// Answers every request waiting in a folder, once, as the game would, against two small whitelists.
// The clock is an argument, so a test decides how old a request is.
using System;
using System.Collections.Generic;
using System.Globalization;
using YesYourGraceBridge;

namespace ChannelHost
{
    internal static class Host
    {
        public static int Main(string[] words)
        {
            var queries = new Dictionary<string, Func<string, object?>>
            {
                ["state"] = argument => new Dictionary<string, object?>
                {
                    ["asked"] = argument, ["nothing"] = null, ["yes"] = true, ["number"] = -1.5,
                    ["list"] = new object?[] { 1, "two", Array.Empty<string>(), null }, ["other"] = DayOfWeek.Monday,
                },
            };
            var actions = new Dictionary<string, Func<string, object?>>
            {
                ["quit"] = argument => "quit asked",
                ["break"] = argument => throw new InvalidOperationException("broke on purpose"),
            };
            foreach (Request request in Channel.TakeRequests(words[0]))
                Channel.WriteAnswer(words[0], Channel.Answer(request, queries, actions, double.Parse(words[1], CultureInfo.InvariantCulture)));
            return 0;
        }
    }
}
