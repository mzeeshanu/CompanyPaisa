import { describe, expect, it } from 'vitest';
import { companyPath, movesPath, parseRoute, personPath, placeToken, salariesPath, searchPath, storiesPath } from '../lib/router';

describe('router helpers', () => {
  it('parses all public routes accurately', () => {
    expect(parseRoute('/')).toEqual({ kind: 'home', search: null });
    expect(parseRoute(storiesPath)).toEqual({ kind: 'stories' });
    expect(parseRoute(movesPath)).toEqual({ kind: 'moves' });
    expect(parseRoute('/company/aapl')).toEqual({ kind: 'company', ticker: 'AAPL', salaries: false });
    expect(parseRoute('/company/MSFT/salaries')).toEqual({ kind: 'company', ticker: 'MSFT', salaries: true });
    expect(parseRoute('/executive/tim-cook-123')).toEqual({ kind: 'executive', personId: 'tim-cook-123' });
    expect(parseRoute('/near/84043')).toEqual({ kind: 'home', search: { place: '84043', executives: false, salaries: false } });
    expect(parseRoute('/near/84043/executives')).toEqual({ kind: 'home', search: { place: '84043', executives: true, salaries: false } });
    expect(parseRoute('/near/84043/salaries')).toEqual({ kind: 'home', search: { place: '84043', executives: false, salaries: true } });
  });

  it('builds canonical paths', () => {
    expect(companyPath('googl')).toBe('/company/GOOGL');
    expect(salariesPath('googl')).toBe('/company/GOOGL/salaries');
    expect(personPath('satya-nadella')).toBe('/executive/satya-nadella');
    expect(searchPath('84043', 'companies')).toBe('/near/84043');
    expect(searchPath('84043', 'executives')).toBe('/near/84043/executives');
    expect(searchPath('84043', 'salaries')).toBe('/near/84043/salaries');
  });

  it('prefixes non-US postcodes that collide with US ZIPs', () => {
    expect(placeToken('84043', 'US')).toBe('84043');
    expect(placeToken('SW1A 1AA', 'UK')).toBe('SW1A1AA');
    expect(placeToken('75008', 'FR')).toBe('FR-75008');
    expect(placeToken('54000', 'PK')).toBe('PK-54000');
  });
});
