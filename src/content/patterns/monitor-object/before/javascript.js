// Without the pattern: check-then-act on shared state with no lock. Threads are simulated by a tiny scheduler
// that runs one step of the chosen thread at a time, so the unlucky interleaving is the same on every run.

const counter = { tickets: 1 }; // Shared state, one ticket left

function* buyer(name) {
  const seen = counter.tickets; // step 1: check
  console.log(`${name} checks: ${seen} left`);
  yield;
  if (seen > 0) { // step 2: act on a value that may be stale
    counter.tickets -= 1;
    console.log(`${name} sells: ${counter.tickets} left`);
  }
}

const threads = { A: buyer("A"), B: buyer("B") };
for (const id of ["A", "B", "A", "B"]) threads[id].next(); // A checks, B checks, A sells, B sells

console.log(`sold 2 tickets, but only 1 existed (${counter.tickets} left)`);
