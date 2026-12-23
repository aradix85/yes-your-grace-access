using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class NvdaTests
    {
        private readonly List<string> sent = new();
        private readonly Nvda nvda;
        private bool speaks;

        public NvdaTests()
        {
            nvda = new Nvda(text => Send("say " + text), text => Send("show " + text), () => Send("cancel"), () => speaks, 5);
        }

        [Fact]
        public void What_comes_by_itself_waits_its_turn_and_the_display_keeps_it_all()
        {
            nvda.Queue("Gold 8");
            nvda.Queue("New Entry");
            Assert.Equal(new[] { "say Gold 8", "show Gold 8", "say New Entry", "show Gold 8  New Entry" }, sent);
        }

        [Fact]
        public void The_answer_to_a_key_cuts_off_and_begins_the_display_anew()
        {
            nvda.Queue("Gold 8");
            sent.Clear();
            nvda.Replace("Throne");
            nvda.Queue("New Entry");
            Assert.Equal(new[] { "cancel", "say Throne", "show Throne", "say New Entry", "show Throne  New Entry" }, sent);
        }

        [Fact]
        public void Two_equal_messages_are_both_said_and_shown()
        {
            nvda.Queue("Gold minus 5");
            nvda.Queue("Gold minus 5");
            Assert.Equal(new[] { "say Gold minus 5", "show Gold minus 5", "say Gold minus 5", "show Gold minus 5  Gold minus 5" }, sent);
        }

        [Fact]
        public void Stopping_says_nothing_and_empties_the_display_for_what_follows()
        {
            nvda.Queue("Gold 8");
            sent.Clear();
            nvda.Stop();
            nvda.Queue("New Entry");
            Assert.Equal(new[] { "cancel", "say New Entry", "show New Entry" }, sent);
        }

        // As Ctrl, with which one silences NVDA in the credits: the button that comes later stands on the display alone.
        [Fact]
        public void Any_key_empties_the_display_for_what_follows_and_cuts_nothing_off()
        {
            nvda.Queue("Gold 8");
            sent.Clear();
            nvda.KeyPressed();
            nvda.Queue("New Entry");
            Assert.Equal(new[] { "say New Entry", "show New Entry" }, sent);
        }

        [Fact]
        public void It_is_quiet_once_NVDA_has_begun_with_what_it_was_given_and_is_done()
        {
            Assert.True(nvda.IsQuiet());
            nvda.Queue("Gold 8");
            Assert.False(nvda.IsQuiet());
            speaks = true;
            Assert.False(nvda.IsQuiet());
            speaks = false;
            Assert.True(nvda.IsQuiet());
        }

        // For who reads by braille alone.
        [Fact]
        public void When_NVDA_never_begins_it_is_quiet_after_a_moment()
        {
            nvda.Queue("Gold 8");
            Assert.Equal(5, Enumerable.Range(0, 60).TakeWhile(_ => !nvda.IsQuiet()).Count());
            Assert.True(nvda.IsQuiet());
        }

        [Fact]
        public void After_a_key_that_cut_it_off_nothing_begins_any_more()
        {
            nvda.Queue("Gold 8");
            nvda.Stop();
            Assert.True(nvda.IsQuiet());
        }

        private int Send(string call)
        {
            sent.Add(call);
            return 0;
        }
    }
}
