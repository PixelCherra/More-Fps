using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using More_Fps.Optimizers;

namespace More_Fps
{
    public class ScoreModel
    {
        [JsonPropertyName("username")]
        public string UserName { get; set; } = "Unknown";

        [JsonPropertyName("cpu_name")]
        public string CpuName { get; set; } = "Unknown CPU";

        [JsonPropertyName("motherboard")]
        public string MotherboardName { get; set; } = "Unknown Motherboard";

        [JsonPropertyName("hardware_id")]
        public string HardwareId { get; set; } = "";

        [JsonPropertyName("gpu_name")]
        public string GpuName { get; set; } = "Unknown GPU";

        [JsonPropertyName("ram_gb")]
        public double RamGb { get; set; }

        [JsonPropertyName("ram_type")]
        public string RamType { get; set; } = "";

        [JsonPropertyName("ram_speed_mhz")]
        public double RamSpeedMhz { get; set; }

        [JsonPropertyName("single_score")]
        public long SingleScore { get; set; }

        [JsonPropertyName("multi_score")]
        public long MultiScore { get; set; }

        [JsonPropertyName("gpu_score")]
        public long GpuScore { get; set; }

        [JsonPropertyName("score")]
        public long Score { get; set; }

        [JsonPropertyName("created_at")]
        public object CreatedAtRaw { get; set; }

        [JsonIgnore]
        public string CreatedAt
        {
            get
            {
                if (CreatedAtRaw == null) return "-";

                string rawStr = CreatedAtRaw.ToString();

                if (!long.TryParse(rawStr, out long unixSeconds))
                {
                    return rawStr;
                }

                try
                {
                    DateTime dateTime = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).LocalDateTime;
                    return dateTime.ToString("dd.MM.yyyy HH:mm");
                }
                catch
                {
                    return rawStr;
                }
            }
        }

        public long TotalScore => SingleScore + MultiScore + GpuScore;
    }

    public static class CpuLeaderboardManager
    {
        private static readonly HttpClient client = new HttpClient();

        private const string ApiPostUrl = "https://pixelcherra.online/api/benchmark";
        private const string ApiGetUrl = "https://pixelcherra.online/api/leaderboard";

        // Son kaydetme işleminin yeni kayıt mı yoksa güncelleme mi olduğunu ve olası hata mesajını tutar
        public static bool LastSaveWasUpdate { get; private set; } = false;
        public static string LastErrorMessage { get; private set; } = "";

        static CpuLeaderboardManager()
        {
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        }

        public static async Task<bool> SaveScoreAsync(ScoreModel scoreData)
        {
            LastSaveWasUpdate = false;
            LastErrorMessage = "";

            try
            {
                HardwareData hw = null;
                if (string.IsNullOrWhiteSpace(scoreData.HardwareId) ||
                    string.IsNullOrWhiteSpace(scoreData.MotherboardName) ||
                    scoreData.MotherboardName == "Unknown Motherboard" ||
                    scoreData.RamGb <= 0)
                {
                    hw = HardwareInfo.GetHardware();
                }

                string cpuToSend = !string.IsNullOrWhiteSpace(scoreData.CpuName) && scoreData.CpuName != "Unknown CPU"
                    ? scoreData.CpuName
                    : (hw?.CpuName ?? "Unknown CPU");

                string motherboardToSend = !string.IsNullOrWhiteSpace(scoreData.MotherboardName) && scoreData.MotherboardName != "Unknown Motherboard"
                    ? scoreData.MotherboardName
                    : (hw?.MotherboardName ?? "Unknown Motherboard");

                string hardwareIdToSend = !string.IsNullOrWhiteSpace(scoreData.HardwareId)
                    ? scoreData.HardwareId
                    : (hw?.HardwareId ?? HardwareInfo.GetHardwareId());

                string gpuToSend = !string.IsNullOrWhiteSpace(scoreData.GpuName) && scoreData.GpuName != "Unknown GPU"
                    ? scoreData.GpuName
                    : (hw?.GpuName ?? "Unknown GPU");

                string ramTypeToSend = !string.IsNullOrWhiteSpace(scoreData.RamType) && scoreData.RamType != "Unknown"
                    ? scoreData.RamType
                    : (hw?.RamType ?? "DDR4");

                int ramGbToSend = scoreData.RamGb > 0 ? (int)scoreData.RamGb : (hw?.RamGb > 0 ? hw.RamGb : 16);
                int ramSpeedToSend = scoreData.RamSpeedMhz > 0 ? (int)scoreData.RamSpeedMhz : (hw?.RamSpeedMhz > 0 ? hw.RamSpeedMhz : 3200);

                long totalCombinedScore = scoreData.SingleScore + scoreData.MultiScore + scoreData.GpuScore;

                var payload = new
                {
                    username = scoreData.UserName,
                    cpu_name = cpuToSend,
                    motherboard = motherboardToSend,
                    hardware_id = hardwareIdToSend,
                    ram_type = ramTypeToSend,
                    gpu_name = gpuToSend,
                    ram_gb = ramGbToSend,
                    ram_speed_mhz = ramSpeedToSend,
                    single_score = scoreData.SingleScore,
                    multi_score = scoreData.MultiScore,
                    gpu_score = scoreData.GpuScore,
                    score = totalCombinedScore
                };

                string json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync(ApiPostUrl, content);
                string respBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        using (JsonDocument doc = JsonDocument.Parse(respBody))
                        {
                            if (doc.RootElement.TryGetProperty("updated", out JsonElement updEl) &&
                                (updEl.ValueKind == JsonValueKind.True || updEl.ValueKind == JsonValueKind.False))
                            {
                                LastSaveWasUpdate = updEl.GetBoolean();
                            }
                        }
                    }
                    catch { }

                    return true;
                }
                else
                {
                    LastErrorMessage = $"HTTP {(int)response.StatusCode}: {respBody}";
                    return false;
                }
            }
            catch (Exception ex)
            {
                LastErrorMessage = ex.Message;
                return false;
            }
        }

        public static async Task<bool> SubmitScoreAsync(string username, string cpu, string gpu, int score)
        {
            var model = new ScoreModel { UserName = username, CpuName = cpu, GpuName = gpu, MultiScore = score, SingleScore = 0 };
            return await SaveScoreAsync(model);
        }

        public static async Task<List<ScoreModel>> GetScoresAsync()
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(ApiGetUrl + "?limit=100");

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        NumberHandling = JsonNumberHandling.AllowReadingFromString
                    };

                    using (JsonDocument document = JsonDocument.Parse(jsonResponse))
                    {
                        JsonElement root = document.RootElement;

                        if (root.TryGetProperty("success", out JsonElement successElement) && successElement.GetBoolean() && root.TryGetProperty("results", out JsonElement resultsElement))
                        {
                            var scores = JsonSerializer.Deserialize<List<ScoreModel>>(resultsElement.GetRawText(), options);
                            return scores ?? new List<ScoreModel>();
                        }
                    }
                }
                else
                {
                    throw new Exception($"Sunucu Yanıtı: {(int)response.StatusCode} {response.ReasonPhrase}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception("API Veri Çekme Hatası: " + ex.Message);
            }

            return new List<ScoreModel>();
        }
    }
}