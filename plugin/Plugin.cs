// Where the loader and the engine come in.
using System;
using System.IO;
using BepInEx;

namespace YesYourGraceAccess
{
    [BepInPlugin("aradix85.yesyourgraceaccess", "Yes, Your Grace Access", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            string client = Path.Combine(Path.GetDirectoryName(Info.Location), NativeMethods.Client);
            if (NativeMethods.LoadLibrary(client) == IntPtr.Zero) throw new FileNotFoundException(null, client);
        }
    }
}
