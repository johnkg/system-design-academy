// Loads every built page in a real browser and fails on anything a reader would hit:
// uncaught script errors, console errors, accessibility violations (axe), horizontal scroll at 320px (WCAG reflow, i.e. 400% zoom) with the
// WCAG text-spacing overrides applied,
// and any control inside a playground that throws when set to each of its options.
//
// Usage (after `npm run build`): node scripts/smoke-pages.mjs [--only substring] [--no-axe] [--shard 2/5]
// Needs Playwright (with a Chromium browser: `npx playwright install chromium`) and axe-core; both are pinned in devDependencies. `--font "DejaVu Sans"` forces a wider font to mimic a CI runner or an Android phone.
import { createRequire } from 'node:module';
import { spawn } from 'node:child_process';
import { createServer } from 'node:net';
import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { join, relative } from 'node:path';
import { parseShard } from './shard.mjs';

const args = process.argv.slice(2);
const shard = parseShard(args);
const only = args.includes('--only') ? args[args.indexOf('--only') + 1] : '';
const font = args.includes('--font') ? args[args.indexOf('--font') + 1] : '';
const root = new URL('..', import.meta.url).pathname;
const dist = join(root, 'dist');
if (!existsSync(dist)) { console.error('No dist/ folder: run `npm run build` first.'); process.exit(2); }

const load = (id) => {
  for (const base of [root + '/', '/opt/node22/lib/node_modules/']) {
    try { return createRequire(base)(id); } catch { /* try the next place */ }
  }
  return null;
};
const playwright = load('playwright');
if (!playwright) { console.error('Playwright is not installed (npm install --no-save playwright).'); process.exit(2); }
let axeSource = '';
try { axeSource = readFileSync(join(root, 'node_modules/axe-core/axe.min.js'), 'utf8'); } catch {
  // Without axe the accessibility half of this check silently disappears, so a CI run must fail instead of passing quietly.
  console.error('axe-core not found: run `npm install --no-save axe-core` (or pass --no-axe to skip accessibility checks).');
  if (!args.includes('--no-axe')) process.exit(2);
}

// Every built page, as a URL path.
const pages = [];
(function walk(dir) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) walk(p);
    else if (name === 'index.html') pages.push('/' + relative(dist, dir).replace(/\\/g, '/') + (dir === dist ? '' : '/'));
  }
})(dist);
const mockCases = new Map(['notification-system', 'chat-system', 'payment-system'].map(slug => [`/interview/?study=${slug}`, slug]));
pages.push(...mockCases.keys());
pages.sort();
const targets = shard.pick(pages.filter((p) => p.includes(only)));

// Serve dist/ with `astro preview` (our own child process, stopped at the end). The site may live under a base path.
const PORT_BASE = 4400, PORT_SPREAD = 400; // a random free port, so parallel runs (and left-over servers) on one machine do not collide
// A port that something else listens on would serve that server's pages instead of this build: pick one nobody uses.
const freePort = (p) => new Promise((resolve) => { const s = createServer().once('error', () => resolve(false)).listen(p, '127.0.0.1', () => s.close(() => resolve(true))); });
let port = 0;
for (let i = 0; i < PORT_SPREAD && !port; i++) { const p = PORT_BASE + Math.floor(Math.random() * PORT_SPREAD); if (await freePort(p)) port = p; }
if (!port) { console.error('No free port for the preview server.'); process.exit(2); }
const preview = spawn('npx', ['astro', 'preview', '--port', String(port), '--host', '127.0.0.1'], { cwd: root, stdio: 'ignore' });
const stop = () => { try { preview.kill('SIGTERM'); } catch { /* already gone */ } };
process.on('exit', stop);
const origin = `http://127.0.0.1:${port}`;
const START_TRIES = 60, START_POLL_MS = 500; // wait up to 30 s for the preview server
const SERVER_ERROR = 500; // any status below this means the server is up
for (let i = 0; i < START_TRIES; i++) {
  try { if ((await fetch(origin + '/')).status < SERVER_ERROR) break; } catch { /* not up yet */ }
  await new Promise((r) => setTimeout(r, START_POLL_MS));
}
const base = (() => { try { return new URL(process.env.BASE ? `http://x${process.env.BASE}/` : origin + '/').pathname.replace(/\/$/, ''); } catch { return ''; } })();

