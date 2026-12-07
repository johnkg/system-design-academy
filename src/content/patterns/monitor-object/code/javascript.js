// Monitor Object in JavaScript. Plain JavaScript has no shared-memory threads, so there is nothing to lock here:
// this models the monitor's rules. Every public method is one indivisible step, and a buyer that finds no ticket
// joins the condition's wait queue and is woken, to re-check, when tickets arrive. Real code needs a real lock.

class TicketCounter { // The monitor object: state, lock and condition live together
  #tickets; // Shared state, reachable only through the methods below
  #waiting = []; // The monitor condition "tickets available"

  constructor(tickets) { this.#tickets = tickets; }

  buy(name) { // Synchronized method: would hold the monitor lock for its whole body
    if (this.#tickets === 0) {
      this.#waiting.push(name); // wait: give up the lock and queue on the condition
      console.log(`${name} must wait (0 left)`);
      return;
    }
    this.#tickets -= 1;
    console.log(`${name} bought (${this.#tickets} left)`);
  }

  refill(count) { // Synchronized method that changes the state and signals the condition
    this.#tickets += count;
    console.log(`refilled ${count} (${this.#tickets} left)`);
    while (this.#waiting.length > 0 && this.#tickets > 0) { // signal: each woken buyer re-checks the state
      const name = this.#waiting.shift();
      this.#tickets -= 1;
      console.log(`${name} woken, bought (${this.#tickets} left)`);
    }
  }

  get left() { return this.#tickets; }
}

const counter = new TicketCounter(1);
counter.buy("A");
counter.buy("B");
counter.refill(2);
console.log(`sold 2 tickets of 3 supplied (${counter.left} left)`);
