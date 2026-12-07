// Without the pattern: every trigger starts a save, so duplicate saves pile up.
// Real saves run on other threads, so their timing changes from run to run. This sample replays a fixed
// timeline instead (one tick per step), so that the output is the same on every run.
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
        var saver = new AutoSaver();
        var triggers = new HashSet<int>(EditTicks.Concat(IdleTicks));
        int last = triggers.Max();
        for (int tick = 0; tick <= last || saver.Running > 0; tick++)
        {
            saver.FinishDue(tick); // completions first, then new triggers
            if (triggers.Contains(tick)) saver.Trigger(tick);
        }
        Console.WriteLine($"started {saver.Started}, completed {saver.Completed}, balked 0, most at once {saver.Peak}");
    }

    public class AutoSaver
    {
        private readonly List<int> _running = new(); // finish tick of each save in progress
        public int Started { get; private set; }
        public int Completed { get; private set; }
        public int Peak { get; private set; }
        public int Running => _running.Count;

        public void Trigger(int tick) // no check at all: always starts another save
        {
            Started++;
            _running.Add(tick + SaveTicks);
            Peak = Math.Max(Peak, _running.Count);
            Console.WriteLine($"t={tick} trigger -> save {Started} started (running: {_running.Count})");
        }

        public void FinishDue(int tick)
        {
            while (_running.Count > 0 && _running[0] == tick)
            {
                _running.RemoveAt(0);
                Completed++;
                Console.WriteLine($"t={tick} a save completed (running: {_running.Count})");
            }
        }
    }
}
