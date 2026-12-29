import type { NameSearchPlace, NameSearchResponse, PayMix, PayMixResponse } from '../api/types';

/**
 * What the executive pay chapter shows, as its address says it: /stories?pay=utah&role=ceo, /stories?pay=84101&miles=50,
 * /stories?company=AAPL. Nothing = the whole United States.
 */
export interface PayScope { near?: string; company?: string; person?: string }
export interface PayView extends PayScope { miles: number | null; sector: string; role: string }

export const PAY_ROLES: { value: string; one: string; many: string; words: RegExp }[] = [
  { value: 'Ceo', one: 'CEO', many: 'CEOs', words: /\b(ceos?|chief executives?( officers?)?)\b/ },
  { value: 'Cfo', one: 'finance chief', many: 'Finance chiefs', words: /\b(cfos?|(finance|financial) (chiefs?|officers?)|chief financial officers?)\b/ },
  { value: 'Coo', one: 'operating chief', many: 'Operating chiefs', words: /\b(coos?|operating (chiefs?|officers?)|chief operating officers?)\b/ },
  { value: 'Legal', one: 'top lawyer', many: 'Top lawyers', words: /\b(lawyers?|top lawyers?|general counsels?|legal chiefs?)\b/ },
  { value: 'Technology', one: 'technology chief', many: 'Technology chiefs', words: /\b(ctos?|cios?|technology (chiefs?|officers?)|chief technology officers?)\b/ },
  { value: 'Other', one: 'other executive', many: 'Other executives', words: /\bother executives?\b/ },
];

const SECTOR_WORDS: [RegExp, string][] = [
  [/\b(software|tech|technology)\b/, 'Software & IT'], [/\b(banks?|banking|finance|financial|insurance)\b/, 'Finance'],
  [/\b(healthcare|health|biotech|pharma)\b/, 'Healthcare'], [/\b(energy|oil|utilities)\b/, 'Energy & utilities'],
  [/\b(retail|consumer)\b/, 'Consumer & retail'], [/\bindustrials?\b/, 'Industrials'], [/\b(mining|materials)\b/, 'Materials'],
  [/\b(semiconductors?|chips|chipmakers?)\b/, 'Semiconductors'], [/\b(media|telecom)\b/, 'Media & telecom'],
  [/\b(airlines?|transportation)\b/, 'Transportation'], [/\beducation\b/, 'Education'], [/\bhardware\b/, 'Technology hardware'], [/\breal estate\b/, 'Real estate'],
];
const FILLER = /\b(executives?|companies|company|pay|in|at|near|the|of|around|from|and|all)\b/g;

export const PAY_MILES = [10, 25, 50, 100];
export const isZip = (text: string) => /^\d{5}$/.test(text);

/** "ceos in utah", "software texas": the role and sector it names, and the place left over ('' = the whole US). Null when it names neither. */
export function readPhrase(text: string): { role: string; sector: string; place: string } | null {
  let rest = text.toLowerCase().replace(/[^\p{L}\p{N}&]+/gu, ' ').trim();
  const role = PAY_ROLES.find(r => r.words.test(rest));
  if (role) rest = rest.replace(role.words, ' ');
  const sector = SECTOR_WORDS.find(([w]) => w.test(rest));
  if (sector) rest = rest.replace(sector[0], ' ');
  if (!role && !sector && !/\bexecutives?\b/.test(rest)) return null;
  return { role: role?.value ?? '', sector: sector?.[1] ?? '', place: rest.replace(FILLER, ' ').replace(/\s+/g, ' ').trim() };
}

export function readPayView(query: string): PayView {
  const q = new URLSearchParams(query);
  const miles = Number(q.get('miles'));
  const [person, company, near] = [q.get('person'), q.get('company'), q.get('pay')];
  return {
    ...(person ? { person } : company ? { company } : near ? { near } : {}),
    miles: PAY_MILES.includes(miles) ? miles : null,
    sector: q.get('sector') ?? '',
    role: PAY_ROLES.find(r => r.value.toLowerCase() === q.get('role')?.toLowerCase())?.value ?? '',
  };
}

/** Only what was chosen goes in the address. */
export function payQuery(v: PayView): string {
  const q = new URLSearchParams();
  if (v.person) q.set('person', v.person);
  else if (v.company) q.set('company', v.company);
  else {
    if (v.near) q.set('pay', v.near);
    if (v.miles) q.set('miles', String(v.miles));
    if (v.sector) q.set('sector', v.sector);
    if (v.role) q.set('role', v.role.toLowerCase());
  }
  return q.size ? `?${q}` : '';
}

/** Something to pick in the search box. */
export interface PayPick { key: string; group: string; label: string; sub: string; amount?: { value: number; currency: string }; scope: PayScope; role?: string; sector?: string }

export const zipPick = (zip: string): PayPick => ({ key: `z:${zip}`, group: 'Places', label: `ZIP ${zip}`, sub: 'Companies within 25 miles', scope: { near: zip } });

