using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class NativeMethodsTests
    {
        // The library is for 32 bits, so a test cannot call it: it looks for the names in the file.
        [Fact]
        public void Every_function_we_call_is_in_the_library_of_NVDA()
        {
            string library = Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, NativeMethods.Client)));
            Func<string, int>[] texts = { NativeMethods.Speak, NativeMethods.Braille };
            Func<int> cancel = NativeMethods.Cancel;
            foreach (MethodInfo call in texts.Select(text => text.Method).Append(cancel.Method).Append(typeof(NativeMethods).GetMethod(nameof(NativeMethods.IsSpeaking))))
                Assert.Contains("\0" + call.GetCustomAttribute<DllImportAttribute>().EntryPoint + "\0", library, StringComparison.Ordinal);
        }
    }
}
