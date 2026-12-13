using System.Diagnostics;
using System.Runtime.InteropServices;

namespace More_Fps.Optimizers
{
    internal static class RamCleaner
    {
        [DllImport("psapi.dll", SetLastError = true)]
        private static extern int EmptyWorkingSet(IntPtr hwProc);

        public static bool Apply()
        {
            try
            {
                Process[] processes = Process.GetProcesses();

                foreach (Process process in processes)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            EmptyWorkingSet(process.Handle);
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}