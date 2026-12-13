using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace More_Fps.Optimizers
{
    public static class VirusTotalChecker
    {
        // VirusTotal'den aldığın ücretsiz API anahtarını buraya yazabilirsin (İsteğe bağlı)
        private const string ApiKey = "BURAYA_VIRUSTOTAL_API_KEYINIZI_YAZIN";

        // Dosyanın SHA-256 parmak izini hesaplar
        public static string GetSHA256(string filePath)
        {
            using (var sha256 = SHA256.Create())
            using (var stream = File.OpenRead(filePath))
            {
                byte[] hash = sha256.ComputeHash(stream);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static async Task CheckFileAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                MessageBox.Show("Seçilen dosya diske erişilemediği için taranamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string hash = GetSHA256(filePath);

            // API anahtarı girilmemişse doğrudan tarayıcıda ilgili VirusTotal sayfasını aç
            if (string.IsNullOrWhiteSpace(ApiKey) || ApiKey == "BURAYA_VIRUSTOTAL_API_KEYINIZI_YAZIN")
            {
                OpenInBrowser(hash);
                return;
            }

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("x-apikey", ApiKey);

                try
                {
                    HttpResponseMessage response = await client.GetAsync($"https://www.virustotal.com/api/v3/files/{hash}");

                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        using (JsonDocument doc = JsonDocument.Parse(json))
                        {
                            var stats = doc.RootElement
                                .GetProperty("data")
                                .GetProperty("attributes")
                                .GetProperty("last_analysis_stats");

                            int malicious = stats.GetProperty("malicious").GetInt32();
                            int harmless = stats.GetProperty("harmless").GetInt32();
                            int undetected = stats.GetProperty("undetected").GetInt32();
                            int total = malicious + harmless + undetected;

                            if (malicious > 0)
                            {
                                MessageBox.Show(
                                    $"⚠️ ZARARLI YAZILIM TESPİT EDİLDİ!\n\nDosya: {Path.GetFileName(filePath)}\n" +
                                    $"Sonuç: {malicious} / {total} antivirüs bu dosyayı TEHDİT olarak işaretledi!",
                                    "VirusTotal Uyarısı",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                            }
                            else
                            {
                                MessageBox.Show(
                                    $"✅ GÜVENLİ / TEMİZ!\n\nDosya: {Path.GetFileName(filePath)}\n" +
                                    $"Sonuç: VirusTotal veritabanında {total} antivirüs motorunun hiçbiri tehdit bulamadı.",
                                    "VirusTotal Sonucu",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information);
                            }
                        }
                    }
                    else
                    {
                        // Veritabanında bulunamadıysa (daha önce taranmamışsa) web sayfasını aç
                        OpenInBrowser(hash);
                    }
                }
                catch
                {
                    OpenInBrowser(hash);
                }
            }
        }

        public static void OpenInBrowser(string hash)
        {
            string url = $"https://www.virustotal.com/gui/file/{hash}";
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
    }
}