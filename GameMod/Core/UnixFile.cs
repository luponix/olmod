using System.Diagnostics;

namespace GameMod
{
    static class UnixFile
    {
        // Restores the executable bit, which a freshly written file does not carry. This shells
        // out rather than P/Invoking chmod because Mono's dllmap points "libc" at libc.so.6,
        // which does not exist on macOS.
        public static void MakeExecutable(string path)
        {
            using (Process chmod = Process.Start(new ProcessStartInfo("/bin/chmod", "755 \"" + path + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            }))
                chmod.WaitForExit();
        }
    }
}
