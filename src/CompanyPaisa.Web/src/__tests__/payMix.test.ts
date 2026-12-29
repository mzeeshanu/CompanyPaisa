import { describe, expect, it } from 'vitest';
import type { NameSearchResponse, PayMix, PayMixResponse } from '../api/types';
import { amountAt, change, exampleOf, flowSides, positionOf, payQuery, phrasePick, readPayView, readPhrase, searchPicks, zipPick } from '../lib/payMix';

describe('executive pay chapter', () => {
  it('keeps the view in the address, and leaves out what was not chosen', () => {
    for (const q of ['', '?pay=utah&role=ceo', '?pay=84101&miles=50', '?company=AAPL', '?person=tim-cook-1', '?pay=texas&sector=Software+%26+IT'])
      expect(payQuery(readPayView(q))).toBe(q);
    expect(payQuery(readPayView('?miles=7&role=king'))).toBe('');
  });

  it('reads a role, a sector and a place out of a phrase', () => {
    expect(readPhrase('CEOs in Utah')).toEqual({ role: 'Ceo', sector: '', place: 'utah' });
    expect(readPhrase('software texas')).toEqual({ role: '', sector: 'Software & IT', place: 'texas' });
    expect(readPhrase('bank finance chiefs near 84101')).toEqual({ role: 'Cfo', sector: 'Finance', place: '84101' });
    expect(readPhrase('executives')).toEqual({ role: '', sector: '', place: '' });
    expect(readPhrase('salt lake city')).toBeNull();
    expect(readPhrase('tim cook')).toBeNull();
  });

  it('names a phrase by who and where', () => {
    expect(phrasePick('Ceo', '', null).label).toBe('CEOs in the US');
    expect(phrasePick('', 'Finance', zipPick('84101')).label).toBe('Executives near ZIP 84101');
  });

  it('puts a ticker typed in full before a place', () => {
    const r = (query: string): NameSearchResponse => ({
      query, executives: [], places: [{ label: 'Coin, IA', place: 'Coin, IA', region: null }],
      companies: [{ ticker: 'COIN', name: 'Coinbase', exchange: 'NASDAQ', sector: 'Finance', city: null, state: null, ttmRevenue: 1, currency: 'USD' }],
    });
    expect(searchPicks(r('coin'))[0].label).toBe('Coinbase');
    expect(searchPicks(r('coi'))[0].label).toBe('Coin, IA');
    const started = { ...r('coi'), places: [], placesLike: r('coi').places };   // only the start of a city: after the companies
    expect(searchPicks(started).map(p => p.label)).toEqual(['Coinbase', 'Coin, IA']);
  });

  it('starts the tax example at the typical executive, never at a named person', () => {
    const pay = (cash: number, equity: number): PayMix => ({ salary: cash, cashIncentives: 0, shares: equity, options: 0, other: 0, cash, equity, total: cash + equity });
    const d = (kind: string, typical: PayMix | null, home: PayMix | null) =>
      ({ scope: { kind, inSentence: 'in Utah', state: home && { key: 'utah', name: 'Utah', typical: home } }, typical }) as unknown as PayMixResponse;
    expect(exampleOf(d('Region', pay(800_000, 900_000), null))).toMatchObject({ amount: 900_000, cash: 800_000 });
    expect(exampleOf(d('Person', pay(15e6, 57e6), pay(800_000, 900_000)))).toEqual({ amount: 900_000, cash: 800_000, from: 'What a typical executive in Utah was promised in shares and options.' });
    expect(exampleOf(d('Company', pay(15e6, 57e6), null))).toEqual({ amount: 500_000, cash: 500_000, from: '' });
  });

  it('moves the amount in round steps', () => {
    expect([0, 40, 100].map(amountAt)).toEqual([100_000, 1_000_000, 32_000_000]);
    expect([100_000, 1_000_000, 99e6].map(positionOf)).toEqual([0, 40, 100]);
    expect([50, 0, -20].map(change)).toEqual(['+50%', '0%', '−20%']);
  });

  it('draws only the parts that were paid', () => {
    const [parts, kinds] = flowSides({ salary: 1, cashIncentives: 0, shares: 2, options: 0, other: -1, cash: 1, equity: 2, total: 2 }, false);
    expect(parts.map(p => p.label)).toEqual(['Salary', 'Shares']);
    expect(kinds.map(p => p.label)).toEqual(['Cash', 'Shares and options']);
  });
});
