import type { SalariesNearResponse, SalarySort, SalarySourceFilter } from '../api/types';
import { money } from '../lib/format';
import { companyPath, Link, salariesPath } from '../lib/router';

interface Props {
  data: SalariesNearResponse;
  placeName: string;
  isRegion: boolean;
  query: string;
  onQuery: (q: string) => void;
  source: SalarySourceFilter;
  onSource: (s: SalarySourceFilter) => void;
  sort: SalarySort;
  onSort: (s: SalarySort) => void;
  loading: boolean;
  onMore: () => void;
  loadingMore: boolean;
}

/**
 * Cross-company job salary search ("software engineer near 84043").
 * Shows area-wide median & 25th–75th range, clickable popular role chips, source/sort toggles,
 * and visual pay-band bars for every matching role + company.
 */
export function SalariesView({
  data, placeName, isRegion, query, onQuery, source, onSource, sort, onSort, loading, onMore, loadingMore,
}: Props) {
  const scaleMax = Math.max(1, ...data.items.map(i => i.high));
  const placePhrase = isRegion ? `in ${placeName}` : `near ${placeName}`;

  return (
    <main className={`wrap sal-view${loading ? ' loading' : ''}`}>
      <section className="hero">
        <h1>
          <em>{data.totalMatches.toLocaleString()} salary {data.totalMatches === 1 ? 'band' : 'bands'}</em> {placePhrase}
        </h1>
        <div className="hero-stats">
          {data.overallMedianUsd !== null && (
            <span className="num"><b>{money(data.overallMedianUsd, 'USD')}</b> median</span>
          )}
          {data.overallLowUsd !== null && data.overallHighUsd !== null && (
            <span className="num"><b>{money(data.overallLowUsd, 'USD')} – {money(data.overallHighUsd, 'USD')}</b> typical range</span>
          )}
          <span className="num"><b>{data.totalCompanies.toLocaleString()}</b> {data.totalCompanies === 1 ? 'company' : 'companies'}</span>
          <span className="num"><b>{data.totalFilings.toLocaleString()}</b> filings &amp; ads</span>
        </div>
      </section>

      <section className="pane sal-panel">
        <div className="sal-controls">
          <div className="sal-search-wrap">
            <svg viewBox="0 0 16 16" aria-hidden="true" className="sal-ico">
              <circle cx="7" cy="7" r="4.8" fill="none" stroke="currentColor" strokeWidth="1.5" />
              <path d="M10.8 10.8 14 14" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" />
            </svg>
            <input
              type="search"
              value={query}
              onChange={e => onQuery(e.target.value)}
              placeholder="Search role or company — e.g. Software Engineer, Product Manager, Adobe…"
              aria-label="Search job title or company"
            />
          </div>

          <div className="sal-filters">
            <div className="chips" role="group" aria-label="Salary source">
              <button aria-pressed={source === 'all'} onClick={() => onSource('all')}>All sources</button>
              <button aria-pressed={source === 'postings'} onClick={() => onSource('postings')}>Job ads</button>
              <button aria-pressed={source === 'h1b'} onClick={() => onSource('h1b')}>H-1B filings</button>
            </div>
            <div className="chips" role="group" aria-label="Sort salaries">
              <button aria-pressed={sort === 'filings'} onClick={() => onSort('filings')}>Most roles</button>
              <button aria-pressed={sort === 'median'} onClick={() => onSort('median')}>Highest pay</button>
              {!isRegion && (
                <button aria-pressed={sort === 'distance'} onClick={() => onSort('distance')}>Nearest</button>
              )}
            </div>
          </div>
        </div>

        {data.topTitles.length > 0 && (
          <div className="sal-chips" aria-label="Popular titles in this area">
            <span className="sal-chips-lbl">Popular here:</span>
            {data.topTitles.map(t => (
              <button
                key={t}
                className={`sal-chip${query.toLowerCase() === t.toLowerCase() ? ' active' : ''}`}
                onClick={() => onQuery(query.toLowerCase() === t.toLowerCase() ? '' : t)}
              >
                {t}
              </button>
            ))}
          </div>
        )}

        {data.items.length === 0 ? (
          <div className="sal-empty">
            <p>
              No US salary filings or job ads matched{query ? ` "${query}"` : ''} {placePhrase}.
              {query && <> Try a broader title like <button className="linkbtn" onClick={() => onQuery('Software')}>Software</button> or <button className="linkbtn" onClick={() => onQuery('')}>clear the filter</button>.</>}
            </p>
            <p className="fine">Note: H-1B wage filings and US pay-transparency job ads currently cover US workplaces.</p>
          </div>
        ) : (
          <div className="sal-table-wrap">
            <table className="sal-table">
              <thead>
                <tr>
                  <th>Role &amp; Company</th>
                  <th>Location</th>
                  <th>Source</th>
                  <th>Pay Range (25th–75th)</th>
                  <th className="r">Median</th>
                  <th className="r">Filings</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((item, idx) => {
                  const leftPct = Math.max(0, Math.min(95, (item.low / scaleMax) * 100));
                  const widthPct = Math.max(3, Math.min(100 - leftPct, ((item.high - item.low) / scaleMax) * 100));
                  const medPct = Math.max(1, Math.min(99, (item.median / scaleMax) * 100));
                  return (
                    <tr key={`${item.ticker}-${item.title}-${item.city ?? 'all'}-${item.source}-${idx}`}>
                      <td>
                        <div className="sal-role">
                          <b>{item.title}</b>
                          {item.occupation && <span className="sal-occ">{item.occupation}</span>}
                        </div>
                        <div className="sal-co">
                          <Link className="linkbtn" to={companyPath(item.ticker)}>{item.companyName}</Link>
                          <span className="sal-tk">{item.ticker}</span>
                          <span>·</span>
                          <Link className="linkbtn sal-all-link" to={salariesPath(item.ticker)}>All roles →</Link>
                        </div>
                      </td>
                      <td className="sal-loc">
                        {item.city ? `${item.city}, ${item.state ?? ''}` : item.state ?? 'US-wide'}
                        {item.distanceMiles !== null && <div className="sal-dist num">{item.distanceMiles.toFixed(1)} mi</div>}
                      </td>
                      <td>
                        {item.source === 'postings' ? (
                          item.url ? (
                            <a className="sal-src ad" href={item.url} target="_blank" rel="noreferrer" title="Open current job ad">Job ad ↗</a>
                          ) : <span className="sal-src ad">Job ad</span>
                        ) : (
                          <span className="sal-src h1b">H-1B</span>
                        )}
                      </td>
                      <td>
                        <div className="sal-band-wrap">
                          <div className="sal-band-track">
                            <span className="sal-band-bar" style={{ left: `${leftPct}%`, width: `${widthPct}%` }} />
                            <span className="sal-band-med" style={{ left: `${medPct}%` }} />
                          </div>
                          <div className="sal-band-nums num">
                            <span>{money(item.low, item.currency)}</span>
                            <span>{money(item.high, item.currency)}</span>
                          </div>
                        </div>
                      </td>
                      <td className="r num sal-med-val">{money(item.median, item.currency)}</td>
                      <td className="r num sal-filings">{item.filings.toLocaleString()}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {data.hasMore && (
          <div className="more-row">
            <button className="more-btn" onClick={onMore} disabled={loadingMore}>
              {loadingMore ? 'Loading more…' : `Show more (${(data.totalMatches - data.items.length).toLocaleString()} left)`}
            </button>
          </div>
        )}
      </section>
    </main>
  );
}
