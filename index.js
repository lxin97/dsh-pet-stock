import { spawn } from 'node:child_process';
import {
  appendFileSync,
  existsSync,
  mkdirSync,
  renameSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { basename, dirname, extname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { getQuote } from './quote.js';

const QUOTE_POLL_MS = 5000;
const STATE_DIR = join(process.env.LOCALAPPDATA || tmpdir(), 'dsh-pet-stock');
const HOST_STATE_KEY = String(process.pid);
const QUOTE_FILE = join(STATE_DIR, `quote-${HOST_STATE_KEY}.txt`);
const LOG_FILE = join(STATE_DIR, `pet-${HOST_STATE_KEY}.log`);

function hostLog(message) {
  try {
    mkdirSync(STATE_DIR, { recursive: true });
    appendFileSync(LOG_FILE, `${new Date().toISOString()} host: ${message}\n`, 'utf8');
  } catch {
    // Diagnostics must never prevent the pet from starting.
  }
}

function writeQuote(line) {
  try {
    mkdirSync(STATE_DIR, { recursive: true });
    const temp = `${QUOTE_FILE}.${process.pid}.tmp`;
    writeFileSync(temp, line, 'ascii');
    try {
      renameSync(temp, QUOTE_FILE);
    } catch {
      try {
        rmSync(temp, { force: true });
      } catch {
        // Leave the previous complete cache in place and retry next poll.
      }
    }
  } catch {
    // The pet falls back to "--" until the next refresh succeeds.
  }
}

/**
 * Windows desktop pet managed by the DSH plugin.
 *
 * The DSH web UI lives inside the main window, so its overlay disappears when
 * the window is minimized. This host half launches a small native WPF window
 * instead: the pet stays topmost on the desktop, double-click shows the index
 * value, single-click restores the minimized DSH window, and the host supplies
 * a local quote cache every few seconds while the plugin is enabled.
 */
export function apply(ctx) {
  if (process.platform !== 'win32') {
    console.warn('[dsh-pet-stock] The native desktop pet helper currently supports Windows only.');
    return;
  }

  const packageRoot = dirname(fileURLToPath(import.meta.url));
  const helperPath = join(packageRoot, 'native', 'PetStock.exe');
  const framesDir = join(packageRoot, 'assets', 'pet-png');
  if (!existsSync(helperPath) || !existsSync(framesDir)) {
    console.error('[dsh-pet-stock] Native pet helper or frames are missing:', helperPath, framesDir);
    return;
  }

  ctx.effect(() => {
    let disposed = false;
    let child = null;
    let restartTimer = null;
    let restartDelay = 3000;
    let quoteTimer = null;

    mkdirSync(STATE_DIR, { recursive: true });
    writeQuote('0||');
    hostLog(`plugin active; helper=${helperPath}`);

    const refreshQuote = async () => {
      let line = '0||';
      try {
        const quote = await getQuote();
        if (quote && Number.isFinite(quote.price) && quote.price > 0) {
          const pct = Number.isFinite(quote.changePct) ? quote.changePct : 0;
          line = `1|${quote.price.toFixed(2)}|${pct.toFixed(3)}`;
        }
      } catch {
        line = '0||';
      }
      if (!disposed) writeQuote(line);
    };

    void refreshQuote();
    quoteTimer = setInterval(() => {
      void refreshQuote();
    }, QUOTE_POLL_MS);

    const scheduleRestart = () => {
      if (disposed || restartTimer) return;
      restartTimer = setTimeout(() => {
        restartTimer = null;
        startHelper();
      }, restartDelay);
      restartDelay = Math.min(restartDelay + 2000, 10000);
    };

    const startHelper = () => {
      if (disposed) return;
      const args = [
        '--frames', framesDir,
        '--quote-file', QUOTE_FILE,
        '--host-pid', String(process.pid),
        '--main-pid', String(process.ppid),
        '--app-proc', basename(process.execPath, extname(process.execPath)),
        '--log-file', LOG_FILE,
      ];
      if (process.env.DSH_PET_STOCK_DEBUG === '1') {
        args.push('--debug-log', '1');
      }

      let proc;
      try {
        proc = spawn(helperPath, args, { windowsHide: true, stdio: 'ignore' });
      } catch (error) {
        hostLog(`helper spawn threw: ${error && error.message ? error.message : error}`);
        scheduleRestart();
        return;
      }
      child = proc;
      restartDelay = 3000;
      let settled = false;
      const finished = (message) => {
        if (settled) return;
        settled = true;
        if (child === proc) child = null;
        if (disposed) return;
        hostLog(message);
        scheduleRestart();
      };
      proc.once('error', (error) => {
        finished(`helper spawn error: ${error && error.message ? error.message : error}`);
      });
      proc.once('exit', (code, signal) => {
        if (child === proc) child = null;
        finished(`helper exited code=${code} signal=${signal}`);
      });
      hostLog(`helper started pid=${proc.pid || '?'}`);
    };

    startHelper();

    return () => {
      disposed = true;
      if (quoteTimer) {
        clearInterval(quoteTimer);
        quoteTimer = null;
      }
      if (restartTimer) {
        clearTimeout(restartTimer);
        restartTimer = null;
      }
      if (child) {
        const old = child;
        child = null;
        try {
          old.kill();
        } catch {
          // The helper may already have exited.
        }
        hostLog(`helper stopped (plugin unload) oldPid=${old.pid || '?'}`);
      }
      try {
        rmSync(QUOTE_FILE, { force: true });
      } catch {
        // The next activation overwrites the cache.
      }
    };
  }, 'dsh-pet-stock: desktop pet helper');
}
