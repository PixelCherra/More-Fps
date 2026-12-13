using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    internal static class VisualEffects
    {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint Msg,
            UIntPtr wParam,
            string lParam,
            uint fuFlags,
            uint uTimeout,
            out UIntPtr lpdwResult);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;
        private const uint SPI_SETCLIENTAREAANIMATION = 0x1043;
        private const uint SPI_SETANIMATION = 0x0043;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        public static bool Apply()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    if (key != null)
                    {
                        byte[] mask = key.GetValue("UserPreferencesMask") as byte[];
                        if (mask != null && mask.Length >= 4)
                        {
                            mask[0] = (byte)(mask[0] & 0xFD);
                            key.SetValue("UserPreferencesMask", mask, RegistryValueKind.Binary);
                        }
                    }
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Accessibility"))
                {
                    key?.SetValue("DynamicScrollbars", 0, RegistryValueKind.DWord);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects"))
                {
                    key?.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop\WindowMetrics"))
                {
                    key?.SetValue("MinAnimate", "0", RegistryValueKind.String);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop"))
                {
                    key?.SetValue("MenuShowDelay", "0", RegistryValueKind.String);
                    key?.SetValue("DragFullWindows", "0", RegistryValueKind.String);
                    key?.SetValue("FontSmoothing", "2", RegistryValueKind.String);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                {
                    key?.SetValue("TaskbarAnimations", 0, RegistryValueKind.DWord);
                    key?.SetValue("ListviewAlphaSelect", 0, RegistryValueKind.DWord);
                    key?.SetValue("ListviewShadow", 0, RegistryValueKind.DWord);
                    key?.SetValue("IconsOnly", 0, RegistryValueKind.DWord);
                }


                SystemParametersInfo(SPI_SETCLIENTAREAANIMATION, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                SystemParametersInfo(SPI_SETANIMATION, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);

                BroadcastSettingChange();

                KillSettingsApp();

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void BroadcastSettingChange()
        {
            try
            {
                UIntPtr result;
                SendMessageTimeout(
                    (IntPtr)0xffff,
                    WM_SETTINGCHANGE,
                    UIntPtr.Zero,
                    "UserPreferencesMask",
                    SMTO_ABORTIFHUNG,
                    1000,
                    out result);
            }
            catch { }
        }

        private static void KillSettingsApp()
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName("SystemSettings"))
                {
                    proc.Kill();
                }
            }
            catch { }
        }
    }
}