import type { Stay } from '../api/types';

/** What the Executive moves page shows, as its address says it: /moves?stay=1&role=Cfo, /moves?view=teams&months=6. */
export interface MovesView { view: 'stays' | 'teams'; stay: 1 | 2 | 3; role: string; months: 6 | 12 }

export const MOVE_ROLES: [value: string, label: string][] =
  [['Ceo', 'CEO'], ['Cfo', 'CFO'], ['Coo', 'COO'], ['Technology', 'Technology'], ['Legal', 'Legal']];

export function readMovesView(query: string): MovesView {
  const q = new URLSearchParams(query);
  const stay = Number(q.get('stay'));
  const role = MOVE_ROLES.find(([v]) => v.toLowerCase() === q.get('role')?.toLowerCase());
  return {
    view: q.get('view') === 'teams' ? 'teams' : 'stays',
    stay: stay === 1 || stay === 3 ? stay : 2,
    role: role?.[0] ?? '',
    months: q.get('months') === '6' ? 6 : 12,
  };
}

/** Only what differs from the usual view goes in the address. */
export function movesQuery(v: MovesView): string {
  const q = new URLSearchParams();
  if (v.view === 'teams') {
    q.set('view', 'teams');
    if (v.months !== 12) q.set('months', String(v.months));
  } else {
    if (v.stay !== 2) q.set('stay', String(v.stay));
    if (v.role) q.set('role', v.role.toLowerCase());
  }
  return q.size ? `?${q}` : '';
}

const SUFFIX = /[,\s]+(?:inc|incorporated|corp|corporation|co|company|ltd|limited|llc|plc|n\.?v|s\.?a|holdings?|group|\/[a-z]+\/?)\.?$/i;

/** "Illumina, Inc." → "Illumina", so a name fits in a bar. */
export function shortCompany(name: string): string {
  let s = name.trim();
  for (let next = s.replace(SUFFIX, ''); next !== s && next.length > 1; next = s.replace(SUFFIX, '')) s = next;
  return s;
}

/** A date ("2026-01-19") as a point on a scale of years: 2026.05. */
export function yearPoint(iso: string): number {
  const d = new Date(`${iso}T00:00:00Z`);
  const y = d.getUTCFullYear();
  return y + (d.getTime() - Date.UTC(y, 0, 1)) / (Date.UTC(y + 1, 0, 1) - Date.UTC(y, 0, 1));
}

/** "10 months" from dates; "about 2 years" when only years are known. */
export function stayLength(s: Stay): string {
  if (s.months != null) {
    if (s.months < 24) return s.months === 1 ? '1 month' : `${s.months} months`;
    const years = Math.round(s.months / 6) / 2;
    return `${years} years`;
  }
  if (s.years != null) return s.years === 1 ? 'about 1 year' : `about ${s.years} years`;
  return '';
}

const monthYear = (iso: string) => new Date(`${iso}T00:00:00Z`).toLocaleDateString('en-GB', { month: 'short', year: 'numeric', timeZone: 'UTC' });

/** What stands under a stay: its length, or since when. */
export function stayLabel(s: Stay, isLast: boolean, today = new Date()): string {
  if (!isLast || s.toYear != null) return stayLength(s) || (s.toYear != null && !s.startKnown ? `Until ${s.toYear}` : `From ${s.fromYear}`);
  if (s.startsOn) return `${Date.parse(s.startsOn) > today.getTime() ? 'Starts' : 'Since'} ${monthYear(s.startsOn)}`;
  return s.startKnown ? `Since ${s.fromYear}` : `Listed since ${s.fromYear}`;
}

export interface Bar { left: number; width: number; openStart: boolean }

/** Where each stay sits on the timeline, in percent. Bars never overlap: a later job starts where it starts. */
export function stayBars(stays: Stay[], first: number, today = new Date()): Bar[] {
  const now = yearPoint(today.toISOString().slice(0, 10));
  const last = Math.max(now, ...stays.map(s => (s.startsOn ? yearPoint(s.startsOn) + 0.1 : 0)));
  const at = (v: number) => ((Math.min(Math.max(v, first), last) - first) / (last - first)) * 100;
  const starts = stays.map(s => (s.startsOn && new Date(s.startsOn).getUTCFullYear() === s.fromYear ? yearPoint(s.startsOn) : s.fromYear));
  return stays.map((s, i) => {
    const wanted = s.endsOn ? yearPoint(s.endsOn) : s.toYear != null ? s.toYear + 1 : last;
    const end = i + 1 < stays.length ? Math.min(wanted, Math.max(starts[i + 1], starts[i])) : wanted;
    const left = at(starts[i]);
    return { left, width: Math.max(0.8, at(end) - left), openStart: !s.startKnown || starts[i] < first };
  });
}

