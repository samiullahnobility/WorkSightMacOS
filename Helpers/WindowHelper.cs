using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkSightMacOS.Helpers
{
    public static class WindowHelper
    {
        public static string? GetActiveWindowTitle()
        {
            return RunAppleScript("tell application \"System Events\" to get title of window 1 of (process 1 whose frontmost is true)");
        }

        public static string? GetActiveAppName()
        {
            return RunAppleScript("tell application \"System Events\" to get name of (process 1 whose frontmost is true)");
        }

        private static string? RunAppleScript(string script)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "osascript",
                        Arguments = $"-e \"{script}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();

                return string.IsNullOrEmpty(output) ? null : output;
            }
            catch
            {
                return null;
            }
        }
    }
}
