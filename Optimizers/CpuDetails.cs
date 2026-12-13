using System;
using System.Management;
using System.Text;
using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    public static class CpuDetails
    {
        public static string GetDetailedCpuInfo()
        {
            StringBuilder sb = new StringBuilder();

            try
            {
                string cpuName = Language.Get("UnknownProcessor");
                string manufacturer = "";
                string socket = "";
                string coreCount = "?";
                string threadCount = "?";
                string maxClockSpeed = "";
                string currentClockSpeed = "";
                string l2Cache = Language.Get("UnknownCache");
                string l3Cache = Language.Get("UnknownCache");
                string registryStepping = "";
                string registryModel = "";
                string registryFamily = "";
                string processorId = "";
                string l1Data = Language.Get("UnknownCache");

                // --- 1. Kayıt Defterinden (Registry) Ekstra CPU Verileri ---
                try
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    {
                        if (key != null)
                        {
                            cpuName = key.GetValue("ProcessorNameString")?.ToString()?.Trim() ?? cpuName;
                            manufacturer = key.GetValue("VendorIdentifier")?.ToString() ?? manufacturer;

                            // MHz cinsinden hız
                            object mhz = key.GetValue("~MHz");
                            if (mhz != null) currentClockSpeed = mhz.ToString();

                            // Kayıt defterinden Family / Model / Stepping bilgileri
                            object stepObj = key.GetValue("Stepping");
                            if (stepObj != null) registryStepping = stepObj.ToString();

                            object modelObj = key.GetValue("Model");
                            if (modelObj != null) registryModel = modelObj.ToString();

                            object familyObj = key.GetValue("Family");
                            if (familyObj != null) registryFamily = familyObj.ToString();
                        }
                    }
                }
                catch { }

                // --- 2. WMI İşlemci Detayları ---
                try
                {
                    ManagementObjectSearcher cpuSearcher = new ManagementObjectSearcher("select * from Win32_Processor");
                    foreach (ManagementObject obj in cpuSearcher.Get())
                    {
                        if (cpuName == Language.Get("UnknownProcessor"))
                            cpuName = obj["Name"]?.ToString()?.Trim() ?? cpuName;

                        socket = obj["SocketDesignation"]?.ToString() ?? Language.Get("UnknownSocket");
                        coreCount = obj["NumberOfCores"]?.ToString() ?? coreCount;
                        threadCount = obj["NumberOfLogicalProcessors"]?.ToString() ?? threadCount;
                        maxClockSpeed = obj["MaxClockSpeed"]?.ToString() ?? maxClockSpeed;
                        processorId = obj["ProcessorId"]?.ToString() ?? "";

                        if (string.IsNullOrEmpty(registryStepping))
                            registryStepping = obj["Stepping"]?.ToString() ?? "";
                    }
                }
                catch { }

                // Frekans ve Önbellek Formatlamaları
                string maxClockFormatted = double.TryParse(maxClockSpeed, out double maxMhz) ? $"{maxMhz / 1000.0:0.00} GHz" : $"{maxClockSpeed} MHz";

                // --- 3. Önbellek Detayları ---
                try
                {
                    ManagementObjectSearcher cacheSearcher = new ManagementObjectSearcher("select * from Win32_CacheMemory");
                    foreach (ManagementObject obj in cacheSearcher.Get())
                    {
                        ushort level = 0;
                        if (obj["Level"] != null) ushort.TryParse(obj["Level"].ToString(), out level);

                        uint maxCacheSize = 0;
                        if (obj["MaxCacheSize"] != null) uint.TryParse(obj["MaxCacheSize"].ToString(), out maxCacheSize);

                        string cacheInfo = $"{maxCacheSize / 1024.0:0.00} MB";

                        if (level == 3) l1Data = cacheInfo;
                        else if (level == 4) l2Cache = cacheInfo;
                        else if (level == 5) l3Cache = cacheInfo;
                    }
                }
                catch
                {
                    l2Cache = Language.Get("SharedDynamicCache");
                    l3Cache = Language.Get("SharedDynamicCache");
                }

                sb.AppendLine($" [{Language.Get("CpuHeaderProcessor")}]");
                sb.AppendLine($" • {Language.Get("CpuLabelName")}       : {cpuName}");
                sb.AppendLine($" • {Language.Get("CpuLabelVendor")}  : {manufacturer}");
                sb.AppendLine($" • {Language.Get("CpuLabelSocket")}      : {socket}");
                sb.AppendLine($" • {Language.Get("CpuLabelPid")}  : {processorId}");
                sb.AppendLine("--------------------------------------------------");
                sb.AppendLine($" [{Language.Get("CpuHeaderCores")}]");
                sb.AppendLine($" • {Language.Get("CpuLabelPhysicalCores")} : {coreCount}");
                sb.AppendLine($" • {Language.Get("CpuLabelLogicalCores")}: {threadCount}");
                sb.AppendLine($" • {Language.Get("CpuLabelMaxSpeed")}      : {maxClockFormatted}");
                sb.AppendLine("--------------------------------------------------");
                sb.AppendLine($" [{Language.Get("CpuHeaderCache")}]");
                sb.AppendLine($" • {Language.Get("CpuLabelL1")}       : {l1Data}");
                sb.AppendLine($" • {Language.Get("CpuLabelL2")}       : {l2Cache}");
                sb.AppendLine($" • {Language.Get("CpuLabelL3")}       : {l3Cache}");
                sb.AppendLine("==================================================");

                return sb.ToString();
            }
            catch (Exception ex)
            {
                return Language.Get("CpuDetailErrorLog") + ": " + ex.Message;
            }
        }
    }
}