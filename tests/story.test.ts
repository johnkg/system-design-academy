import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { actorIcon, deliveryRounds, phoneLayout, storyGuide } from '../src/story.ts';

test('parallel sends start together, responses and forwarding wait for input', () => {
  const messages = [['a','b'], ['a','c'], ['b','a'], ['c','d'], ['d','a'], ['a','e']];
  assert.deepEqual(deliveryRounds(messages.map(([from,to]) => ({from,to,label:''}))), [0,0,1,1,2,3]);
});

test('every guided animation has ordered chapters and a title for every frame', () => {
  for (const group of ['concepts', 'patterns']) {
    const base = 'src/content/' + group;
    for (const slug of readdirSync(base, {withFileTypes:true}).filter(f => f.isDirectory()).map(f => f.name)) {
      if (slug === 'caching') continue;
      const {actors, frames} = JSON.parse(readFileSync(base + '/' + slug + '/visuals/steps.json', 'utf8'));
      const {titles, jumps} = storyGuide(slug, frames, actors);
      assert.equal(titles.length, frames.length);
      assert.ok(titles.every(t => t && !t.includes('undefined')), slug);
      assert.equal(jumps[0][0], 0);
      for (const [i, [index, label]] of jumps.entries()) {
        assert.ok(index < frames.length && label && (!i || index > jumps[i-1][0]), slug);
      }
      for (const actor of actors) assert.match(actorIcon(actor), /^M/);
    }
  }
});

test('phone columns keep the busiest nodes clear of surrounding cards', () => {
  for (let n = 4; n <= 7; n++) {
    const nodes = Array.from({length:n}, (_, i) => ({fx:i/n,fy:.5,w:98,h:90+i*4}));
    const edges = nodes.slice(1).map((_, i): [number,number] => [0,i+1]);
    const {pos, height} = phoneLayout(nodes, 288, edges);
    pos.forEach(({x,y},i) => {
      assert.ok(x >= 49 && x <= 239 && y >= nodes[i].h/2 && y + nodes[i].h/2 <= height);
      for (let j=0; j<i; j++) {
        assert.ok(Math.abs(pos[j].x-x) >= 98 || Math.abs(pos[j].y-y) >= (nodes[j].h+nodes[i].h)/2 + 40);
      }
    });
  }
});
