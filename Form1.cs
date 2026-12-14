using Microsoft.Win32;
using More_Fps.Optimizers;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Management;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace More_Fps
{
    public partial class MainForm : System.Windows.Forms.Form
    {
        private bool isGpuValid = false;
        private System.Windows.Forms.Timer refreshCooldownTimer;
        private int remainingSeconds = 180;

        private WaveOutEvent waveOut;
        private AudioFileReader audioFileReader;
        private bool isMusicPlaying = true;

        private MascotForm activeMascot;

        private long lastSingleScore = 0;
        private long lastMultiScore = 0;
        private long lastGpuScore = 0;

        private Button dynamicGpuBenchButton;
        private Label dynamicGpuResultLabel;
        private Button dynamicStopScanButton;

        // Hakkında (About) Sekmesi Pixelcherra GIF Değişkenleri
        private System.Windows.Forms.Timer gifTimer;
        private Image studioGif;
        private int gifFrameCount = 0;
        private FrameDimension gifDimension;
        private int gifCurrentFrame = 0;

        public MainForm()
        {
            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            CheckWindowsVersion();
            btnMusic.Click -= btnMusic_Click;
            btnMusic.Click += btnMusic_Click;
            trackBarVolume.Scroll -= trackBarVolume_Scroll;
            trackBarVolume.Scroll += trackBarVolume_Scroll;
            btnWin10Menu.Click += btnWin10Menu_Click;
            btnWin11Menu.Click += btnWin11Menu_Click;
            if (btnWin10Menu != null) btnWin10Menu.Text = Language.Get("BtnWin10Menu");
            if (btnWin11Menu != null) btnWin11Menu.Text = Language.Get("BtnWin11Menu");

            if (chkPrivacy != null)
            {
                chkPrivacy.CheckedChanged -= chkPrivacy_CheckedChanged;
                chkPrivacy.CheckedChanged += chkPrivacy_CheckedChanged;
            }
            if (ChkServices != null)
            {
                ChkServices.CheckedChanged -= ChkServices_CheckedChanged;
                ChkServices.CheckedChanged += ChkServices_CheckedChanged;
            }


            InitializeAboutGif();

            CheckAndDisplayGpu();
            CheckChipsetDriver();
            UpdateOverallStatus();
            PlayBackgroundMusic();
            pnlHome.BringToFront();

            EnsureGpuBenchmarkUI();
            EnsureScanStopUI();

            refreshCooldownTimer = new System.Windows.Forms.Timer();
            refreshCooldownTimer.Interval = 1000;
            refreshCooldownTimer.Tick += RefreshCooldownTimer_Tick;

            // YENİ MASKOTU BAŞLATMA
            activeMascot = new MascotForm(this);
            activeMascot.Show();

            string savedLang = Properties.Settings.Default.SelectedLanguage;
            if (savedLang == "TR")
            {
                SetLanguage("TR", false);
            }
            else if (savedLang == "JPN")
            {
                SetLanguage("JPN", false);
            }
            else
            {
                SetLanguage("ENG", false);
            }

            MascotSay(Language.Get("Hello"));
        }

        private void InitializeAboutGif()
        {
            try
            {
                if (pictureBox1 == null)
                    return;

                // 1. Önce Designer'da verilmiş Image veya BackgroundImage var mı bak
                Image candidate = pictureBox1.Image ?? pictureBox1.BackgroundImage;

                // 2. Yoksa Properties.Resources içindeki tüm kaynakları tara (Image VEYA byte[] olarak eklenmiş GIF)
                if (candidate == null)
                {
                    foreach (var prop in typeof(Properties.Resources).GetProperties(
                        System.Reflection.BindingFlags.Static |
                        System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Public))
                    {
                        object val = prop.GetValue(null, null);

                        if (val is Image resImg && resImg.RawFormat.Equals(ImageFormat.Gif))
                        {
                            candidate = resImg;
                            break;
                        }
                        else if (val is byte[] bytes && bytes.Length > 6)
                        {
                            // GIF87a veya GIF89a dosya başlığı kontrolü
                            if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46)
                            {
                                MemoryStream ms = new MemoryStream(bytes);
                                candidate = Image.FromStream(ms);
                                break;
                            }
                        }
                    }
                }

                // 3. Kaynaklarda da yoksa exe'nin çalıştığı klasördeki ilk .gif dosyasını bul
                if (candidate == null)
                {
                    string[] gifFiles = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "*.gif");
                    if (gifFiles.Length > 0)
                    {
                        candidate = Image.FromFile(gifFiles[0]);
                    }
                }

                // Hâlâ bulunamadıysa kullanıcıyı uyaralım ki sebebi belli olsun
                if (candidate == null)
                {
                    pictureBox1.BackColor = Color.FromArgb(40, 44, 62);
                    return;
                }

                studioGif = candidate;
                gifDimension = new FrameDimension(studioGif.FrameDimensionsList[0]);
                gifFrameCount = studioGif.GetFrameCount(gifDimension);
                gifCurrentFrame = 0;

                pictureBox1.BackgroundImage = null;
                pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                pictureBox1.Visible = true;
                pictureBox1.BringToFront();

                if (gifFrameCount > 1)
                {
                    studioGif.SelectActiveFrame(gifDimension, 0);
                }
                pictureBox1.Image = new Bitmap(studioGif);

                gifTimer = new System.Windows.Forms.Timer();
                gifTimer.Interval = 40;
                gifTimer.Tick += GifTimer_Tick;

                pictureBox1.Cursor = Cursors.Hand;
                pictureBox1.Click -= pictureBox1_Click;
                pictureBox1.Click += pictureBox1_Click;
            }
            catch { }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            if (studioGif == null || gifFrameCount <= 1 || gifTimer == null)
                return;

            gifCurrentFrame = 0;
            gifTimer.Stop();
            gifTimer.Start();
        }

        private void GifTimer_Tick(object sender, EventArgs e)
        {
            if (studioGif == null || pictureBox1 == null || pictureBox1.IsDisposed)
            {
                gifTimer?.Stop();
                return;
            }

            if (gifCurrentFrame < gifFrameCount)
            {
                studioGif.SelectActiveFrame(gifDimension, gifCurrentFrame);

                Image oldFrame = pictureBox1.Image;
                pictureBox1.Image = new Bitmap(studioGif);
                if (oldFrame != null && oldFrame != studioGif)
                {
                    oldFrame.Dispose();
                }

                gifCurrentFrame++;
            }
            else
            {
                gifTimer.Stop();
                gifCurrentFrame = 0;
            }
        }

        private string GetLangOrFallback(string key, string trFallback, string engFallback, string jpnFallback)
        {
            string val = Language.Get(key);
            if (!string.IsNullOrWhiteSpace(val) && val != key)
                return val;

            if (Language.CurrentLang == "ENG") return engFallback;
            if (Language.CurrentLang == "JPN") return jpnFallback;
            return trFallback;
        }

        private void chkPrivacy_CheckedChanged(object sender, EventArgs e)
        {
            if (chkPrivacy != null && chkPrivacy.Checked)
            {
                string msg = GetLangOrFallback(
                    "MascotPrivacyWarning",
                    "⚠️ Gizlilik ayarı Windows telemetrisini ve arka plan izinlerini kapatır!",
                    "⚠️ Privacy optimization disables Windows telemetry and background permissions!",
                    "⚠️ プライバシー最適化はWindowsのテレメトリとバックグラウンド権限を無効にします！");
                MascotSay(msg);
            }
        }

        private void ChkServices_CheckedChanged(object sender, EventArgs e)
        {
            if (ChkServices != null && ChkServices.Checked)
            {
                string msg = GetLangOrFallback(
                    "MascotServicesWarning",
                    "⚠️ Dikkat! Gereksiz servisleri kapatmak Bluetooth, Yazıcı veya Xbox hizmetlerini durdurabilir.",
                    "⚠️ Heads up! Disabling services may stop Bluetooth, Print Spooler, or Xbox services.",
                    "⚠️ 注意！サービスを無効にするとBluetoothや印刷、Xboxサービスが停止する場合があります。");
                MascotSay(msg);
            }
        }

        private void EnsureGpuBenchmarkUI()
        {
            if (btnStartBenchmark == null || btnStartBenchmark.Parent == null) return;

            Control parentPanel = btnStartBenchmark.Parent;

            Control[] existingBtn = this.Controls.Find("btnStartGpuBenchmark", true);
            if (existingBtn.Length > 0 && existingBtn[0] is Button foundBtn)
            {
                dynamicGpuBenchButton = foundBtn;
                dynamicGpuBenchButton.Click -= btnStartGpuBenchmark_Click;
                dynamicGpuBenchButton.Click += btnStartGpuBenchmark_Click;
            }
            else
            {
                dynamicGpuBenchButton = new Button
                {
                    Name = "btnStartGpuBenchmark",
                    Text = Language.Get("BtnStartGpuBench"),
                    Size = btnStartBenchmark.Size,
                    Font = btnStartBenchmark.Font,
                    BackColor = btnStartBenchmark.BackColor,
                    ForeColor = btnStartBenchmark.ForeColor,
                    FlatStyle = btnStartBenchmark.FlatStyle,
                    Cursor = Cursors.Hand,
                    Location = new Point(btnStartBenchmark.Right + 10, btnStartBenchmark.Top)
                };

                if (dynamicGpuBenchButton.Right > parentPanel.ClientSize.Width - 10)
                {
                    dynamicGpuBenchButton.Location = new Point(btnStartBenchmark.Left, btnStartBenchmark.Bottom + 8);
                }

                dynamicGpuBenchButton.Click += btnStartGpuBenchmark_Click;
                parentPanel.Controls.Add(dynamicGpuBenchButton);
                dynamicGpuBenchButton.BringToFront();
            }

            Control[] existingLbl = this.Controls.Find("lblGpuResult", true);
            if (existingLbl.Length > 0 && existingLbl[0] is Label foundLbl)
            {
                dynamicGpuResultLabel = foundLbl;
            }
            else if (lblMultiResult != null)
            {
                dynamicGpuResultLabel = new Label
                {
                    Name = "lblGpuResult",
                    AutoSize = true,
                    Font = lblMultiResult.Font,
                    ForeColor = lblMultiResult.ForeColor,
                    BackColor = lblMultiResult.BackColor,
                    Text = "GPU: -",
                    Location = new Point(lblMultiResult.Right + 20, lblMultiResult.Top)
                };
                parentPanel.Controls.Add(dynamicGpuResultLabel);
                dynamicGpuResultLabel.BringToFront();
            }
        }

        private void EnsureScanStopUI()
        {
            if (btnStartScan == null || btnStartScan.Parent == null) return;

            Control parentPanel = btnStartScan.Parent;

            Control[] existingStopBtn = this.Controls.Find("btnStopScan", true);
            if (existingStopBtn.Length > 0 && existingStopBtn[0] is Button foundStopBtn)
            {
                dynamicStopScanButton = foundStopBtn;
                dynamicStopScanButton.Click -= btnStopScan_Click;
                dynamicStopScanButton.Click += btnStopScan_Click;
            }
            else
            {
                dynamicStopScanButton = new Button
                {
                    Name = "btnStopScan",
                    Text = GetStopScanButtonText(),
                    Size = btnStartScan.Size,
                    Font = btnStartScan.Font,
                    BackColor = Color.FromArgb(175, 45, 55),
                    ForeColor = btnStartScan.ForeColor,
                    FlatStyle = btnStartScan.FlatStyle,
                    Cursor = Cursors.Hand,
                    Location = new Point(btnStartScan.Right + 10, btnStartScan.Top)
                };

                if (dynamicStopScanButton.Right > parentPanel.ClientSize.Width - 10)
                {
                    dynamicStopScanButton.Location = new Point(btnStartScan.Left, btnStartScan.Bottom + 8);
                }

                dynamicStopScanButton.Click += btnStopScan_Click;
                parentPanel.Controls.Add(dynamicStopScanButton);
                dynamicStopScanButton.BringToFront();
            }

            dynamicStopScanButton.Enabled = false;
        }

        private string GetStopScanButtonText()
        {
            return GetLangOrFallback(
                "BtnStopScan",
                "⏹ Taramayı Durdur",
                "⏹ Stop Scan",
                "⏹ スキャン停止");
        }

        private void SetStopScanButtonEnabled(bool enabled)
        {
            if (dynamicStopScanButton != null && !dynamicStopScanButton.IsDisposed)
            {
                dynamicStopScanButton.Enabled = enabled;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            if (e.Cancel)
                return;

            try
            {
                scanCancellationTokenSource?.Cancel();
            }
            catch { }

            if (gifTimer != null)
            {
                gifTimer.Stop();
                gifTimer.Dispose();
                gifTimer = null;
            }

            if (studioGif != null)
            {
                studioGif.Dispose();
                studioGif = null;
            }

            MascotForm mascot = activeMascot;
            activeMascot = null;

            if (mascot != null && !mascot.IsDisposed)
            {
                mascot.Close();
            }
        }

        private void RefreshCooldownTimer_Tick(object sender, EventArgs e)
        {
            remainingSeconds--;

            if (remainingSeconds > 0)
            {
                RefleshBtn.Text = Language.Format("RefreshCooldownFmt", remainingSeconds);
            }
            else
            {
                refreshCooldownTimer.Stop();
                RefleshBtn.Enabled = true;
                RefleshBtn.Text = Language.Get("RefreshList");
                remainingSeconds = 180;
            }
        }

        private async void RefleshBtn_Click(object sender, EventArgs e)
        {
            RefleshBtn.Enabled = false;
            remainingSeconds = 180;
            refreshCooldownTimer.Start();
            MascotSay(Language.Get("MascotLeaderboardRefresh"));
            await LoadLeaderboardToUI();
        }

        private async Task LoadLeaderboardToUI()
        {
            try
            {
                listBoxScores.Items.Clear();
                listBoxScores.Items.Add(Language.Get("LoadingLeaderboard"));

                var list = await CpuLeaderboardManager.GetScoresAsync();

                listBoxScores.Items.Clear();

                if (list == null || list.Count == 0)
                {
                    listBoxScores.Items.Add(Language.Get("EmptyLeaderboard"));
                    return;
                }

                int rank = 1;
                foreach (var score in list)
                {
                    string motherboardInfo = string.IsNullOrWhiteSpace(score.MotherboardName) || score.MotherboardName == "Unknown Motherboard"
                        ? "-"
                        : score.MotherboardName;
                    string ramInfo = $"{score.RamGb} GB {score.RamType} {score.RamSpeedMhz} MHz";
                    string singleFormatted = score.SingleScore.ToString("N0");
                    string multiFormatted = score.MultiScore.ToString("N0");
                    string gpuFormatted = score.GpuScore > 0 ? score.GpuScore.ToString("N0") : "-";
                    string dateStr = string.IsNullOrWhiteSpace(score.CreatedAt) ? "-" : score.CreatedAt;

                    string listItem = $"{rank}. {score.UserName} | {score.CpuName} | {motherboardInfo} | {ramInfo} | {score.GpuName} | S: {singleFormatted} - M: {multiFormatted} - GPU: {gpuFormatted} | {dateStr}";

                    listBoxScores.Items.Add(listItem);
                    rank++;
                }
            }
            catch (Exception ex)
            {
                listBoxScores.Items.Clear();
                listBoxScores.Items.Add(Language.Get("LeaderboardFetchError") + ex.Message);
            }
        }

        private void CheckWindowsVersion()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        string productName = key.GetValue("ProductName")?.ToString() ?? "Unknown";
                        string buildNumberStr = key.GetValue("CurrentBuildNumber")?.ToString();
                        string displayVersion = key.GetValue("DisplayVersion")?.ToString() ?? "";

                        if (int.TryParse(buildNumberStr, out int buildNumber) && buildNumber >= 22000)
                        {
                            productName = productName.Replace("Windows 10", "Windows 11");
                        }

                        lblWindows.Text = $"✔ {productName} {displayVersion}";
                    }
                    else
                    {
                        lblWindows.Text = Language.Get("dontReadWindows");
                    }
                }
            }
            catch
            {
                lblWindows.Text = Language.Get("dontReadWindows");
            }
        }

        private void CheckAndDisplayGpu()
        {
            try
            {
                string gpuName = HardwareInfo.GetGpuName();
                bool gpuFound = gpuName != "Unknown GPU";
                bool isGpuWorking = false;

                if (gpuFound)
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("select ConfigManagerErrorCode from Win32_VideoController"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            object errorCode = obj["ConfigManagerErrorCode"];
                            if (errorCode != null && Convert.ToInt32(errorCode) == 0)
                            {
                                isGpuWorking = true;
                                break;
                            }
                        }
                    }
                }

                lblGpu.Text = gpuFound ? $"✔ {gpuName}" : Language.Get("dontFoundGpu");
                isGpuValid = gpuFound && isGpuWorking;

                if (!isGpuWorking && gpuFound)
                {
                    AddLog(Language.Get("GpuErrorLog"));
                    MascotSay(Language.Get("GpuErrorMascot"));
                }
                else if (gpuFound)
                {
                    AddLog(Language.Get("GpuNormalLog"));
                }
            }
            catch
            {
                lblGpu.Text = Language.Get("GpuError");
                isGpuValid = false;
                AddLog(Language.Get("Gpudont"));
            }

            UpdateOverallStatus();
        }

        private void CheckChipsetDriver()
        {
            try
            {
                bool found = false;

                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string name = obj["Name"]?.ToString() ?? "";

                        if (name.Contains("AMD SMBus") ||
                            name.Contains("AMD GPIO") ||
                            name.Contains("AMD PSP") ||
                            name.Contains("AMD PCI") ||
                            name.Contains("Intel SMBus") ||
                            name.Contains("Intel Management Engine") ||
                            name.Contains("Intel Chipset") ||
                            name.Contains("Intel Serial IO"))
                        {
                            found = true;
                            lblChipset.Text = name.Contains("AMD")
                                ? "✔ AMD Chipset Driver"
                                : "✔ Intel Chipset Driver";
                            break;
                        }
                    }
                }

                if (!found)
                {
                    lblChipset.Text = Language.Get("DontFoundChipset");
                }
            }
            catch
            {
                lblChipset.Text = Language.Get("Error");
            }
        }

        private void UpdateOverallStatus()
        {
            bool windowsOk = lblWindows.Text.StartsWith("✔");
            bool gpuOk = isGpuValid;
            bool chipsetOk = lblChipset.Text.StartsWith("✔");

            if (windowsOk && gpuOk && chipsetOk)
            {
                lblStatus.Text = Language.Get("SystemReady");
                lblStatus.ForeColor = Color.Black;
                SetIndicator(pnlIndicator, true);
            }
            else
            {
                lblStatus.Text = Language.Get("AttentionRequired");
                lblStatus.ForeColor = Color.Black;
                SetIndicator(pnlIndicator, false);
            }
        }

        private void PlayBackgroundMusic()
        {
            try
            {
                UnmanagedMemoryStream resourceStream = Properties.Resources.arka_fon;
                string tempFile = Path.Combine(Path.GetTempPath(), "arka_fon.wav");

                using (FileStream fileStream = new FileStream(tempFile, FileMode.Create, FileAccess.Write))
                {
                    resourceStream.CopyTo(fileStream);
                }

                audioFileReader = new AudioFileReader(tempFile);
                waveOut = new WaveOutEvent();
                waveOut.Init(audioFileReader);
                waveOut.PlaybackStopped += (s, e) =>
                {
                    if (isMusicPlaying)
                    {
                        audioFileReader.Position = 0;
                        waveOut.Play();
                    }
                };

                waveOut.Play();
                SetVolume(trackBarVolume.Value);
            }
            catch
            {
                System.Diagnostics.Debug.WriteLine(Language.Get("MusicDontRun"));
            }
        }

        private void btnMusic_Click(object sender, EventArgs e)
        {
            if (waveOut == null) return;

            if (isMusicPlaying)
            {
                waveOut.Pause();
                btnMusic.Text = Language.Get("OpenMusic");
                isMusicPlaying = false;
                MascotSay(Language.Get("MascotMusicPaused"));
            }
            else
            {
                waveOut.Play();
                btnMusic.Text = Language.Get("MuteMusic");
                isMusicPlaying = true;
                MascotSay(Language.Get("MascotMusicResumed"));
            }
        }

        private void trackBarVolume_Scroll(object sender, EventArgs e)
        {
            SetVolume(trackBarVolume.Value);
        }

        private void SetVolume(int volumePercent)
        {
            try
            {
                if (audioFileReader != null)
                {
                    audioFileReader.Volume = (float)volumePercent / 100f;
                }
            }
            catch
            {
                System.Diagnostics.Debug.WriteLine(Language.Get("DontSetVolume"));
            }
        }

        private void SetIndicator(Panel panel, bool isSuccess)
        {
            int size = Math.Min(panel.Width, panel.Height);
            if (size <= 0) size = 20;

            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(0, 0, size, size);
            panel.Region = new Region(path);

            panel.BackColor = isSuccess ? Color.Green : Color.Red;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OptimizeWindows();
        }

        private void OptimizeWindows()
        {
            if (!chkVisual.Checked && !chkPrivacy.Checked && !chkDisk.Checked &&
                !chkStartUp.Checked && !chkRam.Checked && !chkNetwork.Checked &&
                !ChkServices.Checked && !chkGaming.Checked && !chkPower.Checked)
            {
                MascotSay(Language.Get("SelectSomething"));
                return;
            }

            lstLog.Items.Clear();
            MascotSay(Language.Get("OptStarting"));

            if (chkVisual.Checked)
            {
                if (VisualEffects.Apply()) AddLog(Language.Get("VisualDone"));
                else { AddLog(Language.Get("VisualFail")); MascotSay(Language.Get("VisualFail")); return; }
            }
            if (chkPrivacy.Checked)
            {
                if (Privacy.Apply()) AddLog(Language.Get("PrivacyDone"));
                else { AddLog(Language.Get("PrivacyFail")); MascotSay(Language.Get("PrivacyFail")); return; }
            }
            if (chkDisk.Checked)
            {
                if (DiskCleaner.Apply()) AddLog(Language.Get("DiskDone"));
                else { AddLog(Language.Get("DiskFail")); MascotSay(Language.Get("DiskFail")); return; }
            }
            if (chkStartUp.Checked)
            {
                if (StartUp.Apply()) AddLog(Language.Get("StartUpDone"));
                else { AddLog(Language.Get("StartUpFail")); MascotSay(Language.Get("StartUpFail")); return; }
            }
            if (chkRam.Checked)
            {
                if (RamCleaner.Apply()) AddLog(Language.Get("RamDone"));
                else { AddLog(Language.Get("RamFail")); MascotSay(Language.Get("RamFail")); return; }
            }
            if (chkNetwork.Checked)
            {
                if (Network.Apply()) AddLog(Language.Get("NetworkDone"));
                else { AddLog(Language.Get("NetworkFail")); MascotSay(Language.Get("NetworkFail")); return; }
            }
            if (ChkServices.Checked)
            {
                if (ServicesOptimizer.Apply()) AddLog(Language.Get("ServicesDone"));
                else { AddLog(Language.Get("ServicesFail")); MascotSay(Language.Get("ServicesFail")); return; }
            }
            if (chkGaming.Checked)
            {
                if (Gaming.Apply()) AddLog(Language.Get("GamingDone"));
                else { AddLog(Language.Get("GamingFail")); MascotSay(Language.Get("GamingFail")); return; }
            }
            if (chkPower.Checked)
            {
                if (PowerPlan.Apply()) AddLog(Language.Get("PowerDone"));
                else { AddLog(Language.Get("PowerFail")); MascotSay(Language.Get("PowerFail")); return; }
            }

            MascotSay(Language.Get("OptCompleted"));
        }

        private void AddLog(string text)
        {
            lstLog.Items.Add(text);
            lstLog.TopIndex = lstLog.Items.Count - 1;
            Application.DoEvents();
        }

        private async void btnStartBenchmark_Click(object sender, EventArgs e)
        {
            btnStartBenchmark.Enabled = false;
            if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Enabled = false;

            HardwareData myHardware = HardwareInfo.GetHardware();
            lblCpuName.Text = $"CPU: {myHardware.CpuName} | {Language.Get("MotherboardLabel")}: {myHardware.MotherboardName}";

            MascotSay(Language.Get("MascotCpuBenchStart"));

            Action<int> updateTimerUI = (remaining) =>
            {
                string timerText = Language.Get("RemainingPrefix") + " " + remaining + " " + Language.Get("SecondsUnit");
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => { lblTimer.Text = timerText; }));
                }
                else
                {
                    lblTimer.Text = timerText;
                }
            };

            lblStatusTest.Text = Language.Get("SingleCoreTestStatus");
            long singleScore = await CpuBenchmark.RunSingleCoreTestAsync(remaining =>
            {
                updateTimerUI(remaining);
            });

            lblStatusTest.Text = Language.Get("MultiCoreTestStatus");
            MascotSay(Language.Get("MascotCpuBenchMulti"));

            var timerTask = Task.Run(async () =>
            {
                for (int i = 5; i >= 0; i--)
                {
                    if (this.InvokeRequired)
                    {
                        this.Invoke(new Action(() => { updateTimerUI(i); }));
                    }
                    else
                    {
                        updateTimerUI(i);
                    }
                    await Task.Delay(1000);
                }
            });

            long multiScore = await CpuBenchmark.RunMultiCoreTestAsync(remaining => { });
            await timerTask;

            lastSingleScore = singleScore;
            lastMultiScore = multiScore;

            lblSingleResult.Text = singleScore.ToString();
            lblMultiResult.Text = multiScore.ToString();

            lblStatusTest.Text = Language.Get("TestCompletedStatus");
            btnStartBenchmark.Enabled = true;
            if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Enabled = true;

            MascotSay(Language.Format("MascotCpuBenchDone", singleScore.ToString("N0"), multiScore.ToString("N0")));

            await PromptAndSaveBenchmarkAsync(myHardware, lastSingleScore, lastMultiScore, lastGpuScore);
        }

        public async void btnStartGpuBenchmark_Click(object sender, EventArgs e)
        {
            btnStartBenchmark.Enabled = false;
            if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Enabled = false;

            HardwareData myHardware = HardwareInfo.GetHardware();
            lblCpuName.Text = $"GPU: {myHardware.GpuName} | {Language.Get("MotherboardLabel")}: {myHardware.MotherboardName}";

            MascotSay(Language.Get("MascotGpuBenchStart"));

            Action<int> updateTimerUI = (remaining) =>
            {
                string timerText = Language.Get("RemainingPrefix") + " " + remaining + " " + Language.Get("SecondsUnit");
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => { lblTimer.Text = timerText; }));
                }
                else
                {
                    lblTimer.Text = timerText;
                }
            };

            lblStatusTest.Text = Language.Get("GpuTestRunningStatus");

            try
            {
                long gpuScore = await GpuBenchmark.RunGpuTestAsync(remaining =>
                {
                    updateTimerUI(remaining);
                }, 6);

                lastGpuScore = gpuScore;

                if (dynamicGpuResultLabel != null)
                {
                    dynamicGpuResultLabel.Text = $"GPU: {gpuScore:N0}";
                }

                lblStatusTest.Text = $"{Language.Get("TestCompletedStatus")} (GPU: {gpuScore:N0})";
                btnStartBenchmark.Enabled = true;
                if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Enabled = true;

                MascotSay(Language.Format("MascotGpuBenchDone", gpuScore.ToString("N0")));

                await PromptAndSaveBenchmarkAsync(myHardware, lastSingleScore, lastMultiScore, lastGpuScore);
            }
            catch (Exception ex)
            {
                lblStatusTest.Text = Language.Get("Error");
                btnStartBenchmark.Enabled = true;
                if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Enabled = true;

                MascotSay(Language.Format("MascotGpuBenchFail", ex.Message));
            }
        }

        private async Task PromptAndSaveBenchmarkAsync(HardwareData myHardware, long singleScore, long multiScore, long gpuScore)
        {
            try
            {
                string userName = Microsoft.VisualBasic.Interaction.InputBox(
                    Language.Get("EnterNamePrompt"),
                    Language.Get("RegisterTitle"),
                    Language.Get("DefaultPlayerName"));

                if (string.IsNullOrWhiteSpace(userName))
                {
                    MascotSay(Language.Get("MascotScoreSkipped"));
                    return;
                }

                MascotSay(Language.Get("MascotScoreSending"));

                ScoreModel newScore = new ScoreModel
                {
                    UserName = userName.Trim(),
                    CpuName = myHardware.CpuName,
                    MotherboardName = myHardware.MotherboardName,
                    HardwareId = myHardware.HardwareId,
                    GpuName = myHardware.GpuName,
                    RamGb = myHardware.RamGb,
                    RamType = myHardware.RamType,
                    RamSpeedMhz = myHardware.RamSpeedMhz,
                    SingleScore = singleScore,
                    MultiScore = multiScore,
                    GpuScore = gpuScore
                };

                bool isSaved = await CpuLeaderboardManager.SaveScoreAsync(newScore);

                if (isSaved)
                {
                    string successMsg = CpuLeaderboardManager.LastSaveWasUpdate
                        ? Language.Get("MascotScoreUpdated")
                        : Language.Get("MascotScoreSaved");

                    MascotSay(successMsg);
                    await LoadLeaderboardToUI();
                }
                else
                {
                    MascotSay(Language.Format("MascotScoreFail", CpuLeaderboardManager.LastErrorMessage));
                }
            }
            catch (Exception ex)
            {
                MascotSay(Language.Format("MascotScoreFail", ex.Message));
            }
        }

        private void LoadDiskHealthToUI()
        {
            listDiskHealth.Clear();
            var disks = More_Fps.Optimizers.DiskHealthChecker.GetDiskHealthList();

            foreach (var disk in disks)
            {
                listDiskHealth.AppendText($"• {Language.Get("DiskModel")}: {disk.Model}" + Environment.NewLine);
                listDiskHealth.AppendText($"  {Language.Get("DiskSize")}: {disk.Size}" + Environment.NewLine);
                listDiskHealth.AppendText($"  {Language.Get("DiskHealth")}: %{disk.HealthPercentage}" + Environment.NewLine);
                listDiskHealth.AppendText("------------------------------------" + Environment.NewLine + Environment.NewLine);
                listDiskHealth.SelectionStart = 0;
                listDiskHealth.ScrollToCaret();
            }

            MascotSay(Language.Format("MascotDiskHealthDone", disks.Count));
        }

        private void MascotSay(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(() => MascotSay(text)));
                }
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }

                return;
            }

            MascotForm mascot = activeMascot;

            if (mascot == null || mascot.IsDisposed || !mascot.IsHandleCreated)
                return;

            try
            {
                mascot.Speak(text);
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private static readonly HttpClient httpClient = new HttpClient();

        private const string DiscordWebhookUrl = "https://discord.com/api/webhooks/1580985023950229584/d4FGeLa_RBxd3zQA-hRGifFh45aeJOy2X1GKzeWEWYPM2RprcbjRJKfC3VXgXy-t9Ws2";

        private async void btnSendFeedback_Click(object sender, EventArgs e)
        {
            string message = txtFeedback.Text.Trim();

            if (string.IsNullOrEmpty(message))
            {
                MascotSay(Language.Get("FeedbackEmpty"));
                return;
            }

            try
            {
                MascotSay(Language.Get("MascotFeedbackSending"));

                if (message.Length > 1800)
                    message = message.Substring(0, 1800) + "...";

                var payload = new
                {
                    content = $"**More_Fps | Yeni Öneri / Hata Bildirimi**\n\n{message}",
                    allowed_mentions = new
                    {
                        parse = Array.Empty<string>()
                    }
                };

                string json = JsonSerializer.Serialize(payload);

                using (var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json"))
                {
                    using (var response = await httpClient.PostAsync(
                        DiscordWebhookUrl,
                        content))
                    {
                        response.EnsureSuccessStatusCode();
                    }
                }

                MascotSay(Language.Get("FeedbackSuccess"));
                txtFeedback.Clear();
            }
            catch
            {
                MascotSay(Language.Get("FeedbackError"));
            }
        }

        private void SetLanguage(string langCode, bool announceChange = true)
        {
            Language.CurrentLang = langCode;
            Properties.Settings.Default.SelectedLanguage = langCode;
            Properties.Settings.Default.Save();

            UpdateUI();
            lstLog.Items.Clear();

            btnSendFeedback.Text = Language.Get("BtnSendFeedback");
            btnHome.Text = Language.Get("BtnHome");
            btnOptimize.Text = Language.Get("BtnOptimize");
            btnAbout.Text = Language.Get("BtnAbout");
            label5.Text = Language.Get("LblFeedbackHint");
            chkNetwork.Text = Language.Get("ChkNetwork");
            chkDisk.Text = Language.Get("ChkDisk");
            chkRam.Text = Language.Get("ChkRam");
            chkGaming.Text = Language.Get("ChkGaming");
            chkPrivacy.Text = Language.Get("ChkPrivacy");
            chkVisual.Text = Language.Get("ChkVisual");
            chkPower.Text = Language.Get("ChkPower");
            ChkServices.Text = Language.Get("ChkServices");
            chkStartUp.Text = Language.Get("ChkStartUp");
            Windows.Text = Language.Get("LblWindowsVer");
            Gpu.Text = Language.Get("LblGpuDriver");
            Chipset.Text = Language.Get("LblChipsetDriver");
            RefleshBtn.Text = Language.Get("RefreshList");
            button3.Text = Language.Get("BtnCpuBenchTab");
            btnStartBenchmark.Text = Language.Get("BtnStartCpuBench");
            if (dynamicGpuBenchButton != null) dynamicGpuBenchButton.Text = Language.Get("BtnStartGpuBench");
            btnGetCpuDetails.Text = Language.Get("BtnGetCpuDetails");
            btnGetDiskDetails.Text = Language.Get("BtnGetDiskDetails");
            btnDiskAndCpu.Text = Language.Get("BtnDiskAndCpuTab");
            about.Text = Language.Get("AboutText");
            if (btnWin10Menu != null) btnWin10Menu.Text = Language.Get("BtnWin10Menu");
            if (btnWin11Menu != null) btnWin11Menu.Text = Language.Get("BtnWin11Menu");

            if (btnScan != null) btnScan.Text = Language.Get("BtnScanTab");
            if (btnStartScan != null) btnStartScan.Text = Language.Get("BtnStartScan");
            if (dynamicStopScanButton != null) dynamicStopScanButton.Text = GetStopScanButtonText();
            if (btnScanRam != null) btnScanRam.Text = Language.Get("BtnScanRam");
            if (btnAddToWhitelist != null) btnAddToWhitelist.Text = Language.Get("BtnAddWhitelist");
            if (btnWebsite != null) btnWebsite.Text = Language.Get("BtnWebsite");

            UpdateOverallStatus();
            CheckAndDisplayGpu();

            if (activeMascot != null && !activeMascot.IsDisposed)
            {
                activeMascot.RefreshMenuLanguage();
            }

            if (announceChange)
            {
                MascotSay(Language.Get("MascotLangChanged"));
            }
        }
        private void PlayAboutGifOnce()
        {
            if (studioGif == null || gifFrameCount <= 1 || gifTimer == null)
                return;

            if (pictureBox1 != null && !pictureBox1.IsDisposed)
            {
                if (pnlAbout != null && pictureBox1.Parent != pnlAbout)
                {
                    pictureBox1.Parent = pnlAbout;
                }
                pictureBox1.Visible = true;
                pictureBox1.BringToFront();
            }

            gifCurrentFrame = 0;
            gifTimer.Stop();
            gifTimer.Start();
        }

        private async void btnWin10Menu_Click(object sender, EventArgs e)
        {
            btnWin10Menu.Enabled = false;
            if (btnWin11Menu != null) btnWin11Menu.Enabled = false;

            bool success = await Task.Run(() => ContextMenuOptimizer.ApplyWin10Style(true));

            if (success)
            {
                AddLog(Language.Get("LogWin10MenuApplied"));
                MascotSay(Language.Get("MascotWin10MenuApplied"));
            }
            else
            {
                AddLog(Language.Get("LogContextMenuError"));
                MascotSay(Language.Get("MascotContextMenuError"));
            }

            btnWin10Menu.Enabled = true;
            if (btnWin11Menu != null) btnWin11Menu.Enabled = true;
        }

        private async void btnWin11Menu_Click(object sender, EventArgs e)
        {
            btnWin11Menu.Enabled = false;
            if (btnWin10Menu != null) btnWin10Menu.Enabled = false;

            bool success = await Task.Run(() => ContextMenuOptimizer.RestoreWin11Style(true));

            if (success)
            {
                AddLog(Language.Get("LogWin11MenuRestored"));
                MascotSay(Language.Get("MascotWin11MenuRestored"));
            }
            else
            {
                AddLog(Language.Get("LogContextMenuError"));
                MascotSay(Language.Get("MascotContextMenuError"));
            }

            btnWin11Menu.Enabled = true;
            if (btnWin10Menu != null) btnWin10Menu.Enabled = true;
        }
        private void btnEng_Click(object sender, EventArgs e)
        {
            SetLanguage("ENG", true);
        }

        private void btnJPN_Click(object sender, EventArgs e)
        {
            SetLanguage("JPN", true);
        }

        private void btnTR_Click(object sender, EventArgs e)
        {
            SetLanguage("TR", true);
        }

        private void UpdateUI()
        {
            btnMusic.Text = isMusicPlaying
                ? Language.Get("MuteMusic")
                : Language.Get("OpenMusic");
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            pnlHome.BringToFront();
            MascotSay(Language.Get("MascotTabHome"));
        }

        private void button3_Click(object sender, EventArgs e)
        {
            pnlAbout.BringToFront();
            MascotSay(Language.Get("MascotTabAbout"));
            PlayAboutGifOnce();
        }

        private void button3_Click_1(object sender, EventArgs e)
        {
            pnlCpu.BringToFront();
            MascotSay(Language.Get("MascotTabBench"));
        }

        private void button4_Click(object sender, EventArgs e)
        {
            pnlCpux.BringToFront();
            MascotSay(Language.Get("MascotTabHardware"));
        }

        private void btnGetCpuDetails_Click(object sender, EventArgs e)
        {
            txtCpuDetails.Text = More_Fps.Optimizers.CpuDetails.GetDetailedCpuInfo();
            MascotSay(Language.Get("MascotCpuDetailsDone"));
        }

        private void button5_Click(object sender, EventArgs e)
        {
            LoadDiskHealthToUI();
        }

        // Boş Event Handler'lar
        private void txtCpuDetails_TextChanged(object sender, EventArgs e) { }
        private void btnMusic_Click_1(object sender, EventArgs e) { }
        private void chkStartUp_CheckedChanged(object sender, EventArgs e) { }
        private void label1_Click_1(object sender, EventArgs e) { }
        private void pnlAbout_Paint(object sender, PaintEventArgs e) { }
        private void label4_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void checkBox3_CheckedChanged(object sender, EventArgs e) { }
        private void checkBox2_CheckedChanged(object sender, EventArgs e) { }
        private void checkBox1_CheckedChanged(object sender, EventArgs e) { }
        private void checkBox6_CheckedChanged(object sender, EventArgs e) { }
        private void button2_Click(object sender, EventArgs e) { }
        private void lstLog_SelectedIndexChanged(object sender, EventArgs e) { }
        private void lblStatus_Click(object sender, EventArgs e) { }
        private void toolTip2_Popup(object sender, PopupEventArgs e) { }
        private void groupBox1_Enter(object sender, EventArgs e) { }
        private void label4_Click_1(object sender, EventArgs e) { }
        private void label5_Click(object sender, EventArgs e) { }
        private void chkDisk_CheckedChanged(object sender, EventArgs e) { }
        private void pnlHome_Paint(object sender, PaintEventArgs e) { }
        private void btnOptimize_Click(object sender, EventArgs e) { }
        private void Chipset_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
        private void pnlMenu_Paint(object sender, PaintEventArgs e) { }

        private CancellationTokenSource scanCancellationTokenSource;

        private async void btnStartScan_Click(object sender, EventArgs e)
        {
            listUnsignedFiles.Items.Clear();
            btnStartScan.Enabled = false;
            if (btnScanRam != null) btnScanRam.Enabled = false;
            if (btnAddToWhitelist != null) btnAddToWhitelist.Enabled = false;
            SetStopScanButtonEnabled(true);

            scanCancellationTokenSource?.Dispose();
            scanCancellationTokenSource = new CancellationTokenSource();
            var currentCts = scanCancellationTokenSource;

            string targetPath = @"C:\";
            int lastTotalScanned = 0;

            lblCurrentScan.Text = Language.Get("ScanStarting");
            lblUnsignedCount.Text = Language.Format("UnsignedFileCountFmt", 0);
            MascotSay(Language.Get("MascotScanStart"));

            var progress = new Progress<ScanProgressModel>(report =>
            {
                if (currentCts.IsCancellationRequested)
                    return;

                lastTotalScanned = report.TotalScanned;

                lblCurrentScan.Text = Language.Format("ScanningFileFmt", report.TotalScanned, report.CurrentFile);
                lblUnsignedCount.Text = Language.Format("UnsignedFileCountFmt", report.UnsignedCount);

                if (report.UnsignedFilesBatch != null && report.UnsignedFilesBatch.Count > 0)
                {
                    listUnsignedFiles.BeginUpdate();
                    foreach (var file in report.UnsignedFilesBatch)
                    {
                        listUnsignedFiles.Items.Add(file);
                    }
                    listUnsignedFiles.EndUpdate();
                    listUnsignedFiles.TopIndex = listUnsignedFiles.Items.Count - 1;
                }
            });

            try
            {
                await SignatureScanner.StartScanAsync(targetPath, progress, currentCts.Token);

                if (currentCts.IsCancellationRequested)
                {
                    lblCurrentScan.Text = Language.Get("ScanCancelled");
                    MascotSay(Language.Get("MascotScanCancel"));
                }
                else
                {
                    lblCurrentScan.Text = Language.Format("ScanCompletedFmt", lastTotalScanned);
                    MascotSay(Language.Format("MascotScanDone", lastTotalScanned));
                }
            }
            catch (OperationCanceledException)
            {
                lblCurrentScan.Text = Language.Get("ScanCancelled");
                MascotSay(Language.Get("MascotScanCancel"));
            }
            catch (Exception ex)
            {
                lblCurrentScan.Text = Language.Format("ScanErrorFmt", ex.Message);
                MascotSay(Language.Format("ScanErrorFmt", ex.Message));
            }
            finally
            {
                SetStopScanButtonEnabled(false);
                btnStartScan.Enabled = true;
                if (btnScanRam != null) btnScanRam.Enabled = true;
                if (btnAddToWhitelist != null) btnAddToWhitelist.Enabled = true;

                if (scanCancellationTokenSource == currentCts)
                    scanCancellationTokenSource = null;

                currentCts.Dispose();
            }
        }

        public void btnStopScan_Click(object sender, EventArgs e)
        {
            if (scanCancellationTokenSource == null || scanCancellationTokenSource.IsCancellationRequested)
                return;

            SetStopScanButtonEnabled(false);
            lblCurrentScan.Text = Language.Get("ScanCancelled");
            scanCancellationTokenSource.Cancel();
        }

        private void btnScan_Click(object sender, EventArgs e)
        {
            pnlScan.BringToFront();
            MascotSay(Language.Get("MascotTabScan"));
        }

        private void btnAddToWhitelist_Click(object sender, EventArgs e)
        {
            if (listUnsignedFiles.Items.Count == 0)
            {
                MascotSay(Language.Get("MascotWhitelistEmpty"));
                return;
            }

            List<string> itemsToWhitelist = new List<string>();
            foreach (var item in listUnsignedFiles.Items)
            {
                itemsToWhitelist.Add(item.ToString());
            }

            SignatureScanner.SaveToWhitelist(itemsToWhitelist);

            int addedCount = itemsToWhitelist.Count;
            listUnsignedFiles.Items.Clear();
            lblUnsignedCount.Text = Language.Format("UnsignedFileCountFmt", 0);

            MascotSay(Language.Format("MascotWhitelistAdded", addedCount));
        }

        private string ExtractCleanFilePath(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                return string.Empty;

            string cleaned = rawText.Trim();

            // "[RAM] Süreç (PID: 1234) -> C:\Yol\dosya.exe" formatındaki " -> " ayracından sonrasını al
            int arrowIndex = cleaned.LastIndexOf(" -> ", StringComparison.Ordinal);
            if (arrowIndex >= 0)
            {
                cleaned = cleaned.Substring(arrowIndex + 4).Trim();
            }
            else
            {
                // Farklı bir ön ek varsa doğrudan sürücü harfinden ("C:\") itibaren kes
                int driveIndex = cleaned.IndexOf(":\\", StringComparison.Ordinal);
                if (driveIndex >= 1)
                {
                    cleaned = cleaned.Substring(driveIndex - 1).Trim();
                }
            }

            return cleaned.Trim('"');
        }
        private async void listUnsignedFiles_DoubleClick(object sender, EventArgs e)
        {
            if (listUnsignedFiles.SelectedItem == null)
                return;

            // "[RAM] Süreç (PID: 1234) -> C:\yol\dosya.exe" metninden sadece dosya yolunu alır
            string filePath = ExtractCleanFilePath(listUnsignedFiles.SelectedItem.ToString());

            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show($"The file could not be found on the disk:\n{filePath}", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string sha256;
                using (FileStream stream = File.OpenRead(filePath))
                using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
                {
                    byte[] hashBytes = await Task.Run(() => sha.ComputeHash(stream));
                    sha256 = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = $"https://www.virustotal.com/gui/file/{sha256}",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred while scanning the file:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnWebsite_Click(object sender, EventArgs e)
        {
            MascotSay(Language.Get("MascotWebsiteOpen"));
            OpenWebsite("https://pixelcherra.online/#benchmark");
        }

        private void OpenWebsite(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private async void btnScanRam_Click(object sender, EventArgs e)
        {
            listUnsignedFiles.Items.Clear();
            btnScanRam.Enabled = false;
            btnStartScan.Enabled = false;

            lblCurrentScan.Text = Language.Get("RamScanStarting");
            lblUnsignedCount.Text = Language.Format("UnsignedProcessCountFmt", 0);
            MascotSay(Language.Get("MascotRamScanStart"));

            var progress = new Progress<string>(status =>
            {
                lblCurrentScan.Text = status;
            });

            try
            {
                var result = await ProcessScanner.ScanRamAsync(progress);

                listUnsignedFiles.BeginUpdate();
                foreach (var item in result)
                {
                    listUnsignedFiles.Items.Add($"[{item.ProcessName}.exe | PID:{item.ProcessId}] -> {item.FilePath}");
                }
                listUnsignedFiles.EndUpdate();

                lblUnsignedCount.Text = Language.Format("UnsignedProcessCountFmt", result.Count);
                lblCurrentScan.Text = Language.Format("RamScanCompletedFmt", result.Count);
                MascotSay(Language.Format("MascotRamScanDone", result.Count));
            }
            catch (Exception ex)
            {
                lblCurrentScan.Text = Language.Format("RamScanErrorFmt", ex.Message);
                MascotSay(Language.Format("RamScanErrorFmt", ex.Message));
            }
            finally
            {
                btnScanRam.Enabled = true;
                btnStartScan.Enabled = true;
            }
        }

        private void btnWin10Menu_Click_1(object sender, EventArgs e)
        {

        }
    }
}