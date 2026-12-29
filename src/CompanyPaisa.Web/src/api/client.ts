import type {
  ClientConfig, CompanyDetail, CompanyInsights, RoleFilter, CompanySort, DataMeta, ExecutiveDetail, ExecutiveSort, ExecutivesNearResponse,
  ExecutivesResponse, FinancialsResponse, GeoLookup, JobSalariesResponse, NameSearchResponse, NearbyResponse, PeriodType, ProblemDetails,
  NewTeamsResponse, PayMixResponse, ReportsOverview, ShareTaxResponse, ShortStaysResponse, SalariesNearResponse, SalarySort, SalarySourceFilter,
} from './types';

/** Error carrying the API's problem details; `message` is safe to show to users. */
export class ApiError extends Error {
  constructor(public readonly status: number, public readonly problem: ProblemDetails | null) {
    super(problem?.detail ?? firstFieldError(problem) ?? problem?.title ?? `Request failed (${status}).`);
  }
}

function firstFieldError(p: ProblemDetails | null): string | undefined {
  return p?.errors ? Object.values(p.errors).flat()[0] : undefined;
}

// The website only talks to the public API — the same one other apps use.
const BASE = '/api/v1';

async function get<T>(path: string, params?: Record<string, string | number | boolean | null | undefined>, signal?: AbortSignal): Promise<T> {
  const qs = new URLSearchParams();
  for (const [k, v] of Object.entries(params ?? {})) if (v !== undefined && v !== null && v !== '') qs.set(k, String(v));
  const url = `${BASE}${path}${qs.size ? `?${qs}` : ''}`;
  const init: RequestInit = { signal, headers: { Accept: 'application/json' } };
  await sitePass();
  let res = await fetch(url, init);
  // The page's pass to the API ran out (it was left open for hours, or the server restarted): get a new one, try again once.
  if (res.status === 401 && (await renewSession())) res = await fetch(url, init);
  if (!res.ok) {
    let problem: ProblemDetails | null = null;
    try { problem = await res.json(); } catch { /* not JSON */ }
    throw new ApiError(res.status, problem);
  }
  return res.json() as Promise<T>;
}

/**
 * The website's pass to the API is a cookie from /api/session (pages don't carry one, so Cloudflare can cache them). The
 * site asks for it once when it starts; every API call waits for that. (Nothing is stored for it beyond the cookie itself.)
 */
let pass: Promise<boolean> | null = null;
export function sitePass(): Promise<boolean> {
  pass ??= renewSession();
  return pass;
}

/** One renewal at a time, however many calls failed together. */
let renewing: Promise<boolean> | null = null;
function renewSession(): Promise<boolean> {
  renewing ??= fetch('/api/session', { credentials: 'same-origin' })
    .then(r => r.ok, () => false)
    .finally(() => setTimeout(() => { renewing = null; }, 10_000));
  return renewing;
}

/** Rows of the ranked company list fetched at a time ("Show more" asks for the next page). */
export const LIST_PAGE = 100;
/** Executives load a page at a time — a big city has thousands. */
export const EXECUTIVES_PAGE = 200;

export interface NearbyQuery {
  latitude: number; longitude: number; radiusMiles: number;
  /** A country or state code ("US", "US-TX"): every company there, instead of the radius. */
  region?: string;
  sector?: string; headquarteredOnly?: boolean; sort?: CompanySort; pageSize?: number;
  /** The list's page, its opposite order, and a name / ticker search (narrows the list only). */
  page?: number; reverse?: boolean; search?: string;
  /** Also every company in the area as a bubble: once per search, not for each page. */
  includeBubbles?: boolean;
}

