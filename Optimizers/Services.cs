using System.Diagnostics;

namespace More_Fps.Optimizers
{
    public static class ServicesOptimizer
    {
        public static bool Apply()
        {
            try
            {
                string[] servicesToDisable = new string[]
                {
                    "DiagTrack",
                    "SysMain",
                    "WSearch",
                    "DmSvc",
                    "RetailDemo",
                    "MapsBroker",
                    "XboxGipSvc",
                    "fax"
                };

                foreach (string serviceName in servicesToDisable)
                {
                    ExecuteCommand($"net stop \"{serviceName}\"");
                    ExecuteCommand($"sc config \"{serviceName}\" start= disabled");
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void ExecuteCommand(string command)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c " + command)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    Verb = "runas"
                };

                using (Process proc = Process.Start(psi))
                {
                    proc?.WaitForExit(3000);
                }
            }
            catch
            {
            }
        }
    }
}