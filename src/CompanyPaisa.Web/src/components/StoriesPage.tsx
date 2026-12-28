import { useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import type { CompanyFlow, MacroComparison, ReportsOverview } from '../api/types';
import { money } from '../lib/format';
import { companyPath, Link, personPath, searchPath } from '../lib/router';
import { titled } from '../lib/title';
import { PayMixSection } from './PayMixSection';

const HOURS_PER_YEAR = 365.25 * 24;
const SECONDS_PER_YEAR = 365.25 * 86400;
const SECTOR_COLORS = ['var(--s1)', 'var(--s2)', 'var(--s3)', 'var(--up)', 'var(--flat)', 'var(--down)', 'var(--s4)'];

function fmtHumanDuration(hours: number): string {
  if (!Number.isFinite(hours) || hours <= 0) return '—';
  if (hours < 1 / 60) return `${(hours * 3600).toFixed(1)} sec`;
  if (hours < 1) return `${Math.round(hours * 60)} min`;
  if (hours < 24) return `${hours.toFixed(1)} hrs`;
  return `${(hours / 24).toFixed(1)} days`;
}

/**
 * Editorial Money Flows & Fun Facts page (/stories):
 * 01. Making vs. Spending (Sankey flow)
 * 02. Executive pay in cash and in shares (when switched on; the next ones move down)
 * 03. Bigger Than a Country (States, Cities & Companies vs. World Bank GDPs)
 * 04. One Year of Your Work (Executive & Company pace vs. typical US worker)
 * 05. Quiet Fun Facts
 */
export function StoriesPage({ onLoaded, showPayMix }: { onLoaded: (about: string) => void; showPayMix: boolean }) {
  const [data, setData] = useState<ReportsOverview | null>(null);
  const [error, setError] = useState('');
  const [flowTarget, setFlowTarget] = useState<string>('all');
  const [macroTab, setMacroTab] = useState<'states' | 'cities' | 'companies'>('states');
  const [salary, setSalary] = useState(62000);
  const [live, setLive] = useState(false);
  const [elapsedSec, setElapsedSec] = useState(0);

  useEffect(() => {
    let cancelled = false;
    document.title = titled('Money flows, macro comparisons & fun facts');
    onLoaded('Money flows & fun facts (/stories)');
    api.reportsOverview()
      .then(res => {
        if (cancelled) return;
        setData(res);
        if (res.usMedianWorker.annualPayUsd > 0) {
          setSalary(Math.round(res.usMedianWorker.annualPayUsd / 1000) * 1000);
        }
      })
      .catch(e => {
        if (!cancelled) setError(e instanceof ApiError ? e.message : 'Could not load money stories. Please try again.');
      });
    return () => { cancelled = true; };
  }, [onLoaded]);

  useEffect(() => {
    if (!live) { setElapsedSec(0); return; }
    const start = Date.now();
    const t = setInterval(() => setElapsedSec((Date.now() - start) / 1000), 150);
    return () => clearInterval(t);
  }, [live]);

  if (error) {
    return (
      <main className="wrap page">
        <section className="pane page-card page-missing">
          <h1>Something went wrong</h1>
          <p>{error}</p>
          <Link className="primary" to="/">Back to home</Link>
        </section>
      </main>
    );
  }
  if (!data) return <main className="wrap page"><p className="fine page-loading">Loading money stories…</p></main>;

  const pickedCompany: CompanyFlow | null = flowTarget === 'all'
    ? null
    : data.topCompanies.find(c => c.ticker === flowTarget) ?? null;

  const flowRev = pickedCompany ? pickedCompany.revenueUsd : data.totalRevenueUsd;
  const flowNet = pickedCompany ? pickedCompany.netIncomeUsd : data.totalNetIncomeUsd;
  const flowSpent = pickedCompany ? pickedCompany.spentUsd : data.totalSpentUsd;
  const keepPct = flowRev > 0 ? Math.max(0, Math.min(100, (flowNet / flowRev) * 100)) : 0;
  const spendPct = Math.max(0, 100 - keepPct);

  const macroRows: MacroComparison[] = macroTab === 'states'
    ? data.stateVsCountry
    : macroTab === 'cities'
      ? data.cityVsCountry
      : data.companyVsCountry;
  const macroMax = Math.max(1, ...macroRows.flatMap(r => [r.revenueUsd, r.countryGdpUsd]));

  const chapter = (n: number) => `0${showPayMix ? n : n - 1}`;
  const topCo = data.topCompanies[0];
  const topExecs = data.topExecutives.slice(0, 3);

  return (
    <main className="wrap stories">
      <section className="stories-hero">
        <p className="eyebrow">CompanyPaisa · Money Stories</p>
        <h1>The scale of corporate money, made human.</h1>
        <p className="stories-lede">
          {showPayMix ? 'Five' : 'Four'} quiet perspectives built from {data.totalCompanies.toLocaleString()} public companies’ official filings —
          where the money flows, how states and cities rival nations, and what it looks like next to a typical paycheck.
        </p>
      </section>

      {/* CHAPTER 1: MAKING VS SPENDING SANKEY */}
      <section className="stories-sec">
        <div className="stories-head">
          <div>
            <p className="subh">01 · Money Flow</p>
            <h2>Making money vs. spending money</h2>
            <p className="stories-sub">Revenue is only the beginning. Most of every dollar flows back out to suppliers, payroll, R&amp;D, and taxes.</p>
          </div>
          <div className="chips" role="group" aria-label="Select money flow view">
            <button aria-pressed={flowTarget === 'all'} onClick={() => setFlowTarget('all')}>All companies</button>
            {data.topCompanies.slice(0, 5).map(c => (
              <button key={c.ticker} aria-pressed={flowTarget === c.ticker} onClick={() => setFlowTarget(c.ticker)}>{c.ticker}</button>
            ))}
          </div>
        </div>

        <div className="pane page-card stories-card">
          <div className="sankey-wrap">
            <MoneyFlowSvg
              title={pickedCompany ? `${pickedCompany.name} (${pickedCompany.ticker})` : `${data.totalCompanies.toLocaleString()} Public Companies`}
              totalRev={flowRev}
              spent={flowSpent}
              net={flowNet}
              sectors={pickedCompany ? null : data.sectors}
            />
          </div>
          <div className="stories-flow-foot">
            <p>
              {pickedCompany ? (
                <>
                  <Link className="linkbtn" to={companyPath(pickedCompany.ticker)}>{pickedCompany.name}</Link> brings in{' '}
                  <b className="num">{money(flowRev, 'USD')}</b>, spends roughly <b className="num">{money(flowSpent, 'USD')}</b> ({spendPct.toFixed(1)}%),
                  and keeps <b className="num up">{money(flowNet, 'USD')}</b> ({keepPct.toFixed(1)}%) as net profit.
                </>
              ) : (
                <>
                  Across all {data.totalCompanies.toLocaleString()} reporting companies (<b className="num">{money(flowRev, 'USD')}</b> combined),
                  about <b className="num">{spendPct.toFixed(1)}¢</b> of every dollar goes to implied costs, wages, and taxes — leaving{' '}
                  <b className="num up">{keepPct.toFixed(1)}¢</b> in net profit.
                </>
              )}
            </p>
            <span className="fine">Implied spending = Revenue − Net Income (USD-normalized)</span>
          </div>
        </div>
      </section>

      {showPayMix && <PayMixSection chapter="02" />}

      {/* BIGGER THAN A COUNTRY */}
      <section className="stories-sec">
        <div className="stories-head">
          <div>
            <p className="subh">{chapter(3)} · Scale of Places</p>
            <h2>States, cities &amp; companies vs. countries</h2>
            <p className="stories-sub">Combined public-company revenue matched against {data.gdpSource}.</p>
          </div>
          <div className="chips" role="group" aria-label="Comparison category">
            <button aria-pressed={macroTab === 'states'} onClick={() => setMacroTab('states')}>US States</button>
            <button aria-pressed={macroTab === 'cities'} onClick={() => setMacroTab('cities')}>Cities</button>
            <button aria-pressed={macroTab === 'companies'} onClick={() => setMacroTab('companies')}>1 Company</button>
          </div>
        </div>

        <div className="macro-grid">
          {macroRows.map(row => (
            <article key={`${row.kind}-${row.label}`} className="pane page-card macro-card">
              <div className="macro-top">
                <div>
                  <h3>
                    {row.ticker ? (
                      <Link className="linkbtn" to={companyPath(row.ticker)}>{row.label}</Link>
                    ) : row.placeSlug ? (
                      <Link className="linkbtn" to={searchPath(row.placeSlug, false)}>{row.label}</Link>
                    ) : row.label}
                  </h3>
                  <small>{row.subtitle}</small>
                </div>
                <b className="num macro-val">{money(row.revenueUsd, 'USD')}</b>
              </div>

              <div className="macro-bars">
                <div className="macro-bar-row">
                  <span>{row.label}</span>
                  <div className="macro-track"><i className="a" style={{ width: `${Math.max(5, (row.revenueUsd / macroMax) * 100)}%` }} /></div>
                  <b className="num">{money(row.revenueUsd, 'USD')}</b>
                </div>
                <div className="macro-bar-row">
                  <span>{row.countryName} (GDP)</span>
                  <div className="macro-track"><i className="b" style={{ width: `${Math.max(5, (row.countryGdpUsd / macroMax) * 100)}%` }} /></div>
                  <b className="num">{money(row.countryGdpUsd, 'USD')}</b>
                </div>
              </div>
            </article>
          ))}
        </div>
      </section>

      {/* ONE YEAR OF YOUR WORK */}
      <section className="stories-sec">
        <div className="stories-head">
          <div>
            <p className="subh">{chapter(4)} · Human Scale</p>
            <h2>One year of your work, in corporate time</h2>
            <p className="stories-sub">
              Starts at the typical {data.usMedianWorker.description} ({money(data.usMedianWorker.annualPayUsd, 'USD')}/yr, {data.usMedianWorker.source}) — slide to any annual income.
            </p>
          </div>
          <label className="switch">
            <input type="checkbox" checked={live} onChange={e => setLive(e.target.checked)} />
            <span>Watch in real time</span>
          </label>
        </div>

        <div className="pane page-card stories-card human-card">
          <div className="human-slider-wrap">
            <div className="human-slider-head">
              <label htmlFor="human-salary">Annual income</label>
              <b className="num human-sal">{money(salary, 'USD')} / yr</b>
            </div>
            <input
              id="human-salary"
              type="range"
              min={25000}
              max={300000}
              step={1000}
              value={salary}
              onChange={e => setSalary(Number(e.target.value))}
              className="human-range"
            />
          </div>

          <div className="human-cols">
            {topCo && (
              <div className="human-col accent">
                <span className="human-k">{topCo.name} (Revenue)</span>
                <b className="num human-time">{fmtHumanDuration((salary / topCo.revenueUsd) * HOURS_PER_YEAR)}</b>
                <p>To bring in {money(salary, 'USD')} in worldwide sales (<Link className="linkbtn" to={companyPath(topCo.ticker)}>{topCo.ticker}</Link>, {money(topCo.revenueUsd, 'USD')}/yr).</p>
              </div>
            )}

            {topExecs.slice(0, 2).map(ex => (
              <div key={ex.personId} className="human-col">
                <span className="human-k">
                  <Link className="linkbtn" to={personPath(ex.personId)}>{ex.name}</Link> ({ex.ticker})
                </span>
                <b className="num human-time">{fmtHumanDuration((salary / ex.totalPayUsd) * HOURS_PER_YEAR)}</b>
                <p>Reported {ex.year} pay of {money(ex.totalPayUsd, 'USD')} ({Math.round(ex.totalPayUsd / salary).toLocaleString()}× this income).</p>
              </div>
            ))}
          </div>

          {live && topCo && topExecs[0] && (
            <div className="human-live">
              <span className="human-live-tag">Live ({Math.floor(elapsedSec)}s elapsed)</span>
              <span className="num">Selected income: <b>${(elapsedSec * (salary / SECONDS_PER_YEAR)).toFixed(4)}</b></span>
              <span className="num">{topExecs[0].name}: <b>${(elapsedSec * (topExecs[0].totalPayUsd / SECONDS_PER_YEAR)).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</b></span>
              <span className="num">{topCo.ticker} revenue: <b className="up">${Math.round(elapsedSec * (topCo.revenueUsd / SECONDS_PER_YEAR)).toLocaleString()}</b></span>
            </div>
          )}
        </div>
      </section>

      {/* FUN FACTS */}
      {data.funFacts.length > 0 && (
        <section className="stories-sec">
          <div className="stories-head">
            <div>
              <p className="subh">{chapter(5)} · Highlights</p>
              <h2>Quiet fun facts from the filings</h2>
            </div>
          </div>
          <div className="facts-grid">
            {data.funFacts.map(f => (
              <article key={f.category} className="pane page-card fact-tile">
                <span className="fact-cat">{f.category}</span>
                <b className="num fact-big">{f.headline}</b>
                <p>{f.detail}</p>
                {f.ticker && <Link className="linkbtn" to={companyPath(f.ticker)}>View {f.ticker} →</Link>}
              </article>
            ))}
          </div>
        </section>
      )}
    </main>
  );
}

function MoneyFlowSvg({
  title, totalRev, spent, net, sectors,
}: {
  title: string;
  totalRev: number;
  spent: number;
  net: number;
  sectors: { sector: string; revenueUsd: number }[] | null;
}) {
  const ins = sectors && sectors.length > 0
    ? sectors.map((s, i) => ({ label: s.sector, val: s.revenueUsd, share: totalRev > 0 ? s.revenueUsd / totalRev : 1 / sectors.length, color: SECTOR_COLORS[i % SECTOR_COLORS.length] }))
    : [{ label: title, val: totalRev, share: 1, color: 'var(--s1)' }];

  const multi = ins.length > 1;
  const H = multi ? 240 : 196;
  const Y0 = 38;
  const spendShare = totalRev > 0 ? Math.max(0.05, Math.min(0.95, spent / totalRev)) : 0.9;
  const keepShare = 1 - spendShare;
  const hSpend = Math.max(24, spendShare * H);
  const hKeep = Math.max(24, keepShare * H);

  // Left-side sector nodes get generous minimum height + vertical gap so 2-line labels never collide.
  const leftGap = multi ? 10 : 0;
  const leftHeights = ins.map(item => (multi ? Math.max(30, item.share * H) : H));
  const totalLeftH = leftHeights.reduce((a, b) => a + b, 0) + leftGap * Math.max(0, ins.length - 1);
  const blockH = Math.max(H, totalLeftH);
  const midY0 = Y0 + (blockH - H) / 2;
  const leftY0 = Y0 + (blockH - totalLeftH) / 2;
  const svgH = Math.ceil(Y0 + blockH + 28);

  const midS = midY0 + hSpend / 2;
  const midK = midY0 + hSpend + hKeep / 2;

  let yL = leftY0;
  let yM = midY0;

  return (
    <svg viewBox={`0 0 980 ${svgH}`} className="sankey-svg" role="img" aria-label={`Money flow for ${title}`}>
      <text x="490" y="20" textAnchor="middle" className="sk-title">{title} · {money(totalRev, 'USD')}</text>
      <rect x="478" y={midY0} width="24" height={H} rx="7" fill="var(--accent)" />

      {ins.map((item, idx) => {
        const hL = leftHeights[idx];
        const hM = Math.max(8, item.share * H);
        const midL = yL + hL / 2;
        const midM = yM + hM / 2;
        const node = (
          <g key={item.label}>
            <path d={`M 218 ${midL} C 345 ${midL}, 355 ${midM}, 478 ${midM}`} stroke={item.color} strokeWidth={Math.max(4, hM - 3)} fill="none" opacity="0.34" />
            <rect x="204" y={yL} width="14" height={Math.max(10, hL - 2)} rx="4" fill={item.color} />
            <text x="194" y={midL - 2} textAnchor="end" className="sk-lbl">{item.label}</text>
            <text x="194" y={midL + 13} textAnchor="end" className="sk-val">{money(item.val, 'USD')}</text>
          </g>
        );
        yL += hL + leftGap;
        yM += hM;
        return node;
      })}

      {/* Spent */}
      <path d={`M 502 ${midS} C 635 ${midS}, 645 ${midS - 6}, 762 ${midS - 6}`} stroke="var(--s2)" strokeWidth={Math.max(8, hSpend - 6)} fill="none" opacity="0.4" />
      <rect x="762" y={midY0 - 6} width="14" height={hSpend} rx="4" fill="var(--s2)" />
      <text x="786" y={midS - 8} className="sk-lbl">Spent (Costs, Payroll, Taxes)</text>
      <text x="786" y={midS + 8} className="sk-val">{money(spent, 'USD')} · {(spendShare * 100).toFixed(1)}%</text>

      {/* Net Profit Kept */}
      <path d={`M 502 ${midK} C 635 ${midK}, 645 ${midK + 8}, 762 ${midK + 8}`} stroke="var(--up)" strokeWidth={Math.max(8, hKeep - 6)} fill="none" opacity="0.48" />
      <rect x="762" y={midY0 + hSpend + 8} width="14" height={hKeep} rx="4" fill="var(--up)" />
      <text x="786" y={midK + 6} className="sk-lbl">Kept (Net Profit)</text>
      <text x="786" y={midK + 22} className="sk-val up">{money(net, 'USD')} · {(keepShare * 100).toFixed(1)}%</text>
    </svg>
  );
}
