using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    internal static class Gaming
    {
        public static bool Apply()
        {
            try
            {
                Registry.CurrentUser.CreateSubKey(
                    @"System\GameConfigStore")
                    ?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);

                Registry.CurrentUser.CreateSubKey(
                    @"SOFTWARE\Microsoft\GameBar")
                    ?.SetValue("ShowStartupPanel", 0, RegistryValueKind.DWord);

                Registry.CurrentUser.CreateSubKey(
                    @"SOFTWARE\Microsoft\GameBar")
                    ?.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);

                Registry.CurrentUser.CreateSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR")
                    ?.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}