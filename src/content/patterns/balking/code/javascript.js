// Balking in JavaScript. A trigger that finds the object in the wrong state returns at once instead of
// waiting or doing duplicate work. Plain JavaScript has no parallel threads, so this replays a fixed timeline
// (one tick per step) so that the output is the same on every run. In threaded code the state check and the
// state change below must happen under one lock or one atomic operation.

const SAVE_TICKS = 3; // how long one save takes
const EDIT_TICKS = [0, 1, 2, 3, 4, 5]; // a user edit triggers a save request
const IDLE_TICKS = [9, 13]; // a timer asks for a save with no new edit

// Balking object: it guards its own state and refuses requests that make no sense right now.
class AutoSaver {
  #saving = false; // state guard, part 1: a save is running
  #dirty = false; // state guard, part 2: there are unsaved edits
  #finishTick = 0;
  started = 0;
  balked = 0;
  completed = 0;

  edit() { this.#dirty = true; }

  // Returns the outcome, so that the caller knows whether the work was done. Check and change are one step.
  trySave(tick) {
    if (this.#saving) return this.#balk("already saving");
    if (!this.#dirty) return this.#balk("nothing changed");
    this.#saving = true;
    this.#dirty = false;
    this.#finishTick = tick + SAVE_TICKS;
    this.started += 1;
    return `save ${this.started} started`;
  }

  #balk(reason) {
    this.balked += 1;
    return `balked: ${reason}`;
  }

  finishDue(tick) {
    if (this.#saving && this.#finishTick === tick) {
      this.#saving = false;
      this.completed += 1;
      console.log(`t=${tick} save completed`);
    }
  }

  get busy() { return this.#saving; }
}

// Caller: many triggers, and it reads the result instead of assuming the save happened.
const saver = new AutoSaver();
const edits = new Set(EDIT_TICKS);
const triggers = new Set([...EDIT_TICKS, ...IDLE_TICKS]);
const last = Math.max(...triggers);
for (let tick = 0; tick <= last || saver.busy; tick++) {
  saver.finishDue(tick); // completions first, then new triggers
  if (triggers.has(tick)) {
    if (edits.has(tick)) saver.edit();
    console.log(`t=${tick} trigger -> ${saver.trySave(tick)}`);
  }
}
console.log(`started ${saver.started}, completed ${saver.completed}, balked ${saver.balked}`);
