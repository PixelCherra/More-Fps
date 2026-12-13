using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    internal static class StartUp
    {
        public static bool Apply()
        {
            try
            {
                string currentUserRunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
                DisableStartupApps(Registry.CurrentUser, currentUserRunPath);

                string localMachineRunPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
                DisableStartupApps(Registry.LocalMachine, localMachineRunPath);

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void DisableStartupApps(RegistryKey rootKey, string subKeyPath)
        {
            using (RegistryKey key = rootKey.OpenSubKey(subKeyPath, writable: true))
            {
                if (key == null) return;

                string[] valueNames = key.GetValueNames();

                foreach (string valueName in valueNames)
                {
                    try
                    {
                        if (IsCriticalSystemApp(valueName)) continue;

                        key.DeleteValue(valueName);
                    }
                    catch
                    {
                        continue;
                    }
                }
            }
        }

        private static bool IsCriticalSystemApp(string appName)
        {
            string nameLower = appName.ToLower();

            return nameLower.Contains("securityhealth") ||
                   nameLower.Contains("windowsdender") ||
                   nameLower.Contains("realtek") ||    
                   nameLower.Contains("nvidia") ||  
                   nameLower.Contains("amd") ||
                   nameLower.Contains("intel");
        }
    }
}