import { useCallback, useEffect, useState } from 'react';

interface JobOptionSpec {
  name: string;
  label: string;
  allowedValues: string[];
  defaultValue?: string | null;
}

interface JobDefinition {
  id: string;
  name: string;
  description: string;
  concurrencyGroup: string;
  defaultSchedule?: string | null;
  nextRunUtc?: string | null;
  paused: boolean;
  timeoutSeconds: number;
  allowedOptions: JobOptionSpec[];
}

interface AgentRecord {
  agentId: string;
  name: string;
  version: string;
  hostName: string;
  status: 'online' | 'offline';
  lastHeartbeatUtc: string;
  diskFreeBytes?: number | null;
  diskTotalBytes?: number | null;
  catalogHash: string;
  jobs: JobDefinition[];
}

interface RunCounts {
  companies: number;
  financialPeriods: number;
  executiveRows: number;
  salaryRows: number;
}

interface RunRecord {
  runId: string;
  agentId: string;
  jobId: string;
  jobName: string;
  status: 'queued' | 'running' | 'succeeded' | 'failed' | 'cancelled';
  trigger: string;
  startedUtc: string;
  finishedUtc?: string | null;
  exitCode?: number | null;
  summary?: string | null;
  warningsCount: number;
  countsBefore?: RunCounts | null;
  countsAfter?: RunCounts | null;
  logTail: string[];
}

interface CommandRecord {
  commandId: string;
  agentId: string;
  kind: string;
  jobId?: string | null;
  targetRunId?: string | null;
  options?: Record<string, string> | null;
  requestedBy: string;
  createdUtc: string;
  status: string;
  resultMessage?: string | null;
}

interface AuditEntry {
  id: number;
  atUtc: string;
  actor: string;
  actorKind: string;
  ip: string;
  action: string;
  target: string;
  detail?: string | null;
  outcome: string;
}

interface MarketHealth {
  market: string;
  label: string;
  asOfDate?: string | null;
  ageDays?: number | null;
  isStale: boolean;
}

interface DataHealth {
  companies: number;
  locations: number;
  executives: number;
  asOfDate?: string | null;
  isSampleData: boolean;
  workingSetMb: number;
  managedHeapMb: number;
  uptimeSeconds: number;
  markets: MarketHealth[];
}

interface OpsAlert {
  alertKey: string;
  severity: 'error' | 'warn' | 'info';
  kind: string;
  title: string;
  detail: string;
  targetId?: string | null;
  acknowledged?: boolean;
  acknowledgedUtc?: string | null;
  acknowledgedBy?: string | null;
}

interface ValidationCheck {
  area: string;
  check: string;
  level: string;
  openCount: number;
  reviewedCount: number;
}

interface AgreementRow {
  measure: string;
  compared: number;
  within1Pct: number;
  oneToTenPct: number;
  over10Pct: number;
  agreementPct: number;
}

interface DiscrepancyItem {
  company: string;
  fiscalYear: string;
  ours: string;
  annualReport: string;
  gap: string;
  currency: string;
}

interface WorklistDecision {
  itemKey: string;
  verdict: 'verified_real' | 'needs_fix' | 'ignored';
  note?: string | null;
  decidedBy: string;
  decidedUtc: string;
}

interface WorklistItem {
  itemKey: string;
  area: string;
  check: string;
  level: string;
  companyId: string;
  finding: string;
  decision?: WorklistDecision | null;
}

interface DataConfidence {
  validationReportUtc?: string | null;
  errorsCount: number;
  openWarningsCount: number;
  reviewedCount: number;
  checks: ValidationCheck[];
  crossCheckUtc?: string | null;
  companiesRead: number;
  companiesOk: number;
  companiesNoReport: number;
  companiesNoFigures: number;
  agreementMatrix: AgreementRow[];
  topDiscrepancies: DiscrepancyItem[];
  worklist: WorklistItem[];
}

interface OpsOverview {
  overallHealth: 'healthy' | 'degraded' | 'offline';
  generatedUtc: string;
  actorEmail: string;
  agents: AgentRecord[];
  activeRuns: RunRecord[];
  recentRuns: RunRecord[];
  pendingCommands: CommandRecord[];
  dataHealth: DataHealth;
  alerts: OpsAlert[];
  recentAudit: AuditEntry[];
  backups: { name: string; latest: string | null; count: number; error: string | null; checkedUtc: string }[];
  agentKeys: { agentId: string; active: boolean; changedUtc: string }[];
  dataUpdates: DataUpdate[];
}

interface DataRevision {
  revision: string;
  current: boolean;
  publishedAt: string | null;
  job: string | null;
  companies: number;
  bytes: number;
}

interface DataUpdate {
  batchId: string;
  worker: string;
  atUtc: string;
  outcome: string;
  message?: string | null;
  needsOk: boolean;
}

const UPDATE_RESULT: Record<string, string> = {
  applied: 'Applied',
  unchanged: 'Nothing new',
  repeated: 'Already applied',
  wentBack: 'Went back',
  TooManyRemovals: 'Refused: removes a lot',
};

type Tab = 'jobs' | 'runs' | 'health' | 'confidence' | 'audit';

function revisionDate(r: DataRevision): string {
  return r.publishedAt ? new Date(r.publishedAt).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' }) : 'the first copy';
}

