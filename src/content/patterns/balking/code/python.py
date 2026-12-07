# Balking in Python. A trigger that finds the object in the wrong state returns at once instead of
# waiting or doing duplicate work. This replays a fixed timeline (one tick per step) so that the output is the
# same on every run. In threaded code the state check and the state change below must happen under one lock
# (threading.Lock) or one atomic operation.

SAVE_TICKS = 3  # how long one save takes
EDIT_TICKS = [0, 1, 2, 3, 4, 5]  # a user edit triggers a save request
IDLE_TICKS = [9, 13]  # a timer asks for a save with no new edit


# Balking object: it guards its own state and refuses requests that make no sense right now.
class AutoSaver:
    def __init__(self) -> None:
        self._saving = False  # state guard, part 1: a save is running
        self._dirty = False  # state guard, part 2: there are unsaved edits
        self._finish_tick = 0
        self.started = 0
        self.balked = 0
        self.completed = 0

    def edit(self) -> None:
        self._dirty = True

    # Returns the outcome, so that the caller knows whether the work was done. Check and change are one step.
    def try_save(self, tick: int) -> str:
        if self._saving:
            return self._balk("already saving")
        if not self._dirty:
            return self._balk("nothing changed")
        self._saving = True
        self._dirty = False
        self._finish_tick = tick + SAVE_TICKS
        self.started += 1
        return f"save {self.started} started"

    def _balk(self, reason: str) -> str:
        self.balked += 1
        return f"balked: {reason}"

    def finish_due(self, tick: int) -> None:
        if self._saving and self._finish_tick == tick:
            self._saving = False
            self.completed += 1
            print(f"t={tick} save completed")

    @property
    def busy(self) -> bool:
        return self._saving


# Caller: many triggers, and it reads the result instead of assuming the save happened.
saver = AutoSaver()
edits = set(EDIT_TICKS)
triggers = set(EDIT_TICKS) | set(IDLE_TICKS)
last = max(triggers)
tick = 0
while tick <= last or saver.busy:
    saver.finish_due(tick)  # completions first, then new triggers
    if tick in triggers:
        if tick in edits:
            saver.edit()
        print(f"t={tick} trigger -> {saver.try_save(tick)}")
    tick += 1
print(f"started {saver.started}, completed {saver.completed}, balked {saver.balked}")
