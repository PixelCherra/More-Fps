namespace More_Fps
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            groupBox1 = new GroupBox();
            pnlIndicator = new Panel();
            lblWindows = new Label();
            lblStatus = new Label();
            lblChipset = new Label();
            lblGpu = new Label();
            btnOptimize = new Button();
            lstLog = new ListBox();
            groupBox2 = new GroupBox();
            ChkServices = new CheckBox();
            chkStartUp = new CheckBox();
            chkVisual = new CheckBox();
            chkPrivacy = new CheckBox();
            chkNetwork = new CheckBox();
            chkPower = new CheckBox();
            chkGaming = new CheckBox();
            chkDisk = new CheckBox();
            chkRam = new CheckBox();
            pnlMenu = new Panel();
            btnScan = new Button();
            btnJPN = new Button();
            btnDiskAndCpu = new Button();
            button3 = new Button();
            trackBarVolume = new TrackBar();
            btnMusic = new Button();
            button2 = new Button();
            btnAbout = new Button();
            button1 = new Button();
            btnHome = new Button();
            pictureBox1 = new PictureBox();
            listDiskHealth = new TextBox();
            pnlCpu = new Panel();
            btnWebsite = new Label();
            RefleshBtn = new Button();
            lblMultiResult = new Label();
            lblSingleResult = new Label();
            lblTimer = new Label();
            lblStatusTest = new Label();
            lblCpuName = new Label();
            listBoxScores = new ListBox();
            btnStartBenchmark = new Button();
            pnlAbout = new Panel();
            label1 = new Label();
            about = new TextBox();
            label5 = new Label();
            btnSendFeedback = new Button();
            txtFeedback = new TextBox();
            pnlScan = new Panel();
            btnStopScan = new Button();
            btnScanRam = new Button();
            btnAddToWhitelist = new Button();
            lblUnsignedCount = new Label();
            listUnsignedFiles = new ListBox();
            btnStartScan = new Button();
            lblCurrentScan = new Label();
            pnlHome = new Panel();
            btnWin11Menu = new Button();
            btnWin10Menu = new Button();
            groupBox4 = new GroupBox();
            label4 = new Label();
            Chipset = new Label();
            Gpu = new Label();
            Windows = new Label();
            pnlCpux = new Panel();
            btnGetDiskDetails = new Button();
            btnGetCpuDetails = new Button();
            txtCpuDetails = new TextBox();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            pnlMenu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)trackBarVolume).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            pnlCpu.SuspendLayout();
            pnlAbout.SuspendLayout();
            pnlScan.SuspendLayout();
            pnlHome.SuspendLayout();
            groupBox4.SuspendLayout();
            pnlCpux.SuspendLayout();
            SuspendLayout();
            // 
            // groupBox1
            // 
            groupBox1.BackColor = Color.Silver;
            groupBox1.Controls.Add(pnlIndicator);
            groupBox1.Controls.Add(lblWindows);
            groupBox1.Controls.Add(lblStatus);
            groupBox1.Controls.Add(lblChipset);
            groupBox1.Controls.Add(lblGpu);
            groupBox1.ImeMode = ImeMode.Off;
            groupBox1.Location = new Point(180, 47);
            groupBox1.Margin = new Padding(4, 5, 4, 5);
            groupBox1.Name = "groupBox1";
            groupBox1.Padding = new Padding(4, 5, 4, 5);
            groupBox1.Size = new Size(321, 232);
            groupBox1.TabIndex = 0;
            groupBox1.TabStop = false;
            groupBox1.Enter += groupBox1_Enter;
            // 
            // pnlIndicator
            // 
            pnlIndicator.Location = new Point(71, 188);
            pnlIndicator.Margin = new Padding(4, 5, 4, 5);
            pnlIndicator.Name = "pnlIndicator";
            pnlIndicator.Size = new Size(14, 17);
            pnlIndicator.TabIndex = 17;
            // 
            // lblWindows
            // 
            lblWindows.AutoSize = true;
            lblWindows.Location = new Point(9, 32);
            lblWindows.Margin = new Padding(4, 0, 4, 0);
            lblWindows.Name = "lblWindows";
            lblWindows.Size = new Size(59, 25);
            lblWindows.TabIndex = 3;
            lblWindows.Text = "label3";
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(89, 188);
            lblStatus.Margin = new Padding(4, 0, 4, 0);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(59, 25);
            lblStatus.TabIndex = 2;
            lblStatus.Text = "label2";
            lblStatus.Click += lblStatus_Click;
            // 
            // lblChipset
            // 
            lblChipset.AutoSize = true;
            lblChipset.Location = new Point(9, 132);
            lblChipset.Margin = new Padding(4, 0, 4, 0);
            lblChipset.Name = "lblChipset";
            lblChipset.Size = new Size(59, 25);
            lblChipset.TabIndex = 4;
            lblChipset.Text = "label4";
            lblChipset.Click += label4_Click;
            // 
            // lblGpu
            // 
            lblGpu.AutoSize = true;
            lblGpu.Location = new Point(9, 83);
            lblGpu.Margin = new Padding(4, 0, 4, 0);
            lblGpu.Name = "lblGpu";
            lblGpu.Size = new Size(59, 25);
            lblGpu.TabIndex = 1;
            lblGpu.Text = "label1";
            // 
            // btnOptimize
            // 
            btnOptimize.Location = new Point(136, 557);
            btnOptimize.Margin = new Padding(4, 5, 4, 5);
            btnOptimize.Name = "btnOptimize";
            btnOptimize.Size = new Size(149, 78);
            btnOptimize.TabIndex = 5;
            btnOptimize.Text = "Optimize";
            btnOptimize.UseVisualStyleBackColor = true;
            btnOptimize.Click += button1_Click;
            // 
            // lstLog
            // 
            lstLog.FormattingEnabled = true;
            lstLog.Location = new Point(23, 645);
            lstLog.Margin = new Padding(4, 5, 4, 5);
            lstLog.Name = "lstLog";
            lstLog.Size = new Size(497, 204);
            lstLog.TabIndex = 7;
            lstLog.SelectedIndexChanged += lstLog_SelectedIndexChanged;
            // 
            // groupBox2
            // 
            groupBox2.BackColor = Color.Silver;
            groupBox2.Controls.Add(ChkServices);
            groupBox2.Controls.Add(chkStartUp);
            groupBox2.Controls.Add(chkVisual);
            groupBox2.Controls.Add(chkPrivacy);
            groupBox2.Controls.Add(chkNetwork);
            groupBox2.ForeColor = SystemColors.ControlText;
            groupBox2.Location = new Point(56, 325);
            groupBox2.Margin = new Padding(4, 5, 4, 5);
            groupBox2.Name = "groupBox2";
            groupBox2.Padding = new Padding(4, 5, 4, 5);
            groupBox2.Size = new Size(276, 205);
            groupBox2.TabIndex = 8;
            groupBox2.TabStop = false;
            // 
            // ChkServices
            // 
            ChkServices.AutoSize = true;
            ChkServices.Location = new Point(9, 173);
            ChkServices.Margin = new Padding(4, 5, 4, 5);
            ChkServices.Name = "ChkServices";
            ChkServices.Size = new Size(101, 29);
            ChkServices.TabIndex = 9;
            ChkServices.Text = "Services";
            ChkServices.UseVisualStyleBackColor = true;
            ChkServices.CheckedChanged += checkBox6_CheckedChanged;
            // 
            // chkStartUp
            // 
            chkStartUp.AutoSize = true;
            chkStartUp.Location = new Point(9, 48);
            chkStartUp.Margin = new Padding(4, 5, 4, 5);
            chkStartUp.Name = "chkStartUp";
            chkStartUp.Size = new Size(97, 29);
            chkStartUp.TabIndex = 11;
            chkStartUp.Text = "StartUp";
            chkStartUp.UseVisualStyleBackColor = true;
            chkStartUp.CheckedChanged += chkStartUp_CheckedChanged;
            // 
            // chkVisual
            // 
            chkVisual.AutoSize = true;
            chkVisual.Location = new Point(9, 10);
            chkVisual.Margin = new Padding(4, 5, 4, 5);
            chkVisual.Name = "chkVisual";
            chkVisual.Size = new Size(82, 29);
            chkVisual.TabIndex = 0;
            chkVisual.Text = "Effect";
            chkVisual.UseVisualStyleBackColor = true;
            chkVisual.CheckedChanged += checkBox1_CheckedChanged;
            // 
            // chkPrivacy
            // 
            chkPrivacy.AutoSize = true;
            chkPrivacy.Location = new Point(9, 132);
            chkPrivacy.Margin = new Padding(4, 5, 4, 5);
            chkPrivacy.Name = "chkPrivacy";
            chkPrivacy.Size = new Size(93, 29);
            chkPrivacy.TabIndex = 1;
            chkPrivacy.Text = "Privacy";
            chkPrivacy.UseVisualStyleBackColor = true;
            chkPrivacy.CheckedChanged += checkBox2_CheckedChanged;
            // 
            // chkNetwork
            // 
            chkNetwork.AutoSize = true;
            chkNetwork.Location = new Point(9, 90);
            chkNetwork.Margin = new Padding(4, 5, 4, 5);
            chkNetwork.Name = "chkNetwork";
            chkNetwork.Size = new Size(105, 29);
            chkNetwork.TabIndex = 12;
            chkNetwork.Text = "Network";
            chkNetwork.UseVisualStyleBackColor = true;
            // 
            // chkPower
            // 
            chkPower.AutoSize = true;
            chkPower.Location = new Point(9, 10);
            chkPower.Margin = new Padding(4, 5, 4, 5);
            chkPower.Name = "chkPower";
            chkPower.Size = new Size(138, 29);
            chkPower.TabIndex = 3;
            chkPower.Text = "Power Mode";
            chkPower.UseVisualStyleBackColor = true;
            // 
            // chkGaming
            // 
            chkGaming.AutoSize = true;
            chkGaming.Location = new Point(9, 48);
            chkGaming.Margin = new Padding(4, 5, 4, 5);
            chkGaming.Name = "chkGaming";
            chkGaming.Size = new Size(152, 29);
            chkGaming.TabIndex = 2;
            chkGaming.Text = "Gaming Mode";
            chkGaming.UseVisualStyleBackColor = true;
            chkGaming.CheckedChanged += checkBox3_CheckedChanged;
            // 
            // chkDisk
            // 
            chkDisk.AutoSize = true;
            chkDisk.Location = new Point(9, 132);
            chkDisk.Margin = new Padding(4, 5, 4, 5);
            chkDisk.Name = "chkDisk";
            chkDisk.Size = new Size(72, 29);
            chkDisk.TabIndex = 14;
            chkDisk.Text = "Disk";
            chkDisk.UseVisualStyleBackColor = true;
            chkDisk.CheckedChanged += chkDisk_CheckedChanged;
            // 
            // chkRam
            // 
            chkRam.AutoSize = true;
            chkRam.Location = new Point(9, 90);
            chkRam.Margin = new Padding(4, 5, 4, 5);
            chkRam.Name = "chkRam";
            chkRam.Size = new Size(74, 29);
            chkRam.TabIndex = 13;
            chkRam.Text = "Ram";
            chkRam.UseVisualStyleBackColor = true;
            // 
            // pnlMenu
            // 
            pnlMenu.BackColor = Color.FromArgb(192, 192, 255);
            pnlMenu.Controls.Add(btnScan);
            pnlMenu.Controls.Add(btnJPN);
            pnlMenu.Controls.Add(btnDiskAndCpu);
            pnlMenu.Controls.Add(button3);
            pnlMenu.Controls.Add(trackBarVolume);
            pnlMenu.Controls.Add(btnMusic);
            pnlMenu.Controls.Add(button2);
            pnlMenu.Controls.Add(btnAbout);
            pnlMenu.Controls.Add(button1);
            pnlMenu.Controls.Add(btnHome);
            pnlMenu.Dock = DockStyle.Left;
            pnlMenu.Location = new Point(0, 0);
            pnlMenu.Margin = new Padding(4, 5, 4, 5);
            pnlMenu.Name = "pnlMenu";
            pnlMenu.Size = new Size(146, 865);
            pnlMenu.TabIndex = 5;
            pnlMenu.Paint += pnlMenu_Paint;
            // 
            // btnScan
            // 
            btnScan.FlatAppearance.BorderSize = 0;
            btnScan.FlatStyle = FlatStyle.Flat;
            btnScan.Location = new Point(0, 285);
            btnScan.Margin = new Padding(4, 5, 4, 5);
            btnScan.Name = "btnScan";
            btnScan.Size = new Size(146, 72);
            btnScan.TabIndex = 24;
            btnScan.Text = "Scan";
            btnScan.UseVisualStyleBackColor = true;
            btnScan.Click += btnScan_Click;
            // 
            // btnJPN
            // 
            btnJPN.FlatAppearance.BorderSize = 0;
            btnJPN.FlatStyle = FlatStyle.Flat;
            btnJPN.Location = new Point(96, 0);
            btnJPN.Margin = new Padding(4, 5, 4, 5);
            btnJPN.Name = "btnJPN";
            btnJPN.Size = new Size(50, 38);
            btnJPN.TabIndex = 23;
            btnJPN.Text = "JPN";
            btnJPN.UseVisualStyleBackColor = true;
            btnJPN.Click += btnJPN_Click;
            // 
            // btnDiskAndCpu
            // 
            btnDiskAndCpu.FlatAppearance.BorderSize = 0;
            btnDiskAndCpu.FlatStyle = FlatStyle.Flat;
            btnDiskAndCpu.Location = new Point(0, 213);
            btnDiskAndCpu.Margin = new Padding(4, 5, 4, 5);
            btnDiskAndCpu.Name = "btnDiskAndCpu";
            btnDiskAndCpu.Size = new Size(146, 70);
            btnDiskAndCpu.TabIndex = 22;
            btnDiskAndCpu.Text = "Disk and Cpu Details";
            btnDiskAndCpu.UseVisualStyleBackColor = true;
            btnDiskAndCpu.Click += button4_Click;
            // 
            // button3
            // 
            button3.FlatAppearance.BorderSize = 0;
            button3.FlatStyle = FlatStyle.Flat;
            button3.Location = new Point(0, 128);
            button3.Margin = new Padding(4, 5, 4, 5);
            button3.Name = "button3";
            button3.Size = new Size(146, 73);
            button3.TabIndex = 4;
            button3.Text = "CPU Benchmark Test";
            button3.UseVisualStyleBackColor = true;
            button3.Click += button3_Click_1;
            // 
            // trackBarVolume
            // 
            trackBarVolume.Location = new Point(0, 815);
            trackBarVolume.Margin = new Padding(4, 5, 4, 5);
            trackBarVolume.Maximum = 100;
            trackBarVolume.Name = "trackBarVolume";
            trackBarVolume.Size = new Size(149, 69);
            trackBarVolume.TabIndex = 21;
            trackBarVolume.TabStop = false;
            trackBarVolume.Value = 50;
            // 
            // btnMusic
            // 
            btnMusic.FlatAppearance.BorderSize = 0;
            btnMusic.FlatStyle = FlatStyle.Flat;
            btnMusic.Location = new Point(0, 767);
            btnMusic.Margin = new Padding(4, 5, 4, 5);
            btnMusic.Name = "btnMusic";
            btnMusic.Size = new Size(149, 38);
            btnMusic.TabIndex = 20;
            btnMusic.Text = "Mute Music";
            btnMusic.UseVisualStyleBackColor = true;
            btnMusic.Click += btnMusic_Click_1;
            // 
            // button2
            // 
            button2.FlatAppearance.BorderSize = 0;
            button2.FlatStyle = FlatStyle.Flat;
            button2.Location = new Point(0, 0);
            button2.Margin = new Padding(4, 5, 4, 5);
            button2.Name = "button2";
            button2.Size = new Size(49, 38);
            button2.TabIndex = 18;
            button2.Text = "TR";
            button2.UseVisualStyleBackColor = true;
            button2.Click += btnTR_Click;
            // 
            // btnAbout
            // 
            btnAbout.FlatAppearance.BorderSize = 0;
            btnAbout.FlatStyle = FlatStyle.Flat;
            btnAbout.Location = new Point(0, 359);
            btnAbout.Margin = new Padding(4, 5, 4, 5);
            btnAbout.Name = "btnAbout";
            btnAbout.Size = new Size(146, 72);
            btnAbout.TabIndex = 2;
            btnAbout.Text = "About";
            btnAbout.UseVisualStyleBackColor = true;
            btnAbout.Click += button3_Click;
            // 
            // button1
            // 
            button1.FlatAppearance.BorderSize = 0;
            button1.FlatStyle = FlatStyle.Flat;
            button1.Location = new Point(43, 0);
            button1.Margin = new Padding(4, 5, 4, 5);
            button1.Name = "button1";
            button1.Size = new Size(60, 38);
            button1.TabIndex = 17;
            button1.Text = "ENG";
            button1.UseVisualStyleBackColor = true;
            button1.Click += btnEng_Click;
            // 
            // btnHome
            // 
            btnHome.FlatAppearance.BorderSize = 0;
            btnHome.FlatStyle = FlatStyle.Flat;
            btnHome.Location = new Point(0, 47);
            btnHome.Margin = new Padding(4, 5, 4, 5);
            btnHome.Name = "btnHome";
            btnHome.Size = new Size(146, 72);
            btnHome.TabIndex = 0;
            btnHome.Text = "Home";
            btnHome.UseVisualStyleBackColor = true;
            btnHome.Click += button1_Click_1;
            // 
            // pictureBox1
            // 
            pictureBox1.BackColor = Color.Transparent;
            pictureBox1.BackgroundImageLayout = ImageLayout.Stretch;
            pictureBox1.Location = new Point(619, 712);
            pictureBox1.Margin = new Padding(4, 5, 4, 5);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(282, 113);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 6;
            pictureBox1.TabStop = false;
            // 
            // listDiskHealth
            // 
            listDiskHealth.Location = new Point(77, 20);
            listDiskHealth.Margin = new Padding(4, 5, 4, 5);
            listDiskHealth.Multiline = true;
            listDiskHealth.Name = "listDiskHealth";
            listDiskHealth.ReadOnly = true;
            listDiskHealth.ScrollBars = ScrollBars.Vertical;
            listDiskHealth.Size = new Size(681, 229);
            listDiskHealth.TabIndex = 3;
            // 
            // pnlCpu
            // 
            pnlCpu.BackgroundImage = Properties.Resources.cherry_blossom;
            pnlCpu.BackgroundImageLayout = ImageLayout.Stretch;
            pnlCpu.Controls.Add(btnWebsite);
            pnlCpu.Controls.Add(RefleshBtn);
            pnlCpu.Controls.Add(lblMultiResult);
            pnlCpu.Controls.Add(lblSingleResult);
            pnlCpu.Controls.Add(lblTimer);
            pnlCpu.Controls.Add(lblStatusTest);
            pnlCpu.Controls.Add(lblCpuName);
            pnlCpu.Controls.Add(listBoxScores);
            pnlCpu.Controls.Add(btnStartBenchmark);
            pnlCpu.Location = new Point(146, 0);
            pnlCpu.Margin = new Padding(4, 5, 4, 5);
            pnlCpu.Name = "pnlCpu";
            pnlCpu.Size = new Size(924, 865);
            pnlCpu.TabIndex = 22;
            // 
            // btnWebsite
            // 
            btnWebsite.AutoSize = true;
            btnWebsite.Cursor = Cursors.Hand;
            btnWebsite.ForeColor = Color.Blue;
            btnWebsite.Location = new Point(33, 193);
            btnWebsite.Margin = new Padding(4, 0, 4, 0);
            btnWebsite.Name = "btnWebsite";
            btnWebsite.Size = new Size(148, 25);
            btnWebsite.TabIndex = 8;
            btnWebsite.Text = "pixelcherra.online";
            btnWebsite.Click += btnWebsite_Click;
            // 
            // RefleshBtn
            // 
            RefleshBtn.Location = new Point(751, 213);
            RefleshBtn.Margin = new Padding(4, 5, 4, 5);
            RefleshBtn.Name = "RefleshBtn";
            RefleshBtn.Size = new Size(130, 38);
            RefleshBtn.TabIndex = 7;
            RefleshBtn.Text = "Refresh List";
            RefleshBtn.UseVisualStyleBackColor = true;
            RefleshBtn.Click += RefleshBtn_Click;
            // 
            // lblMultiResult
            // 
            lblMultiResult.AutoSize = true;
            lblMultiResult.Location = new Point(463, 193);
            lblMultiResult.Margin = new Padding(4, 0, 4, 0);
            lblMultiResult.Name = "lblMultiResult";
            lblMultiResult.Size = new Size(96, 25);
            lblMultiResult.TabIndex = 6;
            lblMultiResult.Text = "MultiScore";
            // 
            // lblSingleResult
            // 
            lblSingleResult.AutoSize = true;
            lblSingleResult.Location = new Point(463, 128);
            lblSingleResult.Margin = new Padding(4, 0, 4, 0);
            lblSingleResult.Name = "lblSingleResult";
            lblSingleResult.Size = new Size(104, 25);
            lblSingleResult.TabIndex = 5;
            lblSingleResult.Text = "SingleScore";
            // 
            // lblTimer
            // 
            lblTimer.AutoSize = true;
            lblTimer.Location = new Point(90, 153);
            lblTimer.Margin = new Padding(4, 0, 4, 0);
            lblTimer.Name = "lblTimer";
            lblTimer.Size = new Size(0, 25);
            lblTimer.TabIndex = 4;
            // 
            // lblStatusTest
            // 
            lblStatusTest.AutoSize = true;
            lblStatusTest.Location = new Point(90, 105);
            lblStatusTest.Margin = new Padding(4, 0, 4, 0);
            lblStatusTest.Name = "lblStatusTest";
            lblStatusTest.Size = new Size(0, 25);
            lblStatusTest.TabIndex = 3;
            // 
            // lblCpuName
            // 
            lblCpuName.AutoSize = true;
            lblCpuName.Location = new Point(90, 53);
            lblCpuName.Margin = new Padding(4, 0, 4, 0);
            lblCpuName.Name = "lblCpuName";
            lblCpuName.Size = new Size(0, 25);
            lblCpuName.TabIndex = 2;
            // 
            // listBoxScores
            // 
            listBoxScores.FormattingEnabled = true;
            listBoxScores.HorizontalScrollbar = true;
            listBoxScores.Location = new Point(33, 253);
            listBoxScores.Margin = new Padding(4, 5, 4, 5);
            listBoxScores.Name = "listBoxScores";
            listBoxScores.Size = new Size(847, 379);
            listBoxScores.TabIndex = 1;
            // 
            // btnStartBenchmark
            // 
            btnStartBenchmark.Location = new Point(311, 645);
            btnStartBenchmark.Margin = new Padding(4, 5, 4, 5);
            btnStartBenchmark.Name = "btnStartBenchmark";
            btnStartBenchmark.Size = new Size(147, 72);
            btnStartBenchmark.TabIndex = 0;
            btnStartBenchmark.Text = "Benchmark";
            btnStartBenchmark.UseVisualStyleBackColor = true;
            btnStartBenchmark.Click += btnStartBenchmark_Click;
            // 
            // pnlAbout
            // 
            pnlAbout.BackgroundImage = Properties.Resources.cherry_blossom;
            pnlAbout.BackgroundImageLayout = ImageLayout.Stretch;
            pnlAbout.Controls.Add(label1);
            pnlAbout.Controls.Add(about);
            pnlAbout.Controls.Add(pictureBox1);
            pnlAbout.Controls.Add(label5);
            pnlAbout.Controls.Add(btnSendFeedback);
            pnlAbout.Controls.Add(txtFeedback);
            pnlAbout.Location = new Point(146, 0);
            pnlAbout.Margin = new Padding(4, 5, 4, 5);
            pnlAbout.Name = "pnlAbout";
            pnlAbout.Size = new Size(924, 865);
            pnlAbout.TabIndex = 9;
            pnlAbout.Paint += pnlAbout_Paint;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(605, 840);
            label1.Name = "label1";
            label1.Size = new Size(319, 25);
            label1.TabIndex = 7;
            label1.Text = "© 2026 PixelCherra. All rights reserved.";
            // 
            // about
            // 
            about.Location = new Point(23, 14);
            about.Margin = new Padding(4, 5, 4, 5);
            about.Multiline = true;
            about.Name = "about";
            about.ReadOnly = true;
            about.ScrollBars = ScrollBars.Vertical;
            about.Size = new Size(830, 301);
            about.TabIndex = 4;
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Font = new Font("Segoe UI", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 162);
            label5.Location = new Point(34, 371);
            label5.Margin = new Padding(4, 0, 4, 0);
            label5.Name = "label5";
            label5.Size = new Size(486, 40);
            label5.TabIndex = 3;
            label5.Text = "Submit a suggestion or report a bug.";
            label5.Click += label5_Click;
            // 
            // btnSendFeedback
            // 
            btnSendFeedback.Location = new Point(189, 678);
            btnSendFeedback.Margin = new Padding(4, 5, 4, 5);
            btnSendFeedback.Name = "btnSendFeedback";
            btnSendFeedback.Size = new Size(163, 73);
            btnSendFeedback.TabIndex = 2;
            btnSendFeedback.Text = "Send";
            btnSendFeedback.UseVisualStyleBackColor = true;
            btnSendFeedback.Click += btnSendFeedback_Click;
            // 
            // txtFeedback
            // 
            txtFeedback.Location = new Point(56, 437);
            txtFeedback.Margin = new Padding(4, 5, 4, 5);
            txtFeedback.Multiline = true;
            txtFeedback.Name = "txtFeedback";
            txtFeedback.Size = new Size(453, 227);
            txtFeedback.TabIndex = 1;
            // 
            // pnlScan
            // 
            pnlScan.BackgroundImage = Properties.Resources.cherry_blossom;
            pnlScan.BackgroundImageLayout = ImageLayout.Stretch;
            pnlScan.Controls.Add(btnStopScan);
            pnlScan.Controls.Add(btnScanRam);
            pnlScan.Controls.Add(btnAddToWhitelist);
            pnlScan.Controls.Add(lblUnsignedCount);
            pnlScan.Controls.Add(listUnsignedFiles);
            pnlScan.Controls.Add(btnStartScan);
            pnlScan.Controls.Add(lblCurrentScan);
            pnlScan.Location = new Point(146, 0);
            pnlScan.Margin = new Padding(4, 5, 4, 5);
            pnlScan.Name = "pnlScan";
            pnlScan.Size = new Size(924, 865);
            pnlScan.TabIndex = 7;
            // 
            // btnStopScan
            // 
            btnStopScan.Location = new Point(657, 579);
            btnStopScan.Name = "btnStopScan";
            btnStopScan.Size = new Size(133, 68);
            btnStopScan.TabIndex = 6;
            btnStopScan.Text = "button4";
            btnStopScan.UseVisualStyleBackColor = true;
            // 
            // btnScanRam
            // 
            btnScanRam.Location = new Point(432, 645);
            btnScanRam.Margin = new Padding(4, 5, 4, 5);
            btnScanRam.Name = "btnScanRam";
            btnScanRam.Size = new Size(125, 53);
            btnScanRam.TabIndex = 5;
            btnScanRam.Text = "ScanRam";
            btnScanRam.UseVisualStyleBackColor = true;
            btnScanRam.Click += btnScanRam_Click;
            // 
            // btnAddToWhitelist
            // 
            btnAddToWhitelist.Location = new Point(564, 173);
            btnAddToWhitelist.Margin = new Padding(4, 5, 4, 5);
            btnAddToWhitelist.Name = "btnAddToWhitelist";
            btnAddToWhitelist.Size = new Size(149, 38);
            btnAddToWhitelist.TabIndex = 4;
            btnAddToWhitelist.Text = "AddToWhitelist";
            btnAddToWhitelist.UseVisualStyleBackColor = true;
            btnAddToWhitelist.Click += btnAddToWhitelist_Click;
            // 
            // lblUnsignedCount
            // 
            lblUnsignedCount.AutoSize = true;
            lblUnsignedCount.Location = new Point(136, 93);
            lblUnsignedCount.Margin = new Padding(4, 0, 4, 0);
            lblUnsignedCount.Name = "lblUnsignedCount";
            lblUnsignedCount.Size = new Size(59, 25);
            lblUnsignedCount.TabIndex = 3;
            lblUnsignedCount.Text = "label2";
            // 
            // listUnsignedFiles
            // 
            listUnsignedFiles.FormattingEnabled = true;
            listUnsignedFiles.HorizontalScrollbar = true;
            listUnsignedFiles.Location = new Point(80, 293);
            listUnsignedFiles.Margin = new Padding(4, 5, 4, 5);
            listUnsignedFiles.Name = "listUnsignedFiles";
            listUnsignedFiles.Size = new Size(743, 279);
            listUnsignedFiles.TabIndex = 2;
            listUnsignedFiles.DoubleClick += listUnsignedFiles_DoubleClick;
            // 
            // btnStartScan
            // 
            btnStartScan.Location = new Point(311, 645);
            btnStartScan.Margin = new Padding(4, 5, 4, 5);
            btnStartScan.Name = "btnStartScan";
            btnStartScan.Size = new Size(113, 53);
            btnStartScan.TabIndex = 1;
            btnStartScan.Text = "button4";
            btnStartScan.UseVisualStyleBackColor = true;
            btnStartScan.Click += btnStartScan_Click;
            // 
            // lblCurrentScan
            // 
            lblCurrentScan.AutoSize = true;
            lblCurrentScan.Location = new Point(136, 138);
            lblCurrentScan.Margin = new Padding(4, 0, 4, 0);
            lblCurrentScan.Name = "lblCurrentScan";
            lblCurrentScan.Size = new Size(63, 25);
            lblCurrentScan.TabIndex = 0;
            lblCurrentScan.Text = "Empty";
            // 
            // pnlHome
            // 
            pnlHome.BackgroundImage = Properties.Resources.cherry_blossom;
            pnlHome.BackgroundImageLayout = ImageLayout.Stretch;
            pnlHome.Controls.Add(btnWin11Menu);
            pnlHome.Controls.Add(btnWin10Menu);
            pnlHome.Controls.Add(groupBox4);
            pnlHome.Controls.Add(Chipset);
            pnlHome.Controls.Add(Gpu);
            pnlHome.Controls.Add(Windows);
            pnlHome.Controls.Add(btnOptimize);
            pnlHome.Controls.Add(groupBox1);
            pnlHome.Controls.Add(groupBox2);
            pnlHome.Controls.Add(lstLog);
            pnlHome.Location = new Point(146, 0);
            pnlHome.Margin = new Padding(4, 5, 4, 5);
            pnlHome.Name = "pnlHome";
            pnlHome.Size = new Size(924, 865);
            pnlHome.TabIndex = 9;
            pnlHome.Paint += pnlHome_Paint;
            // 
            // btnWin11Menu
            // 
            btnWin11Menu.Location = new Point(777, 14);
            btnWin11Menu.Name = "btnWin11Menu";
            btnWin11Menu.Size = new Size(135, 61);
            btnWin11Menu.TabIndex = 18;
            btnWin11Menu.Text = "Win11 Right Click";
            btnWin11Menu.UseVisualStyleBackColor = true;
            // 
            // btnWin10Menu
            // 
            btnWin10Menu.Location = new Point(619, 12);
            btnWin10Menu.Name = "btnWin10Menu";
            btnWin10Menu.Size = new Size(135, 61);
            btnWin10Menu.TabIndex = 17;
            btnWin10Menu.Text = "Win10 Right Click";
            btnWin10Menu.UseVisualStyleBackColor = true;
            btnWin10Menu.Click += btnWin10Menu_Click_1;
            // 
            // groupBox4
            // 
            groupBox4.BackColor = Color.Silver;
            groupBox4.Controls.Add(label4);
            groupBox4.Controls.Add(chkDisk);
            groupBox4.Controls.Add(chkPower);
            groupBox4.Controls.Add(chkGaming);
            groupBox4.Controls.Add(chkRam);
            groupBox4.Location = new Point(331, 325);
            groupBox4.Margin = new Padding(4, 5, 4, 5);
            groupBox4.Name = "groupBox4";
            groupBox4.Padding = new Padding(4, 5, 4, 5);
            groupBox4.Size = new Size(203, 205);
            groupBox4.TabIndex = 16;
            groupBox4.TabStop = false;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(36, 2);
            label4.Margin = new Padding(4, 0, 4, 0);
            label4.Name = "label4";
            label4.Size = new Size(0, 25);
            label4.TabIndex = 15;
            label4.Click += label4_Click_1;
            // 
            // Chipset
            // 
            Chipset.AutoSize = true;
            Chipset.BackColor = Color.Silver;
            Chipset.Location = new Point(33, 178);
            Chipset.Margin = new Padding(4, 0, 4, 0);
            Chipset.Name = "Chipset";
            Chipset.Size = new Size(123, 25);
            Chipset.TabIndex = 12;
            Chipset.Text = "Chipset Driver";
            Chipset.Click += Chipset_Click;
            // 
            // Gpu
            // 
            Gpu.AutoSize = true;
            Gpu.BackColor = Color.Silver;
            Gpu.Location = new Point(33, 130);
            Gpu.Margin = new Padding(4, 0, 4, 0);
            Gpu.Name = "Gpu";
            Gpu.Size = new Size(98, 25);
            Gpu.TabIndex = 11;
            Gpu.Text = "GPU Driver";
            // 
            // Windows
            // 
            Windows.AutoSize = true;
            Windows.BackColor = Color.Silver;
            Windows.Location = new Point(33, 78);
            Windows.Margin = new Padding(4, 0, 4, 0);
            Windows.Name = "Windows";
            Windows.Size = new Size(149, 25);
            Windows.TabIndex = 10;
            Windows.Text = "Windows Version";
            // 
            // pnlCpux
            // 
            pnlCpux.BackgroundImage = Properties.Resources.cherry_blossom;
            pnlCpux.BackgroundImageLayout = ImageLayout.Stretch;
            pnlCpux.Controls.Add(btnGetDiskDetails);
            pnlCpux.Controls.Add(btnGetCpuDetails);
            pnlCpux.Controls.Add(listDiskHealth);
            pnlCpux.Controls.Add(txtCpuDetails);
            pnlCpux.Location = new Point(146, 0);
            pnlCpux.Margin = new Padding(4, 5, 4, 5);
            pnlCpux.Name = "pnlCpux";
            pnlCpux.Size = new Size(924, 865);
            pnlCpux.TabIndex = 22;
            // 
            // btnGetDiskDetails
            // 
            btnGetDiskDetails.Location = new Point(299, 260);
            btnGetDiskDetails.Margin = new Padding(4, 5, 4, 5);
            btnGetDiskDetails.Name = "btnGetDiskDetails";
            btnGetDiskDetails.Size = new Size(187, 55);
            btnGetDiskDetails.TabIndex = 4;
            btnGetDiskDetails.Text = "Get Disk Details";
            btnGetDiskDetails.UseVisualStyleBackColor = true;
            btnGetDiskDetails.Click += button5_Click;
            // 
            // btnGetCpuDetails
            // 
            btnGetCpuDetails.Location = new Point(299, 678);
            btnGetCpuDetails.Margin = new Padding(4, 5, 4, 5);
            btnGetCpuDetails.Name = "btnGetCpuDetails";
            btnGetCpuDetails.Size = new Size(187, 55);
            btnGetCpuDetails.TabIndex = 1;
            btnGetCpuDetails.Text = "Get CPU Details";
            btnGetCpuDetails.UseVisualStyleBackColor = true;
            btnGetCpuDetails.Click += btnGetCpuDetails_Click;
            // 
            // txtCpuDetails
            // 
            txtCpuDetails.Location = new Point(80, 332);
            txtCpuDetails.Margin = new Padding(4, 5, 4, 5);
            txtCpuDetails.Multiline = true;
            txtCpuDetails.Name = "txtCpuDetails";
            txtCpuDetails.ReadOnly = true;
            txtCpuDetails.ScrollBars = ScrollBars.Vertical;
            txtCpuDetails.Size = new Size(678, 301);
            txtCpuDetails.TabIndex = 0;
            txtCpuDetails.WordWrap = false;
            txtCpuDetails.TextChanged += txtCpuDetails_TextChanged;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1070, 865);
            Controls.Add(pnlHome);
            Controls.Add(pnlScan);
            Controls.Add(pnlAbout);
            Controls.Add(pnlCpu);
            Controls.Add(pnlCpux);
            Controls.Add(pnlMenu);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(4, 5, 4, 5);
            MaximizeBox = false;
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "More FPS";
            Load += Form1_Load;
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox2.PerformLayout();
            pnlMenu.ResumeLayout(false);
            pnlMenu.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)trackBarVolume).EndInit();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            pnlCpu.ResumeLayout(false);
            pnlCpu.PerformLayout();
            pnlAbout.ResumeLayout(false);
            pnlAbout.PerformLayout();
            pnlScan.ResumeLayout(false);
            pnlScan.PerformLayout();
            pnlHome.ResumeLayout(false);
            pnlHome.PerformLayout();
            groupBox4.ResumeLayout(false);
            groupBox4.PerformLayout();
            pnlCpux.ResumeLayout(false);
            pnlCpux.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private GroupBox groupBox1;
        private Label lblWindows;
        private Label lblChipset;
        private Label lblGpu;
        private Label lblStatus;
        private Button btnOptimize;
        private ListBox lstLog;
        private GroupBox groupBox2;
        private CheckBox ChkServices;
        private CheckBox chkPower;
        private CheckBox chkGaming;
        private CheckBox chkPrivacy;
        private CheckBox chkVisual;
        private Panel pnlMenu;
        private Panel pnlHome;
        private Button btnAbout;
        private Button btnHome;
        private CheckBox chkStartUp;
        private CheckBox chkNetwork;
        private CheckBox chkRam;
        private CheckBox chkDisk;
        private Panel pnlAbout;
        private Label Chipset;
        private Label Gpu;
        private Label Windows;
        private Label label4;
        private GroupBox groupBox4;
        private Panel pnlIndicator;
        private Label label5;
        private Button btnSendFeedback;
        private TextBox txtFeedback;
        private Button button1;
        private Button button2;
        private TrackBar trackBarVolume;
        private Button btnMusic;
        private Panel pnlCpu;
        private Button button3;
        private Button btnStartBenchmark;
        private ListBox listBoxScores;
        private Label lblStatusTest;
        private Label lblCpuName;
        private Label lblTimer;
        private Label lblMultiResult;
        private Label lblSingleResult;
        private Button RefleshBtn;
        private Panel pnlCpux;
        private TextBox txtCpuDetails;
        private Button btnGetCpuDetails;
        private Button btnDiskAndCpu;
        private TextBox listDiskHealth;
        private Button btnJPN;
        private Button btnGetDiskDetails;
        private TextBox about;
        private PictureBox pictureBox1;
        private Panel pnlScan;
        private Label lblCurrentScan;
        private Button btnStartScan;
        private ListBox listUnsignedFiles;
        private Button btnScan;
        private Label lblUnsignedCount;
        private Button btnAddToWhitelist;
        private Label btnWebsite;
        private Button btnScanRam;
        private Button btnStopScan;
        private Label label1;
        private Button btnWin11Menu;
        private Button btnWin10Menu;
    }
}
