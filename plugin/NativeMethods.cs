// What Windows and NVDA's own library have to be called by. That library is version 3.0, for 32 bits as
// the game is. It lies beside this one, where the runtime of the game does not look, so it is taken in by
// its full path before the first call. Without NVDA a call is silent and says so in the number it returns.
using System;
using System.Runtime.InteropServices;

namespace YesYourGraceAccess
{
    internal static class NativeMethods
    {
        public const string Client = "nvdaControllerClient.dll";
        public const int IsTooOld = 1717;  // what NVDA before 2026.3 answers to IsSpeaking, which it does not know

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr LoadLibrary(string path);

        [DllImport(Client, EntryPoint = "nvdaController_speakText", CharSet = CharSet.Unicode)]
        public static extern int Speak(string text);

        [DllImport(Client, EntryPoint = "nvdaController_brailleMessage", CharSet = CharSet.Unicode)]
        public static extern int Braille(string text);

        [DllImport(Client, EntryPoint = "nvdaController_cancelSpeech")]
        public static extern int Cancel();

        // Stays false when NVDA is not there.
        [DllImport(Client, EntryPoint = "nvdaController_isSpeaking")]
        public static extern int IsSpeaking([MarshalAs(UnmanagedType.I1)] out bool isSpeaking);
    }
}
