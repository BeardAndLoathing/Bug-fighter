// Runs Bug Fighter's browser tests in headless Edge/Chrome over the Chrome DevTools Protocol.
// No dependencies; needs Node 22+ (built-in fetch + WebSocket).
//   node tests/run.mjs                     -> every tests/*.test.js
//   node tests/run.mjs tests/arcade.test.js -> just that file
// Each test file is a JS expression evaluated in web/index.html (after load) that returns a
// promise resolving to { ok: true, ... } or throws. It gets a fresh browser profile, so a clean save.
// Set BF_BROWSER to the browser executable if it isn't found automatically.
import { spawn } from 'node:child_process';
import { readFileSync, readdirSync, existsSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname, basename } from 'node:path';
import { pathToFileURL, fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const PAGE = join(here, '..', 'web', 'index.html');
const BASE_PORT = 9333, TIMEOUT_MS = +process.env.BF_TIMEOUT * 1000 || 120000;
let runIndex = 0;
const sleep = ms => new Promise(r => setTimeout(r, ms));

const candidates = [
  process.env.BF_BROWSER,
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  process.env.LOCALAPPDATA && join(process.env.LOCALAPPDATA, 'Google/Chrome/Application/chrome.exe'),
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
  '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/microsoft-edge',
].filter(Boolean);
const BROWSER = candidates.find(p => existsSync(p));
if (!BROWSER) { console.error('No Edge or Chrome found. Set BF_BROWSER to the browser executable.'); process.exit(3); }

async function runOne(testFile) {
  const PORT = BASE_PORT + runIndex++; // fresh port per file, so a slow-closing browser can't answer
  const prof = mkdtempSync(join(tmpdir(), 'bftest-'));
  const browser = spawn(BROWSER, ['--headless=new', `--remote-debugging-port=${PORT}`, `--user-data-dir=${prof}`,
    '--window-size=420,860', '--no-first-run', '--autoplay-policy=no-user-gesture-required', 'about:blank'], { stdio: 'ignore' });
  const exited = new Promise(r => browser.once('exit', r));
  const errors = [];
  let ws;
  try {
    let targets;
    for (let i = 0; i < 75 && !targets; i++) { try { targets = await (await fetch(`http://127.0.0.1:${PORT}/json`)).json(); } catch { await sleep(200); } }
    if (!targets) throw new Error('browser did not start');
    ws = new WebSocket(targets.find(t => t.type === 'page').webSocketDebuggerUrl);
    await new Promise((r, j) => { ws.addEventListener('open', r); ws.addEventListener('error', j); });
    let id = 0; const pending = new Map();
    ws.addEventListener('message', ev => {
      const m = JSON.parse(ev.data);
      if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id); }
      if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text);
      if (m.method === 'Runtime.consoleAPICalled' && m.params.type === 'error') errors.push(m.params.args.map(a => a.value ?? a.description).join(' '));
    });
    const send = (method, params = {}) => new Promise(r => { const i = ++id; pending.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });
    await send('Runtime.enable');
    await send('Page.enable');
    await send('Page.navigate', { url: pathToFileURL(PAGE).href });
    for (let i = 0; i < 50; i++) { // wait until the game has booted
      const r = await send('Runtime.evaluate', { expression: 'typeof BF', returnByValue: true });
      if (r.result?.result?.value === 'object') break;
      await sleep(200);
    }
    await sleep(300);
    const res = await Promise.race([
      send('Runtime.evaluate', { expression: readFileSync(testFile, 'utf8'), awaitPromise: true, returnByValue: true }),
      sleep(TIMEOUT_MS).then(() => ({ result: { exceptionDetails: { exception: { description: `timed out after ${TIMEOUT_MS / 1000}s` } } } })),
    ]);
    const ex = res.result.exceptionDetails;
    const value = ex ? null : res.result.result.value;
    const fail = ex ? (ex.exception?.description || ex.text) : (!value || value.ok !== true ? 'test did not return { ok: true }' : null);
    return { fail: fail || (errors.length ? 'page errors' : null), value, errors };
  } catch (e) {
    return { fail: String(e), value: null, errors };
  } finally {
    try { ws && ws.close(); } catch {}
    browser.kill();
    await Promise.race([exited, sleep(3000)]);
    try { rmSync(prof, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); } catch {}
  }
}

const files = process.argv.length > 2 ? process.argv.slice(2)
  : readdirSync(here).filter(f => f.endsWith('.test.js')).sort().map(f => join(here, f));
let failed = 0;
for (const f of files) {
  const r = await runOne(f);
  if (r.fail) {
    failed++;
    console.log(`FAIL ${basename(f)}: ${r.fail}`);
    for (const e of r.errors) console.log(`  page error: ${e}`);
  } else console.log(`PASS ${basename(f)}`);
  if (process.env.BF_SHOW) console.log(JSON.stringify(r.value, null, 1));
}
console.log(`${files.length - failed}/${files.length} passed`);
process.exit(failed ? 1 : 0);
