// The bridge's protocol on the game's side: a request is a file, the answer is a file with the
// same id. Pure: no Unity, no game. The session's side is tools\channel.py, and
// tests\test_channel.py runs the two against each other so they cannot drift apart.
//
// A request is lines: id, kind, name, time, and from the fifth line on the argument. The answer is
// JSON. A request is a query or an action. A query only reads and is always answered. An action
// changes something in the game, so it is refused once it is older than StaleSeconds.
//
// The id comes back unchanged. No answer means unknown, not no. Accepted is not succeeded.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace YesYourGraceBridge
{
    internal sealed class Request
    {
        public string Id = "", Kind = "", Name = "", Argument = "";
        public double Time;
    }

    internal static class Channel
    {
        public const string Query = "query", Action = "action";
        public const double StaleSeconds = 10;

        public static readonly string Work = Path.Combine(Path.GetTempPath(), "YesYourGraceBridge");
        public static readonly string Folder = Path.Combine(Work, "bridge");

        public static double Now()
        {
            return (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        }

        // Every waiting request, oldest first; each file is removed as it is read. One that another
        // program holds at that moment stays for the next round.
        public static List<Request> TakeRequests(string folder)
        {
            var found = new List<Request>();
            foreach (string path in Directory.GetFiles(folder, "request-*.txt"))
            {
                string[] lines;
                try
                {
                    lines = File.ReadAllText(path, Encoding.UTF8).Split(new[] { '\n' }, 5);
                    File.Delete(path);
                }
                catch (IOException)
                {
                    continue;
                }
                found.Add(new Request
                {
                    Id = lines[0], Kind = lines[1], Name = lines[2],
                    Time = double.Parse(lines[3], CultureInfo.InvariantCulture), Argument = lines[4],
                });
            }
            return found.OrderBy(request => request.Time).ToList();
        }

        public static void WriteAnswer(string folder, Dictionary<string, object?> answer)
        {
            string path = Path.Combine(folder, "answer-" + answer["id"] + ".json");
            File.WriteAllText(path + ".part", Json.Write(answer), new UTF8Encoding(false));
            File.Move(path + ".part", path);  // a reader never sees half a file
        }

        // Carry out one request against the two whitelists and return the answer to write. This runs
        // inside the game on what came from outside it, so a refusal and a handler that broke both
        // come back as an answer that says so.
        public static Dictionary<string, object?> Answer(Request request, IDictionary<string, Func<string, object?>> queries,
                                                         IDictionary<string, Func<string, object?>> actions, double now)
        {
            var reply = new Dictionary<string, object?> { ["id"] = request.Id, ["ok"] = false };
            IDictionary<string, Func<string, object?>> known = request.Kind == Query ? queries : actions;
            if (!known.TryGetValue(request.Name, out Func<string, object?>? handler))
                reply["error"] = "no " + request.Kind + " is called " + request.Name;
            else if (request.Kind == Action && now - request.Time > StaleSeconds)
                reply["error"] = "refused: this action was asked " + (int)(now - request.Time) + " seconds ago";
            else
            {
                try
                {
                    reply["result"] = handler(request.Argument);
                    reply["ok"] = true;
                }
                catch (Exception trouble)
                {
                    reply["error"] = trouble.ToString();
                }
            }
            return reply;
        }
    }
}
