// Where the loader and the engine come in.
using System.IO;
using BepInEx;

namespace YesYourGraceAccess
{
    [BepInPlugin("aradix85.yesyourgraceaccess", "Yes, Your Grace Access", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal Nvda Nvda { get; } = new(NativeMethods.Speak, NativeMethods.Braille, NativeMethods.Cancel);

        private void Awake()
        {
            NativeMethods.LoadLibrary(Path.Combine(Path.GetDirectoryName(Info.Location), NativeMethods.Client));
        }
    }
}
