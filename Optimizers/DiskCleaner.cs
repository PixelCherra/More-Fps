using System.Diagnostics;

namespace More_Fps.Optimizers
{
    internal static class DiskCleaner
    {
        public static bool Apply()
        {
            try
            {
                ExecuteCmd(@"del /q /f /s %TEMP%\*.*");
                ExecuteCmd(@"for /d %i in (%TEMP%\*) do @rd /s /q ""%i""");

                ExecuteCmd(@"del /q /f /s %WINDIR%\Temp\*.*");
                ExecuteCmd(@"for /d %i in (%WINDIR%\Temp\*) do @rd /s /q ""%i""");

                ExecuteCmd(@"del /q /f /s %WINDIR%\Prefetch\*.*");


                ExecuteCmd(@"del /q /f /s %WINDIR%\SoftwareDistribution\Download\*.*");

                ExecuteCmd(@"del /q /f /s %PROGRAMDATA%\Microsoft\Windows\WER\*.*");

                ExecuteCmd("net stop dosvc");
                ExecuteCmd(@"del /q /f /s %WINDIR%\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache\*.*");
                ExecuteCmd("net start dosvc");

                ExecuteCmd(@"del /q /f /s %WINDIR%\MEMORY.DMP");
                ExecuteCmd(@"del /q /f /s %WINDIR%\Minidump\*.*");


                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\D3DSCache\*.*");

                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\NVIDIA\DXCache\*.*");
                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\NVIDIA\GLCache\*.*");
                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\NVIDIA\NV_Cache\*.*");
                ExecuteCmd(@"del /q /f /s %NVCACHEPATH%\*.*");

                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\AMD\DxCache\*.*");
                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\AMD\GLCache\*.*");

                ExecuteCmd(@"del /q /f /s %LOCALAPPDATA%\Intel\ShaderCache\*.*");

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ExecuteCmd(string command)
        {
            try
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
            catch
            {
            }
        }
    }
}