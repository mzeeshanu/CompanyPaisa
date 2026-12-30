import { describe, expect, it } from 'vitest';
import { installerVersion, isOlder, toHex } from '../ops/installer';

describe('installer', () => {
  it('takes the version from the file name', () => {
    expect(installerVersion('CompanyPaisaSetup-2026.1230.204.exe')).toBe('2026.1230.204');
    expect(installerVersion('CompanyPaisaSetup-2027.105.9 (1).exe')).toBe('2027.105.9');
    for (const other of ['CompanyPaisaSetup.exe', 'setup-2026.1230.204.exe', 'CompanyPaisaSetup-2026.1230.204.zip', 'CompanyPaisaSetup-../x.exe'])
      expect(installerVersion(other)).toBeNull();
  });

  it('compares versions as numbers, and leaves the agent from the source code alone', () => {
    expect(isOlder('2026.1230.204', '2026.1230.1015')).toBe(true);
    expect(isOlder('2026.1230.204', '2027.105.9')).toBe(true);
    expect(isOlder('2027.105.9', '2026.1230.204')).toBe(false);
    expect(isOlder('2026.1230.204', '2026.1230.204')).toBe(false);
    expect(isOlder('1.0.0', '2026.1230.204')).toBe(false);
  });

  it('writes a hash the way Windows and the build script do', () => expect(toHex(new Uint8Array([0, 10, 255]).buffer)).toBe('000aff'));
});
