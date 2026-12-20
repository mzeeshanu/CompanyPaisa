import { describe, expect, it } from 'vitest';
import { HOME_TITLE, titled } from '../lib/title';

describe('SEO title helper', () => {
  it('keeps HOME_TITLE within 60 characters', () => {
    expect(HOME_TITLE.length).toBeLessThanOrEqual(60);
  });

  it('appends brand suffix only when total fits within 60 characters', () => {
    expect(titled('Apple (AAPL) salaries')).toBe('Apple (AAPL) salaries · CompanyPaisa');
    const longTitle = 'International Flavors & Fragrances Inc. (IFF): revenue & pay';
    expect(titled(longTitle)).toBe(longTitle);
  });
});
