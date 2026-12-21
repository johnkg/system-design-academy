type Message = { from: string; to: string; label: string };
type Frame = { messages?: Message[]; highlight?: string[]; states?: Record<string, string>; narration: string };
type Actor = { id: string; role: string; label: string };

// A response must wait for the request. Independent deliveries can travel together.
export function deliveryRounds(messages: Message[]) {
  const ready = new Map<string, number>();
  return messages.map(({ from, to }) => {
    const round = ready.get(from) ?? 0;
    ready.set(to, Math.max(ready.get(to) ?? 0, round + 1));
    return round;
  });
}

const chapters: Record<string, [number, string][]> = {
  'load-balancing': [[0,'Setup'], [1,'Round robin'], [5,'Failure'], [7,'Recovery']],
  'message-queues': [[0,'Checkout'], [2,'Worker crash'], [4,'Retry'], [6,'Bad message']],
  'circuit-breaker': [[0,'Closed'], [2,'Open'], [5,'Probe'], [6,'Recovery']],
  'database-replication': [[0,'Write'], [2,'Replicate'], [3,'Stale read'], [5,'Failover']],
  'consistent-hashing': [[0,'The ring'], [1,'Find a key'], [3,'Add a server'], [6,'Failure']],
  'rate-limiting': [[0,'Tokens'], [2,'Burst'], [3,'Limit reached'], [5,'Refill']],
  observer: [[0,'Subscribe'], [3,'Publish'], [6,'Unsubscribe'], [7,'Publish again']],
  adapter: [[0,'Checkout'], [2,'Translate'], [3,'Payment'], [5,'Result']],
  'factory-method': [[0,'Choose'], [2,'Create'], [4,'Deliver'], [6,'Swap creator']],
  singleton: [[0,'First access'], [2,'Save'], [3,'Reuse'], [5,'Direct creation']],
  strategy: [[0,'Cart'], [2,'Promo code'], [4,'Swap strategy']],
};

export function storyGuide(slug: string, frames: Frame[], actors: Actor[]) {
  const names = new Map(actors.map(a => [a.id, a.label]));
  const focus = (f: Frame) => f.highlight?.[0] ?? f.messages?.[0]?.to ?? Object.keys(f.states ?? {})[0];
  const titles = frames.map((f, i) => {
    const msgs = f.messages ?? [];
    const route = [...new Set(msgs.flatMap(m => [m.from, m.to]))];
    if (msgs.length === 1 && route.length === 2) return route.map(id => names.get(id)).join(' → ');
    if (msgs.length > 1 && msgs.every(m => m.from === msgs[0].from)) return names.get(msgs[0].from) + ' → ' + msgs.length + ' messages';
    return names.get(focus(f)) ?? (i === 0 ? 'Starting point' : i === frames.length - 1 ? 'Result' : 'What changes');
  });
  if (Object.hasOwn(chapters, slug)) return { titles, jumps: chapters[slug] };
  // Use short local landmarks from the lesson. Keep long code and prose in the diagram.
  const jumps: [number, string][] = [[0, 'Start']];
  const end = frames.length - 1;
  const middle = frames.length >= 7 ? [Math.round(end / 3), Math.round(2 * end / 3)] : [Math.floor(end / 2)];
  for (const i of middle) {
    const frame = frames[i];
    const options = [names.get(focus(frame)), frame.messages?.[0]?.label, names.get(frame.messages?.[0]?.from ?? '')];
    const label = options.find(s => s && s.length <= 16 && !jumps.some(([, text]) => text === s));
    jumps.push([i, label ?? 'Step ' + (i + 1)]);
  }
  jumps.push([end, 'Result']);
  return { titles, jumps };
}

