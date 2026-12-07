// Orchestration vs choreography on a toy 5-step process: order, payment, inventory, shipping, notify.
// Toy counting model, no randomness. Assumptions are in the comments.
const STEPS = 5;

// 1. Add a new step after step `after` (0 = first, 5 = last).
// Orchestration: the coordinator is the only existing component that changes.
// Choreography: the step that follows must listen to the new step's event, and, if the new step can fail,
// every step before it must listen to the new failure event to undo its own work.
const orchestrationChanges = () => 1;
const choreographyChanges = (after, needsUndo) => (after < STEPS ? 1 : 0) + (needsUndo ? after : 0);
for (const after of [0, 2, 5]) {
  console.log(`add step after ${after}, undo needed: orchestration changes ${orchestrationChanges()}, choreography changes ${choreographyChanges(after, true)}`);
}
console.log(`add step after 2, no undo needed: orchestration changes ${orchestrationChanges()}, choreography changes ${choreographyChanges(2, false)}`);
console.log(`add step after 5, no undo needed: orchestration changes ${orchestrationChanges()}, choreography changes ${choreographyChanges(5, false)}`);

// 2. Step `failAt` fails after the earlier steps completed.
// Orchestration: 1 failure reply to the coordinator, then 1 undo command per completed step.
// Choreography: 1 failure event, then each completed step undoes its work and publishes one event for the one before it.
// Places to look for the process state: orchestration has one record, choreography has one per service that ran.
for (const failAt of [2, 4, 5]) {
  const done = failAt - 1;
  const orch = 1 + done;
  const choreo = 1 + done;
  console.log(`fail at step ${failAt}: orchestration ${orch} messages, 1 place to look; choreography ${choreo} messages, ${failAt} places to look`);
}

// 3. A cyclic event chain: find a loop in who-listens-to-whom.
const listensTo = {
  order: ['inventory'],
  inventory: ['payment'],
  payment: ['order'],
  shipping: ['payment'],
};
function findCycle(graph) {
  const state = {};
  const path = [];
  function visit(node) {
    state[node] = 1;
    path.push(node);
    for (const next of graph[node] ?? []) {
      if (state[next] === 1) return [...path.slice(path.indexOf(next)), next];
      if (!state[next]) {
        const found = visit(next);
        if (found) return found;
      }
    }
    path.pop();
    state[node] = 2;
    return null;
  }
  for (const node of Object.keys(graph)) {
    if (!state[node]) {
      const found = visit(node);
      if (found) return found;
    }
  }
  return null;
}
const cycle = findCycle(listensTo);
console.log(cycle ? `cycle found: ${cycle.join(' -> ')}` : 'no cycle');
delete listensTo.payment;
console.log(findCycle(listensTo) ? 'cycle found' : 'no cycle after removing one listener');
