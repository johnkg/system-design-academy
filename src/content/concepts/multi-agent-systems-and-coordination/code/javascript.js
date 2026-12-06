// Multi-agent toy models in JavaScript. All numbers are made-up examples, not measurements.
const BASE = 1000; // tokens of instructions and tools every call reads
const MSG = 400; // tokens of output per message

// 1. A chain of handoffs where each step is right with probability p, independently.
for (const n of [1, 3, 5, 10]) {
  let chance = 1;
  for (let i = 0; i < n; i++) chance *= 0.95;
  console.log(`chain of ${n} handoffs at 0.95 each: ${chance.toFixed(3)}`);
}

// 2. Tokens for 4 independent subtasks. A call reads the base plus everything said so far in its context.
function sequentialTokens(calls) {
  let total = 0;
  for (let i = 0; i < calls; i++) total += BASE + MSG * i + MSG; // read the earlier messages, write one
  return total;
}
const subtasks = 4, rounds = 3;
const single = sequentialTokens(subtasks); // one agent, one growing context, 4 calls in order
const plan = BASE + 300; // orchestrator reads the task and writes a 300 token plan
const workers = subtasks * (BASE + MSG); // each worker starts fresh: no shared history
const synth = 300 + MSG * subtasks + MSG; // orchestrator reads the 4 results and writes the answer
const orchestrated = plan + workers + synth;
const debate = sequentialTokens(subtasks * rounds); // 4 agents, 3 rounds, one shared transcript
console.log(`one agent in order: ${single} tokens, ${subtasks} calls in a row`);
console.log(`orchestrator and ${subtasks} workers: ${orchestrated} tokens, 3 calls in a row`);
console.log(`debate of ${subtasks} agents, ${rounds} rounds: ${debate} tokens, ${subtasks * rounds} calls in a row`);

// 3. Shared scratchpad against one owner reading a mailbox. Budget 10, two agents each spend 6.
let shared = 10;
const readA = shared, readB = shared; // both read before either writes
shared = readA - 6;
shared = readB - 6; // the second write overwrites the first
console.log(`shared state: budget left ${shared}, spent 12 of 10`);
let owned = 10, accepted = 0, rejected = 0;
for (const ask of [6, 6]) { // the owner handles one message at a time
  if (ask <= owned) { owned -= ask; accepted++; } else rejected++;
}
console.log(`owner with mailbox: budget left ${owned}, accepted ${accepted}, rejected ${rejected}`);
