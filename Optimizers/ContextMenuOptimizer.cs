using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Threading;

namespace More_Fps.Optimizers
{
    public static class ContextMenuOptimizer
    {
        private const string ClsidBasePath = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        private const string InprocPath = ClsidBasePath + @"\InprocServer32";

        /// <summary>
        /// Sağ tık menüsünü klasik Windows 10 tarzına çevirir.
        /// </summary>
        public static bool ApplyWin10Style(bool restartExplorer = true)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(InprocPath))
                {
                    if (key == null)
                        return false;

                    // Varsayılan (Default) değere boş string atamak klasik menüyü aktif eder
                    key.SetValue("", "", RegistryValueKind.String);
                }

                if (restartExplorer)
                    RestartExplorer();

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Sağ tık menüsünü tekrar varsayılan Windows 11 tarzına döndürür.
        /// </summary>
        public static bool RestoreWin11Style(bool restartExplorer = true)
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(ClsidBasePath, throwOnMissingSubKey: false);

                if (restartExplorer)
                    RestartExplorer();

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Şu anda klasik Windows 10 sağ tık menüsünün aktif olup olmadığını kontrol eder.
        /// </summary>
        public static bool IsWin10StyleActive()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(InprocPath))
                {
                    return key != null && key.GetValue("") != null;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Kayıt defteri değişikliğinin anında uygulanması için explorer.exe'yi yeniler.
        /// </summary>
        private static void RestartExplorer()
        {
            try
            {
                foreach (Process proc in Process.GetProcessesByName("explorer"))
                {
                    proc.Kill();
                    proc.WaitForExit(3000);
                }

                // Windows kabuğu çoğu zaman otomatik yeniden başlatır; başlamadıysa elle başlat
                Thread.Sleep(1000);
                if (Process.GetProcessesByName("explorer").Length == 0)
                {
                    Process.Start("explorer.exe");
                }
            }
            catch { }
        }
    }
}