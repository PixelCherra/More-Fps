using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace More_Fps
{
    public class MascotForm : Form
    {
        private readonly Form ownerForm;
        private readonly Random rng = new Random();

        // Sprite sheet: 3 satır x 8 sütun
        private const int SheetRows = 3;
        private const int SheetCols = 8;
        private const int RenderSize = 150;

        private Bitmap[] walkFramesRight;
        private Bitmap[] walkFramesLeft;
        private Bitmap[] surpriseFrames; // 3. satır 1-2. kare
        private Bitmap[] sleepFrames;    // 3. satır 3-4. kare
        private Bitmap[] smileFrames;    // 3. satır 5-6. kare

        // Zamanlayıcılar
        private System.Windows.Forms.Timer moveTimer;
        private System.Windows.Forms.Timer animTimer;
        private System.Windows.Forms.Timer bubbleTimer;

        // Hareket ve durum bayrakları
        private int targetX;
        private int targetY;
        private bool hasTarget = false;
        private bool facingLeft = false;
        private int idlePauseTicks = 0;

        private bool isDragging = false;
        private Point dragStartMouse;
        private Point dragStartForm;
        private Point lastMousePos;
        private DateTime lastMouseTime = DateTime.UtcNow;
        private double dragVelocityScore = 0;
        private bool didDragMove = false;

        // Özel animasyon durumları
        private bool isSurprised = false;
        private int surpriseFrameIndex = 0;
        private int surpriseCompletedCycles = 0;
        private const int MaxSurpriseCycles = 2; // Üst üste toplamda maksimum 2 kez oynar

        private bool isSleeping = false;
        private DateTime lastActiveTime = DateTime.UtcNow;
        private const double SleepAfterSeconds = 60.0; // Kendi kendine yürürken ~1 dk sonra uyuma

        private bool isDizzy = false;
        private int dizzyTicksRemaining = 0;
        private float starAngle = 0f;

        private int smileTicksRemaining = 0;
        private int animTickCounter = 0;
        private int walkFrameIndex = 0;
        private int subFrameIndex = 0;

        // Konuşma balonu
        private SpeakBubbleForm speechBubble;
        private ContextMenuStrip mascotMenu;
        private ToolStripMenuItem itemTalk;
        private ToolStripMenuItem itemCheer;
        private ToolStripMenuItem itemSleep;
        private ToolStripMenuItem itemReturnHome;
        private ToolStripMenuItem itemClose;

        private void BuildContextMenu()
        {
            mascotMenu = new ContextMenuStrip();

            itemTalk = new ToolStripMenuItem();
            itemTalk.Click += (s, e) =>
            {
                WakeUp(withSurprise: false);
                MascotForm_DoubleClick(this, EventArgs.Empty);
            };

            itemCheer = new ToolStripMenuItem();
            itemCheer.Click += (s, e) =>
            {
                WakeUp(withSurprise: false);
                isSurprised = false;
                smileTicksRemaining = 26;
                subFrameIndex = 0;
                Invalidate();

                string msg = GetLocalizedText(
                    "MascotCheerMsg",
                    "Harika gidiyorsun! Sistemin daha da hızlanacak!",
                    "You are doing great! Your system is getting even faster!",
                    "いい調子だよ！システムがもっと速くなるね！");
                Speak(msg);
            };

            itemSleep = new ToolStripMenuItem();
            itemSleep.Click += (s, e) =>
            {
                if (isSleeping)
                {
                    WakeUp(withSurprise: false);
                    smileTicksRemaining = 14;
                }
                else
                {
                    isSleeping = true;
                    isSurprised = false;
                    hasTarget = false;
                    subFrameIndex = 0;
                    Invalidate();
                }
                RefreshMenuLanguage();
            };

            itemReturnHome = new ToolStripMenuItem();
            itemReturnHome.Click += (s, e) =>
            {
                WakeUp(withSurprise: false);
                hasTarget = false;
                PlaceInitialPosition();
                UpdateBubblePosition();
                Invalidate();
            };

            itemClose = new ToolStripMenuItem();
            itemClose.Click += (s, e) =>
            {
                if (speechBubble != null && !speechBubble.IsDisposed)
                {
                    speechBubble.Hide();
                }
                Hide();
            };

            mascotMenu.Items.AddRange(new ToolStripItem[]
            {
                itemTalk,
                itemCheer,
                itemSleep,
                new ToolStripSeparator(),
                itemReturnHome,
                itemClose
            });

            ContextMenuStrip = mascotMenu;
            RefreshMenuLanguage();
        }

        public void RefreshMenuLanguage()
        {
            if (mascotMenu == null || IsDisposed)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(RefreshMenuLanguage));
                }
                catch { }
                return;
            }

            if (itemTalk != null)
                itemTalk.Text = GetLocalizedText("MascotMenuTalk", "Konuş", "Talk", "話す");

            if (itemCheer != null)
                itemCheer.Text = GetLocalizedText("MascotMenuCheer", "Sevindir", "Cheer", "応援する");

            if (itemSleep != null)
            {
                itemSleep.Text = isSleeping
                    ? GetLocalizedText("MascotMenuWake", "Uyandır", "Wake Up", "起こす")
                    : GetLocalizedText("MascotMenuSleep", "Uyut", "Sleep", "寝かせる");
            }

            if (itemReturnHome != null)
                itemReturnHome.Text = GetLocalizedText("MascotMenuReturn", "Ana Ekrana Dön", "Return Home", "ホームに戻る");

            if (itemClose != null)
                itemClose.Text = GetLocalizedText("MascotMenuClose", "Gizle", "Hide", "非表示");
        }

        public MascotForm(Form owner)
        {
            ownerForm = owner;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(RenderSize, RenderSize + 24);
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;

            LoadSpriteSheet();
            PlaceInitialPosition();
            BuildContextMenu();

            speechBubble = new SpeakBubbleForm();

            moveTimer = new System.Windows.Forms.Timer { Interval = 30 };
            moveTimer.Tick += MoveTimer_Tick;
            moveTimer.Start();

            animTimer = new System.Windows.Forms.Timer { Interval = 110 };
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();

            bubbleTimer = new System.Windows.Forms.Timer { Interval = 4200 };
            bubbleTimer.Tick += BubbleTimer_Tick;

            MouseDown += MascotForm_MouseDown;
            MouseMove += MascotForm_MouseMove;
            MouseUp += MascotForm_MouseUp;
            DoubleClick += MascotForm_DoubleClick;
            LocationChanged += (s, e) => UpdateBubblePosition();

            if (ownerForm != null)
            {
                ownerForm.FormClosed += OwnerForm_FormClosed;
            }
        }

        private void OwnerForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (!IsDisposed)
            {
                Close();
            }
        }

        private void PlaceInitialPosition()
        {
            Rectangle workArea = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.WorkingArea
                : new Rectangle(0, 0, 1280, 720);

            int startX = workArea.Right - Width - 40;
            int startY = workArea.Bottom - Height;

            if (ownerForm != null && !ownerForm.IsDisposed)
            {
                startX = Math.Max(workArea.Left + 10, Math.Min(workArea.Right - Width - 10, ownerForm.Right - Width - 20));
                startY = workArea.Bottom - Height;
            }

            Location = new Point(startX, startY);
            targetX = startX;
            targetY = startY;
        }

        private void LoadSpriteSheet()
        {
            Bitmap rawSheet = FindSpriteSheetBitmap();
            if (rawSheet == null)
            {
                // Yedek boş kare oluştur (çökmeyi önler)
                Bitmap fallback = new Bitmap(RenderSize, RenderSize);
                walkFramesRight = new[] { fallback };
                walkFramesLeft = new[] { (Bitmap)fallback.Clone() };
                surpriseFrames = new[] { (Bitmap)fallback.Clone(), (Bitmap)fallback.Clone() };
                sleepFrames = new[] { (Bitmap)fallback.Clone(), (Bitmap)fallback.Clone() };
                smileFrames = new[] { (Bitmap)fallback.Clone(), (Bitmap)fallback.Clone() };
                return;
            }

            using (rawSheet)
            {
                Bitmap cleanSheet = EnsureCleanAlpha(rawSheet);
                using (cleanSheet)
                {
                    int cellW = cleanSheet.Width / SheetCols;
                    int cellH = cleanSheet.Height / SheetRows;

                    // 1. ve 2. Satır (Satır 0 ve 1, her biri 8 kare = toplam 16 yürüme karesi)
                    var rightList = new List<Bitmap>(16);
                    var leftList = new List<Bitmap>(16);

                    for (int r = 0; r < 2; r++)
                    {
                        for (int c = 0; c < SheetCols; c++)
                        {
                            Bitmap frameRight = ExtractScaledFrame(cleanSheet, c, r, cellW, cellH);
                            Bitmap frameLeft = (Bitmap)frameRight.Clone();
                            frameLeft.RotateFlip(RotateFlipType.RotateNoneFlipX);

                            rightList.Add(frameRight);
                            leftList.Add(frameLeft);
                        }
                    }

                    walkFramesRight = rightList.ToArray();
                    walkFramesLeft = leftList.ToArray();

                    // 3. Satır (index 2):
                    // 1 ve 2. kare -> Şaşırma (col 0, 1)
                    surpriseFrames = new[]
                    {
                        ExtractScaledFrame(cleanSheet, 0, 2, cellW, cellH),
                        ExtractScaledFrame(cleanSheet, 1, 2, cellW, cellH)
                    };

                    // 3 ve 4. kare -> Uyuma (col 2, 3)
                    sleepFrames = new[]
                    {
                        ExtractScaledFrame(cleanSheet, 2, 2, cellW, cellH),
                        ExtractScaledFrame(cleanSheet, 3, 2, cellW, cellH)
                    };

                    // 5 ve 6. kare -> Gülümseme (col 4, 5)
                    smileFrames = new[]
                    {
                        ExtractScaledFrame(cleanSheet, 4, 2, cellW, cellH),
                        ExtractScaledFrame(cleanSheet, 5, 2, cellW, cellH)
                    };
                }
            }
        }

        private Bitmap FindSpriteSheetBitmap()
        {
            // 1. Properties.Resources içinde "anime" veya sprite sheet kaynağını ara
            try
            {
                PropertyInfo[] props = typeof(Properties.Resources).GetProperties(
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

                Bitmap fallbackResource = null;
                foreach (PropertyInfo prop in props)
                {
                    if (typeof(Bitmap).IsAssignableFrom(prop.PropertyType))
                    {
                        Bitmap bmp = prop.GetValue(null, null) as Bitmap;
                        if (bmp != null)
                        {
                            string name = prop.Name.ToLowerInvariant();
                            if (name.Contains("anime") || name.Contains("mascot") || name.Contains("sprite"))
                            {
                                return new Bitmap(bmp);
                            }
                            if (bmp.Width > bmp.Height * 2)
                            {
                                fallbackResource = new Bitmap(bmp);
                            }
                        }
                    }
                }

                if (fallbackResource != null)
                    return fallbackResource;
            }
            catch { }

            // 2. Exe klasöründe veya Assets altında anime.png ara
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidatePaths =
            {
                Path.Combine(baseDir, "anime.png"),
                Path.Combine(baseDir, "Assets", "anime.png"),
                Path.Combine(baseDir, "Resources", "anime.png")
            };

            foreach (string path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    return new Bitmap(path);
                }
            }

            return null;
        }

        private Bitmap EnsureCleanAlpha(Bitmap source)
        {
            Bitmap bmp = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }

            // Eğer görsel şeffaf değil de düz beyaz arka planla kaydedildiyse dış beyazlığı temizle
            Color corner = bmp.GetPixel(0, 0);
            if (corner.A == 255 && corner.R > 245 && corner.G > 245 && corner.B > 245)
            {
                bool[,] visited = new bool[bmp.Width, bmp.Height];
                Queue<Point> queue = new Queue<Point>();
                queue.Enqueue(new Point(0, 0));
                queue.Enqueue(new Point(bmp.Width - 1, 0));
                queue.Enqueue(new Point(0, bmp.Height - 1));
                queue.Enqueue(new Point(bmp.Width - 1, bmp.Height - 1));

                while (queue.Count > 0)
                {
                    Point p = queue.Dequeue();
                    if (p.X < 0 || p.Y < 0 || p.X >= bmp.Width || p.Y >= bmp.Height)
                        continue;
                    if (visited[p.X, p.Y])
                        continue;

                    visited[p.X, p.Y] = true;
                    Color c = bmp.GetPixel(p.X, p.Y);
                    if (c.R > 240 && c.G > 240 && c.B > 240)
                    {
                        bmp.SetPixel(p.X, p.Y, Color.Transparent);
                        queue.Enqueue(new Point(p.X + 1, p.Y));
                        queue.Enqueue(new Point(p.X - 1, p.Y));
                        queue.Enqueue(new Point(p.X, p.Y + 1));
                        queue.Enqueue(new Point(p.X, p.Y - 1));
                    }
                }
            }

            return bmp;
        }

        private Bitmap ExtractScaledFrame(Bitmap sheet, int col, int row, int cellW, int cellH)
        {
            Bitmap dest = new Bitmap(RenderSize, RenderSize, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(dest))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                Rectangle srcRect = new Rectangle(col * cellW, row * cellH, cellW, cellH);

                // En-boy oranını koruyarak RenderSize içine alt-orta hizalı yerleştir
                float scale = Math.Min((float)RenderSize / cellW, (float)RenderSize / cellH);
                int drawW = (int)(cellW * scale);
                int drawH = (int)(cellH * scale);
                int drawX = (RenderSize - drawW) / 2;
                int drawY = RenderSize - drawH;

                g.DrawImage(sheet, new Rectangle(drawX, drawY, drawW, drawH), srcRect, GraphicsUnit.Pixel);
            }
            return dest;
        }

        // Şaşırma animasyonunu başlatır (üst üste en fazla MaxSurpriseCycles = 2 kez oynar)
        private void TriggerSurprise()
        {
            isSleeping = false;
            lastActiveTime = DateTime.UtcNow;
            isSurprised = true;
            surpriseFrameIndex = 0;
            surpriseCompletedCycles = 0;
            Invalidate();
        }

        private void WakeUp(bool withSurprise = false)
        {
            bool wasSleeping = isSleeping;
            isSleeping = false;
            lastActiveTime = DateTime.UtcNow;

            if (wasSleeping && withSurprise)
            {
                TriggerSurprise();
            }
        }

        private void MoveTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            // Sürüklenirken veya başı dönerken otomatik yürüme durur
            if (isDragging)
                return;

            if (isDizzy)
            {
                dizzyTicksRemaining--;
                starAngle += 0.25f;
                if (dizzyTicksRemaining <= 0)
                {
                    isDizzy = false;
                    smileTicksRemaining = 12;
                }
                Invalidate();
                return;
            }

            // Şaşırıyorsa yerinden kıpırdamadan animasyonu tamamlar
            if (isSurprised)
                return;

            // Kendi kendine yürürken ~1 dakika (60 sn) geçtiyse uyuma moduna geç
            if (!isSleeping && (DateTime.UtcNow - lastActiveTime).TotalSeconds >= SleepAfterSeconds)
            {
                isSleeping = true;
                hasTarget = false;
                subFrameIndex = 0;
                Invalidate();
                return;
            }

            if (isSleeping)
                return;

            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            int groundY = workArea.Bottom - Height;

            // Yeni hedef seç
            if (!hasTarget)
            {
                if (idlePauseTicks > 0)
                {
                    idlePauseTicks--;
                    return;
                }

                int minX = workArea.Left + 20;
                int maxX = Math.Max(minX + 40, workArea.Right - Width - 20);
                targetX = rng.Next(minX, maxX);
                targetY = groundY;
                hasTarget = true;

                // Yürüyüş başlar başlamaz beklemeden ilk hareket karesine geç
                if (walkFramesRight != null && walkFramesRight.Length > 1)
                {
                    walkFrameIndex = 1;
                }
            }

            int dx = targetX - Left;
            int dy = targetY - Top;

            if (Math.Abs(dx) <= 3 && Math.Abs(dy) <= 3)
            {
                Location = new Point(targetX, targetY);
                hasTarget = false;
                idlePauseTicks = rng.Next(45, 110); // Kısa duraklama (~1.5 - 3 sn)
                Invalidate();
                return;
            }

            int stepX = Math.Sign(dx) * Math.Min(2, Math.Abs(dx));
            int stepY = Math.Sign(dy) * Math.Min(3, Math.Abs(dy));

            if (stepX < 0) facingLeft = true;
            else if (stepX > 0) facingLeft = false;

            Left += stepX;
            Top += stepY;
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            animTickCounter++;

            if (smileTicksRemaining > 0)
            {
                smileTicksRemaining--;
            }

            // 1. Şaşırma animasyonu: En fazla 2 döngü (MaxSurpriseCycles) oynar ve durur
            if (isSurprised)
            {
                if (animTickCounter % 2 == 0)
                {
                    surpriseFrameIndex++;
                    if (surpriseFrameIndex >= surpriseFrames.Length)
                    {
                        surpriseFrameIndex = 0;
                        surpriseCompletedCycles++;

                        if (surpriseCompletedCycles >= MaxSurpriseCycles)
                        {
                            isSurprised = false;
                            smileTicksRemaining = 10;
                        }
                    }
                }
                Invalidate();
                return;
            }

            // 2. Uyuma animasyonu: Yavaş nefes alma ritmi
            if (isSleeping)
            {
                if (animTickCounter % 5 == 0)
                {
                    subFrameIndex = (subFrameIndex + 1) % sleepFrames.Length;
                }
                Invalidate();
                return;
            }

            bool isWalking = hasTarget && !isDragging && !isDizzy;

            // 3. Yürüme animasyonu (16 kare) — hareket halindeyken gülümsemeyi beklemeden anında oynar
            if (isWalking)
            {
                walkFrameIndex = (walkFrameIndex + 1) % walkFramesRight.Length;
            }
            else
            {
                walkFrameIndex = 0;

                // Dururken gülümseme / konuşma animasyonu
                bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;
                if ((smileTicksRemaining > 0 || isBubbleOpen) && animTickCounter % 3 == 0)
                {
                    subFrameIndex = (subFrameIndex + 1) % smileFrames.Length;
                }
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Bitmap frameToDraw = GetCurrentFrame();
            if (frameToDraw != null)
            {
                int offsetX = 0;
                if (isDizzy)
                {
                    offsetX = (int)(Math.Sin(starAngle * 2.0) * 5);
                }

                g.DrawImage(frameToDraw, offsetX, 24, RenderSize, RenderSize);
            }

            // Uyurken kafa üstünde hafif Zzz göstergesi
            if (isSleeping)
            {
                using (Font zFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (Brush zBrush = new SolidBrush(Color.FromArgb(235, 220, 245)))
                {
                    float bob = (subFrameIndex == 0) ? 0f : -3f;
                    g.DrawString("Zzz", zFont, zBrush, (RenderSize / 2f) + 18f, 12f + bob);
                }
            }

            // Başı dönerken kafa üstünde dönen yıldızlar
            if (isDizzy)
            {
                DrawDizzyStars(g);
            }
        }

        private Bitmap GetCurrentFrame()
        {
            if (isSurprised && surpriseFrames != null && surpriseFrames.Length > 0)
                return surpriseFrames[surpriseFrameIndex % surpriseFrames.Length];

            if (isSleeping && sleepFrames != null && sleepFrames.Length > 0)
                return sleepFrames[subFrameIndex % sleepFrames.Length];

            // Karakter hareket halindeyse gülümseme süresini beklemeden doğrudan yürüme karesini çiz
            bool isWalking = hasTarget && !isDragging && !isDizzy;
            if (isWalking)
            {
                Bitmap[] activeWalkSet = facingLeft ? walkFramesLeft : walkFramesRight;
                if (activeWalkSet != null && activeWalkSet.Length > 0)
                    return activeWalkSet[walkFrameIndex % activeWalkSet.Length];
            }

            bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;
            if ((smileTicksRemaining > 0 || isBubbleOpen) && smileFrames != null && smileFrames.Length > 0)
                return smileFrames[subFrameIndex % smileFrames.Length];

            Bitmap[] walkSet = facingLeft ? walkFramesLeft : walkFramesRight;
            if (walkSet != null && walkSet.Length > 0)
                return walkSet[walkFrameIndex % walkSet.Length];

            return null;
        }

        private void DrawDizzyStars(Graphics g)
        {
            float centerX = RenderSize / 2f;
            float centerY = 18f;
            float radiusX = 28f;
            float radiusY = 7f;

            using (Brush starBrush = new SolidBrush(Color.Gold))
            using (Pen starOutline = new Pen(Color.FromArgb(120, 80, 0), 1f))
            {
                for (int i = 0; i < 3; i++)
                {
                    double angle = starAngle + (i * (Math.PI * 2.0 / 3.0));
                    float sx = centerX + (float)(Math.Cos(angle) * radiusX);
                    float sy = centerY + (float)(Math.Sin(angle) * radiusY);

                    PointF[] starPts = CreateStarPolygon(sx, sy, 6f, 2.8f);
                    g.FillPolygon(starBrush, starPts);
                    g.DrawPolygon(starOutline, starPts);
                }
            }
        }

        private PointF[] CreateStarPolygon(float cx, float cy, float outerR, float innerR)
        {
            PointF[] pts = new PointF[10];
            double angle = -Math.PI / 2.0;
            double step = Math.PI / 5.0;

            for (int i = 0; i < 10; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                pts[i] = new PointF(cx + (float)(Math.Cos(angle) * r), cy + (float)(Math.Sin(angle) * r));
                angle += step;
            }
            return pts;
        }

        // Fare Etkileşimleri
        private void MascotForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            isDragging = true;
            didDragMove = false;
            dragStartMouse = Cursor.Position;
            dragStartForm = Location;
            lastMousePos = dragStartMouse;
            lastMouseTime = DateTime.UtcNow;
            dragVelocityScore = 0;

            // Uyuyorsa uyanır ve en fazla 2 kez şaşırır
            if (isSleeping)
            {
                WakeUp(withSurprise: true);
            }
            else
            {
                lastActiveTime = DateTime.UtcNow;
            }
        }

        private void MascotForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging)
                return;

            Point currentMouse = Cursor.Position;
            int dx = currentMouse.X - dragStartMouse.X;
            int dy = currentMouse.Y - dragStartMouse.Y;

            if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
            {
                didDragMove = true;
            }

            Location = new Point(dragStartForm.X + dx, dragStartForm.Y + dy);

            // Hızlı sürükleme / sallama tespiti
            DateTime now = DateTime.UtcNow;
            double dt = (now - lastMouseTime).TotalSeconds;
            if (dt > 0.005)
            {
                double moveX = currentMouse.X - lastMousePos.X;
                double moveY = currentMouse.Y - lastMousePos.Y;
                double dist = Math.Sqrt(moveX * moveX + moveY * moveY);
                double speed = dist / dt;

                if (speed > 1800)
                {
                    dragVelocityScore += 1.0;
                }
                else
                {
                    dragVelocityScore = Math.Max(0, dragVelocityScore - 0.3);
                }

                if (dragVelocityScore >= 6.0 && !isDizzy)
                {
                    isDizzy = true;
                    isSurprised = false;
                    dizzyTicksRemaining = 95; // ~2.8 sn baş dönmesi
                    dragVelocityScore = 0;
                    TriggerDizzySpeech();
                }

                lastMousePos = currentMouse;
                lastMouseTime = now;
            }
        }

        private void MascotForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (!isDragging)
                return;

            isDragging = false;
            lastActiveTime = DateTime.UtcNow;

            // Sürüklenmediyse (tek tıklama ise) gülümse veya hafif tepki ver
            if (!didDragMove && !isDizzy && !isSurprised)
            {
                smileTicksRemaining = 14;
            }
        }

        private void MascotForm_DoubleClick(object sender, EventArgs e)
        {
            WakeUp(withSurprise: false);
            TriggerSurprise(); // Maksimum 2 kez şaşırır, ardından gülümser

            int idx = rng.Next(1, 5);
            string msg = idx switch
            {
                1 => GetLocalizedText("MascotClick1", "Merhaba! Sistemini hızlandırmaya hazırım.", "Hello! Ready to boost your system.", "こんにちは！システムを最適化する準備ができています。"),
                2 => GetLocalizedText("MascotClick2", "FPS değerlerini takip ediyorum!", "Keeping an eye on your FPS!", "FPS値をしっかりチェックしています！"),
                3 => GetLocalizedText("MascotClick3", "Bir şeye ihtiyacın olursa buradayım.", "I am right here if you need anything.", "何か必要なときはいつでも声をかけてね。"),
                _ => GetLocalizedText("MascotClick4", "Hadi sistemini biraz daha akıcı yapalım!", "Let's make your PC run even smoother!", "PCをもっとサクサク動くようにしましょう！")
            };

            Speak(msg);
        }

        private void TriggerDizzySpeech()
        {
            int idx = rng.Next(1, 5);
            string msg = idx switch
            {
                1 => GetLocalizedText("MascotDizzy1", "Yavaş ol, başım dönüyor!", "Slow down, I am getting dizzy!", "ゆっくりして、目が回っちゃう！"),
                2 => GetLocalizedText("MascotDizzy2", "Dünya etrafımda dönüyor...", "The whole screen is spinning...", "画面がぐるぐる回ってるよ…"),
                3 => GetLocalizedText("MascotDizzy3", "Beni bu kadar hızlı sallama!", "Do not shake me so fast!", "そんなに速く揺らさないで！"),
                _ => GetLocalizedText("MascotDizzy4", "Bir saniye, dengemi toplamam lazım...", "Hold on, I need a moment to recover...", "ちょっと待って、バランスを整えないと…")
            };

            Speak(msg);
        }

        private string GetLocalizedText(string key, string fallbackTr, string fallbackEn, string fallbackJa)
        {
            try
            {
                string val = Language.Get(key);
                if (!string.IsNullOrWhiteSpace(val) && !string.Equals(val, key, StringComparison.OrdinalIgnoreCase))
                    return val;
            }
            catch { }

            string lang = "ENG";
            try
            {
                lang = Properties.Settings.Default.SelectedLanguage ?? "ENG";
            }
            catch { }

            if (lang == "TR") return fallbackTr;
            if (lang == "JPN") return fallbackJa;
            return fallbackEn;
        }

        public void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(() => Speak(text)));
                }
                catch { }
                return;
            }

            WakeUp(withSurprise: false);
            smileTicksRemaining = 24;

            if (speechBubble == null || speechBubble.IsDisposed)
            {
                speechBubble = new SpeakBubbleForm();
            }

            // Sıçramayı önlemek için görünür yapmadan önce konumlandır
            speechBubble.SetText(text);
            UpdateBubblePosition();

            if (!speechBubble.Visible)
            {
                speechBubble.Show(this);
            }

            UpdateBubblePosition();

            bubbleTimer.Stop();
            bubbleTimer.Start();
        }

        private void BubbleTimer_Tick(object sender, EventArgs e)
        {
            bubbleTimer.Stop();
            if (speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible)
            {
                speechBubble.Hide();
            }
        }

        private void UpdateBubblePosition()
        {
            if (speechBubble == null || speechBubble.IsDisposed || IsDisposed)
                return;

            Rectangle screenBounds = Screen.FromControl(this).WorkingArea;

            // Kafa üstü sabit merkez noktası (animasyon karelerine göre oynamaz)
            int headCenterX = Left + (Width / 2);
            int headTopY = Top + 20;

            int bubbleX = headCenterX - (speechBubble.Width / 2);
            int bubbleY = headTopY - speechBubble.Height - 6;

            bubbleX = Math.Max(screenBounds.Left + 8, Math.Min(screenBounds.Right - speechBubble.Width - 8, bubbleX));
            if (bubbleY < screenBounds.Top + 8)
            {
                bubbleY = Top + Height + 4;
            }

            speechBubble.Location = new Point(bubbleX, bubbleY);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (moveTimer != null) { moveTimer.Stop(); moveTimer.Dispose(); }
            if (animTimer != null) { animTimer.Stop(); animTimer.Dispose(); }
            if (bubbleTimer != null) { bubbleTimer.Stop(); bubbleTimer.Dispose(); }

            if (speechBubble != null && !speechBubble.IsDisposed)
            {
                speechBubble.Close();
                speechBubble.Dispose();
            }

            DisposeFrames(walkFramesRight);
            DisposeFrames(walkFramesLeft);
            DisposeFrames(surpriseFrames);
            DisposeFrames(sleepFrames);
            DisposeFrames(smileFrames);

            base.OnFormClosed(e);
        }

        private void DisposeFrames(Bitmap[] frames)
        {
            if (frames == null) return;
            foreach (Bitmap bmp in frames)
            {
                bmp?.Dispose();
            }
        }
    }

    internal class SpeakBubbleForm : Form
    {
        private string currentText = string.Empty;

        public SpeakBubbleForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // Odak çalmayı ve tıklama engellemeyi önler (WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW)
                cp.ExStyle |= 0x08000000 | 0x00000020 | 0x00000080;
                return cp;
            }
        }

        public void SetText(string text)
        {
            currentText = text ?? string.Empty;
            using (Graphics g = CreateGraphics())
            using (Font f = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            {
                SizeF measured = g.MeasureString(currentText, f, 230);
                int w = Math.Max(90, (int)Math.Ceiling(measured.Width) + 26);
                int h = Math.Max(38, (int)Math.Ceiling(measured.Height) + 24);
                Size = new Size(w, h);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int tailH = 8;
            Rectangle box = new Rectangle(1, 1, Width - 3, Height - tailH - 2);

            using (GraphicsPath path = CreateRoundedRect(box, 12))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 33, 48)))
            using (Pen border = new Pen(Color.FromArgb(235, 130, 175), 1.6f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);

                // Alt kuyruk üçgeni
                int midX = Width / 2;
                Point[] tail =
                {
                    new Point(midX - 6, box.Bottom),
                    new Point(midX + 6, box.Bottom),
                    new Point(midX, box.Bottom + tailH)
                };
                g.FillPolygon(bg, tail);
                g.DrawLine(border, tail[0], tail[2]);
                g.DrawLine(border, tail[1], tail[2]);
            }

            using (Font f = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            using (SolidBrush textBrush = new SolidBrush(Color.White))
            {
                Rectangle textRect = new Rectangle(box.X + 10, box.Y + 7, box.Width - 20, box.Height - 14);
                StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(currentText, f, textBrush, textRect, sf);
            }
        }

        private GraphicsPath CreateRoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}