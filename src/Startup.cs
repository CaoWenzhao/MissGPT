using Microsoft.Win32;
using System;
using System.Reflection;

namespace Lilac
{
    // User-initiated only. The installed version has a stable executable path.
    internal static class Startup
    {
        private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "MissGPT";
        private static string Command => "\"" + Assembly.GetExecutingAssembly().Location + "\"";

        internal static bool Enabled
        {
            get
            {
                using (var run = Registry.CurrentUser.OpenSubKey(Key))
                    return string.Equals(run?.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
            }
        }

        internal static void Set(bool enabled)
        {
            if (!enabled && !Enabled)
                return;
            using (var run = Registry.CurrentUser.CreateSubKey(Key))
            {
                if (enabled)
                    run.SetValue(Name, Command, RegistryValueKind.String);
                else
                    run.DeleteValue(Name, false);
            }
        }

        internal static void OnUninstall()
        {
            try
            {
                Set(false);
            }
            catch (Exception e) { System.Diagnostics.Trace.WriteLine(e.Message); }
        }
    }
}