export function actorIcon({ role, label }: Actor) {
  const name = (role + ' ' + label).toLowerCase();
  if (/queue|mailbox|message broker|event bus|stream|topic/.test(name)) return 'M2 10h7v12H2z M12 10h7v12h-7z M22 10h7v12h-7z M4 5h23l-3-3';
  if (/cache|buffer/.test(name)) return 'M16 3 30 10 16 17 2 10Z M2 16l14 7 14-7 M2 22l14 7 14-7';
  if (/database|storage|store|mysql|postgres|\bdb\b|replica/.test(name)) return 'M4 8a12 5 0 1 0 24 0a12 5 0 1 0-24 0 M4 8v16a12 5 0 0 0 24 0V8 M4 16a12 5 0 0 0 24 0';
  if (/layer|stack/.test(name)) return 'M16 3 30 10 16 17 2 10Z M2 16l14 7 14-7 M2 22l14 7 14-7';
  if (/server|host|worker|instance|service/.test(name)) return 'M3 4h26v10H3z M3 18h26v10H3z M8 9h1m4 0h1M8 23h1m4 0h1';
  if (/queue|channel|mail|message|broker/.test(name)) return 'M3 6h26v20H3z M3 7l13 11L29 7';
  if (/user|person|customer|subscriber|admin|shopper|developer|team/.test(name)) return 'M10 10a6 6 0 1 0 12 0a6 6 0 1 0-12 0 M5 28a11 9 0 0 1 22 0';
  if (/app|client|browser|screen|caller/.test(name)) return 'M3 5h26v18H3z M3 11h26 M8 8h.1 M12 8h.1 M16 23v5 M10 28h12';
  if (/router|balancer|proxy|gateway|dispatcher/.test(name)) return 'M3 16h9c7 0 3-10 11-10h6m-5-4 5 4-5 4M12 16c7 0 3 10 11 10h6m-5-4 5 4-5 4';
  if (/token|auth|security|policy/.test(name)) return 'M16 3 28 7v8q0 9-12 14Q4 24 4 15V7Z M10 16l4 4 8-9';
  if (/model|compute|processor|cpu|gpu|engine/.test(name)) return 'M6 6h20v20H6z M12 12h8v8h-8z M11 2v4m10-4v4m-10 20v4m10-4v4M2 11h4m-4 10h4m20-10h4m-4 10h4';
  if (/monitor|metrics|chart|dashboard/.test(name)) return 'M3 4v24h26 M7 20l6-8 6 4 9-11';
  if (/data|file|log|document|record/.test(name)) return 'M6 3h13l7 7v19H6z M19 3v8h7 M11 16h10m-10 6h7';
  if (/edge|api|link|network|proxy/.test(name)) return 'M5 8h22l-5-5 M27 8l-5 5 M27 24H5l5 5 M5 24l5-5';
  if (/async|event|task/.test(name)) return 'M18 2 5 18h10l-1 12 13-17H17z';
  return 'M16 2 29 9v14l-13 7-13-7V9Z M3 9l13 7 13-7 M16 16v14';
}

// On phones a third column leaves too little room for an arrow. Keep the
// busiest neighbours across the aisle, with short runs between linked pairs.
export function phoneLayout(items: {fx:number; fy:number; w:number; h:number}[], width: number, edges: [number,number][]) {
  const n = items.length;
  const rows = Math.ceil(n / 2);
  const rowHeight = Math.max(...items.map(it => it.h)) + 40;
  const height = rows * rowHeight + 40;
  const slots = items.map((_, i) => ({
    side: i % 2,
    y: 32 + (Math.floor(i / 2) + .5 + (i % 2 && n % 2 ? .5 : 0)) * rowHeight,
  }));
  const order = slots.map((_, i) => i);
  function score() {
    let cost = 0;
    items.forEach(({fx,fy}, i) => {
      const slot = slots[order[i]];
      cost += Math.abs(fx - slot.side) + Math.abs(fy - slot.y / height);
    });
    for (const [a,b] of edges) {
      const u = slots[order[a]], v = slots[order[b]];
      const distance = Math.abs(u.y - v.y) / rowHeight;
      cost += distance + (u.side === v.side ? 6 * Math.max(0, distance - 1) + .5 : 0);
    }
    return cost;
  }
  let best = score();
  for (let pass = 0; pass < n; pass++) {
    let improved = false;
    for (let i = 0; i < n; i++) for (let j = i + 1; j < n; j++) {
      [order[i], order[j]] = [order[j], order[i]];
      const cost = score();
      if (cost < best) { best = cost; improved = true; }
      else [order[i], order[j]] = [order[j], order[i]];
    }
    if (!improved) break;
  }
  return { height, pos: order.map((slot, i) => {
    const inset = 6 + items[i].w / 2;
    return { x: slots[slot].side ? width - inset : inset, y: slots[slot].y };
  }) };
}
