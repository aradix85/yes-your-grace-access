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

        // The old text is still heard for a moment, and between that and the new one it is silent.
        [Fact]
        public void The_rest_of_what_a_key_cut_off_is_not_taken_for_the_answer()
        {
            Assert.Equal(new[] { false, false, false, false, true }, After(() => nvda.Replace("Throne"), true, false, false, true, false));
        }

        [Fact]
        public void When_that_silence_is_too_short_to_be_seen_it_is_quiet_a_moment_later()
        {
            Assert.Equal(new[] { false, false, false, false, false, false, false, true }, After(() => nvda.Replace("Throne"), true, true, false, false, false, false, false, false));
        }

        [Fact]
        public void While_NVDA_is_paused_it_is_not_quiet_and_once_it_goes_on_not_before_it_is_done()
        {
            Assert.DoesNotContain(true, After(nvda.Pause, new bool[60]));
            nvda.KeyPressed();
            Assert.Equal(new[] { false, false, false, true }, Looks(nvda.Pause, false, false, true, false));
        }

        [Fact]
        public void Another_key_ends_the_pause_and_a_Shift_in_silence_begins_none()
        {
            Assert.Equal(new[] { true }, After(() => { nvda.Pause(); nvda.Stop(); }, false));
            Assert.True(Looks(nvda.Pause, new bool[10]).Last());
        }

        // Whether it is quiet at each look after that was done while it spoke.
        private List<bool> After(System.Action done, params bool[] speaking)
        {
            nvda.Queue("Gold 8");
            speaks = true;
            nvda.IsQuiet();
            return Looks(done, speaking);
        }

        private List<bool> Looks(System.Action done, params bool[] speaking)
        {
            done();
            return speaking.Select(now =>
            {
                speaks = now;
                return nvda.IsQuiet();
            }).ToList();
        }

        private int Send(string call)
        {
            sent.Add(call);
            return 0;
        }
    }
}