const placePick = (p: NameSearchPlace): PayPick => ({
  key: `l:${p.place}`, group: 'Places', label: p.label, sub: p.region ? (p.region.kind === 'Country' ? 'Country' : 'State') : 'City', scope: { near: p.place },
});

/** The site's search answer as things to pick here: the best named group first, as the visitor most likely meant it. */
export function searchPicks(r: NameSearchResponse): PayPick[] {
  const typed = r.query.trim().toLowerCase();
  const places = (r.places ?? []).map(placePick);
  const states = (r.placesLike ?? []).filter(p => p.region).map(placePick);
  const cities = (r.placesLike ?? []).filter(p => !p.region).map(placePick);
  const companies: PayPick[] = r.companies.map(c => ({ key: `c:${c.ticker}`, group: 'Companies', label: c.name, sub: `${c.ticker}${c.city ? ` · ${c.city}, ${c.state}` : ''}`, scope: { company: c.ticker } }));
  const people: PayPick[] = r.executives.map(e => ({
    key: `p:${e.personId}`, group: 'Executives', label: e.name, sub: `${e.title} · ${e.company.name}`,
    amount: { value: e.latestTotalPay, currency: e.company.currency ?? 'USD' }, scope: { person: e.personId },
  }));
  const ticker = r.companies[0]?.ticker.toLowerCase() === typed && typed.length > 2;
  if (ticker) return [...companies, ...places, ...people];
  // The start of a state comes before companies ("calif"); the start of a city ("app" → Appleton) only when the place itself is named.
  return places.length ? [...places, ...states, ...cities, ...companies, ...people] : [...states, ...companies, ...cities, ...people];
}

/** "ceos in utah" as one thing to pick, once its place is known (null place = the whole US). */
export function phrasePick(role: string, sector: string, place: PayPick | null): PayPick {
  const who = PAY_ROLES.find(r => r.value === role)?.many ?? 'Executives';
  return {
    key: `f:${role}:${sector}:${place?.key ?? 'us'}`, group: 'Show', role, sector, scope: place?.scope ?? {},
    label: `${who} ${place ? (place.key.startsWith('z:') ? `near ${place.label}` : `in ${place.label.replace(/^United States$/, 'the US').replace(/^United /, 'the United ')}`) : 'in the US'}`, sub: sector || 'All sectors',
  };
}

export const share = (part: number, whole: number) => (whole > 0 ? Math.max(0, part) / whole : 0);
export const percent = (x: number) => `${Math.round(x * 100)}%`;

export interface FlowPart { label: string; value: number; color: string }
/** The two sides of the drawing: what the pay is made of, and whether it is cash or shares. */
export function flowSides(p: PayMix, narrow: boolean): [FlowPart[], FlowPart[]] {
  const some = (x: FlowPart) => x.value > 0;
  return [
    [
      { label: 'Salary', value: p.salary, color: 's3' },
      { label: narrow ? 'Bonus and incentives' : 'Bonus and cash incentives', value: p.cashIncentives, color: 's3' },
      { label: 'Shares', value: p.shares, color: 's1' }, { label: 'Stock options', value: p.options, color: 's1' },
      { label: 'Pension and other', value: p.other, color: 's4' },
    ].filter(some),
    [
      { label: 'Cash', value: p.cash, color: 's3' }, { label: 'Shares and options', value: p.equity, color: 's1' },
      { label: 'Pension and other', value: p.other, color: 's4' },
    ].filter(some),
  ];
}

/** Where the tax example starts: the typical executive of the place, or of a company's or person's home state (never the person's own pay). */
export function exampleOf(d: PayMixResponse): { amount: number; cash: number; from: string } {
  const single = d.scope.kind === 'Company' || d.scope.kind === 'Person';
  const typical = single ? d.scope.state?.typical : d.typical;
  if (!typical || typical.equity <= 0) return { amount: 500_000, cash: typical?.cash ?? 500_000, from: '' };
  const amount = Math.max(100_000, typical.equity);
  return { amount, cash: typical.cash, from: amount > typical.equity ? '' : `What a typical executive ${single ? `in ${d.scope.state!.name}` : d.scope.inSentence} was promised in shares and options.` };
}

/** The amount slider runs from $100K to about $30M, each step the same percentage more, on round amounts. */
export function amountAt(position: number): number {
  const x = 10 ** (5 + (position / 100) * 2.5);
  const step = 10 ** (Math.floor(Math.log10(x) + 1e-9) - 1);
  return Math.round(x / step) * step;
}
export const positionOf = (amount: number) => Math.round(Math.min(100, Math.max(0, ((Math.log10(amount) - 5) / 2.5) * 100)));

/** 50 → "+50%", -20 → "−20%". */
export const change = (percentage: number) => `${percentage > 0 ? '+' : percentage < 0 ? '−' : ''}${Math.abs(percentage)}%`;
