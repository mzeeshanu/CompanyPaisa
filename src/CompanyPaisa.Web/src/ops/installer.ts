/** The version in the name tools/build-installer.ps1 gives the file; a browser may have added " (1)". */
export const installerVersion = (fileName: string): string | null =>
  /^CompanyPaisaSetup-(20\d{2}\.\d{3,4}\.\d{1,4})( \(\d+\))?\.exe$/i.exec(fileName)?.[1] ?? null;

/** Only for workers from an installer: the agent that runs from the source code says 1.0.0, and setup can't update it. */
export function isOlder(version: string, latest: string): boolean {
  if (!/^20\d{2}\./.test(version)) return false;
  const [a, b] = [version, latest].map(v => v.split('.').map(Number));
  const at = a.findIndex((n, i) => n !== b[i]);
  return at >= 0 && a[at] < b[at];
}

export const toHex = (bytes: ArrayBuffer): string => [...new Uint8Array(bytes)].map(b => b.toString(16).padStart(2, '0')).join('');
