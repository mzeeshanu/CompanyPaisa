import { useEffect, useRef, useState, type FormEvent } from 'react';
import { api, ApiError } from '../api/client';
import type { Country, CoverageArea, Region } from '../api/types';
import { track } from '../lib/analytics';
import { DISCLAIMER } from '../lib/disclaimer';
import { placeToken } from '../lib/router';
import { NameSearch } from './NameSearch';

/**
 * Where a search is centred; `place` is how the address names it ("84043", "FR-75008", "dallas", "texas", or "me" for the
 * visitor's location). With `region` the search is every company in that country or state, not a radius.
 */
export interface Origin { latitude: number; longitude: number; label: string; place: string; region?: Region }

interface Props {
  coverageMiles: number;
  coverage: CoverageArea[];
  onLocated: (origin: Origin) => void;
  showExecutives: boolean;
  /** Shown when the card opens, e.g. when a search address couldn't be found. */
  notice?: string;
  /** Closes the location picker without changing the current page. */
  onClose?: () => void;
}

const SHOWN_METROS = 6;
/** Countries with more areas than this get a search box when the full list is open. */
const SEARCH_FROM = 20;
const US_ZIP = /^\d{5}$/;
const UK_POSTCODE = /^[A-Z]{1,2}\d[A-Z\d]?(\s*\d[A-Z]{2})?$/i;
const CA_POSTCODE = /^[ABCEGHJ-NPRSTVXY]\d[A-Z](\s*\d[A-Z]\d)?$/i;
/**
 * Postcodes sent with their country ("FR-75008", "AU-2000"): 5 digits in France, Italy, Spain, Sweden ("113 56"),
 * Finland, Lithuania, Croatia and Pakistan; 4 in Australia, New Zealand, Denmark, Norway, Belgium, Austria, Luxembourg,
 * Hungary and Slovenia; Poland "00-950"; a Dutch 4 digits with optional letters ("1012 AB").
 */
const EU_POSTCODE: Partial<Record<Country, RegExp>> = {
  FR: /^\d{5}$/, IT: /^\d{5}$/, ES: /^\d{5}$/, NL: /^\d{4}(\s*[A-Z]{2})?$/i, SE: /^\d{3}\s?\d{2}$/, DK: /^\d{4}$/, FI: /^\d{5}$/,
  NO: /^\d{4}$/, PL: /^\d{2}-?\d{3}$/, BE: /^\d{4}$/, AT: /^\d{4}$/, LU: /^\d{4}$/, HU: /^\d{4}$/,
  LT: /^\d{5}$/, HR: /^\d{5}$/, SI: /^\d{4}$/, AU: /^\d{4}$/, NZ: /^\d{4}$/, PK: /^\d{5}$/
};
const EU_EXAMPLES: Partial<Record<Country, string>> = {
  FR: '75008', IT: '20121', ES: '28013', NL: '1012 AB', SE: '113 56', DK: '1050', FI: '00100', NO: '0150', PL: '00-950', BE: '1000',
  AT: '1010', LU: '1855', HU: '1051', LT: '01103', HR: '10000', SI: '1000', AU: '2000', NZ: '1010', PK: '74000'
};
const COUNTRY_NAMES: Record<Country, string> = {
  US: 'United States', CA: 'Canada', UK: 'United Kingdom', FR: 'France', NL: 'Netherlands', IT: 'Italy', ES: 'Spain',
  SE: 'Sweden', DK: 'Denmark', FI: 'Finland', NO: 'Norway', PL: 'Poland', BE: 'Belgium', AT: 'Austria',
  LU: 'Luxembourg', HU: 'Hungary', LT: 'Lithuania', HR: 'Croatia', SI: 'Slovenia',
  AU: 'Australia', NZ: 'New Zealand', PK: 'Pakistan'
};
const SHORT_NAMES: Record<Country, string> = {
  US: 'US', CA: 'Canada', UK: 'UK', FR: 'France', NL: 'Netherlands', IT: 'Italy', ES: 'Spain', SE: 'Sweden', DK: 'Denmark',
  FI: 'Finland', NO: 'Norway', PL: 'Poland', BE: 'Belgium', AT: 'Austria',
  LU: 'Luxembourg', HU: 'Hungary', LT: 'Lithuania', HR: 'Croatia', SI: 'Slovenia', AU: 'Australia', NZ: 'New Zealand', PK: 'Pakistan'
};
const ORDER: Country[] = ['US', 'CA', 'UK', 'FR', 'NL', 'IT', 'ES', 'SE', 'DK', 'FI', 'NO', 'PL', 'BE', 'AT', 'LU', 'HU', 'LT', 'HR', 'SI', 'AU', 'NZ', 'PK'];
/** "US, Canada & UK" */
const listCountries = (cs: Country[]) => cs.map(c => SHORT_NAMES[c]).join(', ').replace(/, ([^,]*)$/, ' & $1');

