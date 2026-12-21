import { test } from 'node:test';
import assert from 'node:assert/strict';
import { continuation, learningPaths, lessonKeys, lessonUrl, recordVisit, selectedPath, RECENT_LIMIT } from '../src/learning.ts';

test('history is newest first, bounded and de-duplicated', () => {
  const recent = Array.from({length:12}, (_,i) => 'patterns/p'+i);
  const result = recordVisit(recent,'patterns/p6');
  assert.equal(result.length, RECENT_LIMIT);
  assert.equal(result[0], 'patterns/p6');
  assert.equal(new Set(result).size, result.length);
  assert.deepEqual(lessonKeys([null, {}, '__proto__', 'studies/../x', 'concepts/caching', 'concepts/caching']), ['concepts/caching']);
  assert.deepEqual(lessonKeys({}), []);
});

test('free browsing resumes an unfinished lesson before suggesting a starter path', () => {
  const done = new Set(['concepts/caching']);
  const result = continuation(done,['concepts/caching','patterns/observer']);
  assert.equal(result.key,'patterns/observer');
  assert.equal(result.path,undefined);
  assert.equal(continuation(done,[]).key,'concepts/load-balancing');
});

test('the selected path wins over unrelated history and resumes the last unfinished step', () => {
  const path = selectedPath('reliable-systems')!;
  const recent = ['patterns/observer',path.keys[3]];
  assert.equal(continuation(new Set(),recent,path).key,path.keys[3]);
  const after = continuation(new Set([path.keys[0],path.keys[3]]), recent,path);
  assert.equal(after.key,path.keys[1]);
  assert.equal(after.completed,2);
  assert.equal(continuation(new Set(path.keys),recent,path).key,undefined);
});

test('all paths link to lessons using canonical progress keys and case study URLs', () => {
  for (const path of learningPaths) {
    assert.deepEqual(lessonKeys(path.keys),path.keys,path.id);
    for (const key of path.keys) assert.match(lessonUrl(key), /^\/(concepts|patterns|case-studies)\/[a-z0-9-]+\/$/);
  }
  assert.equal(selectedPath('no-such-path'),undefined);
});
