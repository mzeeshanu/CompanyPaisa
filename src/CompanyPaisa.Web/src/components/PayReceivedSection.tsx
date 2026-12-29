import type { PayMixPerson, PayMixResponse } from '../api/types';
import { money } from '../lib/format';
import { share } from '../lib/payMix';

/**
 * Executive pay, what equity brought in: shares and options promised in a year beside those received in it. They are different
 * awards, usually years apart, so they are never added up.
 */
export function PayReceivedSection({ data: d, onPerson }: { data: PayMixResponse; onPerson: (id: string) => void }) {
  const r = d.received;
  if (!r) return null;
  const { person } = d.scope;
  const max = Math.max(r.promised, r.received, 1);
  const people = d.scope.kind === 'Company' ? 'executives' : 'executives here';
  const top = person ? [] : r.most;
  const widest = Math.max(1, ...top.flatMap(p => [p.received!.total, p.pay.equity]));
  const who = person ? person.name : 'The middle executive';
  const got = person?.received;
  const from = got ? [got.shares > 0 && `${money(got.shares)} from shares that became theirs`, got.options > 0 && `${money(got.options)} from options they used`].filter(Boolean) : [];

  return (
    <section className="stories-sec">
      <div className="stories-head">
        <div>
          <h2>Promised vs. received</h2>
          <p className="stories-sub">Shares and options take years to become theirs. This compares what was promised in a year with what earlier promises brought in.</p>
        </div>
        <div className="legend-row pay-legend"><span><i className="i-e" />Received</span><span><i className="i-p" />Promised</span></div>
      </div>
      <div className="pane page-card stories-card human-card">
        <div className="human-cols pay-two">
          <Amount title={`${who} was promised`} value={r.promised} max={max} color="i-p" text="In shares and options, at their value on the day they were promised." />
          <Amount title={`${who} received`} value={r.received} max={max} color="i-e" accent
            text={got && got.total > 0 ? `${from.join(' and ')}, before tax.` : 'From shares that became theirs and options they used, before tax.'} />
        </div>
        <div className="stories-flow-foot">
          <p>
            {person ? <>These are different awards. The shares and options promised in {person.year} may be worth more or less by the time they arrive.</>
              : <><b className="num">{r.receivedMore.toLocaleString()}</b> of {r.people.toLocaleString()} {people} received more than they were promised that year. The two amounts are different awards, so don’t add them up.</>}
          </p>
          {!person && r.people < d.people && <span className="fine">{(d.people - r.people).toLocaleString()} left out: their filing doesn’t say, or we couldn’t read it</span>}
        </div>
        {top.length > 0 && (
          <div className="pay-list pay-most">
            <h3>Received the most</h3>
            {top.map(p => <Row key={p.personId} person={p} widest={widest} inCompany={d.scope.kind === 'Company'} onClick={() => onPerson(p.personId)} />)}
          </div>
        )}
      </div>
    </section>
  );
}

function Amount({ title, value, max, color, text, accent }: { title: string; value: number; max: number; color: string; text: string; accent?: boolean }) {
  return (
    <div className={`human-col${accent ? ' accent' : ''}`}>
      <span className="human-k">{title}</span>
      <b className="num human-time">{money(value)}</b>
      <div className="mix" aria-hidden="true"><i className={color} style={{ width: `${share(value, max) * 100}%` }} /></div>
      <p>{text}</p>
    </div>
  );
}

function Row({ person: p, widest, inCompany, onClick }: { person: PayMixPerson; widest: number; inCompany: boolean; onClick: () => void }) {
  const got = p.received!.total;
  return (
    <button className="similar-row pay-row" onClick={onClick}>
      <span className="similar-who"><b>{p.name}</b><small>{inCompany ? p.title : `${p.title} · ${p.company.name}`} · {p.year}</small></span>
      <span className="pay-bars" role="img" aria-label={`Received ${money(got)}, promised ${money(p.pay.equity)}`}>
        <span className="mix"><i className="i-e" style={{ width: `${(got / widest) * 100}%` }} /></span>
        <span className="mix"><i className="i-p" style={{ width: `${(p.pay.equity / widest) * 100}%` }} /></span>
      </span>
      <span className="num">{money(got)}</span>
    </button>
  );
}
