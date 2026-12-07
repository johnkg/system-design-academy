// Without the pattern: every trigger starts a save, so duplicate saves pile up.
// Real saves run on other threads, so their timing changes from run to run. This sample replays a fixed
// timeline instead (one tick per step), so that the output is the same on every run.

const SAVE_TICKS = 3; // how long one save takes
const EDIT_TICKS = [0, 1, 2, 3, 4, 5]; // a user edit triggers a save request
const IDLE_TICKS = [9, 13]; // a timer asks for a save with no new edit

class AutoSaver {
  running = []; // finish tick of each save in progress
  started = 0;
  completed = 0;
  peak = 0;

  trigger(tick) { // no check at all: always starts another save
    this.started += 1;
    this.running.push(tick + SAVE_TICKS);
    this.peak = Math.max(this.peak, this.running.length);
    console.log(`t=${tick} trigger -> save ${this.started} started (running: ${this.running.length})`);
  }

  finishDue(tick) {
    while (this.running.length > 0 && this.running[0] === tick) {
      this.running.shift();
      this.completed += 1;
      console.log(`t=${tick} a save completed (running: ${this.running.length})`);
    }
  }
}

const saver = new AutoSaver();
const triggers = new Set([...EDIT_TICKS, ...IDLE_TICKS]);
const last = Math.max(...triggers);
for (let tick = 0; tick <= last || saver.running.length > 0; tick++) {
  saver.finishDue(tick); // completions first, then new triggers
  if (triggers.has(tick)) saver.trigger(tick);
}
console.log(`started ${saver.started}, completed ${saver.completed}, balked 0, most at once ${saver.peak}`);