export const api = {
  clientConfig: () => get<ClientConfig>('/client-config'),
  meta: () => get<DataMeta>('/meta'),
  sectors: () => get<string[]>('/sectors'),
  lookup: (q: string) => get<GeoLookup>('/geo/lookup', { q }),
  searchByName: (q: string, signal?: AbortSignal) => get<NameSearchResponse>('/search', { q, limit: 5 }, signal),
  near: (q: NearbyQuery, signal?: AbortSignal) =>
    get<NearbyResponse>('/companies/near', {
      latitude: q.latitude, longitude: q.longitude, radiusMiles: q.radiusMiles, region: q.region,
      sector: q.sector, headquarteredOnly: q.headquarteredOnly || undefined, sort: q.sort, reverse: q.reverse || undefined,
      search: q.search || undefined, includeBubbles: q.includeBubbles || undefined, page: q.page, pageSize: q.pageSize ?? LIST_PAGE,
    }, signal),
  company: (ticker: string) => get<CompanyDetail>(`/companies/${encodeURIComponent(ticker)}`),
  insights: (ticker: string) => get<CompanyInsights>(`/companies/${encodeURIComponent(ticker)}/insights`),
  salaries: (ticker: string) => get<JobSalariesResponse>(`/companies/${encodeURIComponent(ticker)}/salaries`),
  financials: (ticker: string, period: PeriodType, years?: number) =>
    get<FinancialsResponse>(`/companies/${encodeURIComponent(ticker)}/financials`, { period, years }),
  executives: (ticker: string, years = 5) =>
    get<ExecutivesResponse>(`/companies/${encodeURIComponent(ticker)}/executives`, { years }),
  executivesNear: (q: ExecutivesNearQuery, signal?: AbortSignal) =>
    get<ExecutivesNearResponse>('/executives/near', {
      latitude: q.latitude, longitude: q.longitude, radiusMiles: q.radiusMiles, region: q.region, sector: q.sector,
      headquarteredOnly: q.headquarteredOnly || undefined, includeFormer: q.includeFormer || undefined, search: q.search, role: q.role, sort: q.sort, years: q.years, page: q.page, pageSize: q.pageSize ?? EXECUTIVES_PAGE,
    }, signal),
  executive: (personId: string) => get<ExecutiveDetail>(`/executives/${encodeURIComponent(personId)}`),
  salariesNear: (q: SalariesNearQuery, signal?: AbortSignal) =>
    get<SalariesNearResponse>('/salaries/near', {
      latitude: q.latitude, longitude: q.longitude, radiusMiles: q.radiusMiles, region: q.region,
      q: q.q || undefined, source: q.source && q.source !== 'all' ? q.source : undefined,
      sector: q.sector || undefined, sort: q.sort, page: q.page, pageSize: q.pageSize ?? 60,
    }, signal),
  shortStays: (q: { maxYears: number; role?: string; page?: number }, signal?: AbortSignal) =>
    get<ShortStaysResponse>('/executives/moves/short-stays', q, signal),
  newTeams: (q: { months: number; page?: number }, signal?: AbortSignal) => get<NewTeamsResponse>('/executives/moves/new-teams', q, signal),
  payMix: (q: { near?: string; radiusMiles?: number | null; company?: string; person?: string; sector?: string; role?: string; page?: number }, signal?: AbortSignal) =>
    get<PayMixResponse>('/executives/pay-mix', q, signal),
  shareTax: (q: { amount: number; otherCash: number; state?: string; beforeChange: number; afterChange: number }, signal?: AbortSignal) =>
    get<ShareTaxResponse>('/executives/share-tax', q, signal),
  reportsOverview: () => get<ReportsOverview>('/reports/overview'),
};

export interface SalariesNearQuery {
  latitude: number; longitude: number; radiusMiles: number; region?: string;
  q?: string; source?: SalarySourceFilter; sector?: string; sort?: SalarySort; page?: number; pageSize?: number;
}

export interface ExecutivesNearQuery {
  latitude: number; longitude: number; radiusMiles: number; region?: string;
  sector?: string; headquarteredOnly?: boolean; includeFormer?: boolean; search?: string; role?: RoleFilter; sort?: ExecutiveSort; years?: number; page?: number; pageSize?: number;
}
