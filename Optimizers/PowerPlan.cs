using System.Diagnostics;
using System.Text.RegularExpressions;

namespace More_Fps.Optimizers
{
    internal static class PowerPlan
    {
        private const string UltimateTemplateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

        public static bool Apply()
        {
            try
            {
                string existingGuid = GetExistingUltimateGuid();

                if (!string.IsNullOrEmpty(existingGuid))
                {
                    return SetActivePlan(existingGuid);
                }

                string newGuid = CreateUltimateScheme();

                if (!string.IsNullOrEmpty(newGuid))
                {
                    return SetActivePlan(newGuid);
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        private static string GetExistingUltimateGuid()
        {
            string output = RunPowerCfg("/list");

            string[] lines = output.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line.ToLower().Contains("nihai performans") || line.ToLower().Contains("ultimate performance"))
                {
                    Match match = Regex.Match(line, @"[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}");
                    if (match.Success)
                    {
                        return match.Value;
                    }
                }
            }

            return null;
        }

        private static string CreateUltimateScheme()
        {
            string output = RunPowerCfg($"-duplicatescheme {UltimateTemplateGuid}");

            Match match = Regex.Match(output, @"[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}");
            if (match.Success)
            {
                return match.Value;
            }

            return null;
        }

        private static bool SetActivePlan(string guid)
        {
            string result = RunPowerCfg($"-setactive {guid}");
            return true;
        }

        private static string RunPowerCfg(string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using (Process process = Process.Start(psi))
            {
                if (process == null) return string.Empty;
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output;
            }
        }
    }
}