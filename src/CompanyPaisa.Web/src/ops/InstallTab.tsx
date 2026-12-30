import { useCallback, useEffect, useRef, useState } from 'react';
import { installerVersion, isOlder, toHex } from './installer';

interface Release { version: string; size: number; sha256: string; uploadedUtc: string; uploadedBy: string; fileName: string }
interface Installers { available: boolean; partBytes: number; releases: Release[] }
interface Pc { agentId: string; name: string; version: string; hostName: string; status: 'online' | 'offline'; lastHeartbeatUtc: string }
interface Key { agentId: string; active: boolean; changedUtc: string }

interface Props {
  pcs: Pc[];
  keys: Key[];
  newKey: { agentId: string; plaintextKey: string; connectionCode?: string } | null;
  busy: boolean;
  onNewKey: (agentId: string) => Promise<void>;
  onCancelKey: (agentId: string) => Promise<void>;
  ago: (utc: string) => string;
  say: (message: string) => void;
}

const reason = async (res: Response, otherwise: string) => (await res.json().catch(() => null))?.detail ?? `${otherwise} (${res.status})`;

/** Installing the worker on a PC: the download, the connection code, and which PC has which version. */
export function InstallTab({ pcs, keys, newKey, busy, onNewKey, onCancelKey, ago, say }: Props) {
  const [installers, setInstallers] = useState<Installers | null>(null);
  const [problem, setProblem] = useState('');
  const [progress, setProgress] = useState('');
  const [pcName, setPcName] = useState('');
  const [copied, setCopied] = useState(false);
  const picker = useRef<HTMLInputElement>(null);

  const load = useCallback(async () => {
    try {
      const res = await fetch('/ops/installers', { credentials: 'same-origin' });
      if (!res.ok) throw new Error(await reason(res, 'Could not list the installers'));
      setInstallers(await res.json());
      setProblem('');
    } catch (e) {
      setProblem(e instanceof Error ? e.message : 'Could not list the installers.');
    }
  }, []);
  useEffect(() => { void load(); }, [load]);
  useEffect(() => setCopied(false), [newKey]);

  // Closing the page halfway loses the upload.
  useEffect(() => {
    if (!progress) return;
    const warn = (e: BeforeUnloadEvent) => e.preventDefault();
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [progress]);

  const upload = async (file: File) => {
    const version = installerVersion(file.name);
    if (!version || !installers) { setProblem('Pick the CompanyPaisaSetup-<version>.exe that tools\\build-installer.ps1 made.'); return; }
    setProblem('');
    try {
      setProgress('Reading the file…');
      const sha256 = toHex(await crypto.subtle.digest('SHA-256', await file.arrayBuffer()));
      const parts = Math.ceil(file.size / installers.partBytes);
      for (let part = 0; part < parts; part++) {
        setProgress(`Uploading ${version}: ${Math.round((part / parts) * 100)}%`);
        const body = file.slice(part * installers.partBytes, (part + 1) * installers.partBytes);
        const res = await fetch(`/ops/installers/${version}/parts/${part}`, { method: 'PUT', credentials: 'same-origin', headers: { 'Content-Type': 'application/octet-stream' }, body });
        if (!res.ok) throw new Error(await reason(res, 'The upload stopped'));
      }
      setProgress('Checking what arrived…');
      const res = await fetch(`/ops/installers/${version}/finish`, {
        method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ size: file.size, sha256 }),
      });
      if (!res.ok) throw new Error(await reason(res, 'The upload could not be checked'));
      say(`Version ${version} is ready to download.`);
      await load();
    } catch (e) {
      setProblem(e instanceof Error ? e.message : 'The upload failed.');
    } finally {
      setProgress('');
      if (picker.current) picker.current.value = '';
    }
  };

  const copyCode = async () => {
    try { await navigator.clipboard.writeText(newKey?.connectionCode ?? ''); setCopied(true); }
    catch { say('Could not copy it. Select the code and copy it by hand.'); }
  };

  const [latest, ...older] = installers?.releases ?? [];
  const link = (r: Release) => `/ops/installers/${r.version}/download`;

  return (
    <section className="ops-stack ops-install">
      <div className="pane page-card">
        <div className="ops-agent-head">
          <div>
            <h3>1. Download the installer</h3>
            <p className="ops-sub">Only you can download it, signed in here. On a PC that has the worker already, it updates it and keeps its settings.</p>
          </div>
          {latest && <a className="ops-btn primary-sm" href={link(latest)} download>Download for Windows</a>}
        </div>
        {latest && (
          <>
            <p className="ops-sub"><b>Version {latest.version}</b> · {Math.round(latest.size / 1048576)} MB · uploaded {ago(latest.uploadedUtc)}</p>
            <p className="ops-sub ops-install-hash">SHA-256 <code>{latest.sha256}</code></p>
            <p className="ops-sub">Windows may say it protected your PC, because the file isn't signed: choose More info, then Run anyway.</p>
          </>
        )}
        {installers && !installers.available && <p className="ops-sub">This server has no private storage for it. Turn on Backups first.</p>}
        {installers?.available && !latest && <p className="ops-sub">No version has been uploaded yet.</p>}
        {older.length > 0 && <p className="ops-sub">Earlier: {older.map((r, i) => <span key={r.version}>{i > 0 && ', '}<a href={link(r)} download>{r.version}</a></span>)}</p>}
        {problem && <p className="ops-install-problem" role="alert">{problem}</p>}
        {installers?.available && (
          <div className="ops-install-upload">
            <input ref={picker} type="file" accept=".exe" hidden onChange={e => { const f = e.target.files?.[0]; if (f) void upload(f); }} />
            <button className="ops-btn" disabled={!!progress} onClick={() => picker.current?.click()}>Upload a new version</button>
            <span className="ops-sub" role="status">{progress}</span>
          </div>
        )}
      </div>

      <div className="pane page-card">
        <h3>2. Get a connection code</h3>
        <p className="ops-sub">Setup asks for it. It holds the PC's own key, so give each PC a new name and don't share the code.</p>
        <form className="ops-key-form" onSubmit={e => { e.preventDefault(); void onNewKey(pcName); }}>
          <input value={pcName} onChange={e => setPcName(e.target.value)} placeholder="Name of the PC, such as zee-laptop" aria-label="Name of the PC" maxLength={64} />
          <button className="ops-btn primary-sm" disabled={busy || !pcName.trim()}>Get a code</button>
        </form>
        {newKey && (
          <div className="ops-key-reveal">
            {newKey.connectionCode && (
              <>
                <b>Connection code for {newKey.agentId}. It is shown only once.</b>
                <code>{newKey.connectionCode}</code>
                <button className="ops-btn ops-install-copy" onClick={() => void copyCode()}>{copied ? 'Copied' : 'Copy the code'}</button>
              </>
            )}
            <details>
              <summary>Only the key, for tools/install-agent.ps1</summary>
              <code>{newKey.plaintextKey}</code>
            </details>
          </div>
        )}
      </div>

      <div className="pane page-card">
        <h3>3. Your PCs</h3>
        {keys.length === 0 ? <p className="ops-sub">None yet.</p> : (
          <div className="ops-table-wrap">
            <table className="ops-table">
              <thead><tr><th>PC</th><th>Status</th><th>Version</th><th>Key</th><th className="r">Actions</th></tr></thead>
              <tbody>
                {keys.map(k => {
                  const pc = pcs.find(p => p.agentId === k.agentId);
                  return (
                    <tr key={k.agentId}>
                      <td><b>{pc?.name ?? k.agentId}</b><div className="ops-cell-sub">{k.agentId}{pc && ` on ${pc.hostName}`}</div></td>
                      <td>{pc ? <><span className={`ops-dot ${pc.status}`} /> {pc.status === 'online' ? 'Online' : `Last seen ${ago(pc.lastHeartbeatUtc)}`}</> : 'Not installed yet'}</td>
                      <td>{pc?.version ?? '—'}{pc && latest && isOlder(pc.version, latest.version) && <div className="ops-cell-sub">{latest.version} is available</div>}</td>
                      <td>{k.active ? 'Active, set' : 'Cancelled'} {ago(k.changedUtc)}</td>
                      <td className="r">{k.active && <button className="ops-btn" disabled={busy} onClick={() => void onCancelKey(k.agentId)}>Cancel key</button>}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </section>
  );
}
