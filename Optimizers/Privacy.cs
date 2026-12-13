using Microsoft.Win32;

namespace More_Fps.Optimizers
{
    internal static class Privacy
    {
        public static bool Apply()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo"))
                {
                    key?.SetValue("Enabled", 0, RegistryValueKind.DWord);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\InputPersonalization"))
                {
                    key?.SetValue("RestrictImplicitTextCollection", 1, RegistryValueKind.DWord);
                    key?.SetValue("RestrictImplicitInkCollection", 1, RegistryValueKind.DWord);
                }

                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\DataCollection"))
                {
                    key?.SetValue("AllowTelemetry", 0, RegistryValueKind.DWord);
                }


                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"))
                {
                    key?.SetValue("GlobalUserDisabled", 1, RegistryValueKind.DWord);
                }

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Search"))
                {
                    key?.SetValue("BackgroundAppGlobalToggle", 0, RegistryValueKind.DWord);
                }

                return true;
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("You must run the program as 'Administrator' to apply Privacy and Background settings!",
                                "Permission Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while applying the settings:\n{ex.Message}",
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}