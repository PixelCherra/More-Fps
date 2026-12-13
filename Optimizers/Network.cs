using System.Diagnostics;

namespace More_Fps.Optimizers
{
    internal static class Network
    {
        public static bool Apply()
        {
            try
            {
                ExecuteCommand("ipconfig /flushdns");

                ExecuteCommand("ipconfig /registerdns");

                ExecuteCommand("netsh winsock reset");

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ExecuteCommand(string command)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c " + command,
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using (Process process = Process.Start(psi))
            {
                process?.WaitForExit();
            }
        }
    }
}