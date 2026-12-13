using System;
using System.Diagnostics;
using System.Management;
using System.Threading.Tasks;

namespace More_Fps.Optimizers
{
    public static class CpuBenchmark
    {
        // İşlemci adını sistemden çeker
        public static string GetCpuName()
        {
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("select * from Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    if (obj["Name"] != null)
                        return obj["Name"].ToString().Trim();
                }
            }
            catch { }
            return "Unknown CPU";
        }

        // Tekli Çekirdek Testi (10 Saniye Sürer)
        public static async Task<long> RunSingleCoreTestAsync(Action<int> onProgress)
        {
            Stopwatch sw = new Stopwatch();
            long totalOperations = 0;
            int durationSeconds = 5;

            sw.Start();
            await Task.Run(() =>
            {
                while (sw.ElapsedMilliseconds < durationSeconds * 1000)
                {
                    double val = 0;
                    for (int i = 1; i < 10000; i++)
                    {
                        val += Math.Sqrt(i) * Math.Sin(i);
                    }
                    totalOperations++;

                    if (totalOperations % 500 == 0)
                    {
                        int remaining = durationSeconds - (int)(sw.ElapsedMilliseconds / 1000);
                        onProgress(Math.Max(0, remaining));
                    }
                }
            });
            sw.Stop();

            return totalOperations / 10;
        }

        // Çoklu Çekirdek Testi (20 Saniye Sürer)
        public static async Task<long> RunMultiCoreTestAsync(Action<int> onProgress)
        {
            Stopwatch sw = new Stopwatch();
            int durationSeconds = 5;
            long totalOperations = 0;
            object locker = new object();

            sw.Start();
            await Task.Run(() =>
            {
                // Tüm mantıksal işlemciler paralel yük altında çalışır
                Parallel.For(0, Environment.ProcessorCount, _ =>
                {
                    long localOps = 0;
                    while (sw.ElapsedMilliseconds < durationSeconds * 1000)
                    {
                        double val = 0;
                        for (int i = 1; i < 8000; i++)
                        {
                            val += Math.Sqrt(i) * Math.Cos(i);
                        }
                        localOps++;
                    }

                    lock (locker)
                    {
                        totalOperations += localOps;
                    }
                });
            });

            // Süre takibini ve arayüz güncellemesini ana döngü bittikten sonra veya sade bir sayaçla yönetmek yerine 
            // test sırasında güvenli döngü sayacı ile yapalım:
            sw.Stop();

            return totalOperations / 10;
        }
    }
}