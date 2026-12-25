using System;
using System.IO;
using System.Text.RegularExpressions;
using BepInEx;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class PluginTests
    {
        [Fact]
        public void The_changelog_begins_at_the_version_the_loader_reads()
        {
            var plugin = (BepInPlugin)Attribute.GetCustomAttribute(typeof(Plugin), typeof(BepInPlugin));
            string changelog = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CHANGELOG.md"));
            Assert.Equal(Regex.Match(changelog, @"^## (\S+)", RegexOptions.Multiline).Groups[1].Value, plugin.Version.ToString());
        }

        // Of the mod itself, of NVDA's library, and of what loads the mod.
        [Theory]
        [InlineData("LICENSE.txt", "MIT License")]
        [InlineData("nvdaControllerClient-license.txt", "GNU LESSER GENERAL PUBLIC LICENSE")]
        [InlineData("third-party.txt", "BepInEx")]
        public void The_licences_go_along(string file, string holds)
        {
            Assert.Contains(holds, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)), StringComparison.Ordinal);
        }
    }
}
