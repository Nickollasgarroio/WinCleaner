// WinCleaner - MainForm.cs: main window (results, overview, settings), scanning and deletion.
//
// Copyright (c) 2026 Nickollasgarroio - https://github.com/Nickollasgarroio
// Support the project: https://buymeacoffee.com/nickollasgarroio
//
// License: WinCleaner Non-Commercial License (see the LICENSE file).
// - Free to use, modify, fork and share, for non-commercial purposes only.
// - Selling it, or using it in a paid product or service, requires written permission.
// - Keep this notice and the LICENSE file in every copy and fork.
// - Keep, visible in the app, the GitHub link above and the Buy Me a Coffee icon with its link.
// - Modified versions must say they were changed.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace WinCleaner
{
    class MainForm : Form
    {
        // Categories (internal keys in English; the displayed text goes through L.T).
        const string CatFiles = "Largest files", CatDirs = "Largest folders", CatTemp = "Temporary files",
            CatTempDirs = "Cache / temp folders", CatVideo = "Videos", CatAudio = "Audio", CatImage = "Images",
            CatArchive = "Installers and archives", CatOld = "Old (unchanged for 1+ year)", CatFolder = "Folder contents";
        static readonly string[] Cats = { CatFiles, CatDirs, CatTemp, CatTempDirs, CatVideo, CatAudio, CatImage, CatArchive, CatOld, CatFolder };

        static readonly HashSet<string> TempExt = Set(".tmp", ".temp", ".bak", ".old", ".dmp", ".chk", ".log", ".etl", ".crdownload", ".part", ".partial");
        static readonly HashSet<string> TempDirNames = Set("temp", "tmp", "cache", "caches", "cache2", "crashdumps", "crashpad", "inetcache",
            "code cache", "gpucache", "shadercache", "d3dscache", "dxcache", "glcache", "logs", "minidump", "downloading", "$windows.~bt", "$windows.~ws");
        static readonly HashSet<string> VideoExt = Set(".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg", ".ts");
        static readonly HashSet<string> AudioExt = Set(".wav", ".mp3", ".flac", ".aif", ".aiff", ".ogg", ".m4a", ".wma", ".aac", ".opus");
        static readonly HashSet<string> ImageExt = Set(".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tif", ".tiff", ".psd", ".raw", ".cr2", ".nef", ".heic", ".webp");
        static readonly HashSet<string> ArchiveExt = Set(".iso", ".zip", ".rar", ".7z", ".tar", ".gz", ".exe", ".msi", ".cab", ".img", ".dmg", ".ipsw");
        static HashSet<string> Set(params string[] s) { return new HashSet<string>(s, StringComparer.OrdinalIgnoreCase); }
        static readonly string[] ColNames = { "Name", "Size", "Path", "Modified", "Notes" };

        static readonly bool IsAdmin = new System.Security.Principal.WindowsPrincipal(
            System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

        // Controls
        Panel content, footer, ovPage, setPage, scanBar, browseBar;
        DropDown cbDrive = new DropDown(), ovDrive = new DropDown();
        TextBox txtSearch = new TextBox();
        PillButton btnFolder, btnScan, btnCancel, btnDelete, btnProtected, btnOvScan, btnOverview, btnSettings, btnAdmin, btnStop, btnUp, btnVersion;
        TabButton tabFiles, tabDirs, tabMore;
        NumberBox numTop = new NumberBox();
        CheckBox chkRecycle = new CheckBox();
        Label lblStatus = new Label(), lblSel = new Label(), lblScanTitle = new Label(), lblScanPath = new Label(), lblBrowse = new Label(), ovDirsTitle;
        ProgressBar progress = new ProgressBar();
        ListView lv = new ListView();
        ImageList icons = new ImageList();
        ContextMenuStrip menu = new ContextMenuStrip(), filterMenu = new ContextMenuStrip();
        System.Windows.Forms.Timer uiTimer = new System.Windows.Forms.Timer();
        UsageView usage = new UsageView();
        BarList dirsList = new BarList(), filesList = new BarList();
        Panel protWrap, credits;
        const string GitHubUrl = "https://github.com/Nickollasgarroio", CoffeeUrl = "https://buymeacoffee.com/nickollasgarroio";

        // State
        volatile bool cancel;
        volatile string currentDir = "";
        long scannedFiles, scannedBytes;
        int topN;
        DateTime oldLimit;
        string currentCat = CatFiles, lastScanRoot, browsePath, mftError;
        bool scanning, filling;
        int sortCol = 1, browseGen;
        bool sortDesc = true;
        Dictionary<string, SortedSet<Entry>> tops = new Dictionary<string, SortedSet<Entry>>();
        HashSet<string> checkedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ConcurrentDictionary<string, long> dirSizes = new ConcurrentDictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        List<Entry> rootChildren = new List<Entry>();
        Stopwatch scanWatch = new Stopwatch();
        List<Release> releases; // null until a check succeeds
        bool updateBusy;
        string updateStatus = "";
        ContextMenuStrip versionMenu;
        Protection protection;
        string protFile = Path.Combine(Application.StartupPath, "protected.txt");

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "WinCleaner";
            Font = new Font("Segoe UI", 10f);
            BackColor = UI.Bg; ForeColor = UI.Text;
            ClientSize = new Size(UI.Px(1240), UI.Px(820));
            MinimumSize = new Size(UI.Px(1000), UI.Px(620));
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            LoadProtection();

            BuildResults();
            BuildOverview();
            BuildSettings();
            BuildScanBar();
            BuildCredits();
            Controls.Add(setPage); Controls.Add(ovPage); Controls.Add(content); Controls.Add(scanBar); Controls.Add(footer); Controls.Add(credits);
            BuildMenu();
            BuildFilterMenu();

            uiTimer.Interval = 250;
            uiTimer.Tick += delegate {
                var el = scanWatch.Elapsed;
                lblScanTitle.Text = cancel ? L.T("Stopping the scan...") :
                    L.F("Scanning {0}  ·  {1:N0} files  ·  {2}  ·  {3}", lastScanRoot, Interlocked.Read(ref scannedFiles),
                        Fmt(Interlocked.Read(ref scannedBytes)), string.Format("{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds));
                lblScanPath.Text = L.T("Now in: ") + currentDir;
            };

            SetView(CatFiles);
            UpdateHeaders();
            UpdateDeleteButton();
            UpdateSelectionLabel();
            if (Environment.GetCommandLineArgs().Any(a => a.Equals("--overview", StringComparison.OrdinalIgnoreCase)))
                Shown += delegate { ShowPage(1); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (UI.Dark) Native.DarkTitle(Handle);
        }

        // Text boxes and lists follow the theme.
        static T Themed<T>(T c) where T : Control
        {
            c.BackColor = UI.Card; c.ForeColor = UI.Text;
            return c;
        }

        static Label Title(string text, float size)
        {
            return new Label { Text = text, Font = new Font("Segoe UI", size, FontStyle.Bold), ForeColor = UI.Text, AutoSize = true };
        }

        // ================= Results page =================

        void BuildResults()
        {
            content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(32), UI.Px(20), UI.Px(32), UI.Px(8)) };

            // Header with buttons on the right
            var header = new Panel { Dock = DockStyle.Top, Height = UI.Px(92) };
            var title = Title(L.T("Disk cleanup"), 22f); title.Location = new Point(0, 0);
            header.Controls.Add(title);
            header.Controls.Add(new Label { Text = L.T("Find the files and folders that take up the most space."), Font = new Font("Segoe UI", 11.5f), ForeColor = UI.Muted, AutoSize = true, Location = new Point(UI.Px(2), UI.Px(52)) });
            btnOverview = new PillButton(L.T("Overview"), UI.GPie, PillButton.Kind.Secondary);
            btnSettings = new PillButton(L.T("Settings"), "\uE713", PillButton.Kind.Secondary);
            btnAdmin = new PillButton(L.T("Fast mode (admin)"), "\uE7EF", PillButton.Kind.Secondary) { Visible = !IsAdmin };
            foreach (var b in new[] { btnOverview, btnSettings, btnAdmin }) { header.Controls.Add(b); b.BringToFront(); }
            new ToolTip().SetToolTip(btnAdmin, L.T("Reopens WinCleaner as administrator to read the NTFS index (MFT): scanning a whole drive becomes much faster."));
            header.Resize += delegate {
                btnOverview.Location = new Point(header.Width - btnOverview.Width, UI.Px(8));
                btnSettings.Location = new Point(btnOverview.Left - btnSettings.Width - UI.Px(12), UI.Px(8));
                btnAdmin.Location = new Point(btnSettings.Left - btnAdmin.Width - UI.Px(12), UI.Px(8));
            };
            btnOverview.Click += delegate { ShowPage(1); };
            btnSettings.Click += delegate { ShowPage(2); };
            btnAdmin.Click += delegate { RestartApp(true); };

            // Scan card
            var scanWrap = new Panel { Dock = DockStyle.Top, Height = UI.Px(96), Padding = new Padding(0, 0, 0, UI.Px(20)) };
            var scanCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(18), UI.Px(17), UI.Px(18), UI.Px(2)) };
            var scanFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = UI.Card };
            SetupDriveCombo(cbDrive, UI.Px(330));
            cbDrive.Margin = new Padding(0, 0, UI.Px(12), 0);
            foreach (var d in DriveInfo.GetDrives())
                if (d.IsReady)
                {
                    string name = string.IsNullOrEmpty(d.VolumeLabel) ? L.T("Local Disk") : d.VolumeLabel;
                    cbDrive.Items.Add(new DriveItem { Path = d.RootDirectory.FullName,
                        Label = string.Format("{0} ({1})  ·  {2}", name, d.Name.TrimEnd('\\'), L.F("{0} free", Fmt(d.AvailableFreeSpace))) });
                }
            if (cbDrive.Items.Count > 0) cbDrive.SelectedIndex = 0;
            btnFolder = new PillButton(L.T("Choose folder"), UI.GFolder, PillButton.Kind.Secondary) { Margin = new Padding(0, 0, UI.Px(12), 0) };
            btnScan = new PillButton(L.T("Scan"), UI.GSearch, PillButton.Kind.Primary) { Margin = new Padding(0, 0, UI.Px(12), 0), Extra = UI.Px(20) };
            btnScan.Fit();
            btnCancel = new PillButton(L.T("Cancel"), null, PillButton.Kind.Secondary) { Enabled = false, Margin = new Padding(0), Extra = UI.Px(16) };
            btnCancel.Fit();
            var sep = new Panel { Width = 1, Height = UI.Px(34), BackColor = UI.Border, Margin = new Padding(UI.Px(20), UI.Px(3), UI.Px(20), 0) };
            var lblTop = new Label { Text = L.T("Items per category"), AutoSize = true, Font = new Font("Segoe UI", 10.5f), Margin = new Padding(0, UI.Px(10), UI.Px(12), 0) };
            numTop.Minimum = 10; numTop.Maximum = 5000; numTop.Value = 300; numTop.Width = UI.Px(84);
            numTop.Margin = new Padding(0);
            scanFlow.Controls.AddRange(new Control[] { cbDrive, btnFolder, btnScan, btnCancel, sep, lblTop, numTop });
            scanCard.Controls.Add(scanFlow);
            scanWrap.Controls.Add(scanCard);
            btnFolder.Click += delegate { ChooseFolder(); };
            btnScan.Click += delegate { StartScan(); };
            btnCancel.Click += delegate { StopScan(); };

            // Tabs, search and protected items
            var toolbar = new Panel { Dock = DockStyle.Top, Height = UI.Px(62), Padding = new Padding(0, 0, 0, UI.Px(16)) };
            var tabs = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
            tabFiles = new TabButton(L.T(CatFiles)); tabDirs = new TabButton(L.T(CatDirs)); tabMore = new TabButton(L.T("More filters") + "  ▾");
            tabs.Controls.AddRange(new Control[] { tabFiles, tabDirs, tabMore });
            btnProtected = new PillButton(L.T("Protected items"), UI.GShield, PillButton.Kind.Secondary) { Dock = DockStyle.Right };
            var searchHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(28), UI.Px(3), UI.Px(28), UI.Px(3)) };
            var searchCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(12), 0, UI.Px(10), 0) };
            var searchIcon = new Label { Text = UI.GSearch, Font = UI.IconFont(13f), ForeColor = UI.Muted, Dock = DockStyle.Left, Width = UI.Px(30), TextAlign = ContentAlignment.MiddleLeft, BackColor = UI.Card };
            var searchInner = new Panel { Dock = DockStyle.Fill, BackColor = UI.Card };
            txtSearch.BorderStyle = BorderStyle.None; txtSearch.Font = new Font("Segoe UI", 11f);
            Themed(txtSearch);
            searchInner.Controls.Add(txtSearch);
            searchInner.Resize += delegate { txtSearch.Width = searchInner.Width; txtSearch.Top = (searchInner.Height - txtSearch.Height) / 2; };
            searchCard.Controls.Add(searchInner); searchCard.Controls.Add(searchIcon);
            searchHost.Controls.Add(searchCard);
            toolbar.Controls.Add(searchHost); toolbar.Controls.Add(btnProtected); toolbar.Controls.Add(tabs);
            tabFiles.Click += delegate { SetView(CatFiles); };
            tabDirs.Click += delegate { SetView(CatDirs); };
            tabMore.Click += delegate { filterMenu.Show(tabMore, new Point(0, tabMore.Height)); };
            btnProtected.Click += delegate { ShowPage(2); setPage.ScrollControlIntoView(protWrap); };
            txtSearch.TextChanged += delegate { Fill(); };
            txtSearch.HandleCreated += delegate { Native.SendMessage(txtSearch.Handle, 0x1501, (IntPtr)1, L.T("Search by name or path")); };

            // Navigation bar (only in "Folder contents")
            browseBar = new Panel { Dock = DockStyle.Top, Height = UI.Px(54), Padding = new Padding(0, 0, 0, UI.Px(12)), Visible = false };
            btnUp = new PillButton(L.T("Up one folder"), "\uE74A", PillButton.Kind.Secondary) { Dock = DockStyle.Left };
            var btnOpenHere = new PillButton(L.T("Open in Explorer"), UI.GFolder, PillButton.Kind.Secondary) { Dock = DockStyle.Right };
            lblBrowse.Dock = DockStyle.Fill; lblBrowse.TextAlign = ContentAlignment.MiddleLeft; lblBrowse.AutoEllipsis = true;
            lblBrowse.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold); lblBrowse.Padding = new Padding(UI.Px(14), 0, 0, 0);
            browseBar.Controls.Add(lblBrowse); browseBar.Controls.Add(btnOpenHere); browseBar.Controls.Add(btnUp);
            btnUp.Click += delegate {
                if (browsePath == null || browsePath.Length <= 3) return;
                Browse(Protection.ParentOf(browsePath));
            };
            btnOpenHere.Click += delegate { if (browsePath != null) Explorer("\"" + browsePath + "\""); };

            // List
            var listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(2)) };
            lv.View = View.Details; lv.FullRowSelect = true; lv.CheckBoxes = true; lv.Dock = DockStyle.Fill;
            lv.BorderStyle = BorderStyle.None; lv.Font = new Font("Segoe UI", 10.5f);
            Themed(lv);
            icons.ColorDepth = ColorDepth.Depth32Bit; icons.ImageSize = new Size(UI.Px(26), UI.Px(26));
            lv.SmallImageList = icons;
            int[] widths = { 320, 120, 460, 160, 110 };
            for (int i = 0; i < ColNames.Length; i++) lv.Columns.Add(L.T(ColNames[i]), UI.Px(widths[i]));
            lv.ContextMenuStrip = menu;
            Native.Theme(lv);
            if (UI.Dark)
            {
                // The dark ListView theme keeps the header text black: draw the header ourselves, rows stay default.
                lv.OwnerDraw = true;
                lv.DrawColumnHeader += (s, e) => {
                    using (var b = new SolidBrush(UI.Card)) e.Graphics.FillRectangle(b, e.Bounds);
                    using (var p = new Pen(UI.Border))
                    {
                        e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + UI.Px(4), e.Bounds.Right - 1, e.Bounds.Bottom - UI.Px(4));
                        e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                    }
                    var r = new Rectangle(e.Bounds.X + UI.Px(6), e.Bounds.Y, e.Bounds.Width - UI.Px(8), e.Bounds.Height);
                    TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, r, UI.Muted,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                };
                lv.DrawItem += (s, e) => { e.DrawDefault = true; };
                lv.DrawSubItem += (s, e) => { e.DrawDefault = true; };
            }
            listCard.Controls.Add(lv);
            lv.DoubleClick += delegate {
                var sel = Selected();
                if (sel.Count == 0) return;
                if (sel[0].IsDir) Browse(sel[0].Path); else OpenEntry(sel[0]);
            };
            lv.ColumnClick += (s, e) => { sortDesc = sortCol == e.Column ? !sortDesc : true; sortCol = e.Column; SortList(); };
            // A double-click opens the item; the ListView would also toggle its checkbox, so block that.
            bool dblClick = false;
            lv.MouseDown += (s, e) => { dblClick = e.Clicks > 1; };
            lv.MouseUp += (s, e) => { dblClick = false; };
            lv.ItemCheck += (s, e) => {
                if (dblClick) { e.NewValue = e.CurrentValue; return; }
                if (!filling && e.NewValue == CheckState.Checked && IsProt((Entry)lv.Items[e.Index].Tag))
                    e.NewValue = CheckState.Unchecked;
            };
            lv.ItemChecked += (s, e) => {
                if (filling) return;
                var en = (Entry)e.Item.Tag;
                if (e.Item.Checked) checkedPaths.Add(en.Path); else checkedPaths.Remove(en.Path);
                UpdateSelectionLabel();
            };

            // Status line
            var statusBar = new Panel { Dock = DockStyle.Bottom, Height = UI.Px(34), Padding = new Padding(UI.Px(2), UI.Px(10), 0, UI.Px(4)) };
            lblStatus.Dock = DockStyle.Fill; lblStatus.ForeColor = UI.Muted; lblStatus.Font = new Font("Segoe UI", 9.5f); lblStatus.AutoEllipsis = true;
            lblStatus.Text = L.T("Choose a drive or folder and click Scan. Right-click an item for more options.");
            statusBar.Controls.Add(lblStatus);

            content.Controls.Add(listCard); content.Controls.Add(statusBar); content.Controls.Add(browseBar);
            content.Controls.Add(toolbar); content.Controls.Add(scanWrap); content.Controls.Add(header);

            // Footer
            footer = new Panel { Dock = DockStyle.Bottom, Height = UI.Px(80), BackColor = UI.Card, Padding = new Padding(UI.Px(32), UI.Px(16), UI.Px(32), UI.Px(16)) };
            footer.Paint += (s, e) => { using (var p = new Pen(UI.Border)) e.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
            lblSel.Dock = DockStyle.Fill; lblSel.TextAlign = ContentAlignment.MiddleLeft; lblSel.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            var footRight = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, BackColor = UI.Card };
            chkRecycle.Text = L.T("Send to Recycle Bin"); chkRecycle.Checked = true; chkRecycle.AutoSize = true;
            chkRecycle.Font = new Font("Segoe UI", 11f); chkRecycle.Margin = new Padding(0, UI.Px(12), UI.Px(28), 0); chkRecycle.Cursor = Cursors.Hand;
            chkRecycle.ForeColor = UI.Text;
            btnDelete = new PillButton(L.T("Delete"), UI.GDelete, PillButton.Kind.Primary) { Margin = new Padding(0), Height = UI.Px(48), Extra = UI.Px(24) };
            footRight.Controls.AddRange(new Control[] { chkRecycle, btnDelete });
            footer.Controls.Add(lblSel); footer.Controls.Add(footRight);
            chkRecycle.CheckedChanged += delegate { UpdateDeleteButton(); };
            btnDelete.Click += delegate { DeleteEntries(checkedPaths.Select(FindEntry).Where(e => e != null).ToList()); };
        }

        void BuildScanBar()
        {
            scanBar = new Panel { Dock = DockStyle.Bottom, Height = UI.Px(78), BackColor = UI.Card, Visible = false,
                Padding = new Padding(UI.Px(32), UI.Px(12), UI.Px(32), UI.Px(12)) };
            scanBar.Paint += (s, e) => { using (var p = new Pen(UI.Border)) e.Graphics.DrawLine(p, 0, 0, scanBar.Width, 0); };
            btnStop = new PillButton(L.T("Stop scan"), "\uE71A", PillButton.Kind.Danger) { Dock = DockStyle.Right, Extra = UI.Px(16) };
            btnStop.Fit();
            var info = new Panel { Dock = DockStyle.Fill, BackColor = UI.Card, Padding = new Padding(0, 0, UI.Px(24), 0) };
            lblScanTitle.Dock = DockStyle.Top; lblScanTitle.Height = UI.Px(24); lblScanTitle.Font = new Font("Segoe UI", 11f, FontStyle.Bold); lblScanTitle.ForeColor = UI.Text;
            lblScanPath.Dock = DockStyle.Top; lblScanPath.Height = UI.Px(22); lblScanPath.Font = new Font("Segoe UI", 9.5f); lblScanPath.ForeColor = UI.Muted; lblScanPath.AutoEllipsis = true;
            progress.Dock = DockStyle.Bottom; progress.Height = UI.Px(6); progress.Style = ProgressBarStyle.Marquee; progress.MarqueeAnimationSpeed = 25;
            info.Controls.Add(progress); info.Controls.Add(lblScanPath); info.Controls.Add(lblScanTitle);
            scanBar.Controls.Add(info); scanBar.Controls.Add(btnStop);
            btnStop.Click += delegate { StopScan(); };
        }

        // Credits bar at the bottom of the window (all pages): GitHub on the left, Buy Me a Coffee on the right.
        void BuildCredits()
        {
            credits = new Panel { Dock = DockStyle.Bottom, Height = UI.Px(44), BackColor = UI.Bg, Padding = new Padding(UI.Px(32), UI.Px(2), UI.Px(28), UI.Px(2)) };
            credits.Paint += (s, e) => { using (var p = new Pen(UI.Border)) e.Graphics.DrawLine(p, 0, 0, credits.Width, 0); };
            var left = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = UI.Bg };
            btnVersion = new PillButton("v" + Updater.Current, "\uE895", PillButton.Kind.Secondary) { Font = new Font("Segoe UI", 9.5f), Height = UI.Px(32), Margin = new Padding(0, UI.Px(4), UI.Px(16), 0) };
            btnVersion.Fit();
            btnVersion.Click += delegate { ShowVersionMenu(); };
            Shown += delegate { Task.Run((Action)Updater.CleanUp); CheckUpdates(); };
            left.Controls.Add(btnVersion);
            left.Controls.Add(new Label { Text = "WinCleaner  ·  " + L.T("Made by"), AutoSize = true, ForeColor = UI.Muted, Font = new Font("Segoe UI", 9.5f), Margin = new Padding(0, UI.Px(10), 0, 0) });
            var gitHub = GitHubLink(9.5f); gitHub.Margin = new Padding(0, UI.Px(10), 0, 0);
            left.Controls.Add(gitHub);
            var coffee = new CoffeeButton(true) { Dock = DockStyle.Right };
            credits.Controls.Add(left); credits.Controls.Add(coffee);
            // On launch, a balloon invites the user to support the project.
            Shown += delegate {
                var wait = new System.Windows.Forms.Timer { Interval = 1500 };
                wait.Tick += delegate {
                    wait.Stop(); wait.Dispose();
                    if (!coffee.IsHandleCreated || !coffee.Visible) return;
                    var tip = new ToolTip { IsBalloon = true, ToolTipIcon = ToolTipIcon.None };
                    tip.Show(L.T("Consider buying me a coffee! Thank you!") + " ☕", coffee, coffee.Width / 2, -UI.Px(4) - coffee.Height, 6000);
                    coffee.Bounce();
                };
                wait.Start();
            };
        }

        // ================= Updates =================

        // Newer release than the running one, or null.
        Release NewRelease { get { return releases == null ? null : releases.FirstOrDefault(r => r.Version > Updater.Current); } }

        void SetUpdateStatus(string text)
        {
            updateStatus = text;
            btnVersion.Style = NewRelease != null && !updateBusy ? PillButton.Kind.Primary : PillButton.Kind.Secondary;
            btnVersion.Text = "v" + Updater.Current + "  ·  " + text;
            btnVersion.Invalidate();
        }

        async void CheckUpdates()
        {
            if (updateBusy) return;
            updateBusy = true;
            SetUpdateStatus(L.T("Checking..."));
            bool ok = true;
            try { releases = await Task.Run(() => Updater.Fetch()); }
            catch { ok = false; } // offline or GitHub unavailable: only shown in the status
            updateBusy = false;
            if (IsDisposed) return;
            var latest = NewRelease;
            SetUpdateStatus(!ok ? L.T("Could not check for updates") : latest != null ? L.F("{0} available", latest.Name) : L.T("Up to date"));
        }

        void ShowVersionMenu()
        {
            if (versionMenu != null) versionMenu.Dispose();
            versionMenu = new ContextMenuStrip();
            versionMenu.Items.Add(new ToolStripMenuItem(L.F("Version {0} installed", "v" + Updater.Current)) { Enabled = false });
            var latest = NewRelease;
            if (latest != null)
            {
                var update = new ToolStripMenuItem(L.F("Update to {0}", latest.Name)) { Enabled = !updateBusy && !scanning };
                MenuRenderer.SetIcon(update, "\uE896", UI.Blue);
                update.Click += delegate { InstallRelease(latest); };
                versionMenu.Items.Add(update);
            }
            var check = new ToolStripMenuItem(L.T("Check for updates")) { Enabled = !updateBusy };
            MenuRenderer.SetIcon(check, "\uE72C", UI.Muted);
            check.Click += delegate { CheckUpdates(); };
            versionMenu.Items.Add(check);

            var others = releases == null ? new List<Release>() : releases.Where(r => r.Version != Updater.Current && r != latest).ToList();
            var other = new ToolStripMenuItem(L.T("Other versions")) { Enabled = !updateBusy && !scanning && releases != null };
            MenuRenderer.SetIcon(other, "\uE7A7", UI.Muted);
            foreach (var r in others)
            {
                var release = r;
                other.DropDownItems.Add(new ToolStripMenuItem(r.Name, null, delegate { InstallRelease(release); }));
            }
            if (others.Count == 0) other.DropDownItems.Add(new ToolStripMenuItem(L.T("No other versions available")) { Enabled = false });
            versionMenu.Items.Add(other);
            versionMenu.Items.Add(new ToolStripMenuItem(updateStatus) { Enabled = false });
            MenuRenderer.Style(versionMenu);
            MenuRenderer.Style(other.DropDown);
            versionMenu.Show(btnVersion, new Point(0, -UI.Px(4)), ToolStripDropDownDirection.AboveRight);
        }

        async void InstallRelease(Release r)
        {
            if (updateBusy || scanning) return;
            if (MessageBox.Show(this, L.F("Install version {0}? WinCleaner will restart and the current scan results will be lost.", r.Name), "WinCleaner",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            updateBusy = true;
            Enabled = false; // no scan or deletion may start while the app is being replaced
            SetUpdateStatus(L.F("Installing {0}...", r.Name));
            string error = null;
            try { await Task.Run(() => Updater.Install(r, IsAdmin ? "" : "--no-admin")); }
            catch (Exception ex) { error = ex.Message; }
            updateBusy = false;
            Enabled = true;
            if (error == null) { Close(); return; }
            SetUpdateStatus(L.T("Update failed"));
            MessageBox.Show(this, L.F("Could not install the update: {0}", error), "WinCleaner", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        static LinkLabel GitHubLink(float size)
        {
            var l = new LinkLabel { Text = "github.com/Nickollasgarroio", AutoSize = true, Font = new Font("Segoe UI", size, FontStyle.Bold),
                LinkColor = UI.Blue, ActiveLinkColor = UI.BlueHover, VisitedLinkColor = UI.Blue, LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(0, UI.Px(6), 0, 0) };
            l.LinkClicked += delegate { OpenUrl(GitHubUrl); };
            return l;
        }

        static void OpenUrl(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { } }

        // Yellow button in the Buy Me a Coffee style.
        class CoffeeButton : Control
        {
            bool hover, iconOnly;
            float lift;          // bounce offset, in pixels
            int frame = -1;      // animation frame (-1 = idle)
            System.Windows.Forms.Timer every = new System.Windows.Forms.Timer { Interval = 5000 }, anim = new System.Windows.Forms.Timer { Interval = 16 };

            // iconOnly: just the yellow circle with the cup (footer), bouncing every 5 s.
            public CoffeeButton(bool iconOnly)
            {
                this.iconOnly = iconOnly;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
                Text = "Buy me a coffee"; Font = new Font("Segoe UI", 9.5f, FontStyle.Bold); Cursor = Cursors.Hand; BackColor = UI.Bg;
                Width = iconOnly ? UI.Px(40) : TextRenderer.MeasureText(Text, Font).Width + UI.Px(44);
                new ToolTip().SetToolTip(this, "Buy me a coffee  ·  " + CoffeeUrl);
                anim.Tick += delegate {
                    frame++;
                    const int n = 36; // ~0.6 s: two bounces, the second one smaller
                    if (frame >= n) { frame = -1; lift = 0; anim.Stop(); }
                    else { float t = frame / (float)n; lift = (float)Math.Abs(Math.Sin(t * Math.PI * 2)) * UI.Px(7) * (1 - t * 0.6f); }
                    Invalidate();
                };
                if (iconOnly) { every.Tick += delegate { Bounce(); }; every.Start(); }
            }

            public void Bounce() { if (frame < 0) { frame = 0; anim.Start(); } }

            protected override void Dispose(bool disposing) { if (disposing) { every.Dispose(); anim.Dispose(); } base.Dispose(disposing); }
            protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnClick(EventArgs e) { OpenUrl(CoffeeUrl); base.OnClick(e); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                RectangleF r;
                if (iconOnly) { float d = Math.Min(Width, Height) - UI.Px(10); r = new RectangleF((Width - d) / 2, Height - d - UI.Px(2) - lift, d, d); }
                else r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using (var path = UI.Round(r, r.Height / 2))
                using (var b = new SolidBrush(hover ? Color.FromArgb(255, 207, 0) : Color.FromArgb(255, 221, 0)))
                    g.FillPath(b, path);
                // draw the cup
                float w = UI.Px(12), ch = UI.Px(11);
                float cx = iconOnly ? r.X + (r.Width - w) / 2 - UI.Px(1) : UI.Px(12), cy = (iconOnly ? r.Y + r.Height / 2 : Height / 2f) - UI.Px(6);
                var ink = Color.FromArgb(13, 12, 34);
                using (var p = new Pen(ink, UI.Px(2)))
                {
                    g.DrawLine(p, cx, cy + UI.Px(1), cx + w, cy + UI.Px(1));
                    g.DrawLine(p, cx + UI.Px(1), cy + UI.Px(1), cx + UI.Px(3), cy + ch);
                    g.DrawLine(p, cx + w - UI.Px(1), cy + UI.Px(1), cx + w - UI.Px(3), cy + ch);
                    g.DrawLine(p, cx + UI.Px(3), cy + ch, cx + w - UI.Px(3), cy + ch);
                    g.DrawArc(p, cx + w - UI.Px(3), cy + UI.Px(3), UI.Px(6), UI.Px(5), -90, 180);
                }
                if (!iconOnly) TextRenderer.DrawText(g, Text, Font, new Rectangle(UI.Px(30), 0, Width - UI.Px(34), Height), ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
        }

        static void SetupDriveCombo(DropDown cb, int width)
        {
            cb.Width = width;
            cb.TextOf = o => ((DriveItem)o).Label;
            cb.GlyphOf = o => ((DriveItem)o).IsFolder ? UI.GFolder : UI.GDrive;
        }

        void ChooseFolder()
        {
            using (var fb = new FolderBrowserDialog())
            {
                if (fb.ShowDialog(this) != DialogResult.OK) return;
                var existing = cbDrive.Items.Cast<DriveItem>().FirstOrDefault(i => i.IsFolder);
                if (existing != null) cbDrive.Items.Remove(existing);
                var item = new DriveItem { Path = fb.SelectedPath, Label = fb.SelectedPath, IsFolder = true };
                cbDrive.Items.Add(item);
                cbDrive.SelectedItem = item;
            }
        }

        void BuildFilterMenu()
        {
            foreach (var c in Cats.Skip(2))
            {
                string cat = c;
                var mi = new ToolStripMenuItem(L.T(cat)) { Tag = cat };
                mi.Click += delegate {
                    if (cat == CatFolder && browsePath == null) return;
                    SetView(cat);
                };
                filterMenu.Items.Add(mi);
            }
            MenuRenderer.Style(filterMenu);
            filterMenu.Opening += delegate {
                foreach (ToolStripMenuItem mi in filterMenu.Items)
                {
                    mi.Checked = (string)mi.Tag == currentCat;
                    if ((string)mi.Tag == CatFolder) mi.Enabled = browsePath != null;
                }
            };
        }

        void SetView(string cat)
        {
            currentCat = cat;
            tabFiles.Selected = cat == CatFiles;
            tabDirs.Selected = cat == CatDirs;
            tabMore.Selected = !tabFiles.Selected && !tabDirs.Selected;
            tabMore.Text = (tabMore.Selected ? L.T(cat) : L.T("More filters")) + "  ▾";
            tabFiles.Invalidate(); tabDirs.Invalidate(); tabMore.Invalidate();
            browseBar.Visible = cat == CatFolder && browsePath != null;
            if (browseBar.Visible) { lblBrowse.Text = browsePath; btnUp.Enabled = browsePath.Length > 3; }
            Fill();
        }

        void BuildMenu()
        {
            var miOpen = new ToolStripMenuItem(L.T("Open folder in Explorer"));
            var miBrowse = new ToolStripMenuItem(L.T("View folder contents"));
            var miParent = new ToolStripMenuItem(L.T("Show in containing folder"));
            var miCopy = new ToolStripMenuItem(L.T("Copy path"));
            var miCheck = new ToolStripMenuItem(L.T("Mark / unmark for deletion"));
            var miFolderAll = new ToolStripMenuItem(L.T("Select all files in this folder"));
            var miAll = new ToolStripMenuItem(L.T("Mark all in list"));
            var miNone = new ToolStripMenuItem(L.T("Unmark all"));
            var miProtect = new ToolStripMenuItem(L.T("Protect this item"));
            var miDelete = new ToolStripMenuItem(L.T("Delete..."));
            menu.Items.AddRange(new ToolStripItem[] { miOpen, miBrowse, miParent, miCopy, new ToolStripSeparator(),
                miCheck, miFolderAll, miAll, miNone, miProtect, new ToolStripSeparator(), miDelete });
            MenuRenderer.Style(menu);
            miOpen.Font = new Font(menu.Font, FontStyle.Bold);
            miDelete.ForeColor = UI.Red;
            MenuRenderer.SetIcon(miOpen, "\uE838", UI.Blue);
            MenuRenderer.SetIcon(miBrowse, "\uE8B7", UI.Text);
            MenuRenderer.SetIcon(miParent, "\uE8DA", UI.Text);
            MenuRenderer.SetIcon(miCopy, "\uE8C8", UI.Text);
            MenuRenderer.SetIcon(miCheck, "\uE739", UI.Text);
            MenuRenderer.SetIcon(miFolderAll, "\uE762", UI.Text);
            MenuRenderer.SetIcon(miAll, "\uE73A", UI.Text);
            MenuRenderer.SetIcon(miNone, "\uE894", UI.Text);
            MenuRenderer.SetIcon(miProtect, UI.GShield, UI.Text);
            MenuRenderer.SetIcon(miDelete, UI.GDelete, UI.Red);

            menu.Opening += (s, e) => {
                var sel = Selected();
                if (sel.Count == 0) { e.Cancel = true; return; }
                bool anyProt = sel.Any(IsProt);
                miProtect.Enabled = miDelete.Enabled = miCheck.Enabled = !anyProt;
                miParent.Visible = sel[0].IsDir;
            };
            miOpen.Click += delegate { OpenInExplorer(); };
            miBrowse.Click += delegate { var e = Selected()[0]; Browse(e.IsDir ? e.Path : Protection.ParentOf(e.Path)); };
            miParent.Click += delegate { var e = Selected()[0]; Explorer("/select,\"" + e.Path + "\""); };
            miCopy.Click += delegate { Clipboard.SetText(string.Join(Environment.NewLine, Selected().Select(x => x.Path))); };
            miCheck.Click += delegate { foreach (ListViewItem it in lv.SelectedItems) it.Checked = !it.Checked; };
            miFolderAll.Click += delegate { var e = Selected()[0]; SelectAllInFolder(e.IsDir ? e.Path : Protection.ParentOf(e.Path)); };
            miAll.Click += delegate { foreach (ListViewItem it in lv.Items) it.Checked = true; };
            miNone.Click += delegate { checkedPaths.Clear(); Fill(); };
            miProtect.Click += delegate {
                var lines = ReadUserLines();
                lines.AddRange(Selected().Select(x => x.Path));
                SaveUserLines(lines);
                Fill();
            };
            miDelete.Click += delegate { DeleteEntries(Selected()); };
        }

        List<Entry> Selected() { return lv.SelectedItems.Cast<ListViewItem>().Select(i => (Entry)i.Tag).ToList(); }

        // ================= Browse inside a folder =================

        // Shows the folders and files of "folder". Folder sizes come from the last scan; missing ones are computed in the background.
        void Browse(string folder)
        {
            var set = new SortedSet<Entry>(new BySize());
            var unknown = new List<Entry>();
            Native.WIN32_FIND_DATAW fd;
            IntPtr h = Native.FindFirstFileExW(Native.LongPath(folder.TrimEnd('\\')) + "\\*", 1, out fd, 0, IntPtr.Zero, 2);
            if (h == Native.INVALID) { MessageBox.Show(this, L.T("Could not read the folder:") + "\n" + folder); return; }
            try
            {
                do
                {
                    string name = fd.cFileName;
                    if (name == "." || name == ".." || (fd.dwFileAttributes & 0x400) != 0) continue;
                    string full = folder.EndsWith("\\") ? folder + name : folder + "\\" + name;
                    var e = new Entry { Path = full, Modified = Native.FromFileTime(fd.ftWriteHigh, fd.ftWriteLow) };
                    if ((fd.dwFileAttributes & 0x10) != 0)
                    {
                        e.IsDir = true;
                        long sz;
                        if (dirSizes.TryGetValue(full, out sz)) e.Size = sz; else { e.Size = -1; unknown.Add(e); }
                    }
                    else e.Size = ((long)fd.nFileSizeHigh << 32) | fd.nFileSizeLow;
                    set.Add(e);
                } while (Native.FindNextFileW(h, out fd));
            }
            finally { Native.FindClose(h); }

            browsePath = folder;
            tops[CatFolder] = set;
            int gen = ++browseGen;
            filling = true; txtSearch.Text = ""; filling = false;
            SetView(CatFolder);
            lblStatus.Text = L.F("{0} folders and {1} files in {2}. Double-click a folder to open it.",
                set.Count(x => x.IsDir), set.Count(x => !x.IsDir), folder);

            // Computes in the background the size of folders the scan did not cover.
            foreach (var e in unknown)
            {
                var entry = e;
                Task.Factory.StartNew(() => {
                    long size = SizeOf(entry.Path, gen);
                    if (gen != browseGen) return;
                    dirSizes[entry.Path] = size;
                    BeginInvoke(new Action(() => {
                        if (gen != browseGen) return;
                        set.Remove(entry); entry.Size = size; set.Add(entry);
                        if (currentCat == CatFolder) Fill();
                    }));
                });
            }
        }

        long SizeOf(string path, int gen)
        {
            long total = 0;
            var subs = new List<string>();
            Native.WIN32_FIND_DATAW fd;
            IntPtr h = Native.FindFirstFileExW(Native.LongPath(path.TrimEnd('\\')) + "\\*", 1, out fd, 0, IntPtr.Zero, 2);
            if (h == Native.INVALID) return 0;
            try
            {
                do
                {
                    if (gen != browseGen) return total;
                    string name = fd.cFileName;
                    if (name == "." || name == ".." || (fd.dwFileAttributes & 0x400) != 0) continue;
                    if ((fd.dwFileAttributes & 0x10) != 0) subs.Add(path.TrimEnd('\\') + "\\" + name);
                    else total += ((long)fd.nFileSizeHigh << 32) | fd.nFileSizeLow;
                } while (Native.FindNextFileW(h, out fd));
            }
            finally { Native.FindClose(h); }
            foreach (var s in subs) total += SizeOf(s, gen);
            return total;
        }

        // Opens the folder in the list and checks all its files (folders stay unchecked).
        void SelectAllInFolder(string folder)
        {
            Browse(folder);
            if (browsePath != folder) return;
            var files = tops[CatFolder].Where(e => !e.IsDir && !IsProt(e)).ToList();
            foreach (var e in files) checkedPaths.Add(e.Path);
            Fill();
            lblStatus.Text = L.F("{0} files in {1} marked. Protected items are left out.", files.Count, folder);
        }

        // ================= Overview =================

        void BuildOverview()
        {
            ovPage = new Panel { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(32), UI.Px(14), UI.Px(32), UI.Px(24)), Visible = false };

            var titleRow = new Panel { Dock = DockStyle.Top, Height = UI.Px(80) };
            var t = Title(L.T("Disk overview"), 22f); t.Location = new Point(0, UI.Px(10));
            titleRow.Controls.Add(t);
            var right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
            SetupDriveCombo(ovDrive, UI.Px(360));
            ovDrive.Margin = new Padding(0, UI.Px(14), UI.Px(12), 0);
            foreach (DriveItem it in cbDrive.Items) if (!it.IsFolder) ovDrive.Items.Add(it);
            if (ovDrive.Items.Count > 0) ovDrive.SelectedIndex = 0;
            ovDrive.SelectedIndexChanged += delegate { RefreshOverview(); };
            btnOvScan = new PillButton(L.T("Scan"), UI.GSearch, PillButton.Kind.Primary) { Margin = new Padding(0, UI.Px(14), 0, 0), Extra = UI.Px(20) };
            btnOvScan.Fit();
            btnOvScan.Click += delegate { cbDrive.SelectedItem = ovDrive.SelectedItem; StartScan(); };
            right.Controls.AddRange(new Control[] { ovDrive, btnOvScan });
            titleRow.Controls.Add(right);

            var usageWrap = new Panel { Dock = DockStyle.Top, Height = UI.Px(320), Padding = new Padding(0, UI.Px(6), 0, UI.Px(20)) };
            var usageCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(2)) };
            usage.Dock = DockStyle.Fill; usage.BackColor = UI.Card;
            usageCard.Controls.Add(usage);
            usageWrap.Controls.Add(usageCard);

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            filesList.BarColor = UI.Teal; dirsList.BarColor = UI.Blue;
            dirsList.BackColor = filesList.BackColor = UI.Card;
            dirsList.RowOpened += e => { ShowPage(0); Browse(e.Path); };
            filesList.RowOpened += OpenEntry;
            ovDirsTitle = new Label();
            grid.Controls.Add(ListCard(ovDirsTitle, L.T(CatDirs), dirsList, new Padding(0, 0, UI.Px(10), 0)), 0, 0);
            grid.Controls.Add(ListCard(new Label(), L.T(CatFiles), filesList, new Padding(UI.Px(10), 0, 0, 0)), 1, 0);

            ovPage.Controls.Add(grid); ovPage.Controls.Add(usageWrap); ovPage.Controls.Add(titleRow); ovPage.Controls.Add(BackRow(1));
        }

        // Top row of the pages: "← Back" on the left and shortcuts to the other pages on the right.
        Control BackRow(int page)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = UI.Px(52) };
            var nav = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
            var bClean = new PillButton(L.T("Disk cleanup"), UI.GDelete, PillButton.Kind.Secondary) { Margin = new Padding(UI.Px(12), 0, 0, 0) };
            bClean.Click += delegate { ShowPage(0); };
            if (page == 1)
            {
                var bSet = new PillButton(L.T("Settings"), "\uE713", PillButton.Kind.Secondary) { Margin = new Padding(0) };
                bSet.Click += delegate { ShowPage(2); };
                nav.Controls.Add(bSet);
            }
            else
            {
                var bOv = new PillButton(L.T("Overview"), UI.GPie, PillButton.Kind.Secondary) { Margin = new Padding(0) };
                bOv.Click += delegate { ShowPage(1); };
                nav.Controls.Add(bOv);
            }
            nav.Controls.Add(bClean);
            var row = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            bar.Controls.Add(row); bar.Controls.Add(nav);
            var icon = new Label { Text = UI.GBack, Font = UI.IconFont(13f), AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, UI.Px(8), UI.Px(10), 0) };
            var text = new Label { Text = L.T("Back to results"), Font = new Font("Segoe UI", 11.5f), AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, UI.Px(5), 0, 0) };
            icon.Click += delegate { ShowPage(0); };
            text.Click += delegate { ShowPage(0); };
            row.Controls.AddRange(new Control[] { icon, text });
            return bar;
        }

        static Card ListCard(Label title, string text, BarList list, Padding margin)
        {
            var c = new Card { Dock = DockStyle.Fill, Margin = margin, Padding = new Padding(UI.Px(24), UI.Px(16), UI.Px(24), UI.Px(8)) };
            title.Text = text; title.Dock = DockStyle.Top; title.Height = UI.Px(48); title.AutoEllipsis = true;
            title.Font = new Font("Segoe UI", 15f, FontStyle.Bold); title.ForeColor = UI.Text; title.BackColor = UI.Card;
            list.Dock = DockStyle.Fill;
            c.Controls.Add(list); c.Controls.Add(title);
            return c;
        }

        // 0 = results, 1 = overview, 2 = settings
        void ShowPage(int page)
        {
            if (page == 1)
            {
                var cur = cbDrive.SelectedItem as DriveItem;
                if (cur != null)
                {
                    string root = Protection.RootOf(cur.Path) + "\\";
                    var match = ovDrive.Items.Cast<DriveItem>().FirstOrDefault(i => i.Path.Equals(root, StringComparison.OrdinalIgnoreCase));
                    if (match != null) ovDrive.SelectedItem = match;
                }
                RefreshOverview();
            }
            content.Visible = footer.Visible = page == 0;
            ovPage.Visible = page == 1;
            setPage.Visible = page == 2;
        }

        void RefreshOverview()
        {
            var it = ovDrive.SelectedItem as DriveItem;
            if (it == null) return;
            try { var di = new DriveInfo(it.Path); usage.Total = di.TotalSize; usage.Free = di.TotalFreeSpace; } catch { }
            usage.Invalidate();
            bool has = !scanning && lastScanRoot != null && tops.ContainsKey(CatFiles) &&
                string.Equals(Protection.RootOf(lastScanRoot) + "\\", it.Path, StringComparison.OrdinalIgnoreCase);
            string msg = L.T(scanning ? "Scanning the drive..." : "Click Scan to see the largest folders and files on this drive.");
            dirsList.Rows = has ? rootChildren.OrderByDescending(e => e.Size).Take(6).Select(MakeRow).ToList() : new List<BarList.Row>();
            filesList.Rows = has ? tops[CatFiles].Reverse().Take(6).Select(MakeRow).ToList() : new List<BarList.Row>();
            dirsList.Empty = filesList.Empty = msg;
            bool isRoot = has && lastScanRoot.Length <= 3;
            ovDirsTitle.Text = has && !isRoot ? L.F("Largest folders in {0}", Path.GetFileName(lastScanRoot.TrimEnd('\\'))) : L.T(CatDirs);
            dirsList.Invalidate(); filesList.Invalidate();
        }

        BarList.Row MakeRow(Entry e)
        {
            int i = IconIndex(e);
            return new BarList.Row { Name = Path.GetFileName(e.Path.TrimEnd('\\')), Size = e.Size, Entry = e, Icon = i >= 0 ? icons.Images[i] : null };
        }

        // ================= Settings =================

        void BuildSettings()
        {
            setPage = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(UI.Px(32), UI.Px(14), UI.Px(32), UI.Px(24)), Visible = false };
            Native.Theme(setPage);

            var titleRow = new Panel { Dock = DockStyle.Top, Height = UI.Px(76) };
            var t = Title(L.T("Settings"), 22f); t.Location = new Point(0, UI.Px(8));
            titleRow.Controls.Add(t);

            // Language
            var cbLang = new DropDown { Width = UI.Px(320) };
            cbLang.Items.AddRange(L.Names);
            cbLang.SelectedIndex = Math.Max(0, Array.IndexOf(L.Codes, Settings.Lang));
            cbLang.SelectedIndexChanged += delegate {
                Settings.Lang = L.Codes[cbLang.SelectedIndex];
                Settings.Save();
                AskRestart();
            };
            var langWrap = SettingsCard(L.T("Language"), UI.Px(132), cbLang);

            // Appearance
            var chkDark = new CheckBox { Text = L.T("Dark mode"), Checked = Settings.Dark, AutoSize = true, Font = new Font("Segoe UI", 11f), Cursor = Cursors.Hand, ForeColor = UI.Text };
            chkDark.CheckedChanged += delegate { Settings.Dark = chkDark.Checked; Settings.Save(); AskRestart(); };
            var appWrap = SettingsCard(L.T("Appearance"), UI.Px(124), chkDark);

            // Scanning
            var chkFast = new CheckBox { Text = L.T("Always open in fast mode (asks for administrator permission on launch)"), Checked = Settings.FastMode, AutoSize = true, Font = new Font("Segoe UI", 11f), Cursor = Cursors.Hand, ForeColor = UI.Text };
            chkFast.CheckedChanged += delegate { Settings.FastMode = chkFast.Checked; Settings.Save(); };
            var scanSetWrap = SettingsCard(L.T("Scanning"), UI.Px(124), chkFast);

            // Protected items
            var protCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(24), UI.Px(18), UI.Px(24), UI.Px(18)) };
            var protTitle = Title(L.T("Protected folders and files"), 15f); protTitle.AutoSize = false; protTitle.Dock = DockStyle.Top; protTitle.Height = UI.Px(40); protTitle.BackColor = UI.Card;
            var protDesc = new Label { Text = L.T("Windows items protected by default. Untick an item to allow deleting it (not recommended). Drive roots and the profile folders in Users are always protected."),
                Dock = DockStyle.Top, Height = UI.Px(48), ForeColor = UI.Muted, BackColor = UI.Card };
            var clb = new CheckedListBox { Dock = DockStyle.Top, CheckOnClick = true, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10.5f), IntegralHeight = false, MultiColumn = true, ColumnWidth = UI.Px(330) };
            Themed(clb);
            foreach (var r in Protection.BuiltIn) clb.Items.Add(r, !Settings.Unprotected.Contains(r));
            clb.Height = (int)Math.Ceiling(Protection.BuiltIn.Length / 2.0) * clb.ItemHeight + UI.Px(8);
            clb.ItemCheck += (s, e) => {
                string rule = (string)clb.Items[e.Index];
                if (e.NewValue == CheckState.Unchecked)
                {
                    if (!ConfirmUnprotect(rule)) { e.NewValue = CheckState.Checked; return; }
                    Settings.Unprotected.Add(rule);
                }
                else Settings.Unprotected.Remove(rule);
                Settings.Save();
                LoadProtection();
                checkedPaths.RemoveWhere(p => protection.IsProtected(p));
                Fill();
            };
            var gap = new Panel { Dock = DockStyle.Top, Height = UI.Px(22), BackColor = UI.Card };
            var userTitle = Title(L.T("Your protected items"), 13f); userTitle.AutoSize = false; userTitle.Dock = DockStyle.Top; userTitle.Height = UI.Px(34); userTitle.BackColor = UI.Card;
            var userHelp = new Label { Text = L.T("One item per line. With \\ = path (protects everything inside), e.g. D:\\Projects. Without \\ = name anywhere, accepts * and ?, e.g. *.docx. # = comment."),
                Dock = DockStyle.Top, Height = UI.Px(44), ForeColor = UI.Muted, BackColor = UI.Card };
            var userBox = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Top, Height = UI.Px(170), AcceptsReturn = true,
                Font = new Font("Consolas", 10.5f), BorderStyle = BorderStyle.FixedSingle, Text = string.Join(Environment.NewLine, ReadUserLines()) };
            Themed(userBox);
            var saveRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = UI.Px(58), Padding = new Padding(0, UI.Px(12), 0, 0), BackColor = UI.Card };
            var btnSave = new PillButton(L.T("Save"), null, PillButton.Kind.Primary) { Extra = UI.Px(24) };
            btnSave.Fit();
            var lblSaved = new Label { AutoSize = true, ForeColor = UI.Muted, Margin = new Padding(UI.Px(12), UI.Px(11), 0, 0) };
            saveRow.Controls.AddRange(new Control[] { btnSave, lblSaved });
            btnSave.Click += delegate {
                SaveUserLines(userBox.Lines.ToList());
                checkedPaths.RemoveWhere(p => protection.IsProtected(p));
                Fill();
                lblSaved.Text = L.T("Saved.");
            };
            protCard.Controls.Add(saveRow); protCard.Controls.Add(userBox); protCard.Controls.Add(userHelp); protCard.Controls.Add(userTitle);
            protCard.Controls.Add(gap); protCard.Controls.Add(clb); protCard.Controls.Add(protDesc); protCard.Controls.Add(protTitle);
            int protH = UI.Px(40 + 48 + 22 + 34 + 44 + 170 + 58 + 36) + clb.Height + UI.Px(16);
            protWrap = new Panel { Dock = DockStyle.Top, Height = protH, Padding = new Padding(0, 0, 0, UI.Px(16)) };
            protWrap.Controls.Add(protCard);

            // About
            var about = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = UI.Card };
            var line1 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = UI.Card, Margin = new Padding(0) };
            line1.Controls.Add(new Label { Text = "WinCleaner  ·  " + L.T("Free for non-commercial use.") + "  " + L.T("Made by"), AutoSize = true, ForeColor = UI.Text, Margin = new Padding(0, UI.Px(6), 0, 0) });
            line1.Controls.Add(GitHubLink(10f));
            about.Controls.Add(line1);
            about.Controls.Add(new Label { Text = L.T("If WinCleaner helped you, you can support the project:"), AutoSize = true, ForeColor = UI.Muted, Margin = new Padding(0, UI.Px(14), 0, UI.Px(8)) });
            var coffee = new CoffeeButton(false) { Height = UI.Px(36), BackColor = UI.Card };
            about.Controls.Add(coffee);
            var aboutWrap = SettingsCard(L.T("About"), UI.Px(196), about);

            setPage.Controls.Add(aboutWrap); setPage.Controls.Add(protWrap); setPage.Controls.Add(scanSetWrap); setPage.Controls.Add(appWrap); setPage.Controls.Add(langWrap);
            setPage.Controls.Add(titleRow); setPage.Controls.Add(BackRow(2));
        }

        static Panel SettingsCard(string title, int height, Control body)
        {
            var wrap = new Panel { Dock = DockStyle.Top, Height = height, Padding = new Padding(0, 0, 0, UI.Px(16)) };
            var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(UI.Px(24), UI.Px(18), UI.Px(24), UI.Px(12)) };
            var t = Title(title, 15f); t.AutoSize = false; t.Dock = DockStyle.Top; t.Height = UI.Px(40); t.BackColor = UI.Card;
            var host = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = UI.Card };
            host.Controls.Add(body);
            card.Controls.Add(host); card.Controls.Add(t);
            wrap.Controls.Add(card);
            return wrap;
        }

        void AskRestart()
        {
            if (MessageBox.Show(this, L.T("The app needs to restart to apply this change. Restart now?"), "WinCleaner",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                RestartApp(false);
        }

        void RestartApp(bool asAdmin)
        {
            try
            {
                var psi = new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true };
                if (asAdmin) psi.Verb = "runas";
                Process.Start(psi);
                Close();
            }
            catch (System.ComponentModel.Win32Exception) { } // user declined the UAC prompt
        }

        // Risk dialog: protection is only turned off if the user confirms they understand the risks.
        bool ConfirmUnprotect(string rule)
        {
            using (var f = new Form { Text = L.T("Turn off protection?"), ClientSize = new Size(UI.Px(600), UI.Px(440)), FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
                BackColor = UI.Bg, ForeColor = UI.Text, Font = new Font("Segoe UI", 10.5f), AutoScaleMode = AutoScaleMode.None, Padding = new Padding(UI.Px(24)) })
            {
                if (UI.Dark) f.HandleCreated += delegate { Native.DarkTitle(f.Handle); };
                var head = new Panel { Dock = DockStyle.Top, Height = UI.Px(52) };
                head.Controls.Add(new Label { Text = "\uE7BA", Font = UI.IconFont(24f), ForeColor = Color.FromArgb(230, 140, 20), AutoSize = true, Location = new Point(0, UI.Px(4)) });
                var ht = Title(L.T("Turn off protection?"), 15f); ht.Location = new Point(UI.Px(48), UI.Px(6));
                head.Controls.Add(ht);
                var text = new Label { Dock = DockStyle.Fill, Text = L.F("\"{0}\" is part of Windows or of installed programs.\n\nDeleting files or folders here can:\n•  stop Windows from starting;\n•  break programs and drivers;\n•  cause data loss or require reinstalling Windows.\n\nItems sent to the Recycle Bin can sometimes be restored, but permanently deleted items cannot. Only turn off protection if you know exactly what you are doing.", rule) };
                var chk = new CheckBox { Dock = DockStyle.Bottom, Height = UI.Px(40), Text = L.T("I understand the risks and want to turn off protection"), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = UI.Text };
                var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = UI.Px(52), FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, UI.Px(8), 0, 0) };
                var ok = new PillButton(L.T("Turn off protection"), null, PillButton.Kind.Danger) { Enabled = false, Margin = new Padding(UI.Px(10), 0, 0, 0), Extra = UI.Px(16) };
                ok.Fit();
                var keep = new PillButton(L.T("Keep protected"), null, PillButton.Kind.Primary) { Extra = UI.Px(16) };
                keep.Fit();
                btns.Controls.AddRange(new Control[] { ok, keep });
                chk.CheckedChanged += delegate { ok.Enabled = chk.Checked; };
                ok.Click += delegate { if (chk.Checked) f.DialogResult = DialogResult.OK; };
                keep.Click += delegate { f.DialogResult = DialogResult.Cancel; };
                f.Controls.Add(text); f.Controls.Add(chk); f.Controls.Add(btns); f.Controls.Add(head);
                return f.ShowDialog(this) == DialogResult.OK;
            }
        }

        // ================= Protection =================

        List<string> ReadUserLines()
        {
            // Older versions saved this list as protegidos.txt: rename it on first run.
            string legacy = Path.Combine(Application.StartupPath, "protegidos.txt");
            if (!File.Exists(protFile) && File.Exists(legacy)) try { File.Move(legacy, protFile); } catch { }
            if (!File.Exists(protFile))
                File.WriteAllLines(protFile, new[] {
                    "# Items protected by WinCleaner (one per line).",
                    "# With \\  = path: protects the folder/file and everything inside. E.g. D:\\Projects",
                    "# Without \\  = name, matches anywhere, accepts * and ?. E.g. *.docx",
                    "" });
            return File.ReadAllLines(protFile).ToList();
        }

        void SaveUserLines(List<string> lines) { File.WriteAllLines(protFile, lines); LoadProtection(); checkedPaths.RemoveWhere(p => protection.IsProtected(p)); }
        void LoadProtection() { protection = new Protection(ReadUserLines()); }
        bool IsProt(Entry e) { return protection.IsProtected(e.Path); }

        // ================= Scanning =================

        void StartScan()
        {
            var item = cbDrive.SelectedItem as DriveItem;
            if (item == null || !Directory.Exists(item.Path)) { MessageBox.Show(this, L.T("Choose a valid drive or folder.")); return; }
            string scanRoot = Path.GetFullPath(item.Path);
            topN = (int)numTop.Value;
            oldLimit = DateTime.Now.AddYears(-1);
            tops.Clear();
            foreach (var c in Cats) tops[c] = new SortedSet<Entry>(new BySize());
            checkedPaths.Clear();
            dirSizes.Clear();
            browsePath = null; browseGen++;
            scannedFiles = 0; scannedBytes = 0; cancel = false;
            rootChildren = new List<Entry>();
            lastScanRoot = scanRoot;
            if (currentCat == CatFolder) SetView(CatFiles);
            lv.Items.Clear();
            UpdateSelectionLabel();
            SetBusy(true);
            RefreshOverview();

            // Fast mode (MFT): whole NTFS drive with the app running as administrator.
            bool tryMft = IsAdmin && scanRoot.Length <= 3 && IsNtfs(scanRoot);
            var t = new Thread(() => {
                var sw = Stopwatch.StartNew();
                string mode = "parallel";
                if (tryMft)
                {
                    try { ScanMft(scanRoot); mode = "fast (MFT)"; }
                    catch (OperationCanceledException) { mode = "fast (MFT)"; }
                    catch (Exception ex)
                    {
                        mftError = ex.Message; // if the MFT read fails, redo the scan in parallel mode
                        foreach (var c in Cats) tops[c] = new SortedSet<Entry>(new BySize());
                        rootChildren = new List<Entry>();
                        dirSizes.Clear();
                        scannedFiles = 0; scannedBytes = 0;
                        dirSizes[scanRoot] = ScanDir(scanRoot, 0, DateTime.MinValue);
                    }
                }
                else dirSizes[scanRoot] = ScanDir(scanRoot, 0, DateTime.MinValue);
                sw.Stop();
                BeginInvoke(new Action(() => FinishScan(sw.Elapsed, mode)));
            }, 16 * 1024 * 1024);
            t.IsBackground = true;
            t.Start();
        }

        static bool IsNtfs(string p) { try { return new DriveInfo(p).DriveFormat == "NTFS"; } catch { return false; } }

        // Parallel mode: native listing API (fast and long-path safe); the first levels run in parallel.
        long ScanDir(string path, int depth, DateTime mod)
        {
            if (cancel) return 0;
            currentDir = path;
            long total = 0;
            var subdirs = new List<KeyValuePair<string, DateTime>>();
            bool inTempDir = path.Split('\\').Any(s => TempDirNames.Contains(s));

            Native.WIN32_FIND_DATAW fd;
            IntPtr h = Native.FindFirstFileExW(Native.LongPath(path.TrimEnd('\\')) + "\\*", 1, out fd, 0, IntPtr.Zero, 2);
            if (h != Native.INVALID)
            {
                try
                {
                    do
                    {
                        string name = fd.cFileName;
                        if (name == "." || name == "..") continue;
                        if ((fd.dwFileAttributes & 0x400) != 0) continue; // link/junction: do not follow
                        string full = path.EndsWith("\\") ? path + name : path + "\\" + name;
                        DateTime m = Native.FromFileTime(fd.ftWriteHigh, fd.ftWriteLow);
                        if ((fd.dwFileAttributes & 0x10) != 0) { subdirs.Add(new KeyValuePair<string, DateTime>(full, m)); continue; }
                        long len = ((long)fd.nFileSizeHigh << 32) | fd.nFileSizeLow;
                        total += len;
                        Interlocked.Increment(ref scannedFiles);
                        Interlocked.Add(ref scannedBytes, len);
                        AddFile(new Entry { Path = full, Size = len, Modified = m }, name, inTempDir);
                    } while (!cancel && Native.FindNextFileW(h, out fd));
                }
                finally { Native.FindClose(h); }
            }

            if (depth < 3 && subdirs.Count > 1)
            {
                long sub = 0;
                Parallel.ForEach(subdirs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount) },
                    sd => Interlocked.Add(ref sub, ScanDir(sd.Key, depth + 1, sd.Value)));
                total += sub;
            }
            else foreach (var sd in subdirs) total += ScanDir(sd.Key, depth + 1, sd.Value);

            if (depth > 0) AddDir(new Entry { Path = path, Size = total, Modified = mod, IsDir = true }, depth);
            return total;
        }

        void AddFile(Entry e, string name, bool inTempDir)
        {
            string ext = Path.GetExtension(name);
            AddTop(CatFiles, e);
            if (inTempDir || TempExt.Contains(ext) || name.StartsWith("~") || name.Equals("thumbs.db", StringComparison.OrdinalIgnoreCase))
                AddTop(CatTemp, e);
            if (VideoExt.Contains(ext)) AddTop(CatVideo, e);
            else if (AudioExt.Contains(ext)) AddTop(CatAudio, e);
            else if (ImageExt.Contains(ext)) AddTop(CatImage, e);
            else if (ArchiveExt.Contains(ext)) AddTop(CatArchive, e);
            if (e.Modified < oldLimit) AddTop(CatOld, e);
        }

        void AddDir(Entry e, int depth)
        {
            dirSizes[e.Path] = e.Size;
            AddTop(CatDirs, e);
            if (TempDirNames.Contains(e.Path.Substring(e.Path.LastIndexOf('\\') + 1))) AddTop(CatTempDirs, e);
            if (depth == 1) lock (rootChildren) rootChildren.Add(e);
        }

        void AddTop(string cat, Entry e)
        {
            var set = tops[cat];
            lock (set)
            {
                if (set.Count >= topN && e.Size <= set.Min.Size) return;
                set.Add(e);
                if (set.Count > topN) set.Remove(set.Min);
            }
        }

        // Fast mode: reads the NTFS index (MFT) in one pass.
        void ScanMft(string root)
        {
            var m = Mft.Read(root, () => cancel, (done, all) => {
                currentDir = L.F("Reading the NTFS index (MFT): {0}%", all > 0 ? done * 100 / all : 0);
                Interlocked.Exchange(ref scannedFiles, done);
            });
            if (cancel) throw new OperationCanceledException();
            currentDir = L.T("Organizing the results...");
            int n = m.Count;

            // Adds each file's size to every folder above it.
            var dirSize = new long[n];
            long files = 0, bytes = 0;
            for (int i = Mft.FirstUser; i < n; i++)
            {
                if (!m.InUse[i] || m.IsDir[i] || m.Name[i] == null) continue;
                long s = m.Size[i];
                files++; bytes += s;
                int p = m.Parent[i], guard = 0;
                while (p >= 0 && p < n && m.InUse[p] && m.IsDir[p] && guard++ < 512)
                {
                    dirSize[p] += s;
                    if (p == Mft.Root) break;
                    p = m.Parent[p];
                }
            }
            scannedFiles = files; scannedBytes = bytes;

            // Full path (cached for folders) and temp/cache folder flag.
            var dirPath = new string[n];
            var tempFlag = new sbyte[n]; // 1 = no, 2 = yes
            dirPath[Mft.Root] = root.TrimEnd('\\') + "\\";
            tempFlag[Mft.Root] = 1;
            Func<int, string> pathOfDir = d => {
                if (d < 0 || d >= n) return null;
                if (dirPath[d] != null) return dirPath[d];
                var chain = new List<int>();
                int x = d, guard = 0;
                while (x >= 0 && x < n && dirPath[x] == null && m.InUse[x] && m.Name[x] != null && guard++ < 512) { chain.Add(x); x = m.Parent[x]; }
                if (x < 0 || x >= n || dirPath[x] == null) return null; // orphan folder
                for (int k = chain.Count - 1; k >= 0; k--)
                {
                    int c = chain[k], par = m.Parent[c];
                    string pp = dirPath[par];
                    dirPath[c] = pp.EndsWith("\\") ? pp + m.Name[c] : pp + "\\" + m.Name[c];
                    tempFlag[c] = (sbyte)(tempFlag[par] == 2 || TempDirNames.Contains(m.Name[c]) ? 2 : 1);
                }
                return dirPath[d];
            };
            Func<int, string> fullPath = i => {
                string pp = pathOfDir(m.Parent[i]);
                if (pp == null) return null;
                return pp.EndsWith("\\") ? pp + m.Name[i] : pp + "\\" + m.Name[i];
            };

            var cand = new Dictionary<string, List<int>>();
            foreach (var c in Cats) cand[c] = new List<int>();
            for (int i = Mft.FirstUser; i < n; i++)
            {
                if (!m.InUse[i] || m.Name[i] == null) continue;
                if (m.IsDir[i])
                {
                    string dp = pathOfDir(i);
                    if (dp == null) continue;
                    dirSizes[dp] = dirSize[i];
                    cand[CatDirs].Add(i);
                    if (TempDirNames.Contains(m.Name[i])) cand[CatTempDirs].Add(i);
                    continue;
                }
                string name = m.Name[i], ext = Path.GetExtension(name);
                cand[CatFiles].Add(i);
                pathOfDir(m.Parent[i]);
                int pr = m.Parent[i];
                bool inTemp = pr >= 0 && pr < n && tempFlag[pr] == 2;
                if (inTemp || TempExt.Contains(ext) || name.StartsWith("~") || name.Equals("thumbs.db", StringComparison.OrdinalIgnoreCase)) cand[CatTemp].Add(i);
                if (VideoExt.Contains(ext)) cand[CatVideo].Add(i);
                else if (AudioExt.Contains(ext)) cand[CatAudio].Add(i);
                else if (ImageExt.Contains(ext)) cand[CatImage].Add(i);
                else if (ArchiveExt.Contains(ext)) cand[CatArchive].Add(i);
                if (Native.FromFileTime(m.Modified[i]) < oldLimit) cand[CatOld].Add(i);
            }
            dirSizes[root] = bytes;

            var made = new Dictionary<int, Entry>();
            Func<int, Entry> entryOf = i => {
                Entry e;
                if (made.TryGetValue(i, out e)) return e;
                string p = m.IsDir[i] ? pathOfDir(i) : fullPath(i);
                if (p == null) return null;
                e = new Entry { Path = p, IsDir = m.IsDir[i], Size = m.IsDir[i] ? dirSize[i] : m.Size[i], Modified = Native.FromFileTime(m.Modified[i]) };
                made[i] = e;
                return e;
            };
            foreach (var kv in cand)
            {
                if (kv.Key == CatFolder) continue;
                var list = kv.Value;
                bool dirs = kv.Key == CatDirs || kv.Key == CatTempDirs;
                list.Sort((a, b) => (dirs ? dirSize[b] : m.Size[b]).CompareTo(dirs ? dirSize[a] : m.Size[a]));
                foreach (var i in list.Take(topN * 2))
                {
                    var e = entryOf(i);
                    if (e != null) AddTop(kv.Key, e);
                }
            }
            for (int i = Mft.FirstUser; i < n; i++)
                if (m.InUse[i] && m.IsDir[i] && m.Parent[i] == Mft.Root && m.Name[i] != null)
                {
                    var e = entryOf(i);
                    if (e != null) rootChildren.Add(e);
                }
        }

        void FinishScan(TimeSpan elapsed, string mode)
        {
            SetBusy(false);
            Fill();
            RefreshOverview();
            lblStatus.Text = L.T(cancel ? "Cancelled." : "Done:") + " " +
                L.F("{0:N0} files, {1} scanned in {2:N1}s ({3} mode).", scannedFiles, Fmt(scannedBytes), elapsed.TotalSeconds, L.T(mode)) +
                (cancel ? L.T(" Partial result.") : "") +
                (mftError != null ? L.F(" Reading the MFT failed ({0}); used parallel mode instead.", mftError) : "");
            mftError = null;
        }

        void SetBusy(bool busy)
        {
            scanning = busy;
            btnScan.Enabled = btnDelete.Enabled = cbDrive.Enabled = btnFolder.Enabled = btnOvScan.Enabled = ovDrive.Enabled = !busy;
            btnCancel.Enabled = btnStop.Enabled = busy;
            scanBar.Visible = busy;
            if (busy)
            {
                scanWatch.Restart();
                lblScanTitle.Text = L.F("Scanning {0}  ·  {1:N0} files  ·  {2}  ·  {3}", lastScanRoot, 0, Fmt(0), "00:00");
                lblScanPath.Text = L.T("Preparing...");
                lblStatus.Text = L.T("Scanning... see the progress in the bar below.");
                uiTimer.Start();
            }
            else { uiTimer.Stop(); scanWatch.Stop(); }
        }

        void StopScan()
        {
            if (!scanning) return;
            cancel = true;
            btnStop.Enabled = btnCancel.Enabled = false;
            lblScanTitle.Text = L.T("Stopping the scan...");
        }

        // ================= List =================

        int IconIndex(Entry e)
        {
            string key = e.IsDir ? "<folder>" : Path.GetExtension(e.Path).ToLowerInvariant();
            int i = icons.Images.IndexOfKey(key);
            if (i >= 0) return i;
            var bmp = Native.ShellIcon(e.IsDir ? "" : Path.GetExtension(e.Path), e.IsDir);
            if (bmp == null) return -1;
            icons.Images.Add(key, bmp);
            return icons.Images.Count - 1;
        }

        void Fill()
        {
            if (filling) return;
            SortedSet<Entry> set;
            filling = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            if (tops.TryGetValue(currentCat, out set))
            {
                string q = txtSearch.Text.Trim();
                var items = new List<ListViewItem>();
                foreach (var e in set.Reverse())
                {
                    if (q.Length > 0 && e.Path.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    bool prot = IsProt(e);
                    var it = new ListViewItem(Path.GetFileName(e.Path.TrimEnd('\\')), IconIndex(e));
                    it.SubItems.Add(e.Size < 0 ? "…" : Fmt(e.Size));
                    it.SubItems.Add(e.Path);
                    it.SubItems.Add(e.Modified == DateTime.MinValue ? "" : e.Modified.ToString("g"));
                    it.SubItems.Add(prot ? L.T("Protected") : (e.IsDir ? L.T("Folder") : "—"));
                    if (prot) it.ForeColor = UI.ProtFore;
                    it.Tag = e;
                    it.Checked = !prot && checkedPaths.Contains(e.Path);
                    items.Add(it);
                }
                items.Sort(Comparer());
                lv.Items.AddRange(items.ToArray());
            }
            lv.EndUpdate();
            filling = false;
            UpdateSelectionLabel();
        }

        Comparison<ListViewItem> Comparer()
        {
            Comparison<ListViewItem> cmp;
            if (sortCol == 1) cmp = (a, b) => ((Entry)a.Tag).Size.CompareTo(((Entry)b.Tag).Size);
            else if (sortCol == 3) cmp = (a, b) => ((Entry)a.Tag).Modified.CompareTo(((Entry)b.Tag).Modified);
            else { int c = sortCol; cmp = (a, b) => string.Compare(a.SubItems[c].Text, b.SubItems[c].Text, StringComparison.OrdinalIgnoreCase); }
            bool desc = sortDesc;
            return (a, b) => desc ? cmp(b, a) : cmp(a, b);
        }

        void SortList()
        {
            UpdateHeaders();
            var items = lv.Items.Cast<ListViewItem>().ToList();
            items.Sort(Comparer());
            filling = true;
            lv.BeginUpdate(); lv.Items.Clear(); lv.Items.AddRange(items.ToArray()); lv.EndUpdate();
            filling = false;
        }

        void UpdateHeaders()
        {
            for (int i = 0; i < ColNames.Length; i++)
                lv.Columns[i].Text = L.T(ColNames[i]) + (i == sortCol ? (sortDesc ? "  ↓" : "  ↑") : "");
        }

        void UpdateSelectionLabel()
        {
            if (checkedPaths.Count == 0) { lblSel.Text = L.T("No items marked"); lblSel.ForeColor = UI.Muted; return; }
            long total = checkedPaths.Select(FindEntry).Where(e => e != null).Sum(e => Math.Max(0, e.Size));
            lblSel.ForeColor = UI.Text;
            lblSel.Text = L.F(checkedPaths.Count == 1 ? "{0} item selected  •  {1}" : "{0} items selected  •  {1}", checkedPaths.Count, Fmt(total));
        }

        void UpdateDeleteButton()
        {
            btnDelete.Text = L.T(chkRecycle.Checked ? "Delete" : "Delete permanently");
            btnDelete.Style = chkRecycle.Checked ? PillButton.Kind.Primary : PillButton.Kind.Danger;
            btnDelete.Fit();
            btnDelete.Invalidate();
        }

        Entry FindEntry(string path)
        {
            foreach (var s in tops.Values)
                foreach (var e in s)
                    if (e.Path.Equals(path, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        void OpenInExplorer()
        {
            var sel = Selected();
            if (sel.Count > 0) OpenEntry(sel[0]);
        }

        // Folder: opens the folder itself. File: opens its folder with the file selected.
        void OpenEntry(Entry e)
        {
            if (e.IsDir && Directory.Exists(e.Path)) Explorer("\"" + e.Path + "\"");
            else Explorer("/select,\"" + e.Path + "\"");
        }

        static void Explorer(string args) { Process.Start("explorer.exe", args); }

        // ================= Deletion =================

        void DeleteEntries(List<Entry> entries)
        {
            entries = entries.GroupBy(e => e.Path, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
            if (entries.Count == 0) { MessageBox.Show(this, L.T("Tick the box of the items you want to delete.")); return; }

            var blocked = entries.Where(IsProt).ToList();
            if (blocked.Count > 0)
            {
                MessageBox.Show(this, L.T("These items are protected and will not be deleted:") + "\n\n" +
                    string.Join("\n", blocked.Select(b => b.Path)), L.T("Protected"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                entries = entries.Except(blocked).ToList();
                if (entries.Count == 0) return;
            }

            bool recycle = chkRecycle.Checked;
            long total = entries.Sum(e => Math.Max(0, e.Size));
            string list = string.Join("\n", entries.Take(15).Select(e => (e.Size < 0 ? "…" : Fmt(e.Size)) + "   " + e.Path));
            if (entries.Count > 15) list += "\n" + L.F("... and {0} more", entries.Count - 15);
            string msg = (recycle ? L.F("Send {0} items ({1}) to the Recycle Bin?", entries.Count, Fmt(total))
                                  : L.F("PERMANENTLY DELETE {0} items ({1})?", entries.Count, Fmt(total))) +
                         "\n\n" + list + (recycle ? "" : "\n\n" + L.T("This CANNOT be undone."));
            if (MessageBox.Show(this, msg, L.T("Confirm"), MessageBoxButtons.YesNo,
                recycle ? MessageBoxIcon.Question : MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            // One shell operation for everything: Windows shows its own progress dialog (like Explorer).
            // It runs on a separate STA thread so this window keeps repainting meanwhile.
            var paths = entries.Select(e => e.Path.StartsWith(@"\\?\") ? e.Path.Substring(4) : e.Path).ToList();
            IntPtr owner = Handle;
            Enabled = false;
            lblStatus.Text = L.F("Deleting {0} items ({1})...", entries.Count, Fmt(total));
            var worker = new Thread(() =>
            {
                bool aborted = false;
                try { aborted = Native.ShellDelete(owner, paths, recycle); } catch { }
                BeginInvoke((Action)(() => { Enabled = true; AfterDelete(entries, aborted); }));
            });
            worker.SetApartmentState(ApartmentState.STA);
            worker.IsBackground = true;
            worker.Start();
        }

        void AfterDelete(List<Entry> entries, bool aborted)
        {
            var deleted = entries.Where(e => !Directory.Exists(e.Path) && !File.Exists(e.Path)).ToList();
            int failed = entries.Count - deleted.Count;

            Func<Entry, bool> gone = x => deleted.Any(d => x.Path.Equals(d.Path, StringComparison.OrdinalIgnoreCase) ||
                x.Path.StartsWith(d.Path.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
            foreach (var set in tops.Values) set.RemoveWhere(x => gone(x));
            rootChildren.RemoveAll(x => gone(x));
            checkedPaths.RemoveWhere(p => FindEntry(p) == null);
            Fill();
            RefreshOverview();

            lblStatus.Text = L.F("{0} items removed ({1}).", deleted.Count, Fmt(deleted.Sum(e => Math.Max(0, e.Size)))) +
                (aborted ? " " + L.T("Deletion cancelled.") : failed > 0 ? L.F(" {0} failed.", failed) : "");
        }

        static string Fmt(long b) { return UI.Fmt(b); }

        [STAThread]
        static void Main()
        {
            try { Native.SetProcessDPIAware(); } catch { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.Scale = g.DpiX / 96f;
            Settings.Load();
            // Fast mode by default: relaunch asking for administrator rights. If the user declines UAC, keep going without admin.
            var args = Environment.GetCommandLineArgs().Skip(1).ToList();
            if (Settings.FastMode && !IsAdmin && !args.Contains("--no-admin"))
            {
                try
                {
                    args.Add("--no-admin");
                    Process.Start(new ProcessStartInfo(Application.ExecutablePath, string.Join(" ", args)) { Verb = "runas", UseShellExecute = true });
                    return;
                }
                catch (System.ComponentModel.Win32Exception) { }
            }
            if (Settings.Dark) UI.ApplyDark();
            var cultures = new Dictionary<string, string> { { "en", "en-US" }, { "pt", "pt-BR" }, { "es", "es-ES" }, { "ru", "ru-RU" }, { "ja", "ja-JP" }, { "zh", "zh-CN" } };
            try { Thread.CurrentThread.CurrentCulture = new CultureInfo(cultures[Settings.Lang]); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
