using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace More_Fps.Optimizers
{
    public class ScanProgressModel
    {
        public string CurrentFile { get; set; }
        public int TotalScanned { get; set; }
        public int UnsignedCount { get; set; }
        public List<string> UnsignedFilesBatch { get; set; } = new List<string>();
    }

    public static class SignatureScanner
    {
        public static bool CheckIsSafe(string filePath)
        {
            if (IsWhitelisted(filePath))
                return true;

            return IsSigned(filePath);
        }

        private static readonly string WhitelistFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "whitelist.txt");
        private static HashSet<string> WhitelistedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static readonly List<string> WhitelistedDirectories = new List<string>
        {
            @"C:\Windows\WinSxS",
            @"C:\Windows\System32\DriverStore",
            @"C:\Windows\Installer",
            @"C:\Windows\assembly",
            @"C:\Windows\Microsoft.NET",
            @"C:\Windows\Servicing",
            @"C:\Windows\SoftwareDistribution"
        };

        static SignatureScanner()
        {
            LoadWhitelistFromFile();
        }

        public static void LoadWhitelistFromFile()
        {
            try
            {
                WhitelistedFiles.Clear();

                var assembly = Assembly.GetExecutingAssembly();
                string resourceName = "More_Fps.whitelist.txt";

                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (StreamReader reader = new StreamReader(stream))
                        {
                            string line;
                            while ((line = reader.ReadLine()) != null)
                            {
                                if (!string.IsNullOrWhiteSpace(line))
                                {
                                    string realPath = Environment.ExpandEnvironmentVariables(line.Trim());
                                    WhitelistedFiles.Add(realPath);
                                }
                            }
                        }
                    }
                }

                if (File.Exists(WhitelistFilePath))
                {
                    string[] lines = File.ReadAllLines(WhitelistFilePath);
                    foreach (string line in lines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            string realPath = Environment.ExpandEnvironmentVariables(line.Trim());
                            WhitelistedFiles.Add(realPath);
                        }
                    }
                }
            }
            catch { }
        }

        public static void SaveToWhitelist(IEnumerable<string> filePaths)
        {
            try
            {
                List<string> newLinesToAppend = new List<string>();

                foreach (string path in filePaths)
                {
                    if (WhitelistedFiles.Add(path))
                    {
                        newLinesToAppend.Add(path);
                    }
                }

                if (newLinesToAppend.Count > 0)
                {
                    File.AppendAllLines(WhitelistFilePath, newLinesToAppend);
                }
            }
            catch { }
        }

        public static bool IsWhitelisted(string filePath)
        {
            if (WhitelistedFiles.Contains(filePath))
                return true;

            foreach (var dir in WhitelistedDirectories)
            {
                if (filePath.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        #region Windows WinVerifyTrust API (Gömülü + Katalog İmzası Doğrulama)
        private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 = new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private class WINTRUST_FILE_INFO
        {
            public uint cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
            public string pcwszFilePath;
            public IntPtr hFile = IntPtr.Zero;
            public IntPtr pgKnownSubject = IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private class WINTRUST_DATA
        {
            public uint cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA));
            public IntPtr pPolicyCallbackData = IntPtr.Zero;
            public IntPtr pSIPClientData = IntPtr.Zero;
            public uint dwUIChoice = 2;
            public uint fdwRevocationChecks = 0;
            public uint dwUnionChoice = 1;
            public IntPtr pFile;
            public uint dwStateAction = 0;
            public IntPtr hWVTStateData = IntPtr.Zero;
            public string pwszURLReference = null;
            public uint dwProvFlags = 0x00000080;
            public uint dwUIContext = 0;
        }

        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, WINTRUST_DATA pWTD);

        public static bool IsSigned(string filePath)
        {
            try
            {
                using (var cert = X509Certificate2.CreateFromSignedFile(filePath))
                {
                    if (cert != null) return true;
                }
            }
            catch { }

            IntPtr pFile = IntPtr.Zero;
            try
            {
                WINTRUST_FILE_INFO fileInfo = new WINTRUST_FILE_INFO { pcwszFilePath = filePath };
                pFile = Marshal.AllocHGlobal(Marshal.SizeOf(fileInfo));
                Marshal.StructureToPtr(fileInfo, pFile, false);

                WINTRUST_DATA data = new WINTRUST_DATA { pFile = pFile };
                uint result = WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, data);

                return result == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (pFile != IntPtr.Zero)
                    Marshal.FreeHGlobal(pFile);
            }
        }
        #endregion

        public static async Task StartScanAsync(string directoryPath, IProgress<ScanProgressModel> progress, CancellationToken ct)
        {
            await Task.Run(() =>
            {
                int totalScanned = 0;
                int unsignedCount = 0;
                Queue<string> directories = new Queue<string>();
                directories.Enqueue(directoryPath);

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                var batchList = new List<string>();

                while (directories.Count > 0)
                {
                    // Hata fırlatmak yerine temiz çıkış yap
                    if (ct.IsCancellationRequested)
                        return;

                    string currentDir = directories.Dequeue();

                    try
                    {
                        foreach (string subDir in Directory.GetDirectories(currentDir))
                        {
                            if (ct.IsCancellationRequested)
                                return;

                            directories.Enqueue(subDir);
                        }
                    }
                    catch { }

                    List<string> targetFiles = new List<string>();
                    try
                    {
                        targetFiles.AddRange(Directory.GetFiles(currentDir, "*.exe"));
                        targetFiles.AddRange(Directory.GetFiles(currentDir, "*.dll"));
                    }
                    catch { }

                    foreach (string file in targetFiles)
                    {
                        // Durdurma tuşuna basıldıysa anında çık
                        if (ct.IsCancellationRequested)
                            return;

                        totalScanned++;

                        bool isSafe = IsWhitelisted(file);
                        if (!isSafe)
                        {
                            isSafe = IsSigned(file);
                        }

                        if (!isSafe)
                        {
                            unsignedCount++;
                            batchList.Add(file);
                        }

                        if (stopwatch.ElapsedMilliseconds > 100)
                        {
                            if (ct.IsCancellationRequested)
                                return;

                            progress?.Report(new ScanProgressModel
                            {
                                CurrentFile = file,
                                TotalScanned = totalScanned,
                                UnsignedCount = unsignedCount,
                                UnsignedFilesBatch = new List<string>(batchList)
                            });

                            batchList.Clear();
                            stopwatch.Restart();
                        }
                    }
                }

                if (!ct.IsCancellationRequested && batchList.Count > 0)
                {
                    progress?.Report(new ScanProgressModel
                    {
                        CurrentFile = "Tarama Bitiyor...",
                        TotalScanned = totalScanned,
                        UnsignedCount = unsignedCount,
                        UnsignedFilesBatch = batchList
                    });
                }
            });
        }
    }
}