using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace More_Fps
{
    public class MascotForm : Form
    {
        private readonly Form ownerForm;
        private readonly Random rng = new Random();

        private System.Windows.Forms.Timer moveTimer;
        private System.Windows.Forms.Timer animTimer;
        private System.Windows.Forms.Timer bubbleTimer;

        private Bitmap[] walkFramesRight;
        private Bitmap[] walkFramesLeft;
        private Bitmap[] surpriseFrames;
        private Bitmap[] sleepFrames;
        private Bitmap[] smileFrames;

        private int walkFrameIndex = 0;
        private int surpriseFrameIndex = 0;
        private int surpriseCompletedCycles = 0;
        private const int MaxSurpriseCycles = 2;
        private int subFrameIndex = 0;
        private int animTickCounter = 0;

        private bool facingLeft = false;
        private bool hasTarget = false;
        private int targetX = 0;
        private int targetY = 0;
        private float exactX = 0f;
        private float exactY = 0f;

        // Yalnızca yürüme için 1.2x hız
        private const float WalkSpeed = 2.4f;

        private int idlePauseTicks = 25;
        private int idleExpressionCooldown = 15;
        private int smileTicksRemaining = 24;

        private bool isSurprised = false;
        private bool isSleeping = false;
        private bool isDragging = false;
        private bool isDizzy = false;
        private int dizzyTicksRemaining = 0;
        private float starAngle = 0f;
        private int currentWobbleX = 0;

        private Point dragStartCursor;
        private Point dragStartForm;
        private Point lastMousePos;
        private DateTime lastMouseTime;
        private double lastMoveVecX = 0;
        private double lastMoveVecY = 0;
        private float dragShakeEnergy = 0f;

        // 30 saniye etkileşim olmazsa uyur
        private DateTime lastInteractionTime = DateTime.UtcNow;
        private const double SleepAfterSeconds = 30.0;

        private SpeakBubbleForm speechBubble;
        private ContextMenuStrip mascotMenu;
        private ToolStripMenuItem itemTalk;
        private ToolStripMenuItem itemCheer;
        private ToolStripMenuItem itemSleep;
        private ToolStripMenuItem itemReturnHome;
        private ToolStripMenuItem itemClose;

        private const int FrameDrawSize = 96;
        private const int SidePadding = 12;
        private const int TopEffectSpace = 28;

        // Karakterin sprite karesi içindeki gerçek piksel merkezi ve kafa üst noktası
        private float visualCenterOffsetX = FrameDrawSize / 2f;
        private int visualTopOffsetY = 4;

        public MascotForm() : this(null)
        {
        }

        public MascotForm(Form owner)
        {
            ownerForm = owner;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(FrameDrawSize + (SidePadding * 2), FrameDrawSize + TopEffectSpace);
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;

            LoadSpriteFrames();
            PlaceInitialPosition();
            BuildContextMenu();
            InitTimers();

            MouseDown += MascotForm_MouseDown;
            MouseMove += MascotForm_MouseMove;
            MouseUp += MascotForm_MouseUp;
            MouseClick += MascotForm_MouseClick;
            DoubleClick += MascotForm_DoubleClick;
        }

        protected override bool ShowWithoutActivation => true;

        private void PlaceInitialPosition()
        {
            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            int startX = workArea.Right - Width - 32;
            int startY = workArea.Bottom - Height;
            exactX = startX;
            exactY = startY;
            Location = new Point(startX, startY);
        }

        private void LoadSpriteFrames()
        {
            Bitmap sheet = Properties.Resources.anime;
            if (sheet == null)
                return;

            const int cols = 8;
            const int rows = 3;
            int cellW = sheet.Width / cols;
            int cellH = sheet.Height / rows;

            // 1. ve 2. satır (16 kare): Sağa yürüme + sola aynalanmış yürüme
            walkFramesRight = new Bitmap[16];
            walkFramesLeft = new Bitmap[16];

            int idx = 0;
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Bitmap frame = ExtractCell(sheet, c * cellW, r * cellH, cellW, cellH);
                    walkFramesRight[idx] = frame;

                    Bitmap flipped = (Bitmap)frame.Clone();
                    flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    walkFramesLeft[idx] = flipped;
                    idx++;
                }
            }

            // 3. satır: Şaşırma (1-2), Uyuma (3-4), Gülümseme (5-6)
            surpriseFrames = new Bitmap[]
            {
                ExtractCell(sheet, 0 * cellW, 2 * cellH, cellW, cellH),
                ExtractCell(sheet, 1 * cellW, 2 * cellH, cellW, cellH)
            };

            sleepFrames = new Bitmap[]
            {
                ExtractCell(sheet, 2 * cellW, 2 * cellH, cellW, cellH),
                ExtractCell(sheet, 3 * cellW, 2 * cellH, cellW, cellH)
            };

            smileFrames = new Bitmap[]
            {
                ExtractCell(sheet, 4 * cellW, 2 * cellH, cellW, cellH),
                ExtractCell(sheet, 5 * cellW, 2 * cellH, cellW, cellH)
            };

            DetectCharacterVisualBounds(walkFramesRight[0]);
        }

        private void DetectCharacterVisualBounds(Bitmap referenceFrame)
        {
            if (referenceFrame == null)
                return;

            int minX = referenceFrame.Width;
            int maxX = 0;
            int minY = referenceFrame.Height;
            bool found = false;

            for (int y = 0; y < referenceFrame.Height; y++)
            {
                for (int x = 0; x < referenceFrame.Width; x++)
                {
                    if (referenceFrame.GetPixel(x, y).A > 25)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        found = true;
                    }
                }
            }

            if (found && maxX >= minX)
            {
                visualCenterOffsetX = (minX + maxX) / 2f;
                visualTopOffsetY = minY;
            }
        }

        private int GetSpriteBaseDrawX()
        {
            return (ClientSize.Width - FrameDrawSize) / 2;
        }

        private int GetCharacterCenterX(bool includeWobble)
        {
            bool isWalking = hasTarget && !isDragging && !isDizzy && !isSleeping && !isSurprised;
            bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;
            bool usesFlippedSprite = facingLeft && (isWalking || (!isBubbleOpen && smileTicksRemaining <= 0 && !isSleeping && !isSurprised && !isDizzy));

            float localCenterX = usesFlippedSprite
                ? (FrameDrawSize - visualCenterOffsetX)
                : visualCenterOffsetX;

            int centerX = (int)Math.Round(GetSpriteBaseDrawX() + localCenterX);
            if (includeWobble && isDizzy)
            {
                centerX += currentWobbleX;
            }
            return centerX;
        }

        private Bitmap ExtractCell(Bitmap source, int x, int y, int w, int h)
        {
            Bitmap bmp = new Bitmap(FrameDrawSize, FrameDrawSize, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Clear(Color.Transparent);
                g.DrawImage(source, new Rectangle(0, 0, FrameDrawSize, FrameDrawSize), new Rectangle(x, y, w, h), GraphicsUnit.Pixel);
            }
            return bmp;
        }

        private void InitTimers()
        {
            moveTimer = new System.Windows.Forms.Timer { Interval = 30 };
            moveTimer.Tick += MoveTimer_Tick;
            moveTimer.Start();

            // Yalnızca yürüme kareleri 1.2x hızında (75 ms) oynar
            animTimer = new System.Windows.Forms.Timer { Interval = 75 };
            animTimer.Tick += AnimTimer_Tick;
            animTimer.Start();

            bubbleTimer = new System.Windows.Forms.Timer { Interval = 4800 };
            bubbleTimer.Tick += (s, e) =>
            {
                bubbleTimer.Stop();
                if (speechBubble != null && !speechBubble.IsDisposed)
                {
                    speechBubble.Hide();
                }
                Invalidate();
            };
        }

        private void RegisterInteraction(bool wakeUp = true, bool withSurprise = false)
        {
            lastInteractionTime = DateTime.UtcNow;
            if (wakeUp)
            {
                WakeUp(withSurprise);
            }
        }

        public void WakeUp(bool withSurprise = false)
        {
            bool wasSleeping = isSleeping;
            isSleeping = false;

            if (withSurprise)
            {
                TriggerSurprise();
            }

            if (wasSleeping)
            {
                RefreshMenuLanguage();
            }

            Invalidate();
        }

        private void TriggerSurprise()
        {
            isSurprised = true;
            surpriseFrameIndex = 0;
            surpriseCompletedCycles = 0;
            Invalidate();
        }

        private void TriggerDizzy()
        {
            isDizzy = true;
            isSurprised = false;
            hasTarget = false;
            dizzyTicksRemaining = 85;
            starAngle = 0f;
            currentWobbleX = 0;

            int lineNum = rng.Next(1, 5); // MascotDizzy1 .. MascotDizzy4
            string key = $"MascotDizzy{lineNum}";

            string dizzyMsg = lineNum switch
            {
                1 => GetLocalizedText(
                    key,
                    "Waaah dur dur, başım çok döndü~! Her yer dönüyor~ (@_@) 💫",
                    "Waaah stop stop, I'm so dizzy~! Everything is spinning~ (@_@) 💫",
                    "わぁっ止めて止めて、目が回るよ〜！全部回ってる〜 (@_@) 💫"),
                2 => GetLocalizedText(
                    key,
                    "Ayy çok hızlı! Her yerde küçük yıldızlar görüyorum~ ☆(＞＜)☆",
                    "Ouchhh too fast! I'm seeing little stars everywhere~ ☆(＞＜)☆",
                    "あうっ速すぎるよ！あちこちに小さな星が見える〜 ☆(＞＜)☆"),
                3 => GetLocalizedText(
                    key,
                    "Yavaşlaaa! Kendimi hız treninde sandım~ (×_×) 🌀",
                    "Slow downnn! Thought I was on a rollercoaster~ (×_×) 🌀",
                    "ゆっくりして〜！ジェットコースターに乗ってるかと思った〜 (×_×) 🌀"),
                _ => GetLocalizedText(
                    key,
                    "İii~ Beni öyle sallama, dengemi kaybettim~ (＠_＠;) ✨",
                    "Eek~ Don't shake me like that, I lost my balance~ (＠_＠;) ✨",
                    "ひゃっ〜そんなに揺らさないで、バランス崩れちゃう〜 (＠_＠;) ✨")
            };

            Speak(dizzyMsg);
            Invalidate();
        }

        private void TriggerImmediateIdleExpression()
        {
            int roll = rng.Next(100);
            if (roll < 55)
            {
                isSurprised = false;
                smileTicksRemaining = rng.Next(26, 42);
                subFrameIndex = 0;
            }
            else
            {
                TriggerSurprise();
            }
            idleExpressionCooldown = rng.Next(30, 50);
            Invalidate();
        }

        private void MoveTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || Disposing)
                return;

            // Baş dönmesi sayacı sürükleme devam etse bile aksın
            if (isDizzy)
            {
                dizzyTicksRemaining--;
                starAngle += 0.28f;
                currentWobbleX = (int)Math.Round(Math.Sin(starAngle * 3.2) * 4.0);

                if (dizzyTicksRemaining <= 0)
                {
                    isDizzy = false;
                    currentWobbleX = 0;
                    smileTicksRemaining = 20;
                    subFrameIndex = 0;
                }
                UpdateBubblePosition();
                Invalidate();

                if (isDragging || isDizzy)
                    return;
            }
            else
            {
                currentWobbleX = 0;
            }

            if (isDragging)
            {
                UpdateBubblePosition();
                return;
            }

            // 30 saniye boyunca kullanıcı etkileşimi olmadıysa uyu
            if (!isSleeping && (DateTime.UtcNow - lastInteractionTime).TotalSeconds >= SleepAfterSeconds)
            {
                isSleeping = true;
                isSurprised = false;
                hasTarget = false;
                subFrameIndex = 0;
                RefreshMenuLanguage();
                Invalidate();
                return;
            }

            if (isSleeping)
            {
                UpdateBubblePosition();
                return;
            }

            // Konuşma balonu açıkken olduğu yerde durup kullanıcıya gülümser
            bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;
            if (isBubbleOpen || isSurprised)
            {
                UpdateBubblePosition();
                return;
            }

            Rectangle workArea = Screen.FromControl(this).WorkingArea;

            // Hedef yoksa durakla ve idle ifadelerini oynat
            if (!hasTarget)
            {
                if (idlePauseTicks > 0)
                {
                    idlePauseTicks--;
                    idleExpressionCooldown--;

                    if (idleExpressionCooldown <= 0 && smileTicksRemaining <= 0 && !isSurprised)
                    {
                        TriggerImmediateIdleExpression();
                    }

                    UpdateBubblePosition();
                    return;
                }

                // Ekranın herhangi bir yerine rastgele 2D hedef seç
                int minX = workArea.Left + 16;
                int maxX = Math.Max(minX + 40, workArea.Right - Width - 16);
                int minY = workArea.Top + 16;
                int maxY = Math.Max(minY + 40, workArea.Bottom - Height - 16);

                int nextX = rng.Next(minX, maxX);
                int nextY = rng.Next(minY, maxY);

                for (int attempt = 0; attempt < 6; attempt++)
                {
                    double distCheck = Math.Sqrt(Math.Pow(nextX - Left, 2) + Math.Pow(nextY - Top, 2));
                    if (distCheck >= 110)
                        break;
                    nextX = rng.Next(minX, maxX);
                    nextY = rng.Next(minY, maxY);
                }

                targetX = nextX;
                targetY = nextY;
                exactX = Left;
                exactY = Top;
                hasTarget = true;

                if (walkFramesRight != null && walkFramesRight.Length > 1)
                {
                    walkFrameIndex = 1;
                }
            }

            float diffX = targetX - exactX;
            float diffY = targetY - exactY;
            float distance = (float)Math.Sqrt(diffX * diffX + diffY * diffY);

            // Hedefe ulaştığında anında dur ve idle animasyonuna geç
            if (distance <= WalkSpeed)
            {
                exactX = targetX;
                exactY = targetY;
                Location = new Point(targetX, targetY);
                hasTarget = false;
                idlePauseTicks = rng.Next(55, 110);

                TriggerImmediateIdleExpression();
                UpdateBubblePosition();
                return;
            }

            float stepX = (diffX / distance) * WalkSpeed;
            float stepY = (diffY / distance) * WalkSpeed;

            if (Math.Abs(stepX) > 0.05f)
            {
                facingLeft = stepX < 0;
            }

            exactX += stepX;
            exactY += stepY;
            Location = new Point((int)Math.Round(exactX), (int)Math.Round(exactY));
            UpdateBubblePosition();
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

            // 1. Şaşırma animasyonu (doğal yavaş ritim)
            if (isSurprised)
            {
                if (animTickCounter % 3 == 0)
                {
                    surpriseFrameIndex++;
                    if (surpriseFrameIndex >= surpriseFrames.Length)
                    {
                        surpriseFrameIndex = 0;
                        surpriseCompletedCycles++;

                        if (surpriseCompletedCycles >= MaxSurpriseCycles)
                        {
                            isSurprised = false;
                            smileTicksRemaining = 20;
                            subFrameIndex = 0;
                        }
                    }
                }
                Invalidate();
                return;
            }

            // 2. Uyuma animasyonu (doğal yavaş nefes ritmi)
            if (isSleeping)
            {
                if (animTickCounter % 6 == 0)
                {
                    subFrameIndex = (subFrameIndex + 1) % sleepFrames.Length;
                }
                Invalidate();
                return;
            }

            bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;

            // 3. Konuşurken (MascotSay / Speak) gülümseme animasyonu
            if (isBubbleOpen && !isDizzy)
            {
                if (animTickCounter % 4 == 0)
                {
                    subFrameIndex = (subFrameIndex + 1) % smileFrames.Length;
                }
                Invalidate();
                return;
            }

            bool isWalking = hasTarget && !isDragging && !isDizzy;

            // 4. Yalnızca yürüme animasyonu 1.2x hızında (her 75 ms tick'te ilerler)
            if (isWalking)
            {
                walkFrameIndex = (walkFrameIndex + 1) % walkFramesRight.Length;
            }
            else
            {
                walkFrameIndex = 0;

                if (smileTicksRemaining > 0 && animTickCounter % 4 == 0)
                {
                    subFrameIndex = (subFrameIndex + 1) % smileFrames.Length;
                }
            }

            Invalidate();
        }

        private Bitmap GetCurrentFrame()
        {
            // Baş dönmesi sırasında şaşkın/sersemlemiş yüz kareleri dönüşümlü oynar
            if (isDizzy && surpriseFrames != null && surpriseFrames.Length > 0)
                return surpriseFrames[(dizzyTicksRemaining / 3) % surpriseFrames.Length];

            if (isSurprised && surpriseFrames != null && surpriseFrames.Length > 0)
                return surpriseFrames[surpriseFrameIndex % surpriseFrames.Length];

            if (isSleeping && sleepFrames != null && sleepFrames.Length > 0)
                return sleepFrames[subFrameIndex % sleepFrames.Length];

            // Konuşma balonu açıkken (MascotSay / Speak) mutlaka gülümseme karesi oynar
            bool isBubbleOpen = speechBubble != null && !speechBubble.IsDisposed && speechBubble.Visible;
            if (isBubbleOpen && smileFrames != null && smileFrames.Length > 0)
                return smileFrames[subFrameIndex % smileFrames.Length];

            bool isWalking = hasTarget && !isDragging && !isDizzy;
            if (isWalking)
            {
                Bitmap[] activeWalkSet = facingLeft ? walkFramesLeft : walkFramesRight;
                if (activeWalkSet != null && activeWalkSet.Length > 0)
                    return activeWalkSet[walkFrameIndex % activeWalkSet.Length];
            }

            if (smileTicksRemaining > 0 && smileFrames != null && smileFrames.Length > 0)
                return smileFrames[subFrameIndex % smileFrames.Length];

            Bitmap[] walkSet = facingLeft ? walkFramesLeft : walkFramesRight;
            if (walkSet != null && walkSet.Length > 0)
                return walkSet[0];

            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            // TransparencyKey (Magenta) ile pembe kenar izi oluşmaması için keskin çizim
            g.SmoothingMode = SmoothingMode.None;

            int wobbleX = isDizzy ? currentWobbleX : 0;
            int drawX = GetSpriteBaseDrawX() + wobbleX;

            Bitmap frame = GetCurrentFrame();
            if (frame != null)
            {
                g.DrawImage(frame, new Rectangle(drawX, TopEffectSpace, FrameDrawSize, FrameDrawSize));
            }

            // Kafa üstü sarsılma ve baş dönmesi efektleri (karakterin gerçek kafa merkezine hizalı)
            if (isDizzy)
            {
                int centerX = GetCharacterCenterX(includeWobble: true);
                int headTopY = TopEffectSpace + visualTopOffsetY;
                int centerY = Math.Max(12, headTopY - 4);

                // Sağ üstte küçük baş dönmesi spirali
                DrawDizzySpiral(g, centerX + 24, centerY + 10);

                // Kafanın etrafında yörüngede dönen 4 adet 4 köşeli yıldız
                Color[] starColors =
                {
                    Color.Gold,
                    Color.DeepSkyBlue,
                    Color.HotPink,
                    Color.LemonChiffon
                };

                for (int i = 0; i < 4; i++)
                {
                    double a = starAngle + (i * Math.PI * 2.0 / 4.0);
                    int sx = centerX + (int)Math.Round(Math.Cos(a) * 24.0);
                    int sy = centerY + (int)Math.Round(Math.Sin(a) * 6.0);
                    int outerR = (i % 2 == 0) ? 7 : 5;
                    int innerR = (i % 2 == 0) ? 3 : 2;

                    DrawFourPointStar(g, sx, sy, outerR, innerR, starColors[i]);
                }
            }
        }

        private void DrawFourPointStar(Graphics g, int cx, int cy, int outerR, int innerR, Color fillColor)
        {
            Point[] pts =
            {
                new Point(cx, cy - outerR),
                new Point(cx + innerR, cy - innerR),
                new Point(cx + outerR, cy),
                new Point(cx + innerR, cy + innerR),
                new Point(cx, cy + outerR),
                new Point(cx - innerR, cy + innerR),
                new Point(cx - outerR, cy),
                new Point(cx - innerR, cy - innerR)
            };

            using (SolidBrush brush = new SolidBrush(fillColor))
            using (Pen outline = new Pen(Color.FromArgb(35, 35, 50), 1f))
            {
                g.FillPolygon(brush, pts);
                g.DrawPolygon(outline, pts);
            }
        }

        private void DrawDizzySpiral(Graphics g, int cx, int cy)
        {
            using (Pen outline = new Pen(Color.FromArgb(35, 35, 50), 3f))
            using (Pen inner = new Pen(Color.Gold, 1.5f))
            {
                g.DrawArc(outline, cx - 7, cy - 7, 14, 14, 0, 290);
                g.DrawArc(outline, cx - 4, cy - 4, 8, 8, 40, 260);

                g.DrawArc(inner, cx - 7, cy - 7, 14, 14, 0, 290);
                g.DrawArc(inner, cx - 4, cy - 4, 8, 8, 40, 260);
            }
        }

        private void MascotForm_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                RegisterInteraction(wakeUp: true, withSurprise: false);
                isDragging = true;
                hasTarget = false;
                dragStartCursor = Cursor.Position;
                dragStartForm = Location;
                lastMousePos = Cursor.Position;
                lastMouseTime = DateTime.UtcNow;
                lastMoveVecX = 0;
                lastMoveVecY = 0;
                dragShakeEnergy = 0f;
            }
            else if (e.Button == MouseButtons.Right)
            {
                lastInteractionTime = DateTime.UtcNow;
                RefreshMenuLanguage();
            }
        }

        private void MascotForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging)
                return;

            lastInteractionTime = DateTime.UtcNow;

            Point cur = Cursor.Position;
            int dx = cur.X - dragStartCursor.X;
            int dy = cur.Y - dragStartCursor.Y;

            int newX = dragStartForm.X + dx;
            int newY = dragStartForm.Y + dy;
            exactX = newX;
            exactY = newY;
            Location = new Point(newX, newY);
            UpdateBubblePosition();

            // Hızlı sürükleme ve sağa-sola sarsma algılama
            double dt = (DateTime.UtcNow - lastMouseTime).TotalSeconds;
            if (dt > 0.004)
            {
                double moveDx = cur.X - lastMousePos.X;
                double moveDy = cur.Y - lastMousePos.Y;
                double dist = Math.Sqrt(moveDx * moveDx + moveDy * moveDy);
                double speed = dist / dt;

                // Ani yön değiştirme (sallama) bonusu
                bool reversedDirection = ((moveDx * lastMoveVecX) + (moveDy * lastMoveVecY)) < 0 && dist > 4;
                if (reversedDirection && speed > 750)
                {
                    dragShakeEnergy += 280f;
                }

                if (speed > 1250)
                {
                    dragShakeEnergy += (float)(speed * dt * 1.2f);
                }
                else
                {
                    dragShakeEnergy = Math.Max(0f, dragShakeEnergy - 30f);
                }

                if (dragShakeEnergy > 850f && !isDizzy)
                {
                    TriggerDizzy();
                }

                if (dist > 1)
                {
                    lastMoveVecX = moveDx;
                    lastMoveVecY = moveDy;
                }
            }

            lastMousePos = cur;
            lastMouseTime = DateTime.UtcNow;
        }

        private void MascotForm_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && isDragging)
            {
                isDragging = false;
                exactX = Left;
                exactY = Top;
                idlePauseTicks = 25;
                if (!isDizzy)
                {
                    TriggerImmediateIdleExpression();
                }
            }
        }

        private void MascotForm_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || isDizzy)
                return;

            int dist = Math.Abs(Cursor.Position.X - dragStartCursor.X) + Math.Abs(Cursor.Position.Y - dragStartCursor.Y);
            if (dist > 6)
                return;

            RegisterInteraction(wakeUp: true, withSurprise: true);
        }

        private void MascotForm_DoubleClick(object sender, EventArgs e)
        {
            if (isDizzy)
                return;

            RegisterInteraction(wakeUp: true, withSurprise: false);

            string[] lines =
            {
                GetLocalizedText("MascotClick1", "Sistemin gayet akıcı görünüyor!", "Your system is looking super smooth!", "システムはとても快適そうだよ！"),
                GetLocalizedText("MascotClick2", "FPS düşüşü mü var? Hemen optimize edelim!", "Dropping frames? Let's optimize right away!", "FPSが落ちてる？すぐに最適化しよう！"),
                GetLocalizedText("MascotClick3", "Ben buradayım, ekranında nöbetteyim!", "I'm right here, on patrol on your screen!", "ここにいるよ、画面で見張り中！")
            };

            Speak(lines[rng.Next(lines.Length)]);
        }

        public void MascotSay(string text)
        {
            Speak(text);
        }

        public void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || IsDisposed)
                return;

            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(Speak), text); }
                catch { }
                return;
            }

            lastInteractionTime = DateTime.UtcNow;
            if (isSleeping)
            {
                isSleeping = false;
                RefreshMenuLanguage();
            }

            // Baş dönmesi yoksa konuşurken doğrudan gülümseme animasyonunu oynat
            if (!isDizzy)
            {
                isSurprised = false;
                subFrameIndex = 0;
                smileTicksRemaining = 48;
            }

            if (speechBubble == null || speechBubble.IsDisposed)
            {
                speechBubble = new SpeakBubbleForm();
            }

            speechBubble.SetText(text);
            UpdateBubblePosition();

            if (!speechBubble.Visible)
            {
                speechBubble.Show(this);
            }

            bubbleTimer.Stop();
            bubbleTimer.Start();
            Invalidate();
        }

        private void UpdateBubblePosition()
        {
            if (speechBubble == null || speechBubble.IsDisposed || !speechBubble.Visible)
                return;

            Rectangle screenBounds = Screen.FromControl(this).WorkingArea;

            // Konuşma balonunun ok ucunu karakterin gerçek kafa merkezinin tam üstüne hizala
            int charCenterX = Left + GetCharacterCenterX(includeWobble: false);
            int charHeadTopY = Top + TopEffectSpace + visualTopOffsetY;

            int bx = charCenterX - (speechBubble.Width / 2);
            int by = charHeadTopY - speechBubble.Height - 2;

            bx = Math.Max(screenBounds.Left + 6, Math.Min(bx, screenBounds.Right - speechBubble.Width - 6));
            by = Math.Max(screenBounds.Top + 6, by);

            speechBubble.Location = new Point(bx, by);
        }

        private void BuildContextMenu()
        {
            mascotMenu = new ContextMenuStrip();

            itemTalk = new ToolStripMenuItem();
            itemTalk.Click += (s, e) =>
            {
                RegisterInteraction(wakeUp: true, withSurprise: false);
                MascotForm_DoubleClick(this, EventArgs.Empty);
            };

            itemCheer = new ToolStripMenuItem();
            itemCheer.Click += (s, e) =>
            {
                RegisterInteraction(wakeUp: true, withSurprise: false);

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
                lastInteractionTime = DateTime.UtcNow;
                if (isSleeping)
                {
                    WakeUp(withSurprise: false);
                    smileTicksRemaining = 24;
                    subFrameIndex = 0;
                }
                else
                {
                    isSleeping = true;
                    isSurprised = false;
                    isDizzy = false;
                    currentWobbleX = 0;
                    hasTarget = false;
                    subFrameIndex = 0;
                    Invalidate();
                }
                RefreshMenuLanguage();
            };

            itemReturnHome = new ToolStripMenuItem();
            itemReturnHome.Click += (s, e) =>
            {
                RegisterInteraction(wakeUp: true, withSurprise: false);
                isDizzy = false;
                currentWobbleX = 0;
                hasTarget = false;
                PlaceInitialPosition();
                UpdateBubblePosition();
                TriggerImmediateIdleExpression();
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
                try { BeginInvoke(new Action(RefreshMenuLanguage)); }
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

        private string GetLocalizedText(string key, string tr, string eng, string jpn)
        {
            string val = Language.Get(key);
            if (!string.IsNullOrWhiteSpace(val) && val != key)
                return val;

            if (Language.CurrentLang == "ENG") return eng;
            if (Language.CurrentLang == "JPN") return jpn;
            return tr;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            moveTimer?.Stop();
            animTimer?.Stop();
            bubbleTimer?.Stop();

            if (speechBubble != null && !speechBubble.IsDisposed)
            {
                speechBubble.Close();
                speechBubble.Dispose();
            }

            base.OnFormClosing(e);
        }
    }

    internal class SpeakBubbleForm : Form
    {
        private string currentText = string.Empty;

        public SpeakBubbleForm()
        {
            AutoScaleMode = AutoScaleMode.None;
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
                SizeF measured = g.MeasureString(currentText, f, 250);
                int w = Math.Max(95, (int)Math.Ceiling(measured.Width) + 28);
                int h = Math.Max(40, (int)Math.Ceiling(measured.Height) + 24);
                ClientSize = new Size(w, h);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int tailH = 8;
            Rectangle box = new Rectangle(1, 1, ClientSize.Width - 3, ClientSize.Height - tailH - 2);

            using (GraphicsPath path = CreateRoundedRect(box, 12))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 33, 48)))
            using (Pen border = new Pen(Color.FromArgb(235, 130, 175), 1.6f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);

                int midX = ClientSize.Width / 2;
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