const executablePath = process.env.CHROMIUM_PATH || (existsSync('/opt/pw-browsers/chromium-1194/chrome-linux/chrome') ? '/opt/pw-browsers/chromium-1194/chrome-linux/chrome' : undefined);
const browser = await playwright.chromium.launch({ executablePath });

const CONTROL_TIMEOUT_MS = 500; // a control that does not respond in this time is skipped, not a failure
async function exercise(page) {
  // Set every select to each option and every range to its extremes, then press each playground button once.
  const zones = page.locator('.playground, [data-player], [data-grow]');
  for (let z = 0; z < await zones.count(); z++) {
    const zone = zones.nth(z);
    for (const sel of await zone.locator('select').all()) {
      const values = await sel.locator('option').evaluateAll((o) => o.map((x) => x.value));
      for (const v of values) await sel.selectOption(v, { timeout: CONTROL_TIMEOUT_MS }).catch(() => {});
    }
    for (const r of await zone.locator('input[type=range]').all()) {
      for (const attr of ['min', 'max']) { const v = await r.getAttribute(attr); if (v !== null) await r.fill(v, { timeout: CONTROL_TIMEOUT_MS }).catch(() => {}); }
    }
    for (const btn of await zone.locator('button:not([disabled])').all()) await btn.click({ timeout: CONTROL_TIMEOUT_MS }).catch(() => {});
  }
}

const notificationStudy = '/case-studies/notification-system/';
const priorStudies = ['/case-studies/payment-system/', '/case-studies/chat-system/'];

// Visit all three studies in one browser context so a shared storage key fails the test.
async function visitPriorDrafts(page, write) {
  for (const path of priorStudies) {
    await page.goto(origin + base + path);
    const workshop = page.locator('[data-workshop]');
    await workshop.locator('[data-change] > summary').press('Enter');
    for (const stage of ['initial', 'revised']) {
      const field = workshop.locator(`[data-draft^="${stage}-"]`).first();
      const value = path + stage;
      if (write) await field.fill(value);
      else if (await field.inputValue() !== value) throw new Error('Draft overwritten in ' + path);
    }
  }
  await page.goto(origin + base + notificationStudy);
}

async function checkWorkshop(page, path) {
  if (path === notificationStudy) await visitPriorDrafts(page, true);
  const workshop = page.locator('[data-workshop]');
  const change = workshop.locator('[data-change] > summary');
  const examples = workshop.locator('[data-examples] > summary');
  const initial = workshop.locator('[data-draft^="initial-"]');
  const revised = workshop.locator('[data-draft^="revised-"]');
  if (await initial.count() !== 3 || await revised.count() !== 3 || await revised.first().isVisible()) {
    throw new Error('Unexpected initial workshop');
  }
  if (await initial.first().inputValue()) throw new Error('Unexpected draft from another case');
  for (let i = 0; i < 3; i++) await initial.nth(i).fill('Original ' + i);
  await change.press('Enter');
  if (await workshop.locator('[data-examples]').evaluate(el => el.open)) throw new Error('Examples revealed too early');
  for (let i = 0; i < 3; i++) await revised.nth(i).fill('Revised ' + i);
  if (path === notificationStudy) await visitPriorDrafts(page, false);
  await page.reload();
  await change.press('Enter');
  for (let i = 0; i < 3; i++) {
    if (await initial.nth(i).inputValue() !== 'Original ' + i || await revised.nth(i).inputValue() !== 'Revised ' + i) {
      throw new Error('Workshop lost or mixed drafts');
    }
  }
  await examples.press('Enter');
  await workshop.locator('[data-examples] p').first().waitFor({ state: 'visible' });
}

