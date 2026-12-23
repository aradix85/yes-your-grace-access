using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class PartTests
    {
        private static readonly object thing = new(), inside = new();

        [Fact]
        public void The_fingerprint_is_the_same_as_long_as_nothing_changed()
        {
            Assert.Equal(Made(_ => { }).Fingerprint(), Made(_ => { }).Fingerprint());
        }

        // Each alone, at the top and in what lies in it.
        [Fact]
        public void The_fingerprint_is_another_as_soon_as_anything_is()
        {
            Action<Part>[] changes =
            {
                part => part.Thing = inside, part => part.Name = "Other", part => part.Text = "Pay 6", part => part.Colour = "FFFFFF", part => part.Picture = "Gem",
                part => part.Role = Role.Choice, part => part.IsOn = !part.IsOn, part => part.Share = 0.31f, part => part.Parts.Add(new Part { Thing = inside }),
            };
            Action<Part>[] around = { _ => { }, part => part.Parts.Clear(), part => part.Parts.RemoveAt(0), part => part.Parts.Reverse() };
            IEnumerable<Action<Part>> inner = changes.Select(change => new Action<Part>(part => change(part.Parts[1])));
            List<long> found = changes.Concat(around).Concat(inner).Select(change => Made(change).Fingerprint()).ToList();
            Assert.Equal(found.Count, found.Distinct().Count());
        }

        private static Part Made(Action<Part> change)
        {
            var part = new Part { Thing = thing, Name = "Pay", Text = "Pay 5", Colour = "000000", Picture = "Coin", Role = Role.Switch, Share = 0.3f };
            part.Parts.Add(new Part { Thing = "first", Text = "5" });
            part.Parts.Add(new Part { Thing = "second", Text = "6" });
            change(part);
            return part;
        }
    }
}
