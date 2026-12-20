import { describe, expect, it } from 'vitest';
import { bubbleRadius, currencySymbol, money, pct, tone, total } from '../lib/format';

describe('format helpers', () => {
  it('formats currency symbols and falls back to ISO code', () => {
    expect(currencySymbol('USD')).toBe('$');
    expect(currencySymbol('GBP')).toBe('£');
    expect(currencySymbol('PKR')).toBe('Rs ');
    expect(currencySymbol('CHF')).toBe('CHF ');
  });

  it('formats money across K, M, B, T, negatives, and nulls', () => {
    expect(money(null)).toBe('—');
    expect(money(undefined)).toBe('—');
    expect(money(142000, 'USD')).toBe('$142K');
    expect(money(4_600_000, 'USD')).toBe('$4.6M');
    expect(money(540_000_000, 'GBP')).toBe('£540M');
    expect(money(21_500_000_000, 'USD')).toBe('$21.5B');
    expect(money(3_910_000_000_000, 'USD')).toBe('$3.91T');
    expect(money(-12_400_000, 'EUR')).toBe('−€12.4M');
  });

  it('prefixes approximate totals with ≈', () => {
    expect(total(1_200_000_000_000, 'GBP', true)).toBe('≈£1.20T');
    expect(total(1_200_000_000_000, 'GBP', false)).toBe('£1.20T');
  });

  it('formats percentage growth and tones', () => {
    expect(pct(0.093)).toBe('+9.3%');
    expect(pct(-0.042)).toBe('−4.2%');
    expect(pct(null)).toBe('—');
    expect(tone(0.08)).toBe('up');
    expect(tone(0.01)).toBe('flat');
    expect(tone(-0.05)).toBe('down');
  });

  it('keeps bubbleRadius at or above minimum clickable radius', () => {
    expect(bubbleRadius(0)).toBe(14);
    expect(bubbleRadius(55e9)).toBeCloseTo(62, 1);
  });
});
