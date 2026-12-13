using System;
using System.Management;
using System.Collections.Generic;

namespace More_Fps.Optimizers
{
    public class DiskInfoModel
    {
        public string Model { get; set; }
        public string Size { get; set; }
        public int HealthPercentage { get; set; }
        public bool IsHealthy { get; set; }
    }

    public static class DiskHealthChecker
    {
        public static List<DiskInfoModel> GetDiskHealthList()
        {
            List<DiskInfoModel> diskList = new List<DiskInfoModel>();

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");

                foreach (ManagementObject drive in searcher.Get())
                {
                    DiskInfoModel info = new DiskInfoModel();

                    // Sadece saf model adını alıyoruz
                    info.Model = drive["Model"]?.ToString()?.Trim() ?? "Unknown";

                    // Boyutu GB cinsine çevirip sadece sayı ve birim olarak bırakıyoruz
                    if (drive["Size"] != null)
                    {
                        double bytes = Convert.ToDouble(drive["Size"]);
                        double gb = bytes / (1024 * 1024 * 1024);
                        info.Size = $"{gb:0.00} GB";
                    }
                    else
                    {
                        info.Size = "0 GB";
                    }

                    int healthPercent = 100;
                    bool isHealthy = true;

                    try
                    {
                        string pnpDeviceId = drive["PNPDeviceID"]?.ToString();
                        if (!string.IsNullOrEmpty(pnpDeviceId))
                        {
                            string query = $"SELECT * FROM MSStorageDriver_FailurePredictStatus WHERE InstanceName LIKE '%{pnpDeviceId.Replace("\\", "\\\\")}%'";
                            ManagementObjectSearcher smartSearcher = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\wmi"), new ObjectQuery(query));

                            foreach (ManagementObject smart in smartSearcher.Get())
                            {
                                bool predictFailure = (bool)smart["PredictFailure"];
                                if (predictFailure)
                                {
                                    isHealthy = false;
                                    healthPercent = 15;
                                }
                            }

                            string smartDataQuery = $"SELECT * FROM MSStorageDriver_FailurePredictData WHERE InstanceName LIKE '%{pnpDeviceId.Replace("\\", "\\\\")}%'";
                            ManagementObjectSearcher dataSearcher = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\wmi"), new ObjectQuery(smartDataQuery));

                            foreach (ManagementObject data in dataSearcher.Get())
                            {
                                byte[] vendorSpecific = (byte[])data["VendorSpecific"];
                                if (vendorSpecific != null && vendorSpecific.Length > 50)
                                {
                                    int rawHealth = vendorSpecific[vendorSpecific.Length - 2];
                                    if (rawHealth > 0 && rawHealth <= 100)
                                    {
                                        healthPercent = rawHealth;
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                        healthPercent = 99;
                    }

                    if (healthPercent > 100) healthPercent = 100;
                    if (healthPercent < 0) healthPercent = 0;

                    info.HealthPercentage = healthPercent;
                    info.IsHealthy = isHealthy;

                    diskList.Add(info);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"{Language.Get("DiskErrorLog")}: " + ex.Message);
            }

            return diskList;
        }
    }
}