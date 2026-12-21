import { paths } from './data/paths.ts';
import { url } from './url.ts';

export const RECENT_LIMIT = 8;
export const learningPaths = paths.map(p => ({
  id: p.id, title: p.title, intro: p.audience === 'Start here',
  keys: p.steps.map(s => `${s.kind === 'study' ? 'studies' : s.kind + 's'}/${s.slug}`),
}));
export const lessonUrl = (key: string) => url(key.replace(/^studies\//, 'case-studies/') + '/');

export function read(key: string): unknown {
  try { return JSON.parse(localStorage.getItem(key) ?? 'null'); } catch { return null; }
}

export function save(key: string, value: unknown) {
  try { localStorage.setItem(key, JSON.stringify(value)); } catch { return false; }
  document.dispatchEvent(new Event('sda-learning'));
  return true;
}

export function lessonKeys(value: unknown): string[] {
  if (!Array.isArray(value)) return [];
  return [...new Set(value.filter((key): key is string =>
    typeof key === 'string' && /^(concepts|patterns|studies)\/[a-z0-9-]+$/.test(key)))];
}

export function recordVisit(recent: unknown, key: string) {
  return lessonKeys([key, ...lessonKeys(recent)]).slice(0, RECENT_LIMIT);
}

export function toggleBookmark(key: string) {
  const keys = lessonKeys(read('sda-bookmarks'));
  return save('sda-bookmarks', keys.includes(key) ? keys.filter(k => k !== key) : [key, ...keys]);
}

export function selectedPath(id: unknown = read('sda-path')) {
  return learningPaths.find(p => p.id === id);
}

export function continuation(done: Set<string>, recent: string[], active?: typeof learningPaths[number]) {
  // A detour outside the selected curriculum shouldn't replace the learner's goal.
  const resume = recent.find(k => !done.has(k) && (!active || active.keys.includes(k)));
  const path = active ?? (!resume ? learningPaths.find(p => p.intro && p.keys.some(k => !done.has(k))) : undefined);
  const key = resume ?? path?.keys.find(k => !done.has(k));
  return { path, key, resume: !!resume, completed: path?.keys.filter(k => done.has(k)).length ?? 0 };
}

export function onLearningChange(render: () => void) {
  window.addEventListener('pageshow', render);
  window.addEventListener('storage', render);
  document.addEventListener('sda-learning', render);
  document.addEventListener('sda-progress', render);
  render();
}
