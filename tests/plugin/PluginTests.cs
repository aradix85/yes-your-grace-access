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
    }
}
