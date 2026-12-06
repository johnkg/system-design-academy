import type { APIRoute } from 'astro';
import { buildHits } from '../data/searchHits';

// The searchable text of every page, for the search page (/search/). The page fetches this file when the reader first types instead of
// carrying the text in its own HTML: the text grows with every page added and made the search page fall under its Lighthouse floor.
export const GET: APIRoute = async () => {
  const hits = await buildHits();
  return new Response(JSON.stringify(Object.fromEntries(hits.map((h) => [h.key, h.sections]))), { headers: { 'Content-Type': 'application/json' } });
};