async function checkEvidence(page) {
  const review = page.locator('#answer-evidence');
  const verdicts = review.locator('fieldset select');
  if (await verdicts.count() !== 6 || await review.locator('details').evaluate(el => el.open)) {
    throw new Error('Unexpected evidence review');
  }
  await verdicts.first().press('ArrowDown');
  await verdicts.nth(2).selectOption('no');
  await verdicts.nth(3).selectOption('unknown');
  await review.locator('[data-evidence="action"]').selectOption('clarify');
  await review.locator('textarea').fill('Which branch?');
  await page.reload();
  for (const [id, value] of Object.entries({ A1: 'yes', A3: 'no', A4: 'unknown', action: 'clarify', reason: 'Which branch?' })) {
    if (await review.locator(`[data-evidence="${id}"]`).inputValue() !== value) throw new Error('Lost evidence draft: ' + id);
  }
  if (await page.locator('[data-draft^="initial-"]').first().inputValue() !== 'Original 0') throw new Error('Workshop draft changed');
  await page.locator('[data-change] > summary').press('Enter');
  await page.locator('[data-examples] > summary').press('Enter');
  await review.locator('summary').press('Enter');
  await review.locator('details p').first().waitFor({ state: 'visible' });
}

async function checkInterview(page, slug, first, second) {
  const box = page.locator(`#${slug}-interview`);
  const open = box.locator('summary');
  const choice = box.locator('select');
  await open.press('Enter');
  for (const id of [first, second]) {
    await choice.press('ArrowDown');
    const route = box.locator(`[data-route="${id}"]`);
    const reply = route.locator('textarea');
    const button = route.locator('button');
    const review = route.locator('[tabindex]');
    if (!await route.isVisible() || await reply.inputValue() || await review.isVisible()) throw new Error('Wrong initial branch');
    await reply.fill('   ');
    if (await button.isEnabled()) throw new Error('Blank attempt unlocked feedback');
    await reply.fill('My plan for ' + id);
    await button.press('Enter');
    await route.locator('[tabindex]:focus').waitFor({ state: 'visible' });
    await reply.fill('Revised ' + id);
    if (await review.isVisible()) throw new Error('Old review remained open');
  }
  await page.reload();
  await open.press('Enter');
  if (await choice.inputValue() !== second || await box.locator('textarea:visible').inputValue() !== 'Revised ' + second) throw new Error('Lost second draft');
  await choice.press('ArrowUp');
  if (await box.locator('textarea:visible').inputValue() !== 'Revised ' + first || await box.locator('[tabindex]:visible').count()) throw new Error('Lost first draft or exposed feedback');
  await box.locator('button:visible').press('Enter');
}

async function checkRolePaths(page) {
  const practice = page.url();
  const role = page.locator('#practice-role');
  const focus = page.locator('#practice-focus');
  await focus.selectOption('chat-system');
  for (const [id, slug, retry] of [['senior', 'payment-system', 'attempt'], ['staff', 'notification-system', 'signal'], ['architect', 'chat-system', 'receipts']]) {
    await role.press('ArrowDown');
    await page.reload();
    const panel = page.locator(`[data-role-path="${id}"]`);
    if (await role.inputValue() !== id || await focus.inputValue() !== 'chat-system' ||
        await page.locator('[data-role-path]:visible').count() !== 1) throw new Error('Role or skill preference lost');
    await panel.locator('a').first().press('Enter');
    await page.locator(`#retry-${slug}-${retry}:focus`).waitFor({ state: 'visible' });
    await page.goto(practice);
    if (id === 'senior') {
      await panel.locator('a').nth(2).press('Enter');
      await page.waitForURL('**/case-studies/payment-system/#payment-lab');
      const [download] = await Promise.all([
        page.waitForEvent('download'),
        page.locator('#payment-lab a[download]').press('Enter'),
      ]);
      if (!readFileSync(await download.path()).equals(readFileSync(join(root, 'public/labs/PaymentLab.cs')))) {
        throw new Error('The downloaded lab differs from the tested source');
      }
      await page.goto(practice);
    }
    await panel.locator('a').nth(1).press('Enter');
    await page.locator(`[data-workshop="${slug}"]`).waitFor({ state: 'visible' });
    await page.goto(practice);
  }
}

