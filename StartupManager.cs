using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MonitorSwitcher
{
    // Toggles "run at login" via the per-user Run registry key (no admin needed).
    internal static class StartupManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "MonitorSwitcher";

        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                if (key == null)
                    return false;
                string val = key.GetValue(ValueName) as string;
                return !string.IsNullOrEmpty(val);
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (key == null)
                    return;
                if (enabled)
                    key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"");
                else
                    key.DeleteValue(ValueName, false);
            }
        }
    }
}
