import { execFileSync } from 'node:child_process';
import type { Reporter } from '@playwright/test/reporter';

// Killing `docker run` leaves the container running, so remove it. A reporter's onExit also runs
// when a webServer fails to start, unlike globalTeardown.
export default class AzuriteCleanup implements Reporter {
  onExit() {
    if (!process.env.CI) {
      execFileSync('docker', ['rm', '--force', 'tsk-e2e-azurite'], {
        stdio: 'ignore',
      });
    }
    return Promise.resolve();
  }

  printsToStdio() {
    return false;
  }
}
