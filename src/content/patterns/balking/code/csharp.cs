// Balking in C#. A trigger that finds the object in the wrong state returns at once instead of
// waiting or doing duplicate work. This replays a fixed timeline (one tick per step) so that the output is the
// same on every run. In threaded code the state check and the state change below must happen under one lock
// or one atomic operation such as Interlocked.CompareExchange.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int SaveTicks = 3; // how long one save takes
    private static readonly int[] EditTicks = { 0, 1, 2, 3, 4, 5 }; // a user edit triggers a save request
    private static readonly int[] IdleTicks = { 9, 13 }; // a timer asks for a save with no new edit

    public static void Main()
    {
        // Caller: many triggers, and it reads the result instead of assuming the save happened.
        var saver = new AutoSaver();
        var edits = new HashSet<int>(EditTicks);
        var triggers = new HashSet<int>(EditTicks.Concat(IdleTicks));
        int last = triggers.Max();
        for (int tick = 0; tick <= last || saver.Busy; tick++)
        {
            saver.FinishDue(tick); // completions first, then new triggers
            if (triggers.Contains(tick))
            {
                if (edits.Contains(tick)) saver.Edit();
                Console.WriteLine($"t={tick} trigger -> {saver.TrySave(tick)}");
            }
        }
        Console.WriteLine($"started {saver.Started}, completed {saver.Completed}, balked {saver.Balked}");
    }

    // Balking object: it guards its own state and refuses requests that make no sense right now.
    public class AutoSaver
    {
        private bool _saving; // state guard, part 1: a save is running
        private bool _dirty; // state guard, part 2: there are unsaved edits
        private int _finishTick;
        public int Started { get; private set; }
        public int Balked { get; private set; }
        public int Completed { get; private set; }
        public bool Busy => _saving;

        public void Edit() => _dirty = true;

        // Returns the outcome, so that the caller knows whether the work was done. Check and change are one step.
        public string TrySave(int tick)
        {
            if (_saving) return Balk("already saving");
            if (!_dirty) return Balk("nothing changed");
            _saving = true;
            _dirty = false;
            _finishTick = tick + SaveTicks;
            Started++;
            return $"save {Started} started";
        }

        private string Balk(string reason)
        {
            Balked++;
            return $"balked: {reason}";
        }

        public void FinishDue(int tick)
        {
            if (_saving && _finishTick == tick)
            {
                _saving = false;
                Completed++;
                Console.WriteLine($"t={tick} save completed");
            }
        }
    }
}