async function checkFocus(page) {
  const picker = page.locator('#practice-focus');
  const practice = page.url();
  for (const [slug, retry] of [['payment-system', 'timeout'], ['chat-system', 'gap'], ['notification-system', 'capacity']]) {
    await picker.selectOption(slug);
    await page.reload();
    const panel = page.locator(`[data-focus-case="${slug}"]`);
    if (await picker.inputValue() !== slug || await page.locator('[data-focus-case]:visible').count() !== 1) {
      throw new Error('Practice focus did not persist');
    }
    await panel.locator('a').first().press('Enter');
    const notes = page.locator(`#retry-${slug}-${retry}`);
    await notes.waitFor({ state: 'visible' });
    if (!await notes.evaluate(el => el === document.activeElement)) throw new Error('Missing retry focus');
    await page.goto(practice);
    await panel.locator('a').last().press('Enter');
    await page.locator(`[data-workshop="${slug}"]`).waitFor({ state: 'visible' });
    await page.goto(practice);
  }
}

async function checkMock(page, slug) {
  await page.locator(`[data-incident="${slug}"]`).waitFor({ state: 'visible' });
  await page.click('[data-toggle]');
  await page.fill('#n-deep', 'Unknown acceptance');
  await page.click('[data-finish]');
  await page.check('[data-move="0"]');
  const progress = () => page.evaluate(() => localStorage.getItem('sda-interview-last'));
  const before = await progress();
  if (JSON.parse(before)?.hit !== 1) throw new Error('Missing design move');
  const rows = page.locator(`[data-review="${slug}"]:visible [data-criterion]`);
  if (await page.locator('[data-review]:visible').count() !== 1) throw new Error('Unexpected review from another case');
  if (await rows.count() !== 4) throw new Error('Incomplete case rubric');
  for (const row of await rows.all()) {
    await row.locator('summary').press('Enter');
    await row.locator('textarea').fill('My retry');
    await row.locator('input').press('Space');
  }
  await page.reload();
  await page.click('[data-finish]');
  if (await rows.count() !== 4) throw new Error('Missing review after reload');
  if (await progress() !== before) throw new Error('Review changed design move count');
  for (const row of await rows.all()) {
    await row.locator('summary').press('Enter');
    if (!await row.locator('input').isChecked() || await row.locator('textarea').inputValue() !== 'My retry') {
      throw new Error('Missing retry or self-check after reload');
    }
  }
}

