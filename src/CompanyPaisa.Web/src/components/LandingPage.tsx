import { useState } from 'react';
import { api } from '../api/client';
import type { Country, DataMeta } from '../api/types';
import { track } from '../lib/analytics';
import { DISCLAIMER } from '../lib/disclaimer';
import type { Theme } from '../lib/prefs';
import { Link, movesPath, navigate, searchPath, storiesPath } from '../lib/router';
import type { Origin } from './LocationGate';
import { NameSearch } from './NameSearch';
import { ThemeButton } from './TopBar';

interface Props {
  meta: DataMeta | null;
  countries: Country[];
  showExecutives: boolean;
  showMoves: boolean;
  theme: Theme;
  onTheme: (t: Theme) => void;
  onLocated: (origin: Origin) => void;
  onOpenAreas: () => void;
  onOpenAbout: () => void;
  onOpenPrivacy: () => void;
  notice?: string;
}

/**
 * Minimalistic, full-width front door on `/`:
 * - Universal search (company, executive, ZIP/city/state/country) + inline "Near me"
 * - 3 compact entry cards aligned to the exact same span below the search bar
 * - Coverage strip & honest AI-digested data disclaimer anchored at the bottom
 */
export function LandingPage({
  meta, countries, showExecutives, showMoves, theme, onTheme, onLocated, onOpenAreas, onOpenAbout, onOpenPrivacy, notice,
}: Props) {
  const [locating, setLocating] = useState(false);
  const [geoError, setGeoError] = useState(notice ?? '');

  const useNearMe = () => {
    if (!navigator.geolocation) {
      setGeoError('Your browser does not support location — try searching a city, state, or ZIP above.');
      return;
    }
    setLocating(true);
    setGeoError('');
    track('location_gps');
    navigator.geolocation.getCurrentPosition(
      pos => {
        setLocating(false);
        onLocated({
          latitude: pos.coords.latitude,
          longitude: pos.coords.longitude,
          label: 'your location',
          place: 'me',
        });
      },
      () => {
        setLocating(false);
        setGeoError('Could not read your location. Search a ZIP, city, state, or country above, or pick an area below.');
      },
      { timeout: 9000, maximumAge: 600000 },
    );
  };

  const quickLookup = (place: string, executives = false) => {
    track('location_area', place);
    navigate(searchPath(place, executives));
  };

  /** Allows pressing Enter on a bare ZIP / postcode directly from the landing search bar. */
  const onDirectPlace = (query: string) => {
    setGeoError('');
    api.lookup(query)
      .then(hit => {
        const point = { latitude: hit.point.latitude, longitude: hit.point.longitude };
        if (hit.region) {
          onLocated({ ...point, label: hit.region.name, place: query, region: hit.region });
        } else {
          onLocated({
            ...point,
            label: `${hit.city}, ${hit.state}${hit.postalCode ? ` ${hit.postalCode}` : /\d/.test(query) ? ` ${query}` : ''}`,
            place: query,
          });
        }
      })
      .catch(() => setGeoError(`We couldn't find "${query}". Try a company name, ticker, ZIP code, city, or state.`));
  };

  const countryCount = countries.length || 22;

  return (
    <div className="landing">
      <header className="landing-top">
        <div className="landing-wide landing-nav">
          <span className="wordmark">Company<span>Paisa</span></span>
          <nav className="landing-links" aria-label="Primary">
            <button className="landing-link" onClick={() => quickLookup('us')}>Explore</button>
            {showExecutives && (
              <button className="landing-link" onClick={() => quickLookup('us', true)}>Executives</button>
            )}
            {showMoves && <Link className="landing-link" to={movesPath}>Executive moves</Link>}
            <Link className="landing-link" to={storiesPath}>Money Flows</Link>
            <a className="landing-link" href="/swagger" target="_blank" rel="noreferrer">API</a>
            <ThemeButton theme={theme} onTheme={onTheme} />
          </nav>
        </div>
      </header>

      <main className="landing-main">
        <div className="landing-wide">
          <section className="landing-hero">
            <h1>
              Public companies &amp; their<br />financial footprint.
            </h1>
            <p className="landing-sub">
              Company revenue, profit, executive pay, and worker salaries — near you or across {countryCount} countries, straight from public filings.
            </p>

            <div className="landing-core">
              <div className="landing-search pane">
                <NameSearch showExecutives={showExecutives} variant="hero" onSubmitPlace={onDirectPlace} />
                <button className="landing-near" onClick={useNearMe} disabled={locating}>
                  <svg viewBox="0 0 16 16" aria-hidden="true">
                    <path d="M8 14.5s4.8-4.3 4.8-8.1A4.8 4.8 0 0 0 3.2 6.4c0 3.8 4.8 8.1 4.8 8.1z" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="round" />
                    <circle cx="8" cy="6.4" r="1.6" fill="currentColor" />
                  </svg>
                  <span>{locating ? 'Locating…' : 'Near me'}</span>
                </button>
              </div>

              {geoError && <p className="landing-err" role="alert">{geoError}</p>}

              <div className="landing-cards">
                <button className="landing-card pane" onClick={() => quickLookup('us')}>
                  <span className="landing-card-k">Company Income →</span>
                  <b>Revenue &amp; profit near you</b>
                  <p>Public companies around any ZIP, city, state, or country.</p>
                </button>

                <button className="landing-card pane" onClick={() => quickLookup('us', showExecutives)}>
                  <span className="landing-card-k">Executive &amp; Worker Pay →</span>
                  <b>Who gets paid what</b>
                  <p>10-year CEO pay, worker ratios, and H-1B / job-ad salaries.</p>
                </button>

                <button className="landing-card pane" onClick={onOpenAreas}>
                  <span className="landing-card-k">Browse Areas →</span>
                  <b>States, cities &amp; {countryCount} countries</b>
                  <p>Jump straight into US metros, UK, Europe, Canada, ANZ, or Pakistan.</p>
                </button>
              </div>
            </div>
          </section>
        </div>
      </main>

      <footer className="landing-foot">
        <div className="landing-wide landing-foot-inner">
          <div className="landing-stats">
            {meta?.companyCount ? <span><b className="num">{meta.companyCount.toLocaleString()}</b> public companies</span> : null}
            <span><b className="num">{countryCount}</b> countries</span>
            {meta?.locationCount ? <span><b className="num">{meta.locationCount.toLocaleString()}</b> locations</span> : null}
            <span className="landing-sources">SEC EDGAR · UK &amp; EU annual reports · PSX</span>
          </div>

          <div className="landing-disclaimer pane" role="note">
            <p>
              <b>Please note:</b> {DISCLAIMER} Not financial advice — always verify against the company&apos;s original filing.
            </p>
            <span className="landing-foot-links">
              <button className="linkbtn" onClick={onOpenAbout}>About the data</button>
              {' · '}
              <button className="linkbtn" onClick={onOpenPrivacy}>Privacy</button>
              {' · '}
              <a className="linkbtn" href="/swagger" target="_blank" rel="noreferrer">Public API</a>
            </span>
          </div>
        </div>
      </footer>
    </div>
  );
}
