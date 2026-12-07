# Without the pattern: every trigger starts a save, so duplicate saves pile up.
# Real saves run on other threads, so their timing changes from run to run. This sample replays a fixed
# timeline instead (one tick per step), so that the output is the same on every run.

SAVE_TICKS = 3  # how long one save takes
EDIT_TICKS = [0, 1, 2, 3, 4, 5]  # a user edit triggers a save request
IDLE_TICKS = [9, 13]  # a timer asks for a save with no new edit


class AutoSaver:
    def __init__(self) -> None:
        self.running: list[int] = []  # finish tick of each save in progress
        self.started = 0
        self.completed = 0
        self.peak = 0

    def trigger(self, tick: int) -> None:  # no check at all: always starts another save
        self.started += 1
        self.running.append(tick + SAVE_TICKS)
        self.peak = max(self.peak, len(self.running))
        print(f"t={tick} trigger -> save {self.started} started (running: {len(self.running)})")

    def finish_due(self, tick: int) -> None:
        while self.running and self.running[0] == tick:
            self.running.pop(0)
            self.completed += 1
            print(f"t={tick} a save completed (running: {len(self.running)})")


saver = AutoSaver()
triggers = set(EDIT_TICKS) | set(IDLE_TICKS)
last = max(triggers)
tick = 0
while tick <= last or saver.running:
    saver.finish_due(tick)  # completions first, then new triggers
    if tick in triggers:
        saver.trigger(tick)
    tick += 1
print(f"started {saver.started}, completed {saver.completed}, balked 0, most at once {saver.peak}")