/** Which tab a browser starts on: en-GB → UK, en-CA / fr-CA → Canada, fr-FR → France, nl → Netherlands… */
function browserCountry(available: Country[]): Country {
  const lang = navigator.language;
  const pick = (c: Country, re: RegExp) => available.includes(c) && re.test(lang);
  if (pick('UK', /-GB$/i)) return 'UK';
  if (pick('CA', /-CA$/i)) return 'CA';
  if (pick('FR', /^fr(-FR)?$/i)) return 'FR';
  if (pick('NL', /^nl/i)) return 'NL';
  if (pick('IT', /^it/i)) return 'IT';
  if (pick('ES', /^es(-ES)?$/i)) return 'ES';
  if (pick('SE', /^sv/i)) return 'SE';
  if (pick('DK', /^da/i)) return 'DK';
  if (pick('FI', /^fi|-FI$/i)) return 'FI';
  if (pick('NO', /^(nb|nn|no)/i)) return 'NO';
  if (pick('PL', /^pl/i)) return 'PL';
  if (pick('BE', /-BE$/i)) return 'BE';
  if (pick('AT', /-AT$/i)) return 'AT';
  if (pick('LU', /^lb|-LU$/i)) return 'LU';
  if (pick('HU', /^hu/i)) return 'HU';
  if (pick('LT', /^lt/i)) return 'LT';
  if (pick('HR', /^hr/i)) return 'HR';
  if (pick('SI', /^sl/i)) return 'SI';
  if (pick('AU', /-AU$/i)) return 'AU';
  if (pick('NZ', /-NZ$/i)) return 'NZ';
  if (pick('PK', /-PK$|^ur/i)) return 'PK';
  return 'US';
}

