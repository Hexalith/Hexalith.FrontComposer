import { access } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

import { test } from '../fixtures/index.js';
import { spawnOwnedProcess, stopOwnedProcess, waitForOwnedServer } from './owned-process.js';

// Own the Test circuit host for this profile, including when a browser assertion fails.
export function useCounterHost(options: Record<string, string>) {
  let host: ReturnType<typeof spawnOwnedProcess> | undefined;
  let origin: string;
  test.describe.configure({ mode: 'default', timeout: 90_000 });
  test.beforeAll(async () => {
    const cwd = new URL('../../../samples/Counter/Counter.Web/', import.meta.url);
    const configuration = process.env.FC_E2E_BUILD_CONFIGURATION ?? 'Release';
    const assembly = fileURLToPath(new URL(`bin/${configuration}/net11.0/Counter.Web.dll`, cwd));
    await access(assembly);
    host = spawnOwnedProcess('dotnet', [assembly, '--urls', 'http://127.0.0.1:0'], {
      cwd,
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Test',
        DOTNET_ENVIRONMENT: 'Test',
        Hexalith__FrontComposer__Specimens__Enabled: 'true',
        ...options,
      },
    });
    const deadline = Date.now() + 45_000;
    while (!host.listeningOrigins.size) {
      if (host.error || host.child.exitCode !== null || host.child.signalCode || Date.now() >= deadline) {
        throw new Error(`Counter host failed to listen: ${host.error ?? host.child.signalCode ?? host.child.exitCode ?? 'timeout'}\n${host.output}`);
      }
      await new Promise(resolve => setTimeout(resolve, 100));
    }
    [origin] = host.listeningOrigins;
    await waitForOwnedServer(host, origin, deadline);
  });
  test.afterAll(async () => {
    if (host) await stopOwnedProcess(host);
  });
  return () => origin;
}
