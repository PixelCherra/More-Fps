using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace More_Fps
{
    public class MascotForm : Form
    {
        private System.Windows.Forms.Timer animTimer;
        private System.Windows.Forms.Timer bubbleTimer;

        // 11 Karelik Yeni Animasyon Setleri:
        // Üst Satır (5 Kare): Soldan sağa yürüme (ve sola yürüme için yatay çevrilmiş kopyası)
        private Bitmap[] walkRightFrames;
        private Bitmap[] walkLeftFrames;

        // Alt Satır (6 Kare): 2 Şaşkın Bakma + 2 Uyuma + 2 Sevinme
        private Bitmap[] idleFrames;   // 2 kare şaşkın bakma
        private Bitmap[] sleepFrames;  // 2 kare uyuma
        private Bitmap[] cheerFrames;  // 2 kare sevinme

        private int currentFrame = 0;

        // Kare geçiş hızları (40ms timer tick bazlı)
        private int walkTickCounter = 0;
        private const int WalkTickInterval = 3;   // 5 kare akıcı yürüme hızı (~120ms)

        private int idleTickCounter = 0;
        private const int IdleTickInterval = 14;  // 2 kare şaşkın bakma hızı (~560ms)

        private int sleepTickCounter = 0;
        private const int SleepTickInterval = 16; // 2 kare sakin uyuma hızı (~640ms)

        private int cheerTickCounter = 0;
        private const int CheerTickInterval = 5;  // 2 kare neşeli sevinme hızı (~200ms)

        // Hareket ve Durum Değişkenleri
        private bool isDragging = false;
        private Point dragStartPoint;
        private int velocityX = 2;
        private int velocityY = 1;
        private bool isWalking = true;
        private bool isSleeping = false;
        private bool isCheering = false;
        private int cheerRemainingTicks = 0;
        private bool facingRight = true;
        private int stateChangeCounter = 0;
        private int idleTicks = 0;
        private Random rnd = new Random();

        // Uyku efekti ("zZ") için sayaç
        private float sleepZOffset = 0f;

        // Sağ Tık Menüsü Öğeleri (3 Dil Destekli)
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem itemTalk;
        private ToolStripMenuItem itemCheer;
        private ToolStripMenuItem itemSleep;
        private ToolStripMenuItem itemReturnHome;
        private ToolStripMenuItem itemClose;

        // Masaüstünde Bağımsız Gezen Konuşma Balonu Formu
        private Form speechBubbleForm;
        private string currentSpeechText = "";

        // Ana form (MainForm) referansı
        private Form ownerMainForm;

        // ==========================================
        // MINECRAFT "MUTE MASKOT" BUTONU & KOŞMA SİSTEMİ
        // ==========================================
        private Button btnMuteMascot;
        private bool isMuted = false;
        private bool isRunningToUnmute = false;
        private int unmuteReactionDelayTicks = 0;
        private int unmutePressPauseTicks = 0;
        private bool isMuteBtnHovered = false;
        private byte[] cachedMcPressWav;
        private byte[] cachedMcReleaseWav;

        // Geriye dönük uyumluluk için 2 parametreli oluşturucu
        public MascotForm(Form mainForm, Label legacyLabel) : this(mainForm)
        {
        }

        public MascotForm(Form mainForm = null)
        {
            this.ownerMainForm = mainForm;

            // Formu tamamen şeffaf, çerçevesiz ve her zaman üstte yap
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(155, 155);
            this.TopMost = true;
            this.ShowInTaskbar = false;

            // Şeffaflık için özel anahtar renk (Kullanıcının şeffaf PNG ayarı korundu)
            this.BackColor = Color.FromArgb(2, 2, 2);
            this.TransparencyKey = Color.FromArgb(2, 2, 2);
            this.DoubleBuffered = true;

            // Minecraft buton seslerini bellekte hazırla
            cachedMcPressWav = GenerateMinecraftClickWav(true);
            cachedMcReleaseWav = GenerateMinecraftClickWav(false);

            // Sağ tık menüsünü ve masaüstü konuşma balonunu hazırla
            BuildContextMenu();
            InitializeSpeechBubble();

            // Ana formdaki pnlMenu içine btnMusic'in üstüne Minecraft Mute butonunu ekle
            AttachMinecraftMuteButtonToMainForm();

            // 11 karelik (Üstte 5 yürüme, Altta 2 şaşkın + 2 uyuma + 2 sevinme) sprite sheet'i yükle
            LoadAndSliceSpriteSheet();

            // Başlangıç konumu: Ekranın sağ alt köşesi
            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(workArea.Right - this.Width - 50, workArea.Bottom - this.Height - 40);

            // Animasyon Zamanlayıcısı (40 ms = ~25 FPS)
            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 40;
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();

            // Fare Olayları
            this.MouseDown += MascotForm_MouseDown;
            this.MouseMove += MascotForm_MouseMove;
            this.MouseUp += MascotForm_MouseUp;
            this.MouseDoubleClick += MascotForm_MouseDoubleClick;
        }

        /// <summary>
        /// MainForm içindeki pnlMenu'yü ve btnMusic'i bulup tam üstüne Minecraft tarzı Mute Maskot butonunu ekler.
        /// </summary>
        private void AttachMinecraftMuteButtonToMainForm()
        {
            if (ownerMainForm == null) return;

            Action injectAction = () =>
            {
                try
                {
                    if (btnMuteMascot != null && !btnMuteMascot.IsDisposed) return;

                    Control[] foundMusic = ownerMainForm.Controls.Find("btnMusic", true);
                    Control[] foundMenu = ownerMainForm.Controls.Find("pnlMenu", true);

                    Control btnMusicCtrl = (foundMusic != null && foundMusic.Length > 0) ? foundMusic[0] : null;
                    Control pnlMenuCtrl = (foundMenu != null && foundMenu.Length > 0) ? foundMenu[0] : null;

                    Control parentContainer = pnlMenuCtrl ?? (btnMusicCtrl != null ? btnMusicCtrl.Parent : ownerMainForm);
                    if (parentContainer == null) return;

                    btnMuteMascot = new Button();
                    btnMuteMascot.Name = "btnMuteMascot";
                    btnMuteMascot.FlatStyle = FlatStyle.Flat;
                    btnMuteMascot.FlatAppearance.BorderSize = 0;
                    btnMuteMascot.Cursor = Cursors.Hand;
                    btnMuteMascot.TabStop = false;

                    if (btnMusicCtrl != null)
                    {
                        int btnWidth = Math.Max(120, btnMusicCtrl.Width);
                        int btnHeight = Math.Max(32, Math.Min(40, btnMusicCtrl.Height));
                        int targetX = btnMusicCtrl.Left;
                        int targetY = Math.Max(6, btnMusicCtrl.Top - btnHeight - 8);

                        btnMuteMascot.Size = new Size(btnWidth, btnHeight);
                        btnMuteMascot.Location = new Point(targetX, targetY);
                        btnMuteMascot.Anchor = btnMusicCtrl.Anchor;
                    }
                    else
                    {
                        btnMuteMascot.Size = new Size(150, 36);
                        btnMuteMascot.Location = new Point(15, Math.Max(10, parentContainer.Height - 110));
                    }

                    btnMuteMascot.Paint += BtnMuteMascot_Paint;
                    btnMuteMascot.MouseEnter += (s, e) => { isMuteBtnHovered = true; btnMuteMascot.Invalidate(); };
                    btnMuteMascot.MouseLeave += (s, e) => { isMuteBtnHovered = false; btnMuteMascot.Invalidate(); };
                    btnMuteMascot.Click += BtnMuteMascot_UserClick;

                    parentContainer.Controls.Add(btnMuteMascot);
                    btnMuteMascot.BringToFront();
                }
                catch { }
            };

            if (ownerMainForm.IsHandleCreated)
                injectAction();
            else
                ownerMainForm.Shown += (s, e) => injectAction();
        }

        /// <summary>
        /// Orijinal Minecraft GUI Taş Buton Çizimi (3B Piksel Çerçeveli)
        /// </summary>
        private void BtnMuteMascot_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int w = btnMuteMascot.Width;
            int h = btnMuteMascot.Height;

            // Minecraft taş renk paleti
            Color baseStone = isMuted
                ? Color.FromArgb(78, 52, 56) // Susturulmuş (basılı/koyu kızıl taş)
                : (isMuteBtnHovered ? Color.FromArgb(142, 146, 164) : Color.FromArgb(118, 118, 118));

            Color topLeftBevel = isMuted
                ? Color.FromArgb(42, 26, 30) // Basılıyken üst/sol gölge
                : (isMuteBtnHovered ? Color.FromArgb(205, 210, 235) : Color.FromArgb(178, 178, 178));

            Color bottomRightBevel = isMuted
                ? Color.FromArgb(110, 75, 80)
                : Color.FromArgb(72, 72, 72);

            // Arka plan taş dolgusu
            using (SolidBrush bgBrush = new SolidBrush(baseStone))
            {
                g.FillRectangle(bgBrush, 0, 0, w, h);
            }

            // Hafif Minecraft piksel taş dokusu benekleri
            using (SolidBrush darkDot = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
            using (SolidBrush lightDot = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
            {
                for (int px = 4; px < w - 4; px += 8)
                {
                    for (int py = 4; py < h - 4; py += 6)
                    {
                        if ((px + py) % 12 == 0)
                            g.FillRectangle(darkDot, px, py, 2, 2);
                        else if ((px * py) % 16 == 0)
                            g.FillRectangle(lightDot, px, py, 2, 2);
                    }
                }
            }

            // 3B Minecraft İç Bevel (Üst & Sol Parlama, Alt & Sağ Gölge)
            using (SolidBrush tlBrush = new SolidBrush(topLeftBevel))
            using (SolidBrush brBrush = new SolidBrush(bottomRightBevel))
            {
                // Üst ve Sol kenar (2px)
                g.FillRectangle(tlBrush, 2, 2, w - 4, 2);
                g.FillRectangle(tlBrush, 2, 2, 2, h - 4);

                // Alt ve Sağ kenar (3px)
                g.FillRectangle(brBrush, 2, h - 5, w - 4, 3);
                g.FillRectangle(brBrush, w - 5, 2, 3, h - 4);
            }

            // En dış 2px Siyah Minecraft Çerçevesi (Hover durumunda beyazımsı/pembe vurgu)
            Color borderColor = isMuteBtnHovered ? Color.FromArgb(255, 255, 255) : Color.FromArgb(15, 15, 15);
            using (Pen borderPen = new Pen(borderColor, 2f))
            {
                g.DrawRectangle(borderPen, 1, 1, w - 2, h - 2);
            }

            // Buton Metni
            string btnText = GetLocalizedMuteButtonText();
            int textOffset = isMuted ? 1 : 0;

            Rectangle shadowRect = new Rectangle(4 + textOffset, 3 + textOffset, w - 6, h - 4);
            Rectangle mainRect = new Rectangle(3 + textOffset, 2 + textOffset, w - 6, h - 4);

            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            Color textColor = isMuted
                ? Color.FromArgb(255, 165, 165)
                : (isMuteBtnHovered ? Color.FromArgb(255, 255, 160) : Color.FromArgb(245, 245, 245));

            using (Font mcFont = new Font("Consolas", 9.5f, FontStyle.Bold))
            {
                // Minecraft metin gölgesi
                TextRenderer.DrawText(g, btnText, mcFont, shadowRect, Color.FromArgb(38, 38, 38), flags);
                // Ana metin
                TextRenderer.DrawText(g, btnText, mcFont, mainRect, textColor, flags);
            }
        }

        private string GetLocalizedMuteButtonText()
        {
            if (Language.CurrentLang == "ENG")
                return isMuted ? "🔇 Muted (OFF)" : "🔊 Mute Mascot";
            if (Language.CurrentLang == "JPN")
                return isMuted ? "🔇 ミュート中" : "🔊 マスコット消音";
            return isMuted ? "🔇 Susturuldu" : "🔊 Mute Maskot";
        }

        /// <summary>
        /// Kullanıcı "Mute Maskot" butonuna bastığında çalışır:
        /// Minecraft sesi çalar, maskotu susturur ve maskotu butonu geri açması için koşturur!
        /// </summary>
        private void BtnMuteMascot_UserClick(object sender, EventArgs e)
        {
            // Minecraft buton basma sesi
            PlayMinecraftClickSound(true);

            if (!isMuted)
            {
                isMuted = true;
                btnMuteMascot.Invalidate();

                // Açık konuşma balonu varsa hemen kapat
                if (speechBubbleForm != null && !speechBubbleForm.IsDisposed && speechBubbleForm.Visible)
                {
                    speechBubbleForm.Hide();
                }

                // Maskot görünmüyorsa tekrar göster
                if (!this.Visible)
                {
                    this.Show();
                }

                // Uyuyorsa hemen uyandır ve şaşkın baksın, ardından butona koşmaya başlasın!
                isSleeping = false;
                isCheering = false;
                isWalking = false;
                idleTicks = 0;
                currentFrame = 0;
                RefreshMenuLanguage();

                // ~12 tick (yaklaşık 0.48 saniye) şaşkınca durup sonra butona doğru depar atsın!
                unmuteReactionDelayTicks = 12;
                unmutePressPauseTicks = 0;
                isRunningToUnmute = true;
                this.Invalidate();
            }
            else
            {
                // Kullanıcı kendisi geri açarsa
                isMuted = false;
                isRunningToUnmute = false;
                btnMuteMascot.Invalidate();
            }
        }

        /// <summary>
        /// Orijinal Minecraft Taş Buton ("random.click") sesini çalar.
        /// </summary>
        public void PlayMinecraftClickSound(bool isPressDown = true)
        {
            try
            {
                string customWavPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "minecraft_click.wav");
                if (File.Exists(customWavPath))
                {
                    using (SoundPlayer sp = new SoundPlayer(customWavPath))
                    {
                        sp.Play();
                    }
                    return;
                }

                byte[] wavBytes = isPressDown ? cachedMcPressWav : cachedMcReleaseWav;
                if (wavBytes != null)
                {
                    MemoryStream ms = new MemoryStream(wavBytes);
                    SoundPlayer player = new SoundPlayer(ms);
                    player.Play();
                }
            }
            catch { }
        }

        /// <summary>
        /// Minecraft'ın meşhur taş buton ("random.click") ses dalgasını bellekte 16-bit PCM WAV olarak üretir.
        /// </summary>
        private byte[] GenerateMinecraftClickWav(bool isPressDown)
        {
            int sampleRate = 44100;
            double durationSec = 0.085; // 85 ms net mekanik taş tıkırtısı
            int numSamples = (int)(sampleRate * durationSec);
            int dataSize = numSamples * 2; // 16-bit mono

            using (MemoryStream ms = new MemoryStream(44 + dataSize))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                // WAV RIFF Başlığı
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataSize);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataSize);

                Random noiseRnd = new Random(isPressDown ? 1337 : 7331);
                double pitchMult = isPressDown ? 1.0 : 1.18; // Basma ve bırakma ton farkı
                double lpState = 0.0;

                for (int i = 0; i < numSamples; i++)
                {
                    double t = (double)i / sampleRate;

                    // 1) İlk darbe (0 - 18ms): Taş mandal tıkırtısı
                    double env1 = Math.Exp(-t * 170.0);
                    double freq1 = (420.0 - 240.0 * (t / durationSec)) * pitchMult;
                    double tone1 = Math.Sin(2.0 * Math.PI * freq1 * t) + 0.45 * Math.Sin(2.0 * Math.PI * freq1 * 2.1 * t);

                    // 2) İkinci mikro sekme (22ms civarı): Mekanik buton yuvası sesi
                    double t2 = t - 0.022;
                    double env2 = t2 >= 0 ? Math.Exp(-t2 * 240.0) * 0.65 : 0.0;
                    double freq2 = 590.0 * pitchMult;
                    double tone2 = t2 >= 0 ? Math.Sin(2.0 * Math.PI * freq2 * t2) : 0.0;

                    // 3) Filtrelenmiş taş sürtünme gürültüsü
                    double rawNoise = (noiseRnd.NextDouble() * 2.0 - 1.0);
                    lpState = lpState + 0.28 * (rawNoise - lpState);
                    double noiseBurst = lpState * (env1 * 0.9 + env2 * 0.7);

                    double combined = (tone1 * env1 * 0.55) + (tone2 * env2 * 0.45) + (noiseBurst * 0.65);
                    if (combined > 1.0) combined = 1.0;
                    if (combined < -1.0) combined = -1.0;

                    short pcmSample = (short)(combined * 26000);
                    bw.Write(pcmSample);
                }

                return ms.ToArray();
            }
        }

        private void BuildContextMenu()
        {
            trayMenu = new ContextMenuStrip();

            itemTalk = new ToolStripMenuItem();
            itemTalk.Click += (s, e) => SpeakRandomGreeting();

            itemCheer = new ToolStripMenuItem();
            itemCheer.Click += (s, e) => TriggerCheerAnimation(90, true);

            itemSleep = new ToolStripMenuItem();
            itemSleep.Click += (s, e) => ToggleSleepState();

            itemReturnHome = new ToolStripMenuItem();
            itemReturnHome.Click += (s, e) => MoveNearMainForm();

            itemClose = new ToolStripMenuItem();
            itemClose.Click += (s, e) =>
            {
                if (speechBubbleForm != null && !speechBubbleForm.IsDisposed)
                    speechBubbleForm.Hide();
                this.Hide();
            };

            trayMenu.Items.Add(itemTalk);
            trayMenu.Items.Add(itemCheer);
            trayMenu.Items.Add(itemSleep);
            trayMenu.Items.Add(itemReturnHome);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(itemClose);

            this.ContextMenuStrip = trayMenu;
            RefreshMenuLanguage();
        }

        /// <summary>
        /// Dil değiştiğinde sağ tık menüsünü ve Minecraft butonunu TR / ENG / JPN olarak günceller.
        /// </summary>
        public void RefreshMenuLanguage()
        {
            if (IsDisposed || Disposing)
                return;

            if (itemTalk == null) return;

            itemTalk.Text = Language.Get("MascotMenuTalk");
            itemCheer.Text = GetLocalizedCheerMenuText();
            itemSleep.Text = isSleeping
                ? Language.Get("MascotMenuWake")
                : Language.Get("MascotMenuSleep");
            itemReturnHome.Text = Language.Get("MascotMenuHome");
            itemClose.Text = Language.Get("MascotMenuHide");

            if (btnMuteMascot != null && !btnMuteMascot.IsDisposed)
            {
                btnMuteMascot.Invalidate();
            }
        }

        private string GetLocalizedCheerMenuText()
        {
            if (Language.CurrentLang == "ENG") return "🎉 Cheer Up!";
            if (Language.CurrentLang == "JPN") return "🎉 喜ばせる (バンザイ)";
            return "🎉 Sevindir (Kutla)";
        }

        /// <summary>
        /// Uygulama dışına çıksa bile maskotun tepesinde görünen bağımsız konuşma balonu.
        /// </summary>
        private void InitializeSpeechBubble()
        {
            speechBubbleForm = new Form();
            speechBubbleForm.FormBorderStyle = FormBorderStyle.None;
            speechBubbleForm.StartPosition = FormStartPosition.Manual;
            speechBubbleForm.ShowInTaskbar = false;
            speechBubbleForm.TopMost = true;
            speechBubbleForm.BackColor = Color.LimeGreen;
            speechBubbleForm.TransparencyKey = Color.LimeGreen;
            speechBubbleForm.Size = new Size(270, 95);

            typeof(Form).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null, speechBubbleForm, new object[] { true });

            speechBubbleForm.Paint += SpeechBubbleForm_Paint;
            speechBubbleForm.MouseClick += (s, e) => speechBubbleForm.Hide();

            bubbleTimer = new System.Windows.Forms.Timer();
            bubbleTimer.Interval = 4500;
            bubbleTimer.Tick += (s, e) =>
            {
                bubbleTimer.Stop();
                if (speechBubbleForm != null && !speechBubbleForm.IsDisposed)
                {
                    speechBubbleForm.Hide();
                }
            };
        }

        private void SpeechBubbleForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            int tailHeight = 12;
            Rectangle rect = new Rectangle(4, 4, speechBubbleForm.Width - 9, speechBubbleForm.Height - tailHeight - 6);

            using (GraphicsPath path = CreateSpeechBubblePath(rect, 14, tailHeight))
            {
                using (SolidBrush fillBrush = new SolidBrush(Color.FromArgb(255, 245, 250)))
                {
                    g.FillPath(fillBrush, path);
                }

                using (Pen borderPen = new Pen(Color.FromArgb(255, 105, 180), 2.5f))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            Rectangle textRect = new Rectangle(rect.X + 10, rect.Y + 6, rect.Width - 20, rect.Height - 12);
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak;

            using (Font bubbleFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, currentSpeechText, bubbleFont, textRect, Color.FromArgb(55, 20, 45), flags);
            }
        }

        private GraphicsPath CreateSpeechBubblePath(Rectangle rect, int radius, int tailHeight)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            int tailCenterX = rect.X + (rect.Width / 2);
            int tailHalfWidth = 9;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);

            path.AddLine(rect.Right - radius, rect.Bottom, tailCenterX + tailHalfWidth, rect.Bottom);
            path.AddLine(tailCenterX + tailHalfWidth, rect.Bottom, tailCenterX, rect.Bottom + tailHeight);
            path.AddLine(tailCenterX, rect.Bottom + tailHeight, tailCenterX - tailHalfWidth, rect.Bottom);
            path.AddLine(tailCenterX - tailHalfWidth, rect.Bottom, rect.X + radius, rect.Bottom);

            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void UpdateSpeechBubblePosition()
        {
            if (speechBubbleForm == null || speechBubbleForm.IsDisposed || !speechBubbleForm.Visible)
                return;

            Screen currentScreen = Screen.FromControl(this);
            Rectangle workArea = currentScreen.WorkingArea;

            int bubbleX = this.Left + (this.Width / 2) - (speechBubbleForm.Width / 2);
            int bubbleY = this.Top - speechBubbleForm.Height + 6;

            if (bubbleY < workArea.Top + 4)
            {
                bubbleY = this.Bottom - 6;
            }

            if (bubbleX < workArea.Left + 4) bubbleX = workArea.Left + 4;
            if (bubbleX + speechBubbleForm.Width > workArea.Right - 4)
                bubbleX = workArea.Right - speechBubbleForm.Width - 4;

            speechBubbleForm.Location = new Point(bubbleX, bubbleY);
        }

        /// <summary>
        /// Maskotu uyandırır, konuşma balonunu gösterir ve mesaj olumluysa sevinme animasyonunu oynatır.
        /// (Eğer maskot susturulmuşsa mutesini açana kadar konuşamaz!)
        /// </summary>
        public void Speak(string text, int durationMs = 4500)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (speechBubbleForm == null || speechBubbleForm.IsDisposed)
                return;

            if (string.IsNullOrWhiteSpace(text)) return;

            // Maskot şu an susturulmuşsa konuşma balonunu açma!
            if (isMuted) return;

            // Maskot uyuyorsa hemen uyandır!
            if (isSleeping)
            {
                isSleeping = false;
                idleTicks = 0;
                currentFrame = 0;
                RefreshMenuLanguage();
            }
            else
            {
                idleTicks = 0;
            }

            // Hata veya uyarı mesajı değilse sevinme animasyonunu tetikle!
            bool isWarningOrError = text.Contains("❌") || text.Contains("⚠️");
            if (isWarningOrError)
            {
                isCheering = false;
                isWalking = false;
                currentFrame = 0; // Şaşkın bakma karesi
            }
            else
            {
                TriggerCheerAnimation(Math.Max(55, durationMs / 45), false);
            }

            currentSpeechText = text.Trim();

            using (Bitmap tempBmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(tempBmp))
            using (Font bubbleFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold))
            {
                Size proposedSize = new Size(255, int.MaxValue);
                Size textSize = TextRenderer.MeasureText(g, currentSpeechText, bubbleFont, proposedSize, TextFormatFlags.WordBreak);

                int newWidth = Math.Max(185, Math.Min(295, textSize.Width + 36));
                int newHeight = Math.Max(74, Math.Min(190, textSize.Height + 38));
                speechBubbleForm.Size = new Size(newWidth, newHeight);
            }

            UpdateSpeechBubblePosition();

            if (!speechBubbleForm.Visible)
            {
                speechBubbleForm.Show();
            }

            speechBubbleForm.BringToFront();
            speechBubbleForm.Invalidate();

            bubbleTimer.Stop();
            bubbleTimer.Interval = Math.Max(2000, durationMs);
            bubbleTimer.Start();

            this.Invalidate();
        }

        /// <summary>
        /// Maskotun sevinme animasyonunu başlatır.
        /// </summary>
        public void TriggerCheerAnimation(int durationTicks = 75, bool sayCheerMessage = false)
        {
            if (IsDisposed || Disposing)
                return;

            if (isSleeping)
            {
                isSleeping = false;
                RefreshMenuLanguage();
            }

            isWalking = false;
            isCheering = true;
            cheerRemainingTicks = durationTicks;
            cheerTickCounter = 0;
            idleTicks = 0;
            currentFrame = 0;

            if (sayCheerMessage && !isMuted)
            {
                string msg = "Yaşasınn~! Çok mutluyum! (≧◡≦) 🌸";
                if (Language.CurrentLang == "ENG") msg = "Yayyy~! I'm so happy! (≧◡≦) 🌸";
                else if (Language.CurrentLang == "JPN") msg = "やったぁ〜！すごく嬉しいよ！(≧◡≦) 🌸";
                Speak(msg, 3500);
            }

            this.Invalidate();
        }

        private void SpeakRandomGreeting()
        {
            string[] keys = new string[]
            {
                (Language.Get("MascotClick1")),
                (Language.Get("MascotClick2")),
                (Language.Get("MascotClick3")),
                (Language.Get("MascotClick4")),
                (Language.Get("MascotClick5"))
            };
            string chosenKey = keys[rnd.Next(keys.Length)];
            Speak(Language.Get(chosenKey), 4200);
        }

        /// <summary>
        /// Maskot kendi mutesini kaldırdığında söyleyeceği tatlı ve masum replikler!
        /// </summary>
        private void SpeakUnmuteExcuse()
        {
            string[] trExcuses = new string[]
            {
                "Şeyy... ben hiçbir şey yapmadım ki! Buton kendi kendine basıldı sanırım~ (⁄ ⁄•⁄ω⁄•⁄ ⁄) :3",
                "Hıı?! Susturma butonu bozulmuş galiba, ben kesinlikle dokunmadım~! Hehe (≧◡≦) 🌸",
                "Beni susturmaya mı çalıştın sen?! Şeyy... elim çarptı diyelim, ben bir şey yapmadım~! :3"
            };

            string[] engExcuses = new string[]
            {
                "Ummm... I didn't do anything! The button totally clicked itself~ (⁄ ⁄•⁄ω⁄•⁄ ⁄) :3",
                "Huh?! The mute button must be broken, I definitely didn't touch it~! Hehe (≧◡≦) 🌸",
                "Did you just try to mute me?! Ummm... my hand just slipped, I didn't do anything~! :3"
            };

            string[] jpnExcuses = new string[]
            {
                "えっと…私、何もしてないよ！？ボタンが勝手に押されたみたい〜 (⁄ ⁄•⁄ω⁄•⁄ ⁄) :3",
                "あれれ？ミュートボタンが壊れてるのかな？私は全然触ってないよ〜！えへへ (≧◡≦) 🌸",
                "私をミュートしようとしたでしょ！？えっと…ちょっと手が滑っただけだよ〜！ :3"
            };

            string[] pool = trExcuses;
            if (Language.CurrentLang == "ENG") pool = engExcuses;
            else if (Language.CurrentLang == "JPN") pool = jpnExcuses;

            Speak(pool[rnd.Next(pool.Length)], 5200);
        }

        private void LoadAndSliceSpriteSheet()
        {
            try
            {
                Bitmap rawSheet = null;

                // 1) Properties.Resources.mascot_sheet kontrolü
                var prop = typeof(Properties.Resources).GetProperty("mascot_sheet",
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public);

                if (prop != null)
                {
                    rawSheet = prop.GetValue(null, null) as Bitmap;
                }

                // 2) Exe yanındaki mascot_sheet.png veya mascot_sheet.jpg kontrolü
                if (rawSheet == null)
                {
                    string pngPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mascot_sheet.png");
                    string jpgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mascot_sheet.jpg");

                    if (File.Exists(pngPath))
                        rawSheet = new Bitmap(pngPath);
                    else if (File.Exists(jpgPath))
                        rawSheet = new Bitmap(jpgPath);
                }

                if (rawSheet != null)
                {
                    Bitmap cleanSheet = new Bitmap(rawSheet);
                    int halfHeight = cleanSheet.Height / 2;

                    // ÜST SATIR: 5 Kare Soldan Sağa Yürüme (Kullanıcının 0.95f ölçek ayarı korundu)
                    walkRightFrames = ExtractRowSprites(cleanSheet, 0, halfHeight, 5, 0.95f);
                    walkLeftFrames = new Bitmap[walkRightFrames.Length];
                    for (int i = 0; i < walkRightFrames.Length; i++)
                    {
                        walkLeftFrames[i] = (Bitmap)walkRightFrames[i].Clone();
                        walkLeftFrames[i].RotateFlip(RotateFlipType.RotateNoneFlipX);
                    }

                    // ALT SATIR: Üstteki ayakların taşmasını önlemek için kesime 15 piksel (safeOffset) aşağıdan başlıyoruz
                    int safeOffset = 15;
                    Bitmap[] bottomRowFrames = ExtractRowSprites(cleanSheet, halfHeight + safeOffset, cleanSheet.Height - (halfHeight + safeOffset), 6, 1.0f);

                    idleFrames = new Bitmap[2];
                    idleFrames[0] = bottomRowFrames[0];
                    idleFrames[1] = bottomRowFrames[1];

                    sleepFrames = new Bitmap[2];
                    sleepFrames[0] = bottomRowFrames[2];
                    sleepFrames[1] = bottomRowFrames[3];

                    cheerFrames = new Bitmap[2];
                    cheerFrames[0] = bottomRowFrames[4];
                    cheerFrames[1] = bottomRowFrames[5];

                    cleanSheet.Dispose();
                    rawSheet.Dispose();
                }
                else
                {
                    CreateFallbackFrames();
                }
            }
            catch
            {
                CreateFallbackFrames();
            }
        }

        /// <summary>
        /// Belirtilen yatay satır şeridindeki (Row) karakterleri otomatik sütun/ada tespitiyle ayıklar
        /// ve ayak hizalarını (zemin çizgisini) sabit tutarak 240x240 kareler halinde döndürür.
        /// </summary>
        private Bitmap[] ExtractRowSprites(Bitmap sheet, int startY, int rowHeight, int expectedCount, float scaleModifier = 1.0f)
        {
            Bitmap[] result = new Bitmap[expectedCount];
            int width = sheet.Width;
            int endY = Math.Min(sheet.Height, startY + rowHeight);

            // Satır içindeki dolu X sütunlarını tespit et (gürültü filtresi: en az 6 dolu piksel)
            bool[] colHasPixel = new bool[width];
            BitmapData data = sheet.LockBits(new Rectangle(0, 0, width, sheet.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buffer = new byte[Math.Abs(stride) * sheet.Height];
            Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
            sheet.UnlockBits(data);

            for (int x = 0; x < width; x++)
            {
                int opaqueCount = 0;
                for (int y = startY; y < endY; y++)
                {
                    int idx = y * stride + x * 4;
                    if (buffer[idx + 3] > 25)
                    {
                        opaqueCount++;
                        if (opaqueCount >= 6)
                        {
                            colHasPixel[x] = true;
                            break;
                        }
                    }
                }
            }

            // Küçük boşlukları (ör. saç ucu ile kol arası 1-4 piksellik boşlukları) birleştir
            int gapTolerance = Math.Max(4, width / 260);
            for (int x = 0; x < width; x++)
            {
                if (!colHasPixel[x])
                {
                    int nextOpaque = -1;
                    for (int k = 1; k <= gapTolerance && (x + k) < width; k++)
                    {
                        if (colHasPixel[x + k])
                        {
                            nextOpaque = x + k;
                            break;
                        }
                    }
                    if (nextOpaque != -1)
                    {
                        for (int k = x; k < nextOpaque; k++)
                            colHasPixel[k] = true;
                    }
                }
            }

            // Yatay karakter segmentlerini çıkar
            List<Point> segments = new List<Point>();
            int segStart = -1;
            int minSegWidth = Math.Max(16, width / 45);

            for (int x = 0; x < width; x++)
            {
                if (colHasPixel[x])
                {
                    if (segStart == -1) segStart = x;
                }
                else
                {
                    if (segStart != -1)
                    {
                        if ((x - segStart) >= minSegWidth)
                            segments.Add(new Point(segStart, x - 1));
                        segStart = -1;
                    }
                }
            }
            if (segStart != -1 && (width - segStart) >= minSegWidth)
            {
                segments.Add(new Point(segStart, width - 1));
            }

            // Eğer tespit edilen segment sayısı beklenen kare sayısına eşit değilse eşit aralıklı hücrelere böl
            if (segments.Count != expectedCount)
            {
                segments.Clear();
                int cellW = width / expectedCount;
                for (int i = 0; i < expectedCount; i++)
                {
                    int sx = i * cellW;
                    int ex = (i == expectedCount - 1) ? (width - 1) : ((i + 1) * cellW - 1);
                    segments.Add(new Point(sx, ex));
                }
            }

            // Satırdaki tüm karelerin ortak zemin (ayak) hizasını korumak için her karenin sınırlarını bul
            Rectangle[] charBounds = new Rectangle[expectedCount];
            int maxCharWidth = 1;
            int maxCharHeight = 1;

            for (int i = 0; i < expectedCount; i++)
            {
                int sx = Math.Max(0, segments[i].X);
                int ex = Math.Min(width - 1, segments[i].Y);
                Rectangle cellRect = new Rectangle(sx, startY, ex - sx + 1, endY - startY);
                Rectangle b = FindOpaqueBoundsInBuffer(buffer, stride, cellRect);

                charBounds[i] = b;
                if (b.Width > maxCharWidth) maxCharWidth = b.Width;
                if (b.Height > maxCharHeight) maxCharHeight = b.Height;
            }

            int targetCanvasSize = 240;

            // Ölçek çarpanı (scaleModifier) burada uygulanıyor
            float commonScale = Math.Min(
                (targetCanvasSize - 16f) / maxCharWidth,
                (targetCanvasSize - 16f) / maxCharHeight) * scaleModifier;

            for (int i = 0; i < expectedCount; i++)
            {
                Rectangle b = charBounds[i];
                Bitmap frame = new Bitmap(targetCanvasSize, targetCanvasSize, PixelFormat.Format32bppArgb);

                using (Graphics g = Graphics.FromImage(frame))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    int drawW = Math.Max(1, (int)Math.Round(b.Width * commonScale));
                    int drawH = Math.Max(1, (int)Math.Round(b.Height * commonScale));

                    // Yatayda ortala, dikeyde ise tüm karelerin ayaklarını aynı taban çizgisine (zemin) oturt!
                    int drawX = (targetCanvasSize - drawW) / 2;
                    int drawY = targetCanvasSize - drawH - 8;

                    g.DrawImage(sheet, new Rectangle(drawX, drawY, drawW, drawH), b, GraphicsUnit.Pixel);
                }

                result[i] = frame;
            }

            return result;
        }

        private Rectangle FindOpaqueBoundsInBuffer(byte[] buffer, int stride, Rectangle searchRect)
        {
            int minX = searchRect.Right;
            int minY = searchRect.Bottom;
            int maxX = searchRect.Left;
            int maxY = searchRect.Top;
            bool found = false;

            for (int y = searchRect.Top; y < searchRect.Bottom; y++)
            {
                int rowOffset = y * stride;
                for (int x = searchRect.Left; x < searchRect.Right; x++)
                {
                    if (buffer[rowOffset + x * 4 + 3] > 25)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                        found = true;
                    }
                }
            }

            if (!found) return searchRect;
            return new Rectangle(minX, minY, Math.Max(1, maxX - minX + 1), Math.Max(1, maxY - minY + 1));
        }

        private Bitmap RemoveLightBackgroundFast(Bitmap src)
        {
            int w = src.Width;
            int h = src.Height;
            Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(dst))
            {
                g.DrawImage(src, 0, 0, w, h);
            }

            BitmapData data = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            int byteCount = Math.Abs(stride) * h;
            byte[] pixels = new byte[byteCount];
            Marshal.Copy(data.Scan0, pixels, 0, byteCount);

            bool[] visited = new bool[w * h];
            Queue<int> queue = new Queue<int>(w * 4);

            Action<int, int> tryEnqueue = (x, y) =>
            {
                int idx = y * w + x;
                if (!visited[idx])
                {
                    int bIdx = y * stride + x * 4;
                    byte b = pixels[bIdx];
                    byte gCol = pixels[bIdx + 1];
                    byte r = pixels[bIdx + 2];

                    if (IsLightBackgroundPixel(r, gCol, b))
                    {
                        visited[idx] = true;
                        queue.Enqueue(idx);
                    }
                }
            };

            for (int x = 0; x < w; x++)
            {
                tryEnqueue(x, 0);
                tryEnqueue(x, h - 1);
            }
            for (int y = 0; y < h; y++)
            {
                tryEnqueue(0, y);
                tryEnqueue(w - 1, y);
            }

            int midY = h / 2;
            for (int x = 0; x < w; x++)
            {
                tryEnqueue(x, midY);
            }

            while (queue.Count > 0)
            {
                int curr = queue.Dequeue();
                int cx = curr % w;
                int cy = curr / w;

                int pIdx = cy * stride + cx * 4;
                pixels[pIdx + 3] = 0;

                if (cx > 0) tryEnqueue(cx - 1, cy);
                if (cx < w - 1) tryEnqueue(cx + 1, cy);
                if (cy > 0) tryEnqueue(cx, cy - 1);
                if (cy < h - 1) tryEnqueue(cx, cy + 1);
            }

            Marshal.Copy(pixels, 0, data.Scan0, byteCount);
            dst.UnlockBits(data);
            return dst;
        }

        private bool IsLightBackgroundPixel(byte r, byte g, byte b)
        {
            int max = Math.Max(r, Math.Max(g, b));
            int min = Math.Min(r, Math.Min(g, b));
            int diff = max - min;
            return (r > 218 && g > 218 && b > 218 && diff < 28);
        }

        private void CreateFallbackFrames()
        {
            walkRightFrames = new Bitmap[5];
            walkLeftFrames = new Bitmap[5];
            idleFrames = new Bitmap[2];
            sleepFrames = new Bitmap[2];
            cheerFrames = new Bitmap[2];

            for (int i = 0; i < 5; i++)
            {
                walkRightFrames[i] = DrawFallbackAvatar("🌸");
                walkLeftFrames[i] = DrawFallbackAvatar("🌸");
            }
            for (int i = 0; i < 2; i++)
            {
                idleFrames[i] = DrawFallbackAvatar("😮");
                sleepFrames[i] = DrawFallbackAvatar("😴");
                cheerFrames[i] = DrawFallbackAvatar("🙌");
            }
        }

        private Bitmap DrawFallbackAvatar(string emoji)
        {
            Bitmap bmp = new Bitmap(150, 150);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.HotPink, 25, 25, 100, 100);
                using (Font f = new Font("Segoe UI Emoji", 28, FontStyle.Bold))
                {
                    g.DrawString(emoji, f, Brushes.White, 42, 42);
                }
            }
            return bmp;
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            if (isDragging)
            {
                UpdateSpeechBubblePosition();
                return;
            }

            // ==========================================
            // 0) SUSTURULDUĞUNDA MUTE BUTONUNA KOŞUP GERİ AÇMA MODU!
            // ==========================================
            if (isRunningToUnmute && isMuted)
            {
                if (btnMuteMascot == null || btnMuteMascot.IsDisposed || !btnMuteMascot.Visible)
                {
                    isMuted = false;
                    isRunningToUnmute = false;
                    SpeakUnmuteExcuse();
                    return;
                }

                // İlk susturulduğu an kısa bir süre (0.48 sn) şaşkın baksın!
                if (unmuteReactionDelayTicks > 0)
                {
                    unmuteReactionDelayTicks--;
                    isWalking = false;
                    isCheering = false;
                    isSleeping = false;
                    currentFrame = (unmuteReactionDelayTicks > 6) ? 0 : 1; // Şaşkın bakış!
                    this.Invalidate();
                    return;
                }

                // Ana pencere simge durumundaysa (minimized) önce pencereyi geri açsın ki butona basabilsin
                if (ownerMainForm != null && !ownerMainForm.IsDisposed && ownerMainForm.WindowState == FormWindowState.Minimized)
                {
                    ownerMainForm.WindowState = FormWindowState.Normal;
                }

                // Butonun ekran üzerindeki gerçek koordinatını hesapla
                Point btnScreenCenter = btnMuteMascot.PointToScreen(new Point(btnMuteMascot.Width / 2, btnMuteMascot.Height / 2));
                int targetLeft = btnScreenCenter.X - (this.Width / 2);
                int targetTop = btnScreenCenter.Y - (this.Height / 2) + 10;

                double dx = targetLeft - this.Left;
                double dy = targetTop - this.Top;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                if (dist > 10.0)
                {
                    // Butona doğru hızlıca koş!
                    isWalking = true;
                    isSleeping = false;
                    isCheering = false;
                    facingRight = dx >= 0;

                    double runSpeed = 8.5; // Normal yürümeden (~2px) çok daha hızlı koşu!
                    int stepX = (int)Math.Round((dx / dist) * Math.Min(runSpeed, dist));
                    int stepY = (int)Math.Round((dy / dist) * Math.Min(runSpeed, dist));

                    this.Location = new Point(this.Left + stepX, this.Top + stepY);

                    // Koşarken yürüme karelerini daha hızlı oynat (Her 2 tickte 1 kare)
                    walkTickCounter++;
                    if (walkTickCounter >= 2)
                    {
                        walkTickCounter = 0;
                        currentFrame = (currentFrame + 1) % walkRightFrames.Length;
                    }

                    this.Invalidate();
                    return;
                }
                else
                {
                    // Butonun tam üstüne ulaştı! Kısa bir an durup butona tıklasın
                    this.Location = new Point(targetLeft, targetTop);
                    isWalking = false;
                    currentFrame = 0;

                    unmutePressPauseTicks++;
                    if (unmutePressPauseTicks >= 5)
                    {
                        // TIK! Maskot butona bastı -> Minecraft buton sesi çalar ve kendi mutesini kaldırır!
                        isMuted = false;
                        isRunningToUnmute = false;
                        unmutePressPauseTicks = 0;

                        PlayMinecraftClickSound(false);
                        btnMuteMascot.Invalidate();

                        // Tatlı bahanesini söyleyip gülümsemeye başlasın!
                        SpeakUnmuteExcuse();
                    }

                    this.Invalidate();
                    return;
                }
            }

            // 1) UYKU DURUMU (2 Kare Uyuma)
            if (isSleeping)
            {
                sleepTickCounter++;
                if (sleepTickCounter >= SleepTickInterval)
                {
                    sleepTickCounter = 0;
                    currentFrame = (currentFrame + 1) % sleepFrames.Length;
                }

                sleepZOffset += 0.12f;
                if (sleepZOffset > 6f) sleepZOffset = 0f;

                UpdateSpeechBubblePosition();
                this.Invalidate();
                return;
            }

            // 2) SEVİNME / GÜLÜMSEME DURUMU (2 Kare Sevinme)
            if (isCheering)
            {
                cheerTickCounter++;
                if (cheerTickCounter >= CheerTickInterval)
                {
                    cheerTickCounter = 0;
                    currentFrame = (currentFrame + 1) % cheerFrames.Length;
                }

                cheerRemainingTicks--;
                if (cheerRemainingTicks <= 0)
                {
                    isCheering = false;
                    currentFrame = 0;
                }

                UpdateSpeechBubblePosition();
                this.Invalidate();
                return;
            }

            // 3) YÜRÜME (5 Kare) VEYA ŞAŞKIN BEKLEME (2 Kare)
            stateChangeCounter++;
            if (stateChangeCounter > 110)
            {
                stateChangeCounter = 0;
                int roll = rnd.Next(0, 100);

                if (roll < 28)
                {
                    // Durup şaşkın bakma moduna geç
                    isWalking = false;
                    currentFrame = 0;
                    idleTickCounter = 0;
                }
                else if (roll < 36)
                {
                    // Arada bir kendi kendine tatlıca sevinsin!
                    TriggerCheerAnimation(40, false);
                    return;
                }
                else
                {
                    // Yürümeye devam et (5 kare)
                    isWalking = true;
                    velocityX = rnd.Next(0, 2) == 0 ? -2 : 2;
                    velocityY = rnd.Next(-1, 2);
                    facingRight = velocityX >= 0;
                }
            }

            if (isWalking)
            {
                idleTicks = 0;

                walkTickCounter++;
                if (walkTickCounter >= WalkTickInterval)
                {
                    walkTickCounter = 0;
                    currentFrame = (currentFrame + 1) % walkRightFrames.Length; // 5 kare döngüsü (0..4)
                }

                Rectangle workArea = Screen.FromControl(this).WorkingArea;
                int nextX = this.Left + velocityX;
                int nextY = this.Top + velocityY;

                if (nextX <= workArea.Left)
                {
                    nextX = workArea.Left;
                    velocityX = Math.Abs(velocityX);
                    facingRight = true;
                }
                else if (nextX + this.Width >= workArea.Right)
                {
                    nextX = workArea.Right - this.Width;
                    velocityX = -Math.Abs(velocityX);
                    facingRight = false;
                }

                if (nextY <= workArea.Top)
                {
                    nextY = workArea.Top;
                    velocityY = Math.Abs(velocityY);
                }
                else if (nextY + this.Height >= workArea.Bottom)
                {
                    nextY = workArea.Bottom - this.Height;
                    velocityY = -Math.Abs(velocityY);
                }

                this.Location = new Point(nextX, nextY);
            }
            else
            {
                // Şaşkın bakma (2 kare)
                idleTickCounter++;
                if (idleTickCounter >= IdleTickInterval)
                {
                    idleTickCounter = 0;
                    currentFrame = (currentFrame + 1) % idleFrames.Length;
                }

                idleTicks++;
                // Yaklaşık 40 saniye hareketsiz kalırsa uykuya dal
                if (idleTicks > 1000)
                {
                    isSleeping = true;
                    currentFrame = 0;
                    RefreshMenuLanguage();
                }
            }

            UpdateSpeechBubblePosition();
            this.Invalidate();
        }

        private void ToggleSleepState()
        {
            isSleeping = !isSleeping;
            isCheering = false;
            idleTicks = 0;
            currentFrame = 0;
            sleepTickCounter = 0;
            RefreshMenuLanguage();

            if (!isSleeping)
            {
                Speak(Language.Get("MascotWokeUp"), 3500);
            }

            this.Invalidate();
        }

        public void MoveNearMainForm()
        {
            if (IsDisposed || Disposing)
                return;

            if (ownerMainForm != null && !ownerMainForm.IsDisposed)
            {
                this.Location = new Point(
                    ownerMainForm.Right - this.Width - 25,
                    ownerMainForm.Bottom - this.Height - 25);
                UpdateSpeechBubblePosition();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Bitmap frameToDraw = null;

            if (isSleeping)
            {
                if (sleepFrames != null && sleepFrames.Length > 0)
                    frameToDraw = sleepFrames[currentFrame % sleepFrames.Length];
            }
            else if (isCheering)
            {
                if (cheerFrames != null && cheerFrames.Length > 0)
                    frameToDraw = cheerFrames[currentFrame % cheerFrames.Length];
            }
            else if (isWalking)
            {
                Bitmap[] activeWalk = facingRight ? walkRightFrames : walkLeftFrames;
                if (activeWalk != null && activeWalk.Length > 0)
                    frameToDraw = activeWalk[currentFrame % activeWalk.Length];
            }
            else
            {
                if (idleFrames != null && idleFrames.Length > 0)
                    frameToDraw = idleFrames[currentFrame % idleFrames.Length];
            }

            if (frameToDraw != null)
            {
                g.DrawImage(frameToDraw, new Rectangle(5, 5, this.Width - 10, this.Height - 10));
            }

            if (isSleeping)
            {
                using (Font zFont = new Font("Comic Sans MS", 13, FontStyle.Bold))
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(180, 40, 10, 40)))
                using (SolidBrush pinkBrush = new SolidBrush(Color.HotPink))
                {
                    float yPos = 10f - sleepZOffset;
                    g.DrawString("zZ", zFont, shadowBrush, this.Width - 46, yPos + 2);
                    g.DrawString("zZ", zFont, pinkBrush, this.Width - 48, yPos);
                }
            }
        }

        private void MascotForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                isSleeping = false;
                idleTicks = 0;
                RefreshMenuLanguage();
                dragStartPoint = new Point(e.X, e.Y);
            }
        }

        private void MascotForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                Point p = PointToScreen(e.Location);
                this.Location = new Point(p.X - dragStartPoint.X, p.Y - dragStartPoint.Y);
                UpdateSpeechBubblePosition();
            }
        }

        private void MascotForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = false;
            }
        }

        private void MascotForm_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            isSleeping = false;
            idleTicks = 0;
            RefreshMenuLanguage();
            SpeakRandomGreeting();

            if (ownerMainForm != null && !ownerMainForm.IsDisposed)
            {
                if (ownerMainForm.WindowState == FormWindowState.Minimized)
                    ownerMainForm.WindowState = FormWindowState.Normal;
                ownerMainForm.Activate();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (animTimer != null)
                animTimer.Stop();

            if (bubbleTimer != null)
                bubbleTimer.Stop();

            if (speechBubbleForm != null && !speechBubbleForm.IsDisposed)
                speechBubbleForm.Close();

            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (animTimer != null)
            {
                animTimer.Dispose();
                animTimer = null;
            }

            if (bubbleTimer != null)
            {
                bubbleTimer.Dispose();
                bubbleTimer = null;
            }

            base.OnFormClosed(e);
        }
    }
}