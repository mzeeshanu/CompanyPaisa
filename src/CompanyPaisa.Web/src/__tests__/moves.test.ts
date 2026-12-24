import { describe, expect, it } from 'vitest';
import type { Stay } from '../api/types';
import { movesQuery, readMovesView, shortCompany, stayBars, stayLabel, stayLength } from '../lib/moves';

const stay = (s: Partial<Stay>): Stay => ({
  company: { ticker: 'A', name: 'A Inc', sector: 'Tech', currency: 'USD' }, title: 'CFO', fromYear: 2022, startKnown: true, startsOn: null, endsOn: null,
  toYear: null, months: null, years: null, isShort: false, sourceFiling: null, ...s,
});
const today = new Date('2026-12-24T12:00:00Z');

describe('executive moves', () => {
  it('keeps the view in the address, leaving out what is usual', () => {
    expect(movesQuery(readMovesView(''))).toBe('');
    for (const q of ['?stay=1&role=cfo', '?view=teams&months=6', '?view=teams']) expect(movesQuery(readMovesView(q))).toBe(q);
    expect(readMovesView('?stay=9&role=boss&months=7')).toEqual({ view: 'stays', stay: 2, role: '', months: 12 });
  });

  it('shortens company names', () => {
    expect(shortCompany('Illumina, Inc.')).toBe('Illumina');
    expect(shortCompany('Quantum Corp /De/')).toBe('Quantum');
    expect(shortCompany('Sirius Xm Holdings Inc.')).toBe('Sirius Xm');
    expect(shortCompany('T-Mobile US, Inc.')).toBe('T-Mobile US');
    expect(shortCompany('Co')).toBe('Co');
  });

  it('says how long, and how sure', () => {
    expect(stayLength(stay({ months: 10 }))).toBe('10 months');
    expect(stayLength(stay({ months: 1 }))).toBe('1 month');
    expect(stayLength(stay({ months: 30 }))).toBe('2.5 years');
    expect(stayLength(stay({ years: 2 }))).toBe('about 2 years');
    expect(stayLabel(stay({ startsOn: '2026-11-18' }), true, today)).toBe('Since Nov 2026');
    expect(stayLabel(stay({ startsOn: '2027-01-05' }), true, today)).toBe('Starts Jan 2027');
    expect(stayLabel(stay({ startKnown: false, fromYear: 2019, toYear: 2020 }), false, today)).toBe('Until 2020');
  });

  it('places stays on the timeline without overlap', () => {
    const bars = stayBars([
      stay({ fromYear: 2011, toYear: 2023 }), stay({ fromYear: 2023, toYear: 2025, endsOn: '2026-01-19' }), stay({ fromYear: 2026, startsOn: '2026-01-19' }),
    ], 2019, today);
    expect(bars[0].left).toBe(0);
    expect(bars[0].openStart).toBe(true);
    for (let i = 1; i < bars.length; i++) expect(bars[i - 1].left + bars[i - 1].width).toBeLessThanOrEqual(bars[i].left + 0.001);
    expect(bars[2].left + bars[2].width).toBeCloseTo(100);
  });
});