// Two passes per page: a desktop in light mode, and 320 px (a 1280 px screen at 400% zoom, WCAG 1.4.10) in dark mode.
const DESKTOP = 1280, REFLOW = 320, VIEW_HEIGHT = 900;
const LOG_CHARS = 160; // console errors are cut to this length in the report
const MAX_PARALLEL = 6;
const PARALLEL_PAGES = Math.min(MAX_PARALLEL, Math.max(2, availableParallelism())); // one page per core, so a bigger machine is not left idle
async function check(path) {
  const problems = [];
  for (const [width, scheme] of [[DESKTOP, 'light'], [REFLOW, 'dark']]) {
    const page = await browser.newPage({ viewport: { width, height: VIEW_HEIGHT }, colorScheme: scheme });
    page.on('pageerror', (e) => problems.push(`[${width}] script error: ${e.message}`));
    page.on('console', (m) => { if (m.type() === 'error') problems.push(`[${width}] console error: ${m.text().slice(0, LOG_CHARS)}`); });
    try {
      await page.goto(origin + base + path, { waitUntil: 'load' });
      if (path === '/case-studies/ai-answer-engine/' || path === notificationStudy || priorStudies.includes(path)) await checkWorkshop(page, path);
      if (path === '/practice/') {
        await checkFocus(page);
        await checkRolePaths(page);
        await page.locator('#stock-lab summary').press('Enter');
        const [stockFile] = await Promise.all([
          page.waitForEvent('download'),
          page.locator('#stock-lab a[download]').press('Enter'),
        ]);
        if (!readFileSync(await stockFile.path()).equals(readFileSync(join(root, 'public/labs/stock_lab.py')))) {
          throw new Error('Stock lab download differs from tested source');
        }
        await page.locator('[data-queue-lab]').press('Enter');
        await page.waitForURL('**/case-studies/ai-answer-engine/#queue-lab');
        await page.locator('#queue-lab summary').press('Enter');
        await page.locator('#queue-lab details p').first().waitFor({ state: 'visible' });
        const [queueFile] = await Promise.all([
          page.waitForEvent('download'),
          page.locator('#queue-lab a[download]').press('Enter'),
        ]);
        if (!readFileSync(await queueFile.path()).equals(readFileSync(join(root, 'public/labs/AnswerQueueLab.cs')))) {
          throw new Error('Queue lab download differs from tested source');
        }
        await page.goto(origin + base + path);
        await page.locator('[data-ai-evidence]').press('Enter');
        await page.waitForURL('**/case-studies/ai-answer-engine/#answer-evidence');
        await page.locator('#answer-evidence').waitFor({ state: 'visible' });
        await page.goto(origin + base + path);
        await page.locator('[data-ai-budget]').press('Enter');
        await page.waitForURL('**/case-studies/ai-answer-engine/#workshop');
        await page.locator('[data-workshop="ai-answer-engine"]').waitFor({ state: 'visible' });
        await page.goto(origin + base + path);
        await checkInterview(page, 'checkout', 'stock', 'auth');
        await checkInterview(page, 'chat', 'snapshot', 'window');
        await checkInterview(page, 'notification', 'wait', 'switch');
        await checkInterview(page, 'redirect', 'refresh', 'push');
        await checkInterview(page, 'scheduler', 'fixed', 'renew');
        await checkInterview(page, 'autocomplete', 'local', 'pause');
        await checkInterview(page, 'flight', 'share', 'sample');
        await checkInterview(page, 'rate-limit', 'counter', 'regional');
        if (await page.inputValue('#flight-reply-share') !== 'Revised share' || await page.inputValue('#flight-reply-sample') !== 'Revised sample') throw new Error('Lost flight drafts');
        await page.locator('#flight-interview summary').press('Enter');
        await page.locator('#flight-interview button:visible').press('Enter');
        if (await page.inputValue('#autocomplete-reply-local') !== 'Revised local' || await page.inputValue('#autocomplete-reply-pause') !== 'Revised pause') throw new Error('Lost autocomplete drafts');
        await page.locator('#autocomplete-interview summary').press('Enter');
        await page.locator('#autocomplete-interview button:visible').press('Enter');
        if (await page.inputValue('#scheduler-reply-fixed') !== 'Revised fixed' || await page.inputValue('#scheduler-reply-renew') !== 'Revised renew') throw new Error('Lost scheduler drafts');
        await page.locator('#scheduler-interview summary').press('Enter');
        await page.locator('#scheduler-interview button:visible').press('Enter');
        if (await page.inputValue('#redirect-reply-refresh') !== 'Revised refresh' || await page.inputValue('#redirect-reply-push') !== 'Revised push') throw new Error('Lost redirect drafts');
        await page.locator('#redirect-interview summary').press('Enter');
        await page.locator('#redirect-interview button:visible').press('Enter');
        if (await page.inputValue('#notification-reply-wait') !== 'Revised wait' || await page.inputValue('#notification-reply-switch') !== 'Revised switch') throw new Error('Lost notification drafts');
        await page.locator('#notification-interview summary').press('Enter');
        await page.locator('#notification-interview button:visible').press('Enter');
        if (await page.inputValue('#chat-reply-snapshot') !== 'Revised snapshot' || await page.inputValue('#chat-reply-window') !== 'Revised window') throw new Error('Notification changed chat drafts');
        if (await page.inputValue('#reply-stock') !== 'Revised stock' || await page.inputValue('#reply-auth') !== 'Revised auth') throw new Error('Lost checkout drafts');
        await page.locator('#chat-interview summary').press('Enter');
        await page.locator('#chat-interview button:visible').press('Enter');
        await page.locator('#checkout-interview summary').press('Enter');
        await page.locator('#checkout-interview button:visible').press('Enter');
        await page.locator('#stock-lab summary').press('Enter');
      }
      if (path === '/case-studies/chat-system/' || path === notificationStudy) {
        const lab = path === notificationStudy ? 'Notification' : 'Chat';
        const [download] = await Promise.all([
          page.waitForEvent('download'),
          page.locator(`#${lab.toLowerCase()}-lab a[download]`).press('Enter'),
        ]);
        if (!readFileSync(await download.path()).equals(readFileSync(join(root, `public/labs/${lab}Lab.cs`)))) {
          throw new Error(`${lab} lab download differs from the tested source`);
        }
      }
      if (path === '/case-studies/ai-answer-engine/') await checkEvidence(page);
      if (mockCases.has(path)) await checkMock(page, mockCases.get(path));
      if (font) await page.addStyleTag({ content: `html, body, button, input, select, textarea { font-family: '${font}', sans-serif !important }` });
      // WCAG 1.4.12: content must survive these user overrides without clipping or sideways scrolling.
      if (width === REFLOW) await page.addStyleTag({ content: '* { line-height: 1.5 !important; letter-spacing: .12em !important; word-spacing: .16em !important } p { margin-bottom: 2em !important }' });
      await exercise(page);
      if (await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth)) problems.push(`[${width}] horizontal scroll`);
      if (axeSource) { // both passes: light at desktop width, and dark at 320px, so both palettes are contrast-checked
        // Let running animations and transitions finish first: a half-faded control reads as low contrast and would fail on a slow runner.
        await page.evaluate(() => Promise.all(document.getAnimations().filter((a) => a.effect?.getComputedTiming().iterations !== Infinity).map((a) => a.finished.catch(() => {}))));
        await page.addScriptTag({ content: axeSource });
        const res = await page.evaluate(() => axe.run());
        for (const v of res.violations) problems.push(`[${width}] axe ${v.id} x${v.nodes.length}: ${v.nodes[0].target.join(' ').slice(0, 100)}`);
      }
    } catch (e) { problems.push(`[${width}] could not load: ${String(e.message).split('\n')[0]}`); }
    await page.close();
  }
  return problems;
}

// A second attempt rules out a one-off hiccup (a slow runner); a real defect fails twice.
// A first-run failure that then passes is still printed, so an intermittent defect stays visible.
async function checkTwice(path) {
  const first = await check(path);
  if (!first.length) return first;
  const second = await check(path);
  if (!second.length) console.warn(`flaky ${path} (passed on retry)\n  ${first.slice(0, 3).join('\n  ')}`);
  return second;
}

const queue = [...targets];
const failures = [];
await Promise.all(Array.from({ length: PARALLEL_PAGES }, async () => {
  for (let path; (path = queue.shift()); ) {
    const problems = await checkTwice(path);
    if (problems.length) { failures.push({ path, problems }); console.error(`FAIL ${path}\n  ${problems.slice(0, 6).join('\n  ')}`); }
    else console.log(`ok   ${path}`);
  }
}));
await browser.close();
stop();
console.log(`${targets.length - failures.length}/${targets.length} pages clean`);
process.exit(failures.length ? 1 : 0);
