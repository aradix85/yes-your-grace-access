// The bridge inside the game: a session asks the running game, the game answers. A workbench, off
// unless the game was started with -bridge; with -silent as well the game is a trial, see Trial.cs.
//
// Two halves, because the game thread never waits on disk. A thread of our own reads requests and
// writes answers and touches nothing of the game. The main thread carries the requests out, once
// per frame.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace YesYourGraceBridge
{
    [BepInPlugin("aradix85.yesyourgracebridge", "Yes, Your Grace Bridge", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private static readonly Harmony harmony = new("YesYourGraceBridge");
        private readonly Mailbox<Request> inbox = new();
        private readonly Mailbox<Dictionary<string, object?>> outbox = new();

        private void Awake()
        {
            string[] words = Environment.GetCommandLineArgs();
            if (!words.Contains("-bridge")) { enabled = false; return; }
            if (Directory.Exists(Channel.Folder)) Directory.Delete(Channel.Folder, true);  // left by a game that stopped
            Directory.CreateDirectory(Channel.Folder);
            if (words.Contains("-silent")) Trial.Begin(harmony);
            // The game may stand behind the window somebody is reading.
            harmony.Patch(AccessTools.PropertySetter(typeof(Application), nameof(Application.runInBackground)), new HarmonyMethod(typeof(Plugin), nameof(AlwaysRun)));
            Application.runInBackground = true;
        }

        // After every plugin has woken: the workbench listens to the accessibility mod.
        private void Start()
        {
            Workbench.Listen(harmony);
            new Thread(Disk) { IsBackground = true }.Start();
        }

        private static void AlwaysRun(ref bool value) => value = true;

        private void Disk()
        {
            while (true)
            {
                // A reader that died would look exactly like a game that does not answer.
                try
                {
                    foreach (Request request in Channel.TakeRequests(Channel.Folder)) inbox.Put(request);
                    while (outbox.TryTake(out Dictionary<string, object?>? answer)) Channel.WriteAnswer(Channel.Folder, answer!);
                }
                catch (Exception trouble)
                {
                    Logger.LogError(trouble);
                }
                Thread.Sleep(20);
            }
        }

        private void Update()
        {
            Workbench.Watch();
            while (inbox.TryTake(out Request? request))
            {
                Dictionary<string, object?> reply = Channel.Answer(request!, Workbench.Queries, Workbench.Actions, Channel.Now());
                reply["cursor"] = EventLog.Cursor;
                outbox.Put(reply);
            }
        }
    }

    // A queue between the two threads; .NET 3.5 has no concurrent one.
    internal sealed class Mailbox<T> where T : class
    {
        private readonly Queue<T> waiting = new();

        public void Put(T item)
        {
            lock (waiting) waiting.Enqueue(item);
        }

        public bool TryTake(out T? item)
        {
            lock (waiting)
            {
                item = waiting.Count > 0 ? waiting.Dequeue() : null;
                return item != null;
            }
        }
    }
}