/** First screen: blurred page behind a small card asking for location or a ZIP / postcode (US, Canada, UK, Europe, Australia, NZ, Pakistan). */
export function LocationGate({ coverageMiles, coverage, onLocated, showExecutives, notice, onClose }: Props) {
  const [zip, setZip] = useState('');
  const [error, setError] = useState(notice ?? '');
  const [busy, setBusy] = useState<'geo' | 'zip' | null>(null);
  const [allMetros, setAllMetros] = useState(false);
  const countries = ORDER.filter(c => coverage.some(a => (a.country ?? 'US') === c));
  // A British, Canadian or European browser starts on its own country's areas.
  const [country, setCountry] = useState<Country>(() => browserCountry(countries));
  const input = useRef<HTMLInputElement>(null);
  const inCountry = coverage.filter(c => (c.country ?? 'US') === country);
  const example = inCountry[0]?.exampleZip ?? coverage[0]?.exampleZip ?? '84043';
  const [find, setFind] = useState('');
  // A long list (the US has over a hundred areas) gets a search box and scrolls inside the card.
  const searchable = inCountry.length > SEARCH_FROM;
  const metros = !allMetros ? inCountry.slice(0, SHOWN_METROS)
    : inCountry.filter(m => m.name.toLowerCase().includes(find.trim().toLowerCase()));

  useEffect(() => { const t = setTimeout(() => input.current?.focus(), 300); return () => clearTimeout(t); }, []);

  // Make sure there is something to show before closing the gate.
  async function accept(o: Origin) {
    const probe = await api.near({ latitude: o.latitude, longitude: o.longitude, radiusMiles: coverageMiles, region: o.region?.code, pageSize: 1 });
    if (probe.totalCount === 0) {
      setError(o.region
        ? `We don't have any public companies in ${o.region.inSentence} yet. Try another place, or pick an area below.`
        : `We don't cover your area yet — there are no companies within ${coverageMiles} miles. Pick one of the areas below.`);
      return;
    }
    onLocated(o);
  }

  function submitZip(e: FormEvent) {
    e.preventDefault();
    track('location_zip');
    return lookupPlace(zip, country);
  }

  /**
   * A postcode (anything with a digit), or a place name: a city ("Dallas", "Portland, OR") centres the search there; a
   * country, state or province ("Texas", "Canada", "UK") shows every company in it. On a European, Australian, NZ or
   * Pakistani tab a postcode goes to the API with its country ("FR-75008"): a bare 75008 would be a US ZIP.
   */
  async function lookupPlace(typed: string, from: Country) {
    const text = typed.trim().replace(/\s+/g, ' ');
    if (!text) { setError('Enter a ZIP code, a city, a state or a country.'); return; }
    const postcode = /\d/.test(text);
    const code = text.toUpperCase();
    const eu = EU_POSTCODE[from];
    let query = text;
    if (postcode) {
      if (eu) {
        if (!eu.test(code)) { setError(`Enter a ${COUNTRY_NAMES[from]} postcode (e.g. ${EU_EXAMPLES[from]}), or a city or country.`); return; }
        query = `${from}-${code}`;
      } else if (!US_ZIP.test(code) && !UK_POSTCODE.test(code) && !CA_POSTCODE.test(code)) {
        setError('Enter a 5-digit US ZIP code, a Canadian postal code (e.g. M5J 2J2), a UK postcode (e.g. SW1A 1AA), or a place name.');
        return;
      } else query = code;
    }
    setBusy('zip'); setError('');
    try {
      const hit = await api.lookup(query);
      const point = { latitude: hit.point.latitude, longitude: hit.point.longitude };
      if (hit.region) await accept({ ...point, label: hit.region.name, place: hit.region.slug, region: hit.region });
      else if (postcode) await accept({ ...point, label: `${hit.city}, ${hit.state} ${hit.postalCode ?? code}`, place: placeToken(code, eu ? from : null) });
      else await accept({ ...point, label: `${hit.city}, ${hit.state}`, place: `${hit.city}, ${hit.state}` });
    } catch (err) {
      setError(err instanceof ApiError && err.status === 404
        ? `We don't recognise "${text}". Try a ZIP code, a city, a state or a country, or pick an area below.`
        : 'Something went wrong looking that up. Please try again.');
    } finally { setBusy(null); }
  }

  function useMyLocation() {
    // The browser permission prompt only appears after this click (never on page load).
    if (!navigator.geolocation) { setError("This browser can't share location. Type a ZIP code or a place instead."); return; }
    track('location_gps');
    setBusy('geo'); setError('');
    navigator.geolocation.getCurrentPosition(
      async p => {
        try { await accept({ latitude: p.coords.latitude, longitude: p.coords.longitude, label: 'your location', place: 'me' }); }
        catch { setError('Something went wrong. Type a ZIP code or a place instead.'); }
        finally { setBusy(null); }
      },
      err => {
        setBusy(null);
        setError(err.code === 1 ? 'Location access was blocked. Type a ZIP code or a place instead.' : "We couldn't find your location. Type a ZIP code or a place instead.");
      },
      { timeout: 9000, maximumAge: 600000 });
  }

  useEffect(() => {
    if (!onClose) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  return (
    <div className="gate" role="dialog" aria-modal="true" aria-labelledby="gateTitle"
      onClick={e => { if (onClose && e.target === e.currentTarget) onClose(); }}>
      <div className="card pane">
        {onClose && <button type="button" className="iconbtn close" aria-label="Close" onClick={onClose}>✕</button>}
        <svg className="mark" viewBox="0 0 52 52" aria-hidden="true">
          <defs>
            <radialGradient id="mg1" cx="34%" cy="28%" r="80%"><stop offset="0" stopColor="#fff" /><stop offset=".35" stopColor="#C9BBFF" /><stop offset="1" stopColor="#3F48E0" /></radialGradient>
            <radialGradient id="mg2" cx="34%" cy="28%" r="80%"><stop offset="0" stopColor="#fff" /><stop offset="1" stopColor="#0E9E67" /></radialGradient>
            <radialGradient id="mg3" cx="34%" cy="28%" r="80%"><stop offset="0" stopColor="#fff" /><stop offset="1" stopColor="#FFB38A" /></radialGradient>
          </defs>
          <circle cx="22" cy="28" r="16" fill="url(#mg1)" />
          <circle cx="40" cy="14" r="8" fill="url(#mg2)" />
          <circle cx="42" cy="38" r="5" fill="url(#mg3)" />
        </svg>
        <p className="eyebrow">Public companies{coverage.length > 1 ? ` · ${coverage.length} areas in ${countries.length > 3 ? `${countries.length} countries` : `the ${listCountries(countries)}`}` : ''}</p>
        <h1 id="gateTitle">Who's making money around you?</h1>
        <p className="lede">See the public companies near you, how big they are and where they're heading. Your location stays in your browser.</p>
        <button className="primary wide" onClick={useMyLocation} disabled={busy !== null}>
          <svg width="16" height="16" viewBox="0 0 16 16" aria-hidden="true"><path d="M8 1.5c-2.8 0-5 2.1-5 4.9C3 10 8 14.5 8 14.5s5-4.5 5-8.1c0-2.8-2.2-4.9-5-4.9z" fill="none" stroke="currentColor" strokeWidth="1.6" /><circle cx="8" cy="6.4" r="1.8" fill="currentColor" /></svg>
          {busy === 'geo' ? 'Locating…' : 'Use my location'}
        </button>
        <div className="or">OR</div>
        <form className="zip" onSubmit={submitZip}>
          <input ref={input} maxLength={60} aria-label="ZIP code or postcode, city, state or country"
            placeholder={EU_EXAMPLES[country] ? `${SHORT_NAMES[country]} postcode, city or country` : countries.length > 1 ? 'ZIP / postcode, city, state or country' : 'ZIP, city, state or country'}
            autoComplete="off" spellCheck={false}
            value={zip} onChange={e => { setZip(e.target.value.replace(/[^\p{L}\p{N} ,.'-]/gu, '')); setError(''); }} />
          <button className="ghost" type="submit" disabled={busy !== null}>{busy === 'zip' ? '…' : 'Go'}</button>
        </form>
        <p className="err" role="alert">{error}</p>
        <div className="gate-find">
          <p className="fine">Looking for a particular {showExecutives ? 'company or person' : 'company'}?</p>
          <NameSearch showExecutives={showExecutives} variant="inline" />
        </div>
        <p className="fine gate-note" role="note">{DISCLAIMER}</p>
        {coverage.length > 0 ? (
          <div className="metros">
            <div className="metros-h">
              <p className="fine">Or jump to an area we cover:</p>
              {countries.length > 1 && (
                <div className="country-tabs" role="tablist" aria-label="Country">
                  {countries.map(c => (
                    <button key={c} role="tab" type="button" aria-selected={country === c} title={COUNTRY_NAMES[c]}
                      onClick={() => { setCountry(c); setAllMetros(false); setFind(''); }}>{c}</button>
                  ))}
                </div>
              )}
            </div>
            {allMetros && searchable && (
              <input className="metro-find" type="search" placeholder="Find a city or state" aria-label="Find a city or state"
                value={find} onChange={e => setFind(e.target.value)} />
            )}
            <div className={`metro-list${allMetros && searchable ? ' all' : ''}`}>
              {metros.map(m => (
                <button key={m.name} type="button" disabled={busy !== null} onClick={() => { track('location_area', m.name); setZip(m.exampleZip); lookupPlace(m.exampleZip, m.country ?? 'US'); }}>{m.name}</button>
              ))}
              {inCountry.length > SHOWN_METROS && (
                <button type="button" className="more" onClick={() => { setAllMetros(a => !a); setFind(''); }}>
                  {allMetros ? 'Fewer' : `+${inCountry.length - SHOWN_METROS} more`}
                </button>
              )}
            </div>
          </div>
        ) : (
          <p className="fine">Try ZIP <b>{example}</b>.</p>
        )}
      </div>
    </div>
  );
}
