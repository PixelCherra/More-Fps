using System;
using System.Management; // Donanım sorguları için gerekli
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    public class HardwareData
    {
        public string CpuName { get; set; } = "Unknown CPU";
        public string GpuName { get; set; } = "Unknown GPU";
        public string MotherboardName { get; set; } = "Unknown Motherboard";
        public int RamGb { get; set; }
        public string RamType { get; set; } = "Unknown";
        public int RamSpeedMhz { get; set; }
        public string HardwareId { get; set; } = ""; // Sistem için tekil Dijital Parmak İzi (HWID)
    }

    public static class HardwareInfo
    {
        private static string cachedHardwareId = null;

        public static HardwareData GetHardware()
        {
            return new HardwareData
            {
                CpuName = GetCpuName(),
                GpuName = GetGpuName(),
                MotherboardName = GetMotherboardName(),
                RamGb = GetRamCapacity(),
                RamSpeedMhz = GetRamSpeed(),
                RamType = GetRamType(),
                HardwareId = GetHardwareId()
            };
        }

        /// <summary>
        /// Bilgisayarın Anakart UUID, İşlemci ID, Anakart Seri No, BIOS Seri No ve Windows MachineGuid
        /// değerlerini birleştirerek SHA-256 formatında benzersiz ve değişmez bir Dijital Parmak İzi (HWID) üretir.
        /// </summary>
        public static string GetHardwareId()
        {
            if (!string.IsNullOrEmpty(cachedHardwareId))
            {
                return cachedHardwareId;
            }

            try
            {
                StringBuilder rawFingerprint = new StringBuilder();

                // 1. İşlemci Kimliği (ProcessorId)
                rawFingerprint.Append(GetWmiProperty("Win32_Processor", "ProcessorId")).Append("|");

                // 2. Anakart Seri Numarası ve Modeli
                rawFingerprint.Append(GetWmiProperty("Win32_BaseBoard", "SerialNumber")).Append("|");
                rawFingerprint.Append(GetWmiProperty("Win32_BaseBoard", "Product")).Append("|");

                // 3. BIOS Seri Numarası ve SMBIOS UUID
                rawFingerprint.Append(GetWmiProperty("Win32_BIOS", "SerialNumber")).Append("|");
                rawFingerprint.Append(GetWmiProperty("Win32_ComputerSystemProduct", "UUID")).Append("|");

                // 4. Windows MachineGuid (Kayıt Defteri)
                rawFingerprint.Append(GetMachineGuid());

                string combined = rawFingerprint.ToString();
                if (string.IsNullOrWhiteSpace(combined.Replace("|", "")))
                {
                    combined = Environment.MachineName + "|" + Environment.UserName + "|" + GetCpuName();
                }

                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combined));
                    StringBuilder hex = new StringBuilder(hashBytes.Length * 2);
                    foreach (byte b in hashBytes)
                    {
                        hex.Append(b.ToString("x2"));
                    }
                    cachedHardwareId = hex.ToString();
                    return cachedHardwareId;
                }
            }
            catch
            {
                return "HWID-" + Environment.MachineName.GetHashCode().ToString("X");
            }
        }

        private static string GetWmiProperty(string wmiClass, string propertyName)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher($"SELECT {propertyName} FROM {wmiClass}"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string val = obj[propertyName]?.ToString().Trim() ?? "";
                        if (!string.IsNullOrWhiteSpace(val) &&
                            !val.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase) &&
                            !val.Equals("Default string", StringComparison.OrdinalIgnoreCase) &&
                            !val.Equals("None", StringComparison.OrdinalIgnoreCase))
                        {
                            return val;
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static string GetMachineGuid()
        {
            try
            {
                using (RegistryKey localMachineX64View = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey rk = localMachineX64View.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                {
                    if (rk != null)
                    {
                        return rk.GetValue("MachineGuid")?.ToString().Trim() ?? "";
                    }
                }
            }
            catch { }
            return "";
        }

        public static string GetCpuName()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        object value = obj["Name"];
                        if (value != null)
                        {
                            string name = value.ToString();
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                return name.Trim();
                            }
                        }
                    }
                }
            }
            catch { }
            return "Unknown CPU";
        }

        public static string GetGpuName()
        {
            string gpuName = "";
            string pnpId = "";

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        gpuName = obj["Name"]?.ToString().Trim() ?? "";
                        pnpId = obj["PNPDeviceID"]?.ToString().ToUpper() ?? "";
                        if (!string.IsNullOrWhiteSpace(gpuName)) break;
                    }
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(gpuName)) return "Unknown GPU";

            // 1. Aşama: Subsystem Vendor ID (PNPDeviceID) Üzerinden Üretici Tespiti
            string brandPrefix = GetGpuVendorFromPnp(pnpId);

            // 2. Aşama: PNPDeviceID ile bulunamadıysa Sürücü Üreticisinden Bulma
            if (string.IsNullOrEmpty(brandPrefix))
            {
                brandPrefix = GetGpuVendorFromDriver();
            }

            // Metnin başında zaten marka adı yoksa ön ek olarak ekle
            if (!string.IsNullOrEmpty(brandPrefix) && !gpuName.StartsWith(brandPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return $"{brandPrefix}{gpuName}";
            }

            return gpuName;
        }

        private static string GetGpuVendorFromPnp(string pnpId)
        {
            if (pnpId.Contains("1043")) return "ASUS ";
            if (pnpId.Contains("1462")) return "MSI ";
            if (pnpId.Contains("1458")) return "Gigabyte ";
            if (pnpId.Contains("1DA2")) return "Sapphire ";
            if (pnpId.Contains("148C")) return "PowerColor ";
            if (pnpId.Contains("1682")) return "XFX ";
            if (pnpId.Contains("3842")) return "EVGA ";
            if (pnpId.Contains("19DA")) return "Zotac ";
            if (pnpId.Contains("10B0")) return "Gainward ";
            if (pnpId.Contains("1569")) return "Palit ";
            return "";
        }

        private static string GetGpuVendorFromDriver()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Manufacturer FROM Win32_PNPSignedDriver WHERE DeviceClass='DISPLAY'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string mfg = obj["Manufacturer"]?.ToString().ToUpper() ?? "";
                        if (mfg.Contains("ASUSTEK") || mfg.Contains("ASUS")) return "ASUS ";
                        if (mfg.Contains("MSI") || mfg.Contains("MICRO-STAR")) return "MSI ";
                        if (mfg.Contains("GIGABYTE")) return "Gigabyte ";
                        if (mfg.Contains("SAPPHIRE")) return "Sapphire ";
                        if (mfg.Contains("POWERCOLOR")) return "PowerColor ";
                        if (mfg.Contains("XFX")) return "XFX ";
                    }
                }
            }
            catch { }
            return "";
        }

        public static string GetMotherboardName()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string manufacturer = obj["Manufacturer"]?.ToString().Trim() ?? "";
                        string product = obj["Product"]?.ToString().Trim() ?? "";

                        // Uzun üretici isimlerini Leaderboard'da şık durması için kısalt
                        manufacturer = NormalizeBoardManufacturer(manufacturer);

                        if (!string.IsNullOrWhiteSpace(manufacturer) || !string.IsNullOrWhiteSpace(product))
                        {
                            if (!string.IsNullOrEmpty(manufacturer) && product.StartsWith(manufacturer, StringComparison.OrdinalIgnoreCase))
                            {
                                return product;
                            }
                            return $"{manufacturer} {product}".Trim();
                        }
                    }
                }
            }
            catch { }
            return "Unknown Motherboard";
        }

        private static string NormalizeBoardManufacturer(string mfg)
        {
            if (string.IsNullOrWhiteSpace(mfg)) return "";
            string upper = mfg.ToUpperInvariant();
            if (upper.Contains("ASUSTEK") || upper.Contains("ASUS")) return "ASUS";
            if (upper.Contains("MICRO-STAR") || upper.Contains("MSI")) return "MSI";
            if (upper.Contains("GIGABYTE")) return "Gigabyte";
            if (upper.Contains("ASROCK")) return "ASRock";
            if (upper.Contains("BIOSTAR")) return "Biostar";
            if (upper.Contains("EVGA")) return "EVGA";
            if (upper.Contains("NZXT")) return "NZXT";
            return mfg;
        }

        public static int GetRamCapacity()
        {
            try
            {
                long totalBytes = 0;
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        if (obj["TotalPhysicalMemory"] != null)
                        {
                            totalBytes = Convert.ToInt64(obj["TotalPhysicalMemory"]);
                        }
                    }
                }
                return (int)Math.Round(totalBytes / (1024.0 * 1024.0 * 1024.0));
            }
            catch { }
            return 0;
        }

        public static int GetRamSpeed()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT ConfiguredClockSpeed, Speed FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        if (obj["ConfiguredClockSpeed"] != null)
                        {
                            int configuredSpeed = Convert.ToInt32(obj["ConfiguredClockSpeed"]);
                            if (configuredSpeed > 0)
                                return configuredSpeed;
                        }

                        if (obj["Speed"] != null)
                        {
                            int defaultSpeed = Convert.ToInt32(obj["Speed"]);
                            if (defaultSpeed > 0)
                                return defaultSpeed;
                        }
                    }
                }
            }
            catch { }
            return 0;
        }

        public static string GetRamType()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SMBIOSMemoryType FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        if (obj["SMBIOSMemoryType"] != null)
                        {
                            int type = Convert.ToInt32(obj["SMBIOSMemoryType"]);
                            if (type == 34) return "DDR5";
                            if (type == 26) return "DDR4";
                            if (type == 24) return "DDR3";
                        }
                    }
                }
            }
            catch { }
            return "Unknown";
        }
    }
}