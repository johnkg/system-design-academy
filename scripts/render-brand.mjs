// Render the site mark, install icons and social card from the same vector artwork.
// Run from the repository root with CHROMIUM_PATH set for a system Chromium.
import { chromium } from 'playwright';
import { readFile, writeFile } from 'node:fs/promises';

const mark = (mask = false) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
  <defs><linearGradient id="blue" x2=".8" y2="1"><stop stop-color="#3266ff"/><stop offset="1" stop-color="#1436ad"/></linearGradient></defs>
  <rect width="64" height="64" rx="${mask ? 0 : 15}" fill="url(#blue)"/>
  <g transform="${mask ? 'translate(8 8) scale(.75)' : ''}">
    <path d="M17 21v7q0 5 5 5h20q5 0 5-5v-7M32 33v12" fill="none" stroke="white" stroke-width="4"/>
    <rect x="9" y="11" width="16" height="14" rx="4" fill="white"/>
    <rect x="39" y="11" width="16" height="14" rx="4" fill="white"/>
    <rect x="23" y="40" width="18" height="14" rx="4" fill="#61f6cf"/>
  </g>
</svg>`;
await writeFile('public/favicon.svg', mark()+'\n');
const browser = await chromium.launch({executablePath:process.env.CHROMIUM_PATH});
try {
  const page = await browser.newPage();
  async function render(name, width, height, body) {
    await page.setViewportSize({width,height});
    await page.setContent('<!doctype html><style>body{margin:0}svg{display:block}</style>'+body);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({path:'public/'+name+'.png',omitBackground:true});
  }
  for (const size of [192,512]) await render('icon-'+size,size,size,mark());
  await render('icon-maskable-512',512,512,mark(true));
  const font = await readFile('public/fonts/ibm-plex-sans-latin-wght.woff2','base64');
  const server = y => `<g transform="translate(943 ${y})">
    <rect width="166" height="108" rx="20" fill="#fff" stroke="#b9d5d4" stroke-width="2"/>
    <path d="M60 19h46v15H60z M60 41h46v15H60z M67 26h3m-3 22h3" fill="none" stroke="#008575" stroke-width="3" stroke-linejoin="round"/>
    <text x="83" y="88">Server ${y===112?1:2}</text></g>`;
  await render('og',1200,630,`<style>
    @font-face{font-family:Plex;src:url(data:font/woff2;base64,${font});font-weight:100 700}
    body{background:radial-gradient(#ccd9f2 1px,transparent 1.5px) 0 0/24px 24px,#f4f8ff;color:#101f40;font:600 26px Plex}
    header{position:absolute;left:76px;top:73px;display:flex;align-items:center;gap:16px}
    header svg{width:52px}h1{position:absolute;top:197px;left:72px;font:700 79px/1.06 Plex;letter-spacing:-3px;margin:0}
    span{color:#1d4ed8}p{position:absolute;bottom:68px;left:77px;font:500 28px Plex;color:#405477}
    text{fill:#11274a;font:600 22px Plex;text-anchor:middle}
  </style><header>${mark()}System Design Academy</header>
  <h1>See how<br><span>systems scale.</span></h1><p>Interactive lessons and case studies</p>
  <svg width="1200" height="630" viewBox="0 0 1200 630">
    <path d="M810 315h44q24 0 24-24v-101q0-24 24-24h40M854 315q24 0 24 24v101q0 24 24 24h40" stroke="#2456ee" stroke-width="5" fill="none"/>
    <circle cx="878" cy="252" r="10" fill="#2456ee" stroke="white" stroke-width="3"/>
    <rect x="624" y="242" width="207" height="146" rx="24" fill="white" stroke="#3266ff" stroke-width="3"/>
    <path d="M690 297h23q12 0 12-12t12-12h26m-10-10 10 10-10 10M713 297q12 0 12 12t12 12h26m-10-10 10 10-10 10" stroke="#2456ee" stroke-width="5" fill="none" stroke-linejoin="round"/>
    <text x="728" y="362">Load balancer</text>${server(112)}${server(410)}
  </svg>`);
} finally { await browser.close(); }
