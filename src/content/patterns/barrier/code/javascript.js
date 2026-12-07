// Barrier in JavaScript. This is a single-threaded simulation: nothing actually blocks.
// A tiny scheduler replays a fixed arrival order (by duration) and arrive() returns the released parties
// once the last one arrives. Real code would await a promise that the last arrival resolves.

class Barrier {
  #parties;
  #action;
  #waiting = [];

  constructor(parties, action) { // action runs once, when the last party arrives
    this.#parties = parties;
    this.#action = action;
  }

  // Returns the released parties when this one is last, otherwise an empty list (the caller waits)
  arrive(name) {
    this.#waiting.push(name);
    if (this.#waiting.length < this.#parties) {
      console.log(`${name} arrives, waits (${this.#waiting.length} of ${this.#parties})`);
      return [];
    }
    console.log(`${name} is the last party, barrier opens`);
    this.#action();
    const released = this.#waiting;
    this.#waiting = []; // Reset, so the same barrier works for the next phase (cyclic)
    return released;
  }
}

const workers = [
  { id: 1, duration: 3, partial: 10 },
  { id: 2, duration: 1, partial: 20 },
  { id: 3, duration: 2, partial: 30 },
];
const phase1Output = {};
const total = () => Object.values(phase1Output).reduce((a, b) => a + b, 0);

const barrier = new Barrier(workers.length, () => console.log(`barrier action: phase 1 total is ${total()}`));

const finishOrder = [...workers].sort((a, b) => a.duration - b.duration);
for (const w of finishOrder) {
  phase1Output[w.id] = w.partial;
  console.log(`worker ${w.id} finishes phase 1 (partial ${w.partial})`);
  for (const name of barrier.arrive(`worker ${w.id}`)) {
    console.log(`${name} starts phase 2, reads total ${total()}`);
  }
}