function fmtAgo(iso?: string | null): string {
  if (!iso) return '—';
  const sec = Math.max(0, Math.round((Date.now() - Date.parse(iso)) / 1000));
  if (sec < 60) return `${sec}s ago`;
  if (sec < 3600) return `${Math.floor(sec / 60)}m ago`;
  if (sec < 86400) return `${Math.floor(sec / 3600)}h ago`;
  return `${Math.floor(sec / 86400)}d ago`;
}

function fmtDuration(startIso: string, endIso?: string | null): string {
  const end = endIso ? Date.parse(endIso) : Date.now();
  const sec = Math.max(0, Math.round((end - Date.parse(startIso)) / 1000));
  if (sec < 60) return `${sec}s`;
  const m = Math.floor(sec / 60);
  const s = sec % 60;
  return m < 60 ? `${m}m ${s}s` : `${Math.floor(m / 60)}h ${m % 60}m`;
}

function fmtUptime(sec: number): string {
  if (sec < 60) return `${sec}s`;
  if (sec < 3600) return `${Math.floor(sec / 60)}m`;
  const h = Math.floor(sec / 3600);
  return h < 48 ? `${h}h ${Math.floor((sec % 3600) / 60)}m` : `${Math.floor(h / 24)}d ${h % 24}h`;
}

function fmtGb(bytes?: number | null): string {
  if (bytes === undefined || bytes === null) return '—';
  return `${(bytes / (1024 ** 3)).toFixed(0)} GB`;
}

/**
 * Private Ops & Automation Console (served on admin.companypaisa.com, or /ops-console in local dev).
 * Protected by host-gating + Cloudflare Access JWT in production.
 */
