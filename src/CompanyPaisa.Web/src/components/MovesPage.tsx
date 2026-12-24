import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api/client';
import type { NewLeader, NewTeam, NewTeamsResponse, ShortStayPerson, ShortStaysResponse, Stay } from '../api/types';
import { MOVE_ROLES, movesQuery, readMovesView, shortCompany, stayBars, stayLabel, stayLength, type MovesView } from '../lib/moves';
import { companyPath, Link, movesPath, personPath, replaceAddress } from '../lib/router';
import { titled } from '../lib/title';

/** Where the timeline starts: pay data begins about here. */
const FIRST_YEAR = 2019;

const day = (iso: string) => new Date(`${iso}T00:00:00Z`).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
const kind = (s: Stay, isLast: boolean) => (s.isShort ? 'short' : isLast && s.toYear == null ? 'now' : 'long');

/**
 * Executive moves (/moves): people who left a listed company after a short stay and joined another, and companies that
 * brought in several new leaders close together. The filters live in the address, so a view can be shared.
 */
export function MovesPage({ onLoaded }: { onLoaded: (about: string) => void }) {
  const [view, setView] = useState<MovesView>(() => readMovesView(location.search));
  const [stays, setStays] = useState<ShortStaysResponse | null>(null);
  const [teams, setTeams] = useState<NewTeamsResponse | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const request = useRef<AbortController | null>(null);

  useEffect(() => { document.title = titled('Executive moves'); onLoaded('Executive moves (/moves)'); }, [onLoaded]);

  const load = (page: number) => {
    request.current?.abort();
    const { signal } = (request.current = new AbortController());
    setLoading(true); setError('');
    const done = view.view === 'stays'
      ? api.shortStays({ maxYears: view.stay, role: view.role, page }, signal)
        .then(r => setStays(old => (page > 1 && old ? { ...r, people: [...old.people, ...r.people] } : r)))
      : api.newTeams({ months: view.months, page }, signal)
        .then(r => setTeams(old => (page > 1 && old ? { ...r, companies: [...old.companies, ...r.companies] } : r)));
    done.then(() => setLoading(false)).catch(e => {
      if (signal.aborted) return;
      setLoading(false);
      setError(e instanceof ApiError ? e.message : 'Could not load executive moves. Please try again.');
    });
  };

  useEffect(() => {
    replaceAddress(movesPath + movesQuery(view));
    load(1);
    return () => request.current?.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps -- load reads the view it is called for
  }, [view]);

  const change = (v: Partial<MovesView>) => setView(old => ({ ...old, ...v }));
  const onStays = view.view === 'stays';
  const data = onStays ? stays : teams;
  const shown = onStays ? stays?.people.length ?? 0 : teams?.companies.length ?? 0;
  const count = !data ? '' : onStays
    ? `${data.total.toLocaleString()} ${data.total === 1 ? 'person' : 'people'}`
    : `${data.total.toLocaleString()} ${data.total === 1 ? 'company' : 'companies'}`;

  return (
    <main className="wrap page mv">
      <section className="mv-hero">
        <h1>Who's moving, and who's hiring</h1>
        <p>Executives who left a public company after a short stay and joined another, and companies that brought in several new leaders close together.</p>
      </section>

      <div className="mv-tools">
        <div className="chips" role="group" aria-label="View">
          <button aria-pressed={onStays} onClick={() => change({ view: 'stays' })}>Short stays</button>
          <button aria-pressed={!onStays} onClick={() => change({ view: 'teams' })}>New leadership teams</button>
        </div>
        {onStays ? (
          <>
            <div className="sel-wrap">
              <select aria-label="Length of stay" value={view.stay} onChange={e => change({ stay: Number(e.target.value) as MovesView['stay'] })}>
                <option value={1}>Stayed about a year</option>
                <option value={2}>Stayed 2 years or less</option>
                <option value={3}>Stayed 3 years or less</option>
              </select>
            </div>
            <div className="sel-wrap">
              <select aria-label="Role" value={view.role} onChange={e => change({ role: e.target.value })}>
                <option value="">All roles</option>
                {MOVE_ROLES.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
            </div>
          </>
        ) : (
          <div className="sel-wrap">
            <select aria-label="Time window" value={view.months} onChange={e => change({ months: Number(e.target.value) as MovesView['months'] })}>
              <option value={6}>3 or more in 6 months</option>
              <option value={12}>3 or more in 12 months</option>
            </select>
          </div>
        )}
        <span className="mv-count" role="status">{loading && !data ? 'Loading…' : count}</span>
      </div>

      <section className="pane mv-card" aria-busy={loading}>
        {error && <p className="mv-empty" role="alert">{error}</p>}
        {!error && data && data.total === 0 && <p className="mv-empty">Nobody matches these filters. Try a longer stay or all roles.</p>}
        {!error && onStays && stays && stays.total > 0 && <StayRows people={stays.people} />}
        {!error && !onStays && teams?.companies.map(t => <Team key={t.company.ticker} team={t} />)}
        {!error && data && shown < data.total && (
          <button className="ghost mv-more" disabled={loading} onClick={() => load(data.page + 1)}>{loading ? 'Loading…' : 'Show more'}</button>
        )}
      </section>

      {onStays ? (
        <p className="mv-foot"><b>How we count.</b> A stay counts as short only when a company filing shows when the person joined, and they then
          joined another public company we cover. Where a filing gives no exact dates, we count the years the company reported paying them,
          so a length can be out by about a year. Moves between related companies, such as spin-offs and sister companies, and interim roles are
          left out. A short stay can have many causes, including a merger or retirement.</p>
      ) : (
        <p className="mv-foot"><b>How we count.</b> New leaders come from the appointments companies announce to the SEC{teams?.since ? `, from ${day(teams.since).replace(/^\d+ /, '')} on` : ''},
          where the announcement also states their pay. Only people hired from outside count. Someone promoted from inside is marked as promoted.
          People are left out when the announcement doesn't say where they came from, and when they came with a merger.</p>
      )}
    </main>
  );
}

function StayRows({ people }: { people: ShortStayPerson[] }) {
  const now = new Date().getUTCFullYear();
  const years = Array.from({ length: now - FIRST_YEAR + 1 }, (_, i) => FIRST_YEAR + i);
  const span = stayBars([{ fromYear: FIRST_YEAR, startKnown: true } as Stay], FIRST_YEAR)[0];
  return (
    <>
      <div className="mv-axis" aria-hidden="true">
        <span />
        <div className="mv-years">{years.map(y => <span key={y} style={{ left: `${((y - FIRST_YEAR) / (now + 1 - FIRST_YEAR)) * span.width}%` }}>{y}</span>)}</div>
        <span>Shortest stay</span>
      </div>
      <ul className="mv-list">{people.map(p => <Person key={p.personId ?? p.name} person={p} />)}</ul>
      <div className="mv-key">
        <span><i className="short" />Short stay</span>
        <span><i className="now" />Latest role</span>
        <span><i className="long" />Longer stay, or start not on record</span>
      </div>
    </>
  );
}

function Person({ person: p }: { person: ShortStayPerson }) {
  const last = p.stays[p.stays.length - 1];
  const bars = stayBars(p.stays, FIRST_YEAR);
  const companies = p.stays.length;
  return (
    <li className="mv-row">
      <div className="mv-who">
        <b>{p.personId ? <Link to={personPath(p.personId)}>{p.name}</Link> : p.name}</b>
        <div>{p.title}, {shortCompany(last.company.name)}</div>
      </div>
      <div>
        <div className="mv-lane" aria-hidden="true">
          {p.stays.map((s, i) => {
            const { left, width, openStart } = bars[i];
            const wide = width >= 7;
            return (
              <div key={s.company.ticker} className="mv-slot" style={{ left: `${left}%`, width: `calc(${width}% - 3px)` }}
                title={`${s.company.name}: ${s.title}, ${stayLabel(s, i === companies - 1)}`}>
                <Link tabIndex={-1} to={companyPath(s.company.ticker)} className={`mv-stay ${kind(s, i === companies - 1)}${openStart ? ' open' : ''}`}>
                  {wide && <span>{shortCompany(s.company.name)}</span>}
                </Link>
                {wide && <span className="mv-len">{stayLabel(s, i === companies - 1)}</span>}
              </div>
            );
          })}
        </div>
        {/* The same stays as text: what phones show, and what screen readers read. */}
        <ol className="mv-steps">
          {p.stays.map((s, i) => (
            <li key={s.company.ticker}>
              <i className={kind(s, i === companies - 1)} aria-hidden="true" />
              <Link to={companyPath(s.company.ticker)}>{shortCompany(s.company.name)}</Link>
              <span>{stayLabel(s, i === companies - 1)}</span>
            </li>
          ))}
        </ol>
      </div>
      <div className="mv-end">
        <b>{stayLength(p.shortest)}</b>
        <small>{companies} companies{p.shortest.sourceFiling && <> · <a href={p.shortest.sourceFiling} target="_blank" rel="noreferrer"
          aria-label={`Filing for ${p.name} at ${p.shortest.company.name}`}>Filing</a></>}</small>
      </div>
    </li>
  );
}

function Team({ team: t }: { team: NewTeam }) {
  return (
    <article className="mv-co">
      <div>
        <h2><Link to={companyPath(t.company.ticker)}>{shortCompany(t.company.name)}</Link> <span className="num">{t.company.ticker}</span></h2>
        <div className="mv-sector">{t.company.sector}</div>
        <div className="mv-big">{t.hired} in {t.months} {t.months === 1 ? 'month' : 'months'}</div>
      </div>
      <ul className="mv-people">{t.leaders.map(l => <Leader key={`${l.name}${l.announcedOn}`} leader={l} />)}</ul>
    </article>
  );
}

function Leader({ leader: l }: { leader: NewLeader }) {
  return (
    <li className={l.promoted ? 'promoted' : undefined}>
      <span className="num">{l.sourceFiling
        ? <a href={l.sourceFiling} target="_blank" rel="noreferrer" aria-label={`Announcement of ${l.name}, ${day(l.announcedOn)}`}>{day(l.announcedOn)}</a>
        : day(l.announcedOn)}</span>
      <b>{l.personId ? <Link to={personPath(l.personId)}>{l.name}</Link> : l.name}</b>
      <span>{l.title}</span>
      {l.promoted ? <span className="mv-from">Promoted from inside</span> : l.previous && (
        <span className="mv-from">Previously at {l.previousTicker ? <Link to={companyPath(l.previousTicker)}>{shortCompany(l.previous)}</Link> : l.previous}</span>
      )}
    </li>
  );
}
