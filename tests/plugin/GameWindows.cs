// Every window of the game, as tools\windows.py takes them out of its files.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace YesYourGraceAccess.Tests
{
    internal sealed class GameWindow
    {
        private readonly HashSet<Part> idle = new();

        private GameWindow(XElement window)
        {
            Title = window.Attribute("title").Value;
            Root = PartOf(window.Elements().Single());
        }

        public static List<GameWindow> All { get; } = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "windows.xml")).Root.Elements().Select(window => new GameWindow(window)).ToList();

        public string Title { get; }

        public Part Root { get; }

        // Whether a click on a control does nothing at all.
        public bool IsIdle(Part part)
        {
            return idle.Contains(part);
        }

        private Part PartOf(XElement element)
        {
            var part = new Part { Text = element.Attribute("text")?.Value ?? "", Control = ControlOf(element), IsOn = element.Attribute("on")?.Value == "1" };
            part.Parts.AddRange(element.Elements().Select(PartOf));
            if (element.Attribute("idle") != null) idle.Add(part);
            return part;
        }

        private static Control ControlOf(XElement element)
        {
            return element.Attribute("control")?.Value switch
            {
                null => Control.None,
                "Toggle" => element.Attribute("grouped").Value == "1" ? Control.Choice : Control.Switch,
                "Slider" => Control.Slider,
                _ => Control.Button,
            };
        }
    }
}
