import { useEffect, useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react';
import { api, ApiError } from '../api/client';
import type { PayMix, PayMixPerson, PayMixResponse } from '../api/types';
import { track } from '../lib/analytics';
import { money } from '../lib/format';
import {
  flowSides, isZip, PAY_MILES, PAY_ROLES, payQuery, percent, phrasePick, readPayView, readPhrase, searchPicks, share, zipPick,
  type PayPick, type PayScope, type PayView,
} from '../lib/payMix';
import { companyPath, Link, personPath, replaceAddress, storiesPath } from '../lib/router';
import { PayReceivedSection } from './PayReceivedSection';
import { ShareTaxSection } from './ShareTaxSection';

const NARROW = '(max-width:720px)';
function useNarrow(): boolean {
  const [narrow, setNarrow] = useState(() => matchMedia(NARROW).matches);
  useEffect(() => {
    const m = matchMedia(NARROW);
    const on = () => setNarrow(m.matches);
    m.addEventListener('change', on);
    return () => m.removeEventListener('change', on);
  }, []);
  return narrow;
}

const plural = (n: number, one: string, many: string) => `${n.toLocaleString()} ${n === 1 ? one : many}`;
const Num = ({ children }: { children: ReactNode }) => <b className="num">{children}</b>;

/**
 * Money Flows, executive pay: how much is cash and how much is shares, for a place, a company or a person. The choice lives
 * in the address, so a view can be shared.
 */
export function PayMixSection({ chapter }: { chapter: string }) {
  const [view, setView] = useState<PayView>(() => readPayView(location.search));
  const [everyone, setEveryone] = useState(false);
  const [without, setWithout] = useState(false);
  const [data, setData] = useState<PayMixResponse | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [sectors, setSectors] = useState<string[]>([]);
  const request = useRef<AbortController | null>(null);
  const top = useRef<HTMLElement>(null);

  useEffect(() => { api.sectors().then(setSectors).catch(() => {}); }, []);
  // A shared link to a view opens here, not at the top of the page.
  useEffect(() => { if (payQuery(readPayView(location.search))) top.current?.scrollIntoView(); }, []);

  const load = (page: number) => {
    request.current?.abort();
    const { signal } = (request.current = new AbortController());
    setLoading(true); setError('');
    api.payMix({ near: view.near, radiusMiles: view.miles, company: view.company, person: view.person, sector: view.sector, role: view.role, page }, signal)
      .then(r => { setData(old => (page > 1 && old ? { ...r, highestPaid: [...old.highestPaid, ...r.highestPaid] } : r)); setLoading(false); })
      .catch(e => {
        if (signal.aborted) return;
        setLoading(false);
        setError(e instanceof ApiError ? e.message : 'Could not load executive pay. Please try again.');
      });
  };

  useEffect(() => {
    replaceAddress(storiesPath + payQuery(view));
    load(1);
    return () => request.current?.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- load reads the view it is called for
  }, [view]);

  /** A new place, company or person: filters stay only when they still mean something there. */
  const go = (scope: PayScope, filters: { role?: string; sector?: string } = {}, scroll = false) => {
    track('pay_mix_pick', scope.near ?? scope.company ?? (scope.person ? 'person' : 'US'));
    setWithout(false);
    setView({ ...scope, miles: null, role: filters.role ?? '', sector: filters.sector ?? '' });
    if (scroll) top.current?.scrollIntoView({ behavior: matchMedia('(prefers-reduced-motion:reduce)').matches ? 'auto' : 'smooth' });
  };
  const change = (v: Partial<PayView>) => { setWithout(false); setView(old => ({ ...old, ...v })); };

  const kind = data?.scope.kind;
  const single = !!(view.company || view.person);
  const around = !single && !!view.near && (kind === 'City' || kind === 'PostalCode');
  const filtered = !!(view.sector || view.role);
  const picked = !!(view.near || single);

  return (
    <>
      <section className="stories-sec" ref={top} id="executive-pay">
        <div className="stories-head">
          <div>
            <p className="subh">{chapter} · Executive Pay</p>
            <h2>Cash in hand vs. shares in the company</h2>
            <p className="stories-sub">What executives are paid now, and what they are promised in shares and options.</p>
          </div>
          {!single && (
            <div className="chips" role="group" aria-label="What to show">
              <button aria-pressed={!everyone} onClick={() => setEveryone(false)}>Typical executive</button>
              <button aria-pressed={everyone} onClick={() => setEveryone(true)}>Everyone added up</button>
            </div>
          )}
        </div>

        <div className="pay-tools">
          <PaySearch onPick={p => go(p.scope, p)} />
          {picked && data && (
            <button className="region-chip pay-tag" aria-label={`Remove ${data.scope.name} and show the whole US`} onClick={() => go({}, single ? {} : view)}>
              <span>{kind === 'PostalCode' ? `ZIP ${data.scope.name}` : data.scope.name}</span><i aria-hidden="true">×</i>
            </button>
          )}
          {around && (
            <div className="sel-wrap">
              <select aria-label="Distance" value={view.miles ?? (kind === 'City' ? '' : 25)} onChange={e => change({ miles: Number(e.target.value) || null })}>
                {kind === 'City' && <option value="">In the city only</option>}
                {PAY_MILES.map(m => <option key={m} value={m}>Within {m} mi</option>)}
              </select>
            </div>
          )}
          {!single && (
            <>
              <div className="sel-wrap">
                <select aria-label="Sector" value={view.sector} onChange={e => change({ sector: e.target.value })}>
                  <option value="">All sectors</option>
                  {sectors.map(s => <option key={s} value={s}>{s}</option>)}
                </select>
              </div>
              <div className="sel-wrap">
                <select aria-label="Role" value={view.role} onChange={e => change({ role: e.target.value })}>
                  <option value="">All roles</option>
                  {PAY_ROLES.map(r => <option key={r.value} value={r.value}>{r.many}</option>)}
                </select>
              </div>
            </>
          )}
          {filtered && !single && <button className="linkbtn" onClick={() => change({ sector: '', role: '' })}>Clear filters</button>}
        </div>

        <div className="pane page-card stories-card" aria-busy={loading}>
          {error ? <p className="pay-none" role="alert">{error}</p>
            : !data ? <p className="pay-none">Loading executive pay…</p>
              : data.people === 0 ? <p className="pay-none">{nothing(data, filtered, around)}</p>
                : <Figures data={data} view={view} everyone={everyone} without={without} onWithout={setWithout} go={go} />}
        </div>
      </section>

      {data && !error && data.people > 0 && <Lists data={data} go={go} loading={loading} onMore={() => load(data.page + 1)} current={view.person} />}
      {data && !error && data.received && <PayReceivedSection data={data} onPerson={person => go({ person }, {}, true)} />}
      {data && !error && data.people > 0 && data.scope.country === 'US' && <ShareTaxSection data={data} />}
    </>
  );
}

function nothing(d: PayMixResponse, filtered: boolean, around: boolean): string {
  if (d.leftOut > 0 && !filtered) {
    return d.scope.kind === 'Region'
      ? `The reports we read from ${d.scope.name} don’t give cash and shares separately, so there is nothing to show here yet.`
      : `We couldn’t reliably split the pay ${d.scope.inSentence} into cash and shares, so it is left out for now.`;
  }
  if (d.scope.kind === 'Company') return `We have no recent executive pay ${d.scope.inSentence}.`;
  return `No executives ${d.scope.inSentence} match${filtered ? ' these filters. Clear a filter' : ''}${around ? `${filtered ? ' or widen' : '. Widen'} the distance` : ''}.`;
}

type Go = (scope: PayScope, filters?: { role?: string; sector?: string }, scroll?: boolean) => void;

function Figures({ data: d, view, everyone, without, onWithout, go }: {
  data: PayMixResponse; view: PayView; everyone: boolean; without: boolean; onWithout: (on: boolean) => void; go: Go;
}) {
  const narrow = useNarrow();
  const { company, person, state } = d.scope;
  const all = !!company || everyone;
  const pay = all ? (without && !company && d.everyoneElse) || d.everyone : d.typical!;
  const who = PAY_ROLES.find(r => r.value === view.role)?.one ?? 'executive';
  const sector = view.sector && !company ? ` (${view.sector})` : '';
  const split = <><Num>{money(pay.cash)}</Num> in cash and <Num>{money(pay.equity)}</Num> in shares and options</>;
  const title = company ? d.scope.name : `${all ? 'All executives' : `Typical ${who}`} ${d.scope.inSentence}`;
  const place = company && <button className="linkbtn" onClick={() => go({ near: company.place })}>{company.place}</button>;

  return (
    <>
      <div className="sankey-wrap"><PayFlow pay={pay} title={title} narrow={narrow} /></div>
      <div className="stories-flow-foot">
        <p>
          {person ? <><Link className="linkbtn" to={personPath(person.personId)}>{person.name}</Link>, {person.title} at <Link className="linkbtn" to={companyPath(person.company.ticker)}>{person.company.name}</Link>, was paid {split} in {person.year}.</>
            : company ? <><Link className="linkbtn" to={companyPath(company.ticker)}>{company.name}</Link> in {place} paid its {plural(d.people, 'named executive', 'named executives')} {split}.</>
              : all ? <>Executives {d.scope.inSentence}{sector} were paid <Num>{money(pay.total)}</Num>: <Num>{percent(share(pay.cash, pay.total))}</Num> in cash and <Num>{percent(share(pay.equity, pay.total))}</Num> in shares and options.</>
                : <>A typical {who} {d.scope.inSentence}{sector} gets {split}.</>}
          {company && state?.typical && <> Shares and options are <Num>{percent(share(pay.equity, pay.total))}</Num> of it; for a typical executive in {state.name} they are <Num>{percent(share(state.typical.equity, state.typical.total))}</Num>.</>}
          {!company && d.companies < 5 && ' With so few companies, one person’s pay can move these figures a lot.'}
        </p>
        {all && !company && d.everyoneElse && (
          <label className="switch">
            <input type="checkbox" checked={without} onChange={e => onWithout(e.target.checked)} />
            <span>Leave out pay above {money(d.largestAbove)} ({d.largest})</span>
          </label>
        )}
        <span className="fine">
          {person ? `Total ${money(pay.total)}` : company ? 'Each person’s latest year'
            : `${plural(d.people, 'executive', 'executives')} at ${plural(d.companies, 'company', 'companies')}${all ? '' : ` · average of the middle ${d.typicalPeople === 1 ? 'one' : d.typicalPeople.toLocaleString()} by pay`}`}
        </span>
      </div>
      <details className="pay-about">
        <summary>What these figures include</summary>
        <ul>
          <li>Executives named in US companies’ pay tables, usually about five per company. Each person’s latest year, {d.fromYear} or later, in US dollars.</li>
          <li>{d.leftOut > 0 && !person ? `${plural(d.leftOut, 'executive', 'executives')} here ${d.leftOut === 1 ? 'is' : 'are'} left out, because the parts of their pay aren’t given or don’t add up.` : 'Pay whose parts aren’t given or don’t add up is left out.'}</li>
          <li>A place is where the company has its head office. Filings don’t say where an executive lives or pays tax.</li>
          <li>Shares and options are at their reported value on the day they were promised, not what they turned out to be worth. What was received later is shown apart and is never part of these figures.</li>
        </ul>
      </details>
    </>
  );
}

const Legend = () => (
  <div className="legend-row pay-legend">
    <span><i className="i-c" />Cash</span><span><i className="i-e" />Shares and options</span><span><i className="i-r" />Pension and other</span>
  </div>
);

function Lists({ data: d, go, loading, onMore, current }: { data: PayMixResponse; go: Go; loading: boolean; onMore: () => void; current?: string }) {
  const { company } = d.scope;
  const left = company ? 0 : d.people - d.highestPaid.length;
  const personRow = (p: PayMixPerson) => (
    <PayRow key={p.personId} name={p.name} sub={company ? p.title : `${p.title} · ${p.company.name}`} pay={p.pay} end={money(p.pay.total)} on={p.personId === current}
      onClick={() => go({ person: p.personId }, {}, true)} />
  );
  return (
    <>
      {d.highestPaid.length > 0 && (
        <List title={company ? `Executives at ${company.name}` : `Highest paid ${d.scope.inSentence}`} sub={company ? 'Each person’s latest year.' : 'Pick a person to see their pay.'}>
          <div>{d.highestPaid.map(personRow)}</div>
          {left > 0 && <button className="linkbtn page-more" disabled={loading} onClick={onMore}>{loading ? 'Loading…' : `Show more (${left.toLocaleString()} left)`}</button>}
        </List>
      )}
      {d.nearby.length > 0 && (
        <List title="Closest companies" sub="The pay of each company’s named executives, added up.">
          <div>{d.nearby.map(n => (
            <PayRow key={n.company.ticker} name={n.company.name} sub={`${n.company.place} · ${n.distanceMiles < 1 ? 'under a mile' : plural(Math.round(n.distanceMiles), 'mile', 'miles')}`}
              pay={n.pay} end={`${percent(share(n.pay.equity, n.pay.total))} shares`} onClick={() => go({ company: n.company.ticker }, {}, true)} />
          ))}</div>
        </List>
      )}
      {d.places.length > 1 && (
        <List title={d.placesAre === 'City' ? 'Cities side by side' : 'States side by side'}
          sub={`The typical executive in the largest ${d.placesAre === 'City' ? 'cities' : 'states'} with at least five companies.`}>
          <div>{d.places.map(p => (
            <PayRow key={p.key} name={p.name} sub={plural(p.companies, 'company', 'companies')} pay={p.typical} end={`${percent(share(p.typical.equity, p.typical.total))} shares`} on={p.isThis}
              onClick={() => go({ near: p.key }, readPayView(location.search), true)} />
          ))}</div>
        </List>
      )}
    </>
  );
}

const List = ({ title, sub, children }: { title: string; sub: string; children: ReactNode }) => (
  <section className="stories-sec">
    <div className="stories-head"><div><h2>{title}</h2><p className="stories-sub">{sub}</p></div><Legend /></div>
    <div className="pane page-card stories-card pay-list">{children}</div>
  </section>
);

function PayRow({ name, sub, pay, end, on, onClick }: { name: string; sub: string; pay: PayMix; end: string; on?: boolean; onClick: () => void }) {
  const whole = Math.max(0, pay.cash) + Math.max(0, pay.equity) + Math.max(0, pay.other);
  const [c, e, r] = [share(pay.cash, whole), share(pay.equity, whole), share(pay.other, whole)];
  return (
    <button className="similar-row pay-row" aria-pressed={!!on} onClick={onClick}>
      <span className="similar-who"><b>{name}</b><small>{sub}</small></span>
      <span className="mix" role="img" aria-label={`Cash ${percent(c)}, shares and options ${percent(e)}, other ${percent(r)}`}>
        <i className="i-c" style={{ width: `${c * 100}%` }} /><i className="i-e" style={{ width: `${e * 100}%` }} /><i className="i-r" style={{ width: `${r * 100}%` }} />
      </span>
      <span className="num">{end}</span>
    </button>
  );
}

/** The parts of the pay on the left, the total in the middle, cash or shares on the right. On a phone the labels sit on the bands, so it fits the width. */
function PayFlow({ pay, title, narrow }: { pay: PayMix; title: string; narrow: boolean }) {
  const g = narrow
    ? { w: 340, h: 260, left: 0, bar: 8, mid: 160, midW: 14, right: 332, textL: 15, textR: 325, min: 36, foot: 4 }
    : { w: 980, h: 240, left: 274, bar: 14, mid: 478, midW: 24, right: 692, textL: 264, textR: 716, min: 30, foot: 16 };
  const TOP = 38;
  const [parts, kinds] = flowSides(pay, narrow);
  const whole = kinds.reduce((a, k) => a + k.value, 0) || 1;
  const lay = (list: typeof parts, gap: number) => {
    const heights = list.map(x => Math.max(g.min, (x.value / whole) * g.h));
    return { heights, gap, tall: heights.reduce((a, b) => a + b, 0) + gap * (list.length - 1) };
  };
  const [l, r] = [lay(parts, 10), lay(kinds, 12)];
  const block = Math.max(g.h, l.tall, r.tall);
  const midTop = TOP + (block - g.h) / 2;

  const side = (list: typeof parts, at: typeof l, isLeft: boolean) => {
    let y = TOP + (block - at.tall) / 2;
    let yMid = midTop;
    return list.map((x, i) => {
      const height = at.heights[i];
      const band = (x.value / whole) * g.h;
      const outer = y + height / 2;
      const inner = yMid + band / 2;
      const [x1, x2] = isLeft ? [g.left + g.bar, g.mid] : [g.mid + g.midW, g.right];
      const [y1, y2] = isLeft ? [outer, inner] : [inner, outer];
      const cx = (x1 + x2) / 2;
      const text = { x: isLeft ? g.textL : g.textR, textAnchor: (isLeft === narrow ? 'start' : 'end') as 'start' | 'end' };
      const node = {
        band: (
          <g key={`${isLeft}${x.label}`}>
            <path d={`M ${x1} ${y1} C ${cx} ${y1}, ${cx} ${y2}, ${x2} ${y2}`} stroke={`var(--${x.color})`} strokeWidth={Math.max(2, band - 3)} fill="none" opacity={isLeft ? 0.34 : 0.4} />
            <rect x={isLeft ? g.left : g.right} y={y} width={g.bar} height={height - 2} rx="4" fill={`var(--${x.color})`} />
          </g>
        ),
        label: (
          <g key={`${isLeft}${x.label}`}>
            <text {...text} y={outer - 2} className="sk-lbl">{x.label}</text>
            <text {...text} y={outer + 13} className="sk-val">{money(x.value)}{isLeft ? '' : ` · ${((x.value / whole) * 100).toFixed(narrow ? 0 : 1)}%`}</text>
          </g>
        ),
      };
      y += height + at.gap;
      yMid += band;
      return node;
    });
  };
  const nodes = [...side(parts, l, true), ...side(kinds, r, false)];
  const heading = `${title} · ${money(pay.total)}`;

  return (
    <svg viewBox={`0 0 ${g.w} ${Math.ceil(TOP + block + g.foot)}`} className={`sankey-svg${narrow ? ' slim' : ''}`} role="img"
      aria-label={`${title}: ${kinds.map(k => `${k.label} ${money(k.value)}`).join(', ')}`}>
      <text x={g.mid + g.midW / 2} y="20" textAnchor="middle" className="sk-title">{narrow && heading.length > 40 ? money(pay.total) : heading}</text>
      <g>{nodes.map(n => n.band)}</g>
      <rect x={g.mid} y={midTop} width={g.midW} height={g.h} rx="7" fill="var(--accent)" />
      <g>{nodes.map(n => n.label)}</g>
    </svg>
  );
}

/** Things to try before anything is typed; what was picked lately comes first. Kept only while the tab is open. */
const EXAMPLES: PayPick[] = [
  { key: 'l:texas', group: 'Try', label: 'Texas', sub: 'State', scope: { near: 'texas' } },
  { key: 'l:Salt Lake City, UT', group: 'Try', label: 'Salt Lake City, UT', sub: 'City', scope: { near: 'Salt Lake City, UT' } },
  { key: 'c:MSFT', group: 'Try', label: 'Microsoft', sub: 'MSFT · Redmond, WA', scope: { company: 'MSFT' } },
  { ...zipPick('84101'), group: 'Try' },
  { ...phrasePick('Ceo', '', { ...zipPick(''), key: 'l:utah', label: 'Utah', scope: { near: 'utah' } }), group: 'Try' },
];
let recent: PayPick[] = [];

/** One box for a person, company, city, state or ZIP code, and phrases such as "ceos in utah". */
function PaySearch({ onPick }: { onPick: (p: PayPick) => void }) {
  const [text, setText] = useState('');
  const [found, setFound] = useState<{ query: string; picks: PayPick[] } | null>(null);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const box = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLInputElement>(null);
  const listId = useId();
  const narrow = useNarrow();
  const query = text.trim();
  const digits = /^\d+$/.test(query);

  useEffect(() => {
    if (query.length < 2 || digits) { setFound(isZip(query) ? { query, picks: [zipPick(query)] } : null); setActive(0); return; }
    const ctrl = new AbortController();
    const t = setTimeout(async () => {
      try {
        const phrase = readPhrase(query);
        const place = phrase?.place ?? '';
        const [plain, where] = await Promise.all([
          api.searchByName(query, ctrl.signal),
          place.length > 1 && !isZip(place) ? api.searchByName(place, ctrl.signal) : null,
        ]);
        const picks = searchPicks(plain);
        if (!picks.length && !phrase && plain.didYouMean) {
          const meant = searchPicks(await api.searchByName(plain.didYouMean, ctrl.signal))[0];
          if (meant) picks.push({ ...meant, group: 'Did you mean' });
        }
        const at = isZip(place) ? zipPick(place) : (where && searchPicks(where).find(p => p.group === 'Places')) ?? null;
        if (phrase && (at || !place)) {
          const show = phrasePick(phrase.role, phrase.sector, at);
          // "bank of america" is the company, not banks in America.
          const named = plain.companies[0]?.name.toLowerCase().startsWith(query.toLowerCase());
          if (named) picks.push(show); else picks.unshift(show);
        }
        setFound({ query, picks }); setActive(0);
      } catch { /* typed on, or offline: the list stays as it was */ }
    }, 180);
    return () => { clearTimeout(t); ctrl.abort(); };
  }, [query, digits]);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: PointerEvent) => { if (!box.current?.contains(e.target as Node)) setOpen(false); };
    addEventListener('pointerdown', onDown);
    return () => removeEventListener('pointerdown', onDown);
  }, [open]);

  const picks = query ? found?.picks ?? [] : [...recent, ...EXAMPLES.filter(e => !recent.some(r => r.key === e.key))].slice(0, 7);
  const hint = !query ? '' : digits && !isZip(query) ? (query.length < 5 ? 'Keep typing the ZIP code…' : 'US ZIP codes have 5 digits.')
    : found?.query === query && !picks.length ? `No company, executive or place matches “${query}”.` : '';
  const shown = open && (picks.length > 0 || !!hint);

  const pick = (p: PayPick) => {
    recent = [{ ...p, group: 'Recent' }, ...recent.filter(r => r.key !== p.key)].slice(0, 4);
    setText(''); setFound(null); setOpen(false); setActive(0);
    if (matchMedia('(pointer:coarse)').matches) input.current?.blur();
    onPick(p);
  };
  const onKey = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Escape') { if (shown) e.preventDefault(); setOpen(false); return; }
    if (!picks.length) return;
    if (e.key === 'ArrowDown') { e.preventDefault(); if (shown) setActive(a => (a + 1) % picks.length); else setOpen(true); }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive(a => (a - 1 + picks.length) % picks.length); }
    // Only an answer to what is typed now: a slow reply to "tex" isn't what Enter after "texas" means.
    else if (e.key === 'Enter' && shown && (!query || found?.query === query)) { e.preventDefault(); pick(picks[Math.min(active, picks.length - 1)]); }
  };

  return (
    <div className="namesearch" ref={box}>
      <svg className="ns-ico" viewBox="0 0 16 16" aria-hidden="true"><circle cx="7" cy="7" r="4.6" fill="none" stroke="currentColor" strokeWidth="1.6" /><path d="m10.5 10.5 3.5 3.5" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" /></svg>
      <input ref={input} type="search" value={text} placeholder={narrow ? 'Person, company, city, state or ZIP' : 'Find a person, company, city, state or ZIP code'}
        aria-label="Find a person, company, city, state or ZIP code" role="combobox" aria-expanded={shown} aria-controls={listId} aria-autocomplete="list"
        aria-activedescendant={shown && picks.length ? `${listId}-${active}` : undefined} autoComplete="off" spellCheck={false}
        onChange={e => { setText(e.target.value); setOpen(true); }} onFocus={() => setOpen(true)} onClick={() => setOpen(true)} onKeyDown={onKey}
        onBlur={e => { if (e.relatedTarget && !box.current?.contains(e.relatedTarget)) setOpen(false); }} />
      {text && <button className="ns-clear" aria-label="Clear what you typed" onClick={() => { setText(''); input.current?.focus(); }}>×</button>}
      {shown && (
        <div className="ns-list pane" id={listId} role="listbox" aria-label="Matches">
          {hint && <p className="ns-empty">{hint}</p>}
          {picks.map((p, i) => (
            <div key={p.key} role="presentation">
              {p.group !== picks[i - 1]?.group && <p className="ns-h">{p.group}</p>}
              <div id={`${listId}-${i}`} role="option" aria-selected={i === active} className={`ns-opt${i === active ? ' on' : ''}`}
                onMouseEnter={() => setActive(i)} onMouseDown={e => e.preventDefault()} onClick={() => pick(p)}>
                <span className="ns-main"><b>{p.label}</b><small>{p.sub}</small></span>
                {p.amount && <span className="ns-side num">{money(p.amount.value, p.amount.currency)}</span>}
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
