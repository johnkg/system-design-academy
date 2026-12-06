import { getCollection } from 'astro:content';
import { url } from '../lib';
import { areaLabel } from './areas';

// One list of everything on the site: the search page shows it, and /search-sections.json carries the searchable text of each entry.
// Each page's searchable text is kept in named sections, so a result can say where the words were found.
export interface Hit { href: string; key: string; kind: string; name: string; intent: string; where: string; level: string; sections: [string, string][] }
export async function buildHits(): Promise<Hit[]> {
  const concepts = await getCollection('concepts');
  const patterns = await getCollection('patterns');
  const studies = await getCollection('studies');
  const hits: Hit[] = [
    ...concepts.map((c) => ({
      href: url(`concepts/${c.id}/`), key: `concepts/${c.id}`, kind: 'concept', name: c.data.name, intent: c.data.intent, where: areaLabel(c.data.area), level: c.data.difficulty,
      sections: [['the scenario', c.data.scenario], ['the problem', c.data.problem], ['how it works', c.data.howItWorks.map((h) => h.title).join(' ')], ['common pitfalls', c.data.pitfalls.join(' ')], ['when to use it', c.data.whenToUse.join(' ')], ['a quiz question', (c.data.quiz ?? []).map((q) => q.question).join(' ')]],
    })),
    ...patterns.map((p) => ({
      href: url(`patterns/${p.id}/`), key: `patterns/${p.id}`, kind: 'pattern', name: p.data.name, intent: p.data.intent, where: `${p.data.category} pattern`, level: p.data.difficulty,
      sections: [['the scenario', p.data.scenario], ['the problem', p.data.problem], ['common pitfalls', p.data.pitfalls.join(' ')], ['when to use it', p.data.whenToUse.join(' ')], ['', 'design pattern']],
    })),
    ...studies.map((s) => ({
      href: url(`case-studies/${s.id}/`), key: `studies/${s.id}`, kind: 'study', name: s.data.name, intent: s.data.intent, where: 'Case study', level: s.data.difficulty,
      sections: [['the interview prompt', s.data.prompt], ['the design steps', s.data.steps.map((x) => x.title).join(' ')]],
    })),
  ].sort((a, b) => a.name.localeCompare(b.name));
  return hits;
}
