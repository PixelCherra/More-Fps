using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace More_Fps.Optimizers
{
    public class ProcessModel
    {
        public string ProcessName { get; set; }
        public int ProcessId { get; set; }
        public string FilePath { get; set; }
    }

    public static class ProcessScanner
    {
        public static async Task<List<ProcessModel>> ScanRamAsync(IProgress<string> progress)
        {
            return await Task.Run(() =>
            {
                var unsignedProcesses = new List<ProcessModel>();
                Process[] activeProcesses = Process.GetProcesses();
                int totalCount = activeProcesses.Length;
                int current = 0;

                foreach (var proc in activeProcesses)
                {
                    using (proc)
                    {
                        current++;
                        try
                        {
                            // Sistem süreçlerini (System, Idle vb.) atla
                            if (proc.Id <= 4) continue;

                            progress?.Report($"RAM Taranıyor [{current}/{totalCount}]: {proc.ProcessName}");

                            // Çalışan sürecin diske bağlı .exe yolunu al
                            string filePath = proc.MainModule?.FileName;

                            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                                continue;

                            // Dosyanın imzasını ve beyaz listeyi kontrol et
                            bool isSafe = SignatureScanner.CheckIsSafe(filePath);

                            if (!isSafe)
                            {
                                unsignedProcesses.Add(new ProcessModel
                                {
                                    ProcessName = proc.ProcessName,
                                    ProcessId = proc.Id,
                                    FilePath = filePath
                                });
                            }
                        }
                        catch
                        {
                            // Windows'un korumalı sistem süreçlerinde (Access Denied) uygulamanın çökmesini engeller
                        }
                    }
                }

                return unsignedProcesses;
            });
        }
    }
}