export default function OpsApp() {
  const [tab, setTab] = useState<Tab>('jobs');
  const [data, setData] = useState<OpsOverview | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [selectedRun, setSelectedRun] = useState<RunRecord | null>(null);
  const [runModal, setRunModal] = useState<{ agentId: string; job: JobDefinition } | null>(null);
  const [runOptions, setRunOptions] = useState<Record<string, string>>({});
  const [toast, setToast] = useState('');
  const [newAgentId, setNewAgentId] = useState('zee-pc');
  const [rotatedKey, setRotatedKey] = useState<{ agentId: string; plaintextKey: string } | null>(null);
  const [confidence, setConfidence] = useState<DataConfidence | null>(null);
  const [revisions, setRevisions] = useState<DataRevision[] | null>(null);
  const [wlFilter, setWlFilter] = useState<'pending' | 'decided' | 'all'>('pending');

  useEffect(() => {
    document.title = 'Ops Console · CompanyPaisa';
  }, []);

  const fetchOverview = useCallback(async () => {
    try {
      const res = await fetch('/ops/overview', { credentials: 'same-origin' });
      if (res.status === 403) {
        setError('Access denied. Sign in through Cloudflare Access on admin.companypaisa.com.');
        return;
      }
      if (res.status === 404) {
        setError('Ops control plane is disabled on this host.');
        return;
      }
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      const json: OpsOverview = await res.json();
      setData(json);
      setError('');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not reach /ops/overview.');
    }
  }, []);

  useEffect(() => {
    void fetchOverview();
    const timer = setInterval(() => void fetchOverview(), 8000);
    return () => clearInterval(timer);
  }, [fetchOverview]);

  // Keep selected running job log tail live
  useEffect(() => {
    if (!selectedRun || selectedRun.status !== 'running') return;
    const t = setInterval(async () => {
      const res = await fetch(`/ops/runs/${encodeURIComponent(selectedRun.runId)}`, { credentials: 'same-origin' });
      if (res.ok) setSelectedRun(await res.json());
    }, 3000);
    return () => clearInterval(t);
  }, [selectedRun]);

  const showToast = (msg: string) => {
    setToast(msg);
    setTimeout(() => setToast(t => (t === msg ? '' : t)), 4000);
  };

  const queueCommand = async (payload: {
    agentId: string;
    kind: string;
    jobId?: string;
    targetRunId?: string;
    options?: Record<string, string>;
  }) => {
    setBusy(true);
    try {
      const res = await fetch('/ops/commands', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
      });
      if (!res.ok) {
        const err = await res.json().catch(() => null);
        throw new Error(err?.error ?? err?.detail ?? `Failed (${res.status})`);
      }
      showToast(`Queued ${payload.kind} for ${payload.jobId ?? payload.targetRunId ?? payload.agentId}.`);
      setRunModal(null);
      await fetchOverview();
    } catch (e) {
      showToast(e instanceof Error ? e.message : 'Command failed.');
    } finally {
      setBusy(false);
    }
  };

  const rotateKey = async (agentId: string) => {
    if (!agentId.trim()) return;
    setBusy(true);
    try {
      const res = await fetch(`/ops/agents/${encodeURIComponent(agentId.trim())}/keys/rotate`, {
        method: 'POST',
        credentials: 'same-origin',
      });
      if (!res.ok) throw new Error(`Key rotation failed (${res.status})`);
      const json = await res.json();
      setRotatedKey({ agentId: json.agentId, plaintextKey: json.plaintextKey });
      showToast(`Generated new signing key for ${json.agentId}. Copy it now — it is shown once.`);
      await fetchOverview();
    } catch (e) {
      showToast(e instanceof Error ? e.message : 'Could not rotate key.');
    } finally {
      setBusy(false);
    }
  };

  const cancelKey = async (agentId: string) => {
    if (!window.confirm(`Cancel the key of ${agentId}? That PC is refused from now on, until you give it a new key.`)) return;
    setBusy(true);
    try {
      const res = await fetch(`/ops/agents/${encodeURIComponent(agentId)}/keys/cancel`, { method: 'POST', credentials: 'same-origin' });
      if (!res.ok) throw new Error(`Could not cancel the key (${res.status})`);
      setRotatedKey(k => (k?.agentId === agentId ? null : k));
      showToast(`${agentId} no longer has access.`);
      await fetchOverview();
    } catch (e) {
      showToast(e instanceof Error ? e.message : 'Could not cancel the key.');
    } finally {
      setBusy(false);
    }
  };

  const allowRemovals = async (u: DataUpdate) => {
    if (!window.confirm(`${u.message ?? 'This update removes a lot of data.'}\n\nAllow exactly this update?`)) return;
    setBusy(true);
    try {
      const res = await fetch(`/ops/ingest/v1/batches/${encodeURIComponent(u.batchId)}/allow-removals`, { method: 'POST', credentials: 'same-origin' });
      if (!res.ok) throw new Error(`Could not allow the update (${res.status})`);
      showToast('Allowed. Now run "Send Data to the Ingestion API" again.');
      await fetchOverview();
    } catch (e) {
      showToast(e instanceof Error ? e.message : 'Could not allow the update.');
    } finally {
      setBusy(false);
    }
  };

  const fetchRevisions = useCallback(async () => {
    const res = await fetch('/ops/ingest/v1/revisions', { credentials: 'same-origin' }).catch(() => null);
    // The API is off: its address answers with the site's page.
    const json = res?.ok && res.headers.get('content-type')?.includes('json');
    setRevisions(json ? await res.json() : []);
  }, []);

  const lastUpdate = data?.dataUpdates[0]?.atUtc;
  useEffect(() => {
    if (tab === 'health') void fetchRevisions();
  }, [tab, lastUpdate, fetchRevisions]);

  const goBack = async (to: DataRevision) => {
    const now = revisions?.find(r => r.current);
    if (!now) return;
    if (!window.confirm(`Show visitors the data of revision ${to.revision} (${revisionDate(to)}) instead of ${now.revision}?\n\n`
      + `${now.revision} is kept, so you can return to it the same way.\n\n`
      + 'The next "Send Data to the Ingestion API" makes the site the same as GitHub again. Pause that job first if the older data should stay.')) return;
    setBusy(true);
    try {
      const res = await fetch(`/ops/ingest/v1/revisions/${encodeURIComponent(to.revision)}/go-back`, {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ current: now.revision }),
      });
      const json = await res.json().catch(() => null);
      if (!res.ok) throw new Error(json?.detail ?? `Could not go back (${res.status}). Nothing changed.`);
      showToast(`The site now shows the data of ${to.revision}, as revision ${json.revision}.`);
      await fetchOverview();
    } catch (e) {
      showToast(e instanceof Error ? e.message : 'Could not go back.');
    } finally {
      await fetchRevisions();
      setBusy(false);
    }
  };

  const fetchConfidence = useCallback(async () => {
    try {
      const res = await fetch('/ops/confidence', { credentials: 'same-origin' });
      if (res.ok) setConfidence(await res.json());
    } catch { /* non-fatal */ }
  }, []);

  useEffect(() => {
    if (tab === 'confidence' && !confidence) void fetchConfidence();
  }, [tab, confidence, fetchConfidence]);

  const ackAlert = async (alertKey: string) => {
    setBusy(true);
    try {
      const res = await fetch(`/ops/alerts/${encodeURIComponent(alertKey)}/ack`, { method: 'POST', credentials: 'same-origin' });
      if (res.ok) { showToast('Alert acknowledged.'); await fetchOverview(); }
    } finally { setBusy(false); }
  };

  const sendTestAlert = async () => {
    setBusy(true);
    try {
      const res = await fetch('/ops/alerts/test', { method: 'POST', credentials: 'same-origin' });
      if (res.ok) {
        const j = await res.json();
        showToast(j.delivered ? 'Test alert dispatched.' : 'Test alert logged (webhook delivery failed).');
        await fetchOverview();
      }
    } finally { setBusy(false); }
  };

  const decideWorklist = async (itemKey: string, verdict: 'verified_real' | 'needs_fix' | 'ignored') => {
    setBusy(true);
    try {
      const res = await fetch('/ops/confidence/worklist/decide', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ itemKey, verdict }),
      });
      if (res.ok) {
        showToast(`Marked item as ${verdict.replace('_', ' ')}.`);
        await fetchConfidence();
      }
    } finally { setBusy(false); }
  };

  const exportDecisionsCsv = () => {
    if (!confidence) return;
    const rows = confidence.worklist.filter(w => w.decision);
    const csv = ['company_id,area,check,verdict,decided_by,decided_utc,finding']
      .concat(rows.map(w => [
        w.companyId, w.area, w.check, w.decision!.verdict, w.decision!.decidedBy, w.decision!.decidedUtc, w.finding,
      ].map(s => `"${String(s).replace(/"/g, '""')}"`).join(',')))
      .join('\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = `audit-decisions-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
  };

  const openRunModal = (agentId: string, job: JobDefinition) => {
    const defaults: Record<string, string> = {};
    for (const o of job.allowedOptions) {
      defaults[o.name] = o.defaultValue ?? o.allowedValues[0] ?? '';
    }
    setRunOptions(defaults);
    setRunModal({ agentId, job });
  };

  return (
    <>
      <div className="aurora" aria-hidden="true"><i /><i /><i /><i /></div>
      <div className="app">
        <header className="top">
          <div className="wrap">
            <div className="bar pane">
              <div className="bar-row bar-page">
                <span className="wordmark">Company<span>Paisa</span> <small className="ops-tag">Ops</small></span>
                <nav className="bar-nav" aria-label="Ops sections">
                  <button className={`ops-tab${tab === 'jobs' ? ' active' : ''}`} onClick={() => setTab('jobs')}>
                    Jobs &amp; Agents {data ? `(${data.agents.length})` : ''}
                  </button>
                  <button className={`ops-tab${tab === 'runs' ? ' active' : ''}`} onClick={() => setTab('runs')}>
                    Runs &amp; Logs {data?.activeRuns.length ? `· ${data.activeRuns.length} live` : ''}
                  </button>
                  <button className={`ops-tab${tab === 'health' ? ' active' : ''}`} onClick={() => setTab('health')}>
                    Data Health
                  </button>
                  <button className={`ops-tab${tab === 'confidence' ? ' active' : ''}`} onClick={() => setTab('confidence')}>
                    Data Confidence
                  </button>
                  <button className={`ops-tab${tab === 'audit' ? ' active' : ''}`} onClick={() => setTab('audit')}>
                    Audit &amp; Keys
                  </button>
                </nav>
                <span className="spacer" />
                <a className="ops-ext" href="/admin">Analytics</a>
                <button className="ops-refresh" onClick={() => void fetchOverview()}>Refresh</button>
              </div>
            </div>
          </div>
        </header>

        <main className="wrap ops-main">
          {error && <p className="banner-error pane">{error}</p>}
          {toast && <div className="ops-toast pane" role="status">{toast}</div>}

          {data && (
            <>
              {/* TOP HEALTH SUMMARY */}
              <section className="ops-kpis">
                <div className={`pane ops-kpi health-${data.overallHealth}`}>
                  <span className="ops-k">Overall Health</span>
                  <b className="ops-v">{data.overallHealth === 'healthy' ? 'All Systems Healthy' : data.overallHealth === 'offline' ? 'Agent Offline' : 'Needs Attention'}</b>
                  <small>Signed in as {data.actorEmail}</small>
                </div>
                <div className="pane ops-kpi">
                  <span className="ops-k">Active Jobs</span>
                  <b className="num ops-v">{data.activeRuns.length}</b>
                  <small>{data.pendingCommands.length} pending command{data.pendingCommands.length === 1 ? '' : 's'}</small>
                </div>
                <div className="pane ops-kpi">
                  <span className="ops-k">Live Dataset</span>
                  <b className="num ops-v">{data.dataHealth.companies.toLocaleString()}</b>
                  <small>{data.dataHealth.locations.toLocaleString()} locations · {data.dataHealth.asOfDate ?? '—'}</small>
                </div>
                <div className="pane ops-kpi">
                  <span className="ops-k">API Process</span>
                  <b className="num ops-v">{data.dataHealth.workingSetMb} MB</b>
                  <small>Heap {data.dataHealth.managedHeapMb} MB · Up {fmtUptime(data.dataHealth.uptimeSeconds)}</small>
                </div>
              </section>

              {/* ALERTS STRIP */}
              {data.alerts.filter(a => !a.acknowledged).length > 0 && (
                <section className="ops-alerts">
                  {data.alerts.filter(a => !a.acknowledged).map((a, i) => (
                    <div key={`${a.alertKey}-${i}`} className={`pane ops-alert sev-${a.severity}`}>
                      <div>
                        <b>{a.title}</b>
                        <p>{a.detail}</p>
                      </div>
                      <div className="ops-actions">
                        {a.kind === 'run_failed' && a.targetId && (
                          <button className="linkbtn" onClick={() => {
                            const found = data.recentRuns.find(r => r.runId === a.targetId);
                            if (found) { setSelectedRun(found); setTab('runs'); }
                          }}>Inspect log →</button>
                        )}
                        <button className="ops-btn" disabled={busy} onClick={() => void ackAlert(a.alertKey)}>Acknowledge</button>
                      </div>
                    </div>
                  ))}
                </section>
              )}

              {/* TAB 1: JOBS & AGENTS */}
              {tab === 'jobs' && (
                <section className="ops-stack">
                  {data.agents.length === 0 ? (
                    <div className="pane page-card ops-empty">
                      <h2>No jobs agent connected yet</h2>
                      <p>
                        Your Control Plane at <code>/ops</code> is live and ready. Generate an agent signing key under{' '}
                        <button className="linkbtn" onClick={() => setTab('audit')}>Audit &amp; Keys</button>, then start{' '}
                        <code>CompanyPaisa.Agent</code> on your PC to see scheduled jobs, run them on demand, and stream logs here.
                      </p>
                    </div>
                  ) : (
                    data.agents.map(agent => (
                      <div key={agent.agentId} className="pane page-card ops-agent-card">
                        <div className="ops-agent-head">
                          <div>
                            <div className="ops-agent-title">
                              <span className={`ops-dot ${agent.status}`} />
                              <h2>{agent.name}</h2>
                              <span className="ops-pill">{agent.agentId}</span>
                              <span className="ops-pill">v{agent.version}</span>
                            </div>
                            <p className="ops-sub">
                              Host <b>{agent.hostName}</b> · Last heartbeat <b>{fmtAgo(agent.lastHeartbeatUtc)}</b> · Disk free{' '}
                              <b>{fmtGb(agent.diskFreeBytes)}</b> / {fmtGb(agent.diskTotalBytes)}
                            </p>
                          </div>
                          <button className="ops-btn" onClick={() => void rotateKey(agent.agentId)} disabled={busy}>Rotate Key</button>
                        </div>

                        <div className="ops-table-wrap">
                          <table className="ops-table">
                            <thead>
                              <tr>
                                <th>Job</th>
                                <th>Group</th>
                                <th>Schedule / Next Run</th>
                                <th>Last Run</th>
                                <th className="r">Actions</th>
                              </tr>
                            </thead>
                            <tbody>
                              {agent.jobs.map(job => {
                                const last = data.recentRuns.find(r => r.agentId === agent.agentId && r.jobId === job.id);
                                const running = data.activeRuns.find(r => r.agentId === agent.agentId && r.jobId === job.id);
                                return (
                                  <tr key={job.id}>
                                    <td>
                                      <b>{job.name}</b>
                                      <div className="ops-cell-sub">{job.description}</div>
                                    </td>
                                    <td><span className="ops-pill">{job.concurrencyGroup}</span></td>
                                    <td className="num">
                                      <div>{job.defaultSchedule ?? 'Manual only'}</div>
                                      <div className="ops-cell-sub">
                                        {job.paused ? 'Paused' : job.nextRunUtc ? new Date(job.nextRunUtc).toLocaleString() : '—'}
                                      </div>
                                    </td>
                                    <td>
                                      {last ? (
                                        <button className="ops-run-link" onClick={() => { setSelectedRun(last); setTab('runs'); }}>
                                          <span className={`ops-badge st-${last.status}`}>{last.status}</span>
                                          <span>{fmtAgo(last.startedUtc)} · {fmtDuration(last.startedUtc, last.finishedUtc)}</span>
                                        </button>
                                      ) : <span className="ops-cell-sub">Never run</span>}
                                    </td>
                                    <td className="r ops-actions">
                                      {running ? (
                                        <button className="ops-btn danger" disabled={busy}
                                          onClick={() => void queueCommand({ agentId: agent.agentId, kind: 'cancel_run', targetRunId: running.runId })}>
                                          Cancel
                                        </button>
                                      ) : (
                                        <button className="ops-btn primary-sm" disabled={busy} onClick={() => openRunModal(agent.agentId, job)}>
                                          Run now
                                        </button>
                                      )}
                                      <button className="ops-btn" disabled={busy}
                                        onClick={() => void queueCommand({ agentId: agent.agentId, kind: job.paused ? 'resume_schedule' : 'pause_schedule', jobId: job.id })}>
                                        {job.paused ? 'Resume' : 'Pause'}
                                      </button>
                                    </td>
                                  </tr>
                                );
                              })}
                            </tbody>
                          </table>
                        </div>
                      </div>
                    ))
                  )}

                  {data.pendingCommands.length > 0 && (
                    <div className="pane page-card">
                      <h3>Pending Commands Queue ({data.pendingCommands.length})</h3>
                      <div className="ops-table-wrap">
                        <table className="ops-table">
                          <thead>
                            <tr><th>Command</th><th>Agent</th><th>Target</th><th>Options</th><th>Queued</th></tr>
                          </thead>
                          <tbody>
                            {data.pendingCommands.map(c => (
                              <tr key={c.commandId}>
                                <td><span className="ops-pill">{c.kind}</span></td>
                                <td>{c.agentId}</td>
                                <td>{c.jobId ?? c.targetRunId ?? '—'}</td>
                                <td className="num">{c.options ? JSON.stringify(c.options) : '—'}</td>
                                <td>{fmtAgo(c.createdUtc)} by {c.requestedBy}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    </div>
                  )}
                </section>
              )}

              {/* TAB 2: RUNS & LIVE LOGS */}
              {tab === 'runs' && (
                <section className="ops-runs-layout">
                  <div className="pane page-card">
                    <h3>Recent Job Runs ({data.recentRuns.length})</h3>
                    {data.recentRuns.length === 0 ? (
                      <p className="ops-sub">No job runs reported yet.</p>
                    ) : (
                      <div className="ops-table-wrap">
                        <table className="ops-table">
                          <thead>
                            <tr><th>Job</th><th>Status</th><th>Started</th><th>Duration</th><th>Summary</th></tr>
                          </thead>
                          <tbody>
                            {data.recentRuns.map(run => (
                              <tr key={run.runId} className={selectedRun?.runId === run.runId ? 'ops-row-sel' : ''}
                                onClick={() => setSelectedRun(run)} style={{ cursor: 'pointer' }}>
                                <td><b>{run.jobName}</b><div className="ops-cell-sub">{run.agentId} · {run.trigger}</div></td>
                                <td><span className={`ops-badge st-${run.status}`}>{run.status}</span></td>
                                <td className="num">{fmtAgo(run.startedUtc)}</td>
                                <td className="num">{fmtDuration(run.startedUtc, run.finishedUtc)}</td>
                                <td className="ops-cell-sub">{run.summary ?? '—'}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>

                  {selectedRun && (
                    <div className="pane page-card ops-log-panel">
                      <div className="ops-agent-head">
                        <div>
                          <h3>{selectedRun.jobName} <span className={`ops-badge st-${selectedRun.status}`}>{selectedRun.status}</span></h3>
                          <p className="ops-sub">
                            Run <code>{selectedRun.runId}</code> · Exit {selectedRun.exitCode ?? '—'} · Warnings {selectedRun.warningsCount}
                          </p>
                        </div>
                        <button className="ops-btn" onClick={() => setSelectedRun(null)}>Close</button>
                      </div>

                      {selectedRun.countsBefore && selectedRun.countsAfter && (
                        <div className="ops-deltas">
                          <span>Companies: <b>{selectedRun.countsBefore.companies.toLocaleString()} → {selectedRun.countsAfter.companies.toLocaleString()}</b></span>
                          <span>Financials: <b>{selectedRun.countsBefore.financialPeriods.toLocaleString()} → {selectedRun.countsAfter.financialPeriods.toLocaleString()}</b></span>
                          <span>Executives: <b>{selectedRun.countsBefore.executiveRows.toLocaleString()} → {selectedRun.countsAfter.executiveRows.toLocaleString()}</b></span>
                        </div>
                      )}

                      <pre className="ops-terminal">
                        {selectedRun.logTail.length > 0 ? selectedRun.logTail.join('\n') : '(No log lines reported yet)'}
                      </pre>
                    </div>
                  )}
                </section>
              )}

              {/* TAB 3: DATA HEALTH */}
              {tab === 'health' && (
                <section className="ops-stack">
                  <div className="ops-market-grid">
                    {data.dataHealth.markets.map(m => (
                      <article key={m.market} className="pane page-card ops-market-card">
                        <div className="ops-agent-head">
                          <h3>{m.label}</h3>
                          <span className={`ops-badge ${m.isStale ? 'st-failed' : 'st-succeeded'}`}>
                            {m.isStale ? 'Stale' : 'Current'}
                          </span>
                        </div>
                        <b className="num ops-v">{m.asOfDate ?? 'Not loaded'}</b>
                        <p className="ops-sub">
                          {m.ageDays !== null && m.ageDays !== undefined ? `${m.ageDays} days since filing snapshot` : 'No date recorded'}
                        </p>
                      </article>
                    ))}
                  </div>
                  <div className="pane page-card">
                    <h3>Backups</h3>
                    {data.backups.length === 0 ? (
                      <p className="ops-sub">None yet. They are off, or the server has just started.</p>
                    ) : (
                      <div className="ops-table-wrap">
                        <table className="ops-table">
                          <thead>
                            <tr><th>Database</th><th>Latest</th><th>Kept</th><th>State</th></tr>
                          </thead>
                          <tbody>
                            {data.backups.map(b => (
                              <tr key={b.name}>
                                <td><b>{b.name}</b></td>
                                <td className="num">{b.latest ?? '—'}</td>
                                <td className="num">{b.count}</td>
                                <td>{b.error ? `Failed: ${b.error}` : `Checked ${fmtAgo(b.checkedUtc)}`}</td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                  <div className="pane page-card">
                    <h3>Data Updates Received</h3>
                    {data.dataUpdates.length === 0 ? (
                      <p className="ops-sub">None yet. The ingestion API is off, or no PC has sent anything.</p>
                    ) : (
                      <div className="ops-table-wrap">
                        <table className="ops-table">
                          <thead>
                            <tr><th>When</th><th>From</th><th>Result</th><th>Details</th><th /></tr>
                          </thead>
                          <tbody>
                            {data.dataUpdates.map((u, i) => (
                              <tr key={`${u.batchId}-${i}`}>
                                <td>{fmtAgo(u.atUtc)}</td>
                                <td>{u.worker}</td>
                                <td><b>{UPDATE_RESULT[u.outcome] ?? `Refused (${u.outcome})`}</b></td>
                                <td>{u.message ?? '—'}</td>
                                <td className="r">
                                  {u.needsOk && (
                                    <button className="ops-btn" style={{ whiteSpace: 'nowrap' }} disabled={busy} onClick={() => void allowRemovals(u)}>Allow Removals</button>
                                  )}
                                </td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                  <div className="pane page-card">
                    <h3>Go Back to Earlier Data</h3>
                    {!revisions ? (
                      <p className="ops-sub">Loading…</p>
                    ) : revisions.length === 0 ? (
                      <p className="ops-sub">Not available: the ingestion API is off or didn't answer.</p>
                    ) : (
                      <>
                        <p className="ops-sub">The site keeps the last few versions of its data. Going back takes a few seconds and can be undone.</p>
                        <div className="ops-table-wrap">
                          <table className="ops-table">
                            <thead>
                              <tr><th>Revision</th><th>Published</th><th>By</th><th>Companies</th><th>Size</th><th /></tr>
                            </thead>
                            <tbody>
                              {revisions.map(r => (
                                <tr key={r.revision}>
                                  <td className="num"><b>{r.revision}</b></td>
                                  <td>{revisionDate(r)}</td>
                                  <td>{r.job ?? '—'}</td>
                                  <td className="num">{r.companies.toLocaleString()}</td>
                                  <td className="num">{(r.bytes / 1048576).toFixed(0)} MB</td>
                                  <td className="r">
                                    {r.current ? <b>On the site now</b> : (
                                      <button className="ops-btn" style={{ whiteSpace: 'nowrap' }} disabled={busy} onClick={() => void goBack(r)}>Go Back to This</button>
                                    )}
                                  </td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        </div>
                      </>
                    )}
                  </div>
                </section>
              )}

              {/* TAB 4: DATA CONFIDENCE & AUDIT WORKLIST (CP-123) */}
              {tab === 'confidence' && (
                <section className="ops-stack">
                  {!confidence ? (
                    <div className="pane page-card"><p className="ops-sub">Loading validation &amp; cross-check reports…</p></div>
                  ) : (
                    <>
                      <div className="ops-kpis">
                        {confidence.agreementMatrix.map(row => (
                          <div key={row.measure} className="pane ops-kpi health-healthy">
                            <span className="ops-k">{row.measure} Agreement</span>
                            <b className="num ops-v">{row.agreementPct.toFixed(1)}%</b>
                            <small>{row.within1Pct.toLocaleString()} / {row.compared.toLocaleString()} within 1% (10-K/20-F)</small>
                          </div>
                        ))}
                        <div className={`pane ops-kpi ${confidence.errorsCount === 0 ? 'health-healthy' : 'health-degraded'}`}>
                          <span className="ops-k">Validation Errors</span>
                          <b className="num ops-v">{confidence.errorsCount}</b>
                          <small>{confidence.reviewedCount.toLocaleString()} findings reviewed · {confidence.validationReportUtc ?? '—'}</small>
                        </div>
                        <div className="pane ops-kpi">
                          <span className="ops-k">Human Worklist</span>
                          <b className="num ops-v">{confidence.worklist.filter(w => !w.decision).length}</b>
                          <small>{confidence.worklist.filter(w => w.decision).length} triaged · {confidence.companiesRead.toLocaleString()} companies checked</small>
                        </div>
                      </div>

                      {confidence.agreementMatrix.length > 0 && (
                        <div className="pane page-card">
                          <div className="ops-agent-head">
                            <div>
                              <h3>Reader Agreement Matrix (SEC EDGAR vs. EdgarTools)</h3>
                              <p className="ops-sub">
                                Companies read: <b>{confidence.companiesRead.toLocaleString()}</b> (ok {confidence.companiesOk.toLocaleString()}, no report {confidence.companiesNoReport}, no figures {confidence.companiesNoFigures}) · {confidence.crossCheckUtc ?? '—'}
                              </p>
                            </div>
                          </div>
                          <div className="ops-table-wrap">
                            <table className="ops-table">
                              <thead>
                                <tr><th>Measure</th><th className="r">Compared</th><th className="r">Within 1%</th><th className="r">1–10%</th><th className="r">&gt;10%</th><th>Distribution</th></tr>
                              </thead>
                              <tbody>
                                {confidence.agreementMatrix.map(r => {
                                  const tot = Math.max(1, r.compared);
                                  return (
                                    <tr key={r.measure}>
                                      <td><b>{r.measure}</b></td>
                                      <td className="r num">{r.compared.toLocaleString()}</td>
                                      <td className="r num">{r.within1Pct.toLocaleString()} ({r.agreementPct.toFixed(1)}%)</td>
                                      <td className="r num">{r.oneToTenPct.toLocaleString()}</td>
                                      <td className="r num">{r.over10Pct.toLocaleString()}</td>
                                      <td style={{ minWidth: 160 }}>
                                        <div className="ops-agree-bar">
                                          <i className="ok" style={{ width: `${(r.within1Pct / tot) * 100}%` }} />
                                          <i className="mid" style={{ width: `${(r.oneToTenPct / tot) * 100}%` }} />
                                          <i className="bad" style={{ width: `${(r.over10Pct / tot) * 100}%` }} />
                                        </div>
                                      </td>
                                    </tr>
                                  );
                                })}
                              </tbody>
                            </table>
                          </div>
                        </div>
                      )}

                      <div className="pane page-card">
                        <div className="ops-agent-head">
                          <div>
                            <h3>Human Audit Worklist ({confidence.worklist.length})</h3>
                            <p className="ops-sub">Open findings from <code>data/audit-worklist.csv</code>. Decisions are saved to <code>ops.db</code> and can be exported as CSV.</p>
                          </div>
                          <div className="ops-actions">
                            <div className="chips" role="group" aria-label="Filter worklist">
                              <button aria-pressed={wlFilter === 'pending'} onClick={() => setWlFilter('pending')}>Pending ({confidence.worklist.filter(w => !w.decision).length})</button>
                              <button aria-pressed={wlFilter === 'decided'} onClick={() => setWlFilter('decided')}>Decided ({confidence.worklist.filter(w => w.decision).length})</button>
                              <button aria-pressed={wlFilter === 'all'} onClick={() => setWlFilter('all')}>All</button>
                            </div>
                            <button className="ops-btn" onClick={exportDecisionsCsv} disabled={!confidence.worklist.some(w => w.decision)}>Export CSV</button>
                          </div>
                        </div>
                        <div className="ops-table-wrap">
                          <table className="ops-table">
                            <thead>
                              <tr><th>Company</th><th>Check</th><th>Finding</th><th className="r">Decision</th></tr>
                            </thead>
                            <tbody>
                              {confidence.worklist
                                .filter(w => wlFilter === 'all' ? true : wlFilter === 'pending' ? !w.decision : !!w.decision)
                                .map(w => (
                                  <tr key={w.itemKey}>
                                    <td>
                                      <a className="linkbtn" href={`https://companypaisa.com/company/${encodeURIComponent(w.companyId)}`} target="_blank" rel="noreferrer"><b>{w.companyId}</b> ↗</a>
                                      <div className="ops-cell-sub">{w.area}</div>
                                    </td>
                                    <td>{w.check}</td>
                                    <td className="ops-cell-sub">{w.finding}</td>
                                    <td className="r ops-actions">
                                      {w.decision ? (
                                        <span className={`ops-badge ${w.decision.verdict === 'verified_real' ? 'st-succeeded' : w.decision.verdict === 'needs_fix' ? 'st-failed' : 'st-cancelled'}`}>
                                          {w.decision.verdict.replace('_', ' ')}
                                        </span>
                                      ) : null}
                                      <button className="ops-btn" disabled={busy} onClick={() => void decideWorklist(w.itemKey, 'verified_real')}>Real</button>
                                      <button className="ops-btn danger" disabled={busy} onClick={() => void decideWorklist(w.itemKey, 'needs_fix')}>Fix</button>
                                      <button className="ops-btn" disabled={busy} onClick={() => void decideWorklist(w.itemKey, 'ignored')}>Ignore</button>
                                    </td>
                                  </tr>
                                ))}
                            </tbody>
                          </table>
                        </div>
                      </div>
                    </>
                  )}
                </section>
              )}

              {/* TAB 5: AUDIT & AGENT KEYS */}
              {tab === 'audit' && (
                <section className="ops-stack">
                  <div className="pane page-card">
                    <div className="ops-agent-head">
                      <div>
                        <h3>Provision or Rotate Agent Key</h3>
                        <p className="ops-sub">
                          Generates a fresh 256-bit HMAC signing key for an agent. Store it in the agent's local config.
                        </p>
                      </div>
                      <button className="ops-btn" disabled={busy} onClick={() => void sendTestAlert()}>Send Test Alert</button>
                    </div>
                    <div className="ops-key-form">
                      <input value={newAgentId} onChange={e => setNewAgentId(e.target.value)} placeholder="Agent ID (e.g. zee-pc)" />
                      <button className="ops-btn primary-sm" disabled={busy || !newAgentId.trim()} onClick={() => void rotateKey(newAgentId)}>
                        Generate / Rotate Key
                      </button>
                    </div>
                    {rotatedKey && (
                      <div className="ops-key-reveal">
                        <b>New key for {rotatedKey.agentId} (copy now — shown once):</b>
                        <code>{rotatedKey.plaintextKey}</code>
                      </div>
                    )}
                    {data.agentKeys.length > 0 && (
                      <div className="ops-table-wrap">
                        <table className="ops-table">
                          <thead>
                            <tr><th>PC</th><th>Key</th><th className="r">Actions</th></tr>
                          </thead>
                          <tbody>
                            {data.agentKeys.map(k => (
                              <tr key={k.agentId}>
                                <td><b>{k.agentId}</b></td>
                                <td>{k.active ? 'Active, set' : 'Cancelled'} {fmtAgo(k.changedUtc)}</td>
                                <td className="r">
                                  {k.active && (
                                    <button className="ops-btn" disabled={busy} onClick={() => void cancelKey(k.agentId)}>Cancel Key</button>
                                  )}
                                </td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>

                  <div className="pane page-card">
                    <h3>Immutable Audit Log (Latest {data.recentAudit.length})</h3>
                    <div className="ops-table-wrap">
                      <table className="ops-table">
                        <thead>
                          <tr><th>When</th><th>Actor</th><th>Action</th><th>Target</th><th>Detail</th><th>Outcome</th></tr>
                        </thead>
                        <tbody>
                          {data.recentAudit.map(a => (
                            <tr key={a.id}>
                              <td className="num">{fmtAgo(a.atUtc)}</td>
                              <td><b>{a.actor}</b> <span className="ops-cell-sub">({a.actorKind})</span></td>
                              <td><code>{a.action}</code></td>
                              <td>{a.target}</td>
                              <td className="ops-cell-sub">{a.detail ?? '—'}</td>
                              <td><span className={`ops-badge ${a.outcome === 'ok' ? 'st-succeeded' : 'st-failed'}`}>{a.outcome}</span></td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </div>
                </section>
              )}
            </>
          )}
        </main>
      </div>

      {/* RUN JOB MODAL */}
      {runModal && (
        <div className="peek-backdrop" onClick={() => setRunModal(null)}>
          <div className="pane ops-modal" onClick={e => e.stopPropagation()}>
            <h3>Run {runModal.job.name}</h3>
            <p className="ops-sub">{runModal.job.description}</p>
            {runModal.job.allowedOptions.length === 0 ? (
              <p className="ops-sub">No configurable options — will run with catalog defaults.</p>
            ) : (
              <div className="ops-modal-fields">
                {runModal.job.allowedOptions.map(opt => (
                  <label key={opt.name} className="ops-field">
                    <span>{opt.label}</span>
                    <select value={runOptions[opt.name] ?? ''} onChange={e => setRunOptions(prev => ({ ...prev, [opt.name]: e.target.value }))}>
                      {opt.allowedValues.map(v => <option key={v} value={v}>{v}</option>)}
                    </select>
                  </label>
                ))}
              </div>
            )}
            <div className="ops-modal-foot">
              <button className="ops-btn" onClick={() => setRunModal(null)}>Cancel</button>
              <button className="ops-btn primary-sm" disabled={busy}
                onClick={() => void queueCommand({ agentId: runModal.agentId, kind: 'run_job', jobId: runModal.job.id, options: runOptions })}>
                Queue Job Run
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
