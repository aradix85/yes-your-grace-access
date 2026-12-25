// What of the game's options is hooked: the engine calls that by its name.
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class OnScreenTests
    {
        [Fact]
        public void The_options_have_one_method_of_their_own_which_the_engine_calls_as_they_open()
        {
            Assert.Equal("Start", OnScreen.OptionsOpen.Name);
        }
    }
}
