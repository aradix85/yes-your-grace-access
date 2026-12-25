// The spine of the workbench: everything that happened, numbered. Each answer carries the number the
// log stood at, the cursor; `events` with that cursor returns exactly what came after. A session
// acts, then waits for the change it expects, instead of sleeping and hoping.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace YesYourGraceBridge
{
    internal static class EventLog
    {
        private const int Length = 5000;
        private static readonly Queue<object[]> entries = new();  // number, seconds, name, detail

        public static int Cursor { get; private set; }

        public static void Note(string name, string detail)
        {
            Cursor++;
            entries.Enqueue(new object[] { Cursor, Math.Round(Time.realtimeSinceStartup, 2), name, detail });
            if (entries.Count > Length) entries.Dequeue();
        }

        // What the log holds after that number. What it had to let go is not passed over in silence.
        public static object After(string number)
        {
            int since = int.Parse(number, CultureInfo.InvariantCulture);
            if (entries.Count > 0 && since < (int)entries.Peek()[0] - 1) throw new InvalidOperationException("the log begins at " + entries.Peek()[0]);
            return entries.Where(entry => (int)entry[0] > since).ToList();
        }
    }
}
