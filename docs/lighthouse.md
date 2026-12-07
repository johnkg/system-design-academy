# Lighthouse

`npm run check:lighthouse` (after `npm run build`) runs Lighthouse with its default mobile settings (a slow phone on a slow 4G connection) on six pages and fails when a score falls below its floor. CI runs it as the `Lighthouse` job. It needs Chrome (`CHROME_PATH`, or Google Chrome or Chromium installed) and fetches a pinned Lighthouse with npx; Lighthouse is not a dependency of the site.

| Page | Performance | Accessibility | Best practices | SEO | Largest paint |
|---|---|---|---|---|---|
| Home | 99 | 100 | 100 | 100 | 1.8 s |
| A concept (caching) | 99 | 100 | 100 | 100 | 2.0 s |
| A case study (URL shortener) | 98 | 100 | 100 | 100 | 2.1 s |
| Plan an idea | 99 | 100 | 100 | 100 | 2.0 s |
| Search | 98 | 100 | 100 | 100 | 2.0 s |
| Review | 96 | 100 | 100 | 100 | 1.5 s |

Measured on 2026-11-18 (Review re-measured on 2026-11-22 after its questions moved out of the page; Search and Review re-measured on 2026-12-06). The floors are 85 for performance and 95 for the other three, a few points under these scores, because a score moves by a few points between runs. Blocking time is 0 ms on every page. Layout shift is under 0.03 on the pages measured in November; on 2026-12-06 Review measured 0.118 (three runs, same value) because the line that replaces "Loading the questions…" wrapped to two lines and pushed the form down 27 px. Reserving two lines of height for that text (`min-height: 2lh`) brought a Playwright layout-shift measurement of the page from 0.118 to 0.008; the Lighthouse score has not been re-measured since.

## What is heavy

The two lowest scores are the two pages that carry the most text:

- **Review**: every quiz question on the site (over a thousand) used to be inside the page, 1.5 MB of HTML, and the score fell to 84 as questions were added. The questions are now in `/review-data.json`, fetched after the first paint (the page is 20 KB), and the score is 100. The service worker pre-caches the file so review still works offline.
- **Search** (550 KB of HTML, 81 KB gzipped): the searchable text of every page used to be in one block of JSON in the page. It is now in `/search-sections.json` (870 KB, 308 KB gzipped), fetched after the first paint and pre-cached by the service worker. The remaining HTML is the list of hits.

Both are in the green range. If one drops under its floor, the fix is to move that text out of the page into a file that is fetched after the first paint. Mind the service worker (`src/pages/sw.js.ts`): a file fetched later has to be cached too, or search and review stop working offline.

Every other page measured, including the heaviest case studies (about 400 KB of HTML), scores 98 or more.

## Run one page

```bash
npm run build
CHROME_PATH=/path/to/chrome node scripts/check-lighthouse.mjs --only search --verbose
```
