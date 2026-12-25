// A window or a room of the game, as tools\windows.py takes it out of the game's files.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace YesYourGraceAccess.Tests
{
    internal sealed class GameWindow
    {
        private static readonly XElement game = XDocument.Load(Beside("windows.xml")).Root;
        private static readonly Dictionary<int, string> texts = game.Elements("text").ToDictionary(text => int.Parse(text.Attribute("number").Value, CultureInfo.InvariantCulture), text => text.Value);
        private static readonly string[] meanings = Lines(Meanings.File);
        private readonly XElement window;

        private GameWindow(XElement window)
        {
            this.window = window;
        }

        public static List<GameWindow> All { get; } = game.Elements("window").Select(window => new GameWindow(window)).ToList();

        public static List<GameWindow> Rooms { get; } = game.Elements("room").Select(room => new GameWindow(room)).ToList();

        public static Words Words { get; } = new(Lines(Words.File), number => texts[number]);

        // Who can speak: the object, and the name under the mouse, if any.
        public static ILookup<string, string> People { get; } = game.Elements("person").ToLookup(person => person.Attribute("name").Value, person => person.Attribute("called").Value);

        // By its scene, or Room for a script that any can run: the name of each step that shows something, and whether something is
        // seen then, and not only heard or already there.
        public static ILookup<string, (string Name, bool IsSeen)> Steps { get; } = game.Elements("step").ToLookup(step => step.Attribute("where").Value, step => (step.Attribute("name").Value, step.Attribute("seen") != null));

        // The kinds of steps that is asked of.
        public static IEnumerable<string> KindsOfSteps => game.Elements("shows").Select(kind => kind.Attribute("kind").Value);

        public string Title => window.Attribute("title").Value;

        // Every picture it can show, the rows included.
        public IEnumerable<string> Pictures => window.Descendants("picture").Select(picture => picture.Attribute("name").Value);

        // The controls on which a click does nothing at all.
        public IEnumerable<string> Idle => window.Element("part").Descendants().Where(part => part.Attribute("idle") != null).Select(part => part.Attribute("name").Value);

        // Everything in it at once, as it never is in play. New each time: who reads a window changes it.
        public Part Root => PartOf(window.Element("part"));

        // The rows the game makes in it while playing, new each time too.
        public List<Part> Rows => window.Elements("copy").Select(copy => PartOf(copy.Element("part"))).ToList();

        public Meanings Meanings => Rooms.Contains(this) ? new(meanings, Title, nameof(Room)) : new(meanings, Title);

        // As the game does by switching off.
        public static void Remove(Part part, params string[] names)
        {
            part.Parts.RemoveAll(under => names.Contains(under.Name));
            part.Parts.ForEach(under => Remove(under, names));
        }

        public bool PassesClick => window.Attribute("never") != null;

        // As AC.Menu.IsClickable has it.
        public bool TakesClick(bool scene)
        {
            return !PassesClick && (!scene || window.Attribute("in_scene") != null);
        }

        public static string[] Lines(string file)
        {
            return File.ReadAllLines(Beside(file));
        }

        private static string Beside(string file)
        {
            return Path.Combine(AppContext.BaseDirectory, file);
        }

        private static Part PartOf(XElement element)
        {
            string Said(string name) => element.Attribute(name)?.Value ?? "";
            Role role = Said("control") switch
            {
                "" => Role.Loose,
                "Toggle" => Said("grouped") == "1" || element.Ancestors().Any(around => around.Attribute("control")?.Value == "Dropdown") ? Role.Choice : Role.Switch,
                "Slider" => Role.Slider,
                "InputField" => Role.Field,
                "Person" => Role.Person,
                "Thing" => Role.Thing,
                "Way" => Role.Way,
                _ => Role.Button,
            };
            var part = new Part
            {
                Thing = element, Name = Said("name"), Text = Said("text"), Colour = Said("colour"), Picture = Said("picture"), Role = role, IsOn = Said("on") == "1",
                Share = Said("share").Length == 0 ? 0 : float.Parse(Said("share"), CultureInfo.InvariantCulture),
            };
            part.Parts.AddRange(element.Elements().Select(PartOf));
            return part;
        }
    }
}
