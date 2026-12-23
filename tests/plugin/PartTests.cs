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

        // Of two that the engine has one object for each is another, or a list could not tell them apart.
        [Fact]
        public void What_is_carried_is_the_same_in_another_slot_and_two_of_one_are_two()
        {
            Part Slot(string at, string item, params string[] before)
            {
                var slot = new Part { Thing = at, Text = item, Role = Role.Button };
                slot.Hold(item, before);
                return slot;
            }

            var words = new Words(new[] { "Abbreviations = Mr." }, number => "");
            Window Row(params Part[] slots)
            {
                var root = new Part();
                root.Parts.AddRange(slots);
                return new Window(root, new Meanings(Array.Empty<string>(), ""), words);
            }

            Window before = Row(Slot("1", "Dust"), Slot("2", "Dust", "Dust"), Slot("3", "Pie", "Dust", "Dust"));
            Window after = Row(Slot("1", "Crown"), Slot("2", "Dust", "Crown"), Slot("3", "Dust", "Crown", "Dust"), Slot("4", "Pie", "Crown", "Dust", "Dust"));
            Assert.Equal(new[] { "Dust 1", "Dust 2", "Pie" }, before.Items.Select(item => item.Text));
            Assert.Equal(new[] { "Crown" }, after.Since(before).Select(item => item.Text));
            Assert.Equal(new[] { "1", "2", "3", "4" }, after.Items.Select(item => item.Part.Slot));
            Assert.Equal(new[] { 1, 2, 3 }, before.Items.Select(item => after.Items.IndexOf(item)));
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
