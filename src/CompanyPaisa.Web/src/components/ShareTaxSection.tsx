import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from '../api/client';
import type { PayMixResponse, ShareTaxResponse } from '../api/types';
import { track } from '../lib/analytics';
import { money } from '../lib/format';
import { amountAt, change, exampleOf, percent, positionOf } from '../lib/payMix';

/**
 * Executive pay, tax: the same amount in cash or in shares. The amount starts at what the typical executive of the place was
 * promised; for a company or person, of its home state. Never a named person's own tax.
 */
export function ShareTaxSection({ data }: { data: PayMixResponse }) {
  const { scope } = data;
  const example = exampleOf(data);
  const [amount, setAmount] = useState(example.amount);
  const [touched, setTouched] = useState(false);
  const [state, setState] = useState(scope.stateCode ?? '');
  const [before, setBefore] = useState(0);
  const [after, setAfter] = useState(50);
  const [result, setResult] = useState<ShareTaxResponse | null>(null);
  const [error, setError] = useState('');
  const covered = useRef<Set<string> | null>(null);

  // A new place starts a new example; the price changes stay as they were set.
  useEffect(() => { setAmount(example.amount); setTouched(false); }, [example.amount]);
  useEffect(() => { setState(scope.stateCode ?? ''); }, [scope.stateCode, scope.name]);

  // Asked for once the sliders rest, so a drag is one request and not fifty.
  useEffect(() => {
    const ctrl = new AbortController();
    const known = covered.current && !covered.current.has(state) ? '' : state;
    const t = setTimeout(() => {
      const ask = (code: string) => api.shareTax({ amount, otherCash: example.cash, state: code, beforeChange: before / 100, afterChange: after / 100 }, ctrl.signal);
      // The first time we don't know yet which states there are rules for: ask without one, then with it.
      const answer = covered.current ? ask(known) : ask('').then(r => {
        covered.current = new Set(r.states.map(s => s.code));
        return covered.current.has(state) ? ask(state) : r;
      });
      answer.then(r => { setResult(r); setError(''); })
        .catch(e => { if (!ctrl.signal.aborted) setError(e instanceof ApiError ? e.message : 'Could not work out the tax. Please try again.'); });
    }, covered.current ? 200 : 0);
    return () => { clearTimeout(t); ctrl.abort(); };
  }, [amount, example.cash, state, before, after]);

  const missing = result && state && !result.states.some(s => s.code === state);
  const r = result;
  const max = r ? Math.max(r.cash.value, r.received.value, r.sold.kept + r.received.tax + r.sold.tax) : 1;

  return (
    <section className="stories-sec">
      <div className="stories-head">
        <div>
          <p className="subh">Tax</p>
          <h2>The same amount in cash or in shares</h2>
          <p className="stories-sub">An example, not anyone’s tax bill: US federal tax{r ? ` for ${r.taxYear}` : ''}, plus one state. Shares are usually taxed when they are received, not when they are promised.</p>
        </div>
        {r && (
          <div className="sel-wrap">
            <select aria-label="State tax" value={missing ? '' : state} onChange={e => { track('pay_tax_state', e.target.value || 'federal'); setState(e.target.value); }}>
              <option value="">Federal tax only</option>
              {r.states.map(s => <option key={s.code} value={s.code}>{s.name}</option>)}
            </select>
          </div>
        )}
      </div>

      <div className="pane page-card stories-card human-card">
        <div className="tax-knobs">
          <Knob label="Amount" shown={money(amount)} value={positionOf(amount)} min={0} max={100} step={1} onChange={v => { setAmount(amountAt(v)); setTouched(true); }}
            note={`${touched ? '' : `${example.from} `}Paid on top of ${money(example.cash)} in cash.`} />
          <Knob label="Price change before they’re received" shown={change(before)} value={before} min={-80} max={200} step={5} onChange={setBefore} />
          <Knob label="Price change after that" shown={change(after)} value={after} min={-80} max={200} step={5} onChange={setAfter} note="Held for more than a year, then sold." />
        </div>
        {error ? <p className="pay-none" role="alert">{error}</p> : !r ? <p className="pay-none">Working out the tax…</p> : (
          <>
            <div className="human-cols" aria-live="polite">
              <Card title="Kept from cash" kept={r.cash.kept} tax={r.cash.tax} max={max} color="i-c">
                After {money(r.cash.tax)} of tax ({percent(r.cash.taxShare)}), all in the year it is paid.
              </Card>
              <Card title="Kept from shares, on the day received" kept={r.received.kept} tax={r.received.tax} max={max} color="i-e">
                The shares are worth {money(r.received.value)}. Tax of {money(r.received.tax)} ({percent(r.received.taxShare)}) is due even if none are sold.
              </Card>
              <Card title="Kept from shares, sold over a year later" kept={r.sold.kept} tax={r.received.tax + r.sold.tax} max={max} color="i-e" accent>
                {r.sold.gain > 0 ? `The kept shares gain ${money(r.sold.gain)}. That gain is taxed at ${percent(r.sold.taxShare)}, or ${money(r.sold.tax)}.`
                  : r.sold.gain < 0 ? `The kept shares lose ${money(-r.sold.gain)}. The tax already paid doesn’t come back by itself.`
                    : 'No change in price, so no more tax.'}
              </Card>
            </div>
            <div className="stories-flow-foot">
              <p>
                {r.sold.gain > 0 ? <>Shares aren’t taxed less than cash when they arrive. Their later gain is taxed at <b className="num">{percent(r.sold.taxShare)}</b> instead of <b className="num">{percent(r.cash.taxShare)}</b>, but so would the gain on shares bought with the cash.</>
                  : r.sold.gain < 0 ? <>Shares are taxed on their value when they arrive, so a later fall leaves <b className="num">{money(r.sold.kept)}</b>, against <b className="num">{money(r.cash.kept)}</b> from cash.</>
                    : 'Shares aren’t taxed less than cash when they arrive.'}
                {missing && ' We don’t have this state’s rates yet, so this is federal tax only.'}
              </p>
              <span className="fine">General information, not tax advice.</span>
            </div>
            <details className="pay-about">
              <summary>How this is worked out, and the tax sources</summary>
              <ul>
                <li>A single person with the standard deduction, and no other income or deductions. State deductions and city taxes are left out.</li>
                <li>The tax on the shares is paid out of the shares. A loss gives no tax back here; in practice it can lower tax on other gains.</li>
                <li>This is the tax finally due. What a company holds back when it pays can be less.</li>
                <li>Stock options can work differently: most are taxed as pay when used, but one kind (incentive stock options) can be taxed only as a gain. Reports don’t always say which kind it is.</li>
                <li>The state is where the company has its head office. Reports don’t say where an executive pays tax.</li>
                <li>Sources: {r.sources.map((s, i) => <span key={s.url}>{i > 0 && '; '}<a className="linkbtn" href={s.url} target="_blank" rel="noreferrer">{s.name}</a></span>)}.</li>
              </ul>
            </details>
          </>
        )}
      </div>
    </section>
  );
}

function Knob({ label, shown, note, value, min, max, step, onChange }: {
  label: string; shown: string; note?: string; value: number; min: number; max: number; step: number; onChange: (v: number) => void;
}) {
  const id = useId();
  return (
    <div className="human-slider-wrap">
      <div className="human-slider-head"><label htmlFor={id}>{label}</label><b className="num human-sal">{shown}</b></div>
      <input className="human-range" id={id} type="range" min={min} max={max} step={step} value={value} aria-valuetext={shown} onChange={e => onChange(Number(e.target.value))} />
      {note && <p className="fine">{note}</p>}
    </div>
  );
}

function Card({ title, kept, tax, max, color, accent, children }: { title: string; kept: number; tax: number; max: number; color: string; accent?: boolean; children: ReactNode }) {
  return (
    <div className={`human-col${accent ? ' accent' : ''}`}>
      <span className="human-k">{title}</span>
      <b className="num human-time">{money(kept)}</b>
      <div className="mix" role="img" aria-label={`Kept ${money(kept)}, tax ${money(tax)}`}>
        <i className={color} style={{ width: `${(kept / max) * 100}%` }} /><i className="i-t" style={{ width: `${(tax / max) * 100}%` }} />
      </div>
      <p>{children}</p>
    </div>
  );
}
