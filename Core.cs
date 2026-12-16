// WinCleaner - Core.cs: model, protection rules, MFT reader, native calls and UI controls.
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
// Build: build.ps1 (uses the .NET Framework 4 csc, C# 5 syntax).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace WinCleaner
{
    class Entry
    {
        public string Path;
        public long Size;
        public DateTime Modified;
        public bool IsDir;
    }

    // Orders by size; Min = smallest item, used to keep only the N largest.
    class BySize : IComparer<Entry>
    {
        public int Compare(Entry a, Entry b)
        {
            int c = a.Size.CompareTo(b.Size);
            return c != 0 ? c : string.CompareOrdinal(a.Path, b.Path);
        }
    }

    // Protection rules: lines with "\" are paths (protect everything inside); lines without "\" are names with * and ?.
    class Protection
    {
        public static readonly string[] BuiltIn = {
            @"?:\Windows", @"?:\Program Files", @"?:\Program Files (x86)", @"?:\ProgramData",
            @"?:\System Volume Information", @"?:\$RECYCLE.BIN", @"?:\Recovery", @"?:\Boot", @"?:\EFI",
            @"?:\WindowsApps", @"?:\WpSystem", @"?:\Config.Msi",
            "hiberfil.sys", "pagefile.sys", "swapfile.sys", "bootmgr", "BOOTNXT",
            "DumpStack.log*", "NTUSER.DAT*", "ntuser.ini", "UsrClass.dat*"
        };

        class Rule { public Regex Re; public bool IsPath; }
        List<Rule> rules = new List<Rule>();

        public Protection(IEnumerable<string> userLines)
        {
            foreach (var raw in BuiltIn.Where(r => !Settings.Unprotected.Contains(r)).Concat(userLines))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                bool isPath = l.Contains("\\");
                string pat = "^" + Regex.Escape(l.TrimEnd('\\')).Replace(@"\*", ".*").Replace(@"\?", ".");
                pat += isPath ? @"(\\.*)?$" : "$";
                rules.Add(new Rule { Re = new Regex(pat, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), IsPath = isPath });
            }
        }

        // Root without Path.GetPathRoot (which fails on paths longer than 260 characters).
        public static string RootOf(string path)
        {
            if (path.Length >= 2 && path[1] == ':') return path.Substring(0, 2);
            try { return System.IO.Path.GetPathRoot(path).TrimEnd('\\'); } catch { return ""; }
        }

        public static string ParentOf(string path)
        {
            string p = path.TrimEnd('\\');
            int i = p.LastIndexOf('\\');
            return i <= 2 ? p.Substring(0, Math.Max(i, 0)) + "\\" : p.Substring(0, i);
        }

        public bool IsProtected(string path)
        {
            string full = path.TrimEnd('\\');
            string root = RootOf(full);
            if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return true; // drive root
            string[] seg = full.Split('\\');
            if (seg.Length <= 3 && seg.Length >= 2 && seg[1].Equals("Users", StringComparison.OrdinalIgnoreCase)) return true;
            foreach (var r in rules)
            {
                if (r.IsPath) { if (r.Re.IsMatch(full)) return true; }
                else foreach (var s in seg.Skip(1)) if (r.Re.IsMatch(s)) return true;
            }
            return false;
        }
    }

    // ---------- UI ----------

    static class UI
    {
        public static float Scale = 1f;
        public static int Px(float v) { return (int)Math.Round(v * Scale); }

        // Theme colors (light by default; ApplyDark switches to dark before the window is created).
        public static Color Bg = Color.FromArgb(246, 248, 251), Card = Color.White, Border = Color.FromArgb(214, 220, 229),
            Text = Color.FromArgb(17, 27, 51), Muted = Color.FromArgb(84, 96, 117), Blue = Color.FromArgb(11, 99, 229),
            BlueHover = Color.FromArgb(9, 86, 201), BlueSoft = Color.FromArgb(232, 240, 254), Red = Color.FromArgb(198, 40, 40),
            RedHover = Color.FromArgb(170, 30, 30), Hover = Color.FromArgb(242, 245, 249), DisabledBack = Color.FromArgb(241, 243, 246),
            DisabledFore = Color.FromArgb(160, 168, 181), DisabledBorder = Color.FromArgb(225, 229, 234), BtnBorder = Color.FromArgb(196, 204, 216),
            Track = Color.FromArgb(227, 232, 239), Sep = Color.FromArgb(230, 234, 240), RingBg = Color.FromArgb(220, 230, 248),
            TabHover = Color.FromArgb(238, 241, 246), MenuBorder = Color.FromArgb(222, 227, 234), ProtFore = Color.FromArgb(150, 158, 170),
            Teal = Color.FromArgb(46, 166, 150);
        public static bool Dark;

        public static void ApplyDark()
        {
            Dark = true;
            Bg = Color.FromArgb(24, 26, 31); Card = Color.FromArgb(33, 36, 43); Border = Color.FromArgb(54, 59, 70);
            Text = Color.FromArgb(233, 237, 244); Muted = Color.FromArgb(152, 162, 178); Blue = Color.FromArgb(46, 125, 246);
            BlueHover = Color.FromArgb(76, 146, 255); BlueSoft = Color.FromArgb(36, 54, 88); Red = Color.FromArgb(214, 64, 64);
            RedHover = Color.FromArgb(232, 86, 86); Hover = Color.FromArgb(43, 47, 56); DisabledBack = Color.FromArgb(39, 42, 49);
            DisabledFore = Color.FromArgb(102, 110, 122); DisabledBorder = Color.FromArgb(50, 54, 62); BtnBorder = Color.FromArgb(72, 78, 90);
            Track = Color.FromArgb(52, 57, 68); Sep = Color.FromArgb(46, 50, 60); RingBg = Color.FromArgb(46, 60, 92);
            TabHover = Color.FromArgb(40, 44, 53); MenuBorder = Color.FromArgb(62, 67, 78); ProtFore = Color.FromArgb(108, 115, 128);
            Teal = Color.FromArgb(52, 186, 166);
        }

        static Font iconFont;
        public static Font IconFont(float size)
        {
            if (iconFont == null)
            {
                iconFont = new Font("Segoe Fluent Icons", 10f);
                if (iconFont.Name != "Segoe Fluent Icons") iconFont = new Font("Segoe MDL2 Assets", 10f);
            }
            return new Font(iconFont.FontFamily, size);
        }

        public const string GSearch = "\uE721", GFolder = "\uE8B7", GCancel = "\uE711", GShield = "\uEA18",
            GDelete = "\uE74D", GDrive = "\uEDA2", GDown = "\uE70D";

        public const string GBack = "", GPie = "";

        public static string Fmt(long b)
        {
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = b; int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return v.ToString(i == 0 || v >= 100 ? "0" : "0.0") + " " + u[i];
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Card panel with rounded border.
    class Card : Panel
    {
        public Card() { DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true); BackColor = UI.Card; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Parent != null ? Parent.BackColor : UI.Bg)) e.Graphics.FillRectangle(bg, ClientRectangle);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = UI.Round(r, UI.Px(8)))
            {
                using (var b = new SolidBrush(UI.Card)) e.Graphics.FillPath(b, path);
                using (var pen = new Pen(UI.Border)) e.Graphics.DrawPath(pen, path);
            }
        }
    }

    // Rounded button with an icon (glyph) and text.
    class PillButton : Control
    {
        public enum Kind { Secondary, Primary, Danger }
        public Kind Style;
        public string Glyph;
        public int Extra; // extra width added to the measured size
        bool hover;

        public PillButton(string text, string glyph, Kind style)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5f);
            Text = text; Glyph = glyph; Style = style;
            Height = UI.Px(40);
            Fit();
        }

        public void Fit()
        {
            int w = TextRenderer.MeasureText(Text, Font).Width + UI.Px(32);
            if (!string.IsNullOrEmpty(Glyph)) w += UI.Px(28);
            Width = w + Extra;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Fit(); Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back, fore, border;
            if (!Enabled) { back = UI.DisabledBack; fore = UI.DisabledFore; border = UI.DisabledBorder; }
            else if (Style == Kind.Primary) { back = hover ? UI.BlueHover : UI.Blue; fore = Color.White; border = back; }
            else if (Style == Kind.Danger) { back = hover ? UI.RedHover : UI.Red; fore = Color.White; border = back; }
            else { back = hover ? UI.Hover : UI.Card; fore = UI.Text; border = UI.BtnBorder; }

            using (var path = UI.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), UI.Px(6)))
            {
                using (var b = new SolidBrush(back)) g.FillPath(b, path);
                using (var p = new Pen(border)) g.DrawPath(p, path);
            }
            int textW = TextRenderer.MeasureText(Text, Font).Width;
            int glyphW = string.IsNullOrEmpty(Glyph) ? 0 : UI.Px(28);
            int x = (Width - textW - glyphW) / 2;
            if (glyphW > 0)
                using (var f = UI.IconFont(13f))
                    TextRenderer.DrawText(g, Glyph, f, new Rectangle(x, 0, UI.Px(22), Height), fore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + glyphW, 0, textW + 2, Height), fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    // Tab with a blue underline when selected.
    class TabButton : Control
    {
        public bool Selected;
        bool hover;
        public TabButton(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI", 10.5f);
            Cursor = Cursors.Hand;
            Text = text;
            Height = UI.Px(46);
            Margin = Padding.Empty;
            Fit();
        }
        public void Fit() { Width = TextRenderer.MeasureText(Text, new Font(Font, FontStyle.Bold)).Width + UI.Px(44); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { Fit(); Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Selected ? UI.BlueSoft : (hover ? UI.TabHover : Parent.BackColor));
            using (var f = new Font(Font, Selected ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Text, f, ClientRectangle, Selected ? UI.Blue : UI.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            int h = Selected ? UI.Px(3) : 1;
            using (var b = new SolidBrush(Selected ? UI.Blue : UI.Border)) g.FillRectangle(b, 0, Height - h, Width, h);
        }
    }

    // "Disk usage" card: donut with % used and three numbers.
    class UsageView : Control
    {
        public long Total, Free;
        public UsageView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UI.Card;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var f = new Font("Segoe UI", 15f, FontStyle.Bold))
                TextRenderer.DrawText(g, L.T("Disk usage"), f, new Point(UI.Px(26), UI.Px(18)), UI.Text);

            long used = Total - Free;
            float pct = Total > 0 ? (float)used / Total : 0;
            int top = UI.Px(64);
            int d = Math.Min(Height - top - UI.Px(18), UI.Px(250));
            if (d < UI.Px(80)) return;
            int t = UI.Px(36);
            var ring = new RectangleF(UI.Px(170) + t / 2f, top + t / 2f, d - t, d - t);
            using (var pb = new Pen(UI.RingBg, t)) g.DrawEllipse(pb, ring);
            using (var pf = new Pen(UI.Blue, t)) if (pct > 0) g.DrawArc(pf, ring, -90, 360 * pct);
            var center = new Rectangle(UI.Px(170), top, d, d);
            using (var f = new Font("Segoe UI", 28f, FontStyle.Bold))
                TextRenderer.DrawText(g, Math.Round(pct * 100) + "%", f, new Rectangle(center.X, center.Y + d / 2 - UI.Px(46), d, UI.Px(56)), UI.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom);
            using (var f = new Font("Segoe UI", 12f))
                TextRenderer.DrawText(g, L.T("in use"), f, new Rectangle(center.X, center.Y + d / 2 + UI.Px(8), d, UI.Px(30)), UI.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

            int x0 = center.Right + UI.Px(70);
            int colW = (Width - x0 - UI.Px(20)) / 3;
            if (colW < UI.Px(60)) return;
            string[] labels = { L.T("Total capacity"), L.T("Used space"), L.T("Free space") };
            long[] vals = { Total, used, Free };
            int midY = top + d / 2;
            using (var pen = new Pen(UI.Border))
            using (var fl = new Font("Segoe UI", 12f))
            using (var fv = new Font("Segoe UI", 28f, FontStyle.Bold))
                for (int i = 0; i < 3; i++)
                {
                    int x = x0 + i * colW;
                    g.DrawLine(pen, x, midY - UI.Px(70), x, midY + UI.Px(60));
                    TextRenderer.DrawText(g, labels[i], fl, new Point(x + UI.Px(36), midY - UI.Px(56)), UI.Muted);
                    TextRenderer.DrawText(g, UI.Fmt(vals[i]), fv, new Point(x + UI.Px(32), midY - UI.Px(22)), UI.Text);
                }
        }
    }

    // List with icon, name, proportional bar and size. Double-click opens in Explorer.
    class BarList : Control
    {
        public class Row { public string Name; public long Size; public Image Icon; public Entry Entry; }
        public List<Row> Rows = new List<Row>();
        public Color BarColor = UI.Blue;
        public string Empty = "";
        public event Action<Entry> RowOpened;
        int RowH { get { return UI.Px(52); } }

        public BarList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UI.Card;
            Font = new Font("Segoe UI", 11f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Rows.Count == 0)
            {
                TextRenderer.DrawText(g, Empty, Font, ClientRectangle, UI.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            long max = Math.Max(1, Rows.Max(r => r.Size));
            int iconW = UI.Px(26), nameX = UI.Px(40), sizeW = UI.Px(84);
            int barX = nameX + (int)(Width * 0.30), barW = Width - barX - sizeW - UI.Px(16), barH = UI.Px(10);
            using (var sepPen = new Pen(UI.Sep))
            using (var track = new SolidBrush(UI.Track))
            using (var fill = new SolidBrush(BarColor))
                for (int i = 0; i < Rows.Count; i++)
                {
                    int y = i * RowH;
                    if (y + RowH > Height + 2) break;
                    var r = Rows[i];
                    if (r.Icon != null) g.DrawImage(r.Icon, 0, y + (RowH - iconW) / 2, iconW, iconW);
                    TextRenderer.DrawText(g, r.Name, Font, new Rectangle(nameX, y, barX - nameX - UI.Px(12), RowH), UI.Text,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.Left);
                    if (barW > 10)
                    {
                        int by = y + (RowH - barH) / 2;
                        using (var p = UI.Round(new RectangleF(barX, by, barW, barH), barH / 2f)) g.FillPath(track, p);
                        float fw = Math.Max(barH, barW * (float)r.Size / max);
                        using (var p = UI.Round(new RectangleF(barX, by, fw, barH), barH / 2f)) g.FillPath(fill, p);
                    }
                    TextRenderer.DrawText(g, UI.Fmt(r.Size), Font, new Rectangle(Width - sizeW, y, sizeW, RowH), UI.Text,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
                    if (i < Rows.Count - 1 && y + 2 * RowH <= Height + 2) g.DrawLine(sepPen, 0, y + RowH - 1, Width, y + RowH - 1);
                }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = e.Y / RowH < Rows.Count ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int i = e.Y / RowH;
            if (i < Rows.Count && RowOpened != null) RowOpened(Rows[i].Entry);
            base.OnMouseDoubleClick(e);
        }
    }

    // NTFS MFT (Master File Table) reader: reads name, parent folder, size and date of every file at once.
    // Needs administrator rights to open the volume (\\.\C:).
    class Mft
    {
        public const int Root = 5, FirstUser = 16; // records 0-15 are NTFS internal files
        public int Count;
        public int[] Parent;
        public string[] Name;
        public long[] Size, Modified;
        public bool[] IsDir, InUse;
        byte[] nameScore;
        int recSize;

        static ushort U16(byte[] b, int o) { return BitConverter.ToUInt16(b, o); }
        static uint U32(byte[] b, int o) { return BitConverter.ToUInt32(b, o); }
        static long I64(byte[] b, int o) { return BitConverter.ToInt64(b, o); }

        public static Mft Read(string drive, Func<bool> cancelled, Action<long, long> progress)
        {
            string vol = @"\\.\" + drive.TrimEnd('\\');
            using (var h = Native.CreateFileW(vol, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (h.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                using (var fs = new FileStream(h, FileAccess.Read, 1, false))
                {
                    var boot = new byte[512];
                    ReadAt(fs, 0, boot, 512);
                    if (System.Text.Encoding.ASCII.GetString(boot, 3, 4) != "NTFS") throw new IOException("not NTFS");
                    int bps = U16(boot, 0x0B);
                    int spc = boot[0x0D]; if (spc > 0x80) spc = 1 << (256 - spc);
                    long cluster = (long)bps * spc;
                    long mftLcn = I64(boot, 0x30);
                    sbyte cpr = (sbyte)boot[0x40];
                    int recSize = cpr > 0 ? cpr * (int)cluster : 1 << -cpr;

                    // Record 0 is $MFT itself: it holds the runs where the MFT lives on disk.
                    var rec0 = new byte[recSize];
                    ReadAt(fs, mftLcn * cluster, rec0, recSize);
                    if (!Fixup(rec0, 0, recSize)) throw new IOException("invalid $MFT record");
                    long mftSize; var runs = DataRuns(rec0, recSize, out mftSize);
                    if (runs.Count == 0) throw new IOException("MFT sem dados");

                    var m = new Mft();
                    m.recSize = recSize;
                    int n = (int)(mftSize / recSize);
                    m.Count = n;
                    m.Parent = new int[n]; m.Name = new string[n]; m.Size = new long[n]; m.Modified = new long[n];
                    m.IsDir = new bool[n]; m.InUse = new bool[n]; m.nameScore = new byte[n];

                    long chunkBytes = Math.Max(cluster, (4L << 20) / cluster * cluster);
                    var buf = new byte[chunkBytes];
                    long rec = 0;
                    foreach (var run in runs)
                    {
                        long done = 0;
                        while (done < run.Value && rec < n)
                        {
                            if (cancelled()) return m;
                            long clusters = Math.Min(run.Value - done, chunkBytes / cluster);
                            int bytes = (int)(clusters * cluster);
                            ReadAt(fs, (run.Key + done) * cluster, buf, bytes);
                            for (int o = 0; o + recSize <= bytes && rec < n; o += recSize, rec++)
                                m.Parse(buf, o, (int)rec);
                            done += clusters;
                            progress(rec, n);
                        }
                    }
                    return m;
                }
            }
        }

        static void ReadAt(FileStream fs, long offset, byte[] buf, int count)
        {
            fs.Seek(offset, SeekOrigin.Begin);
            int got = 0;
            while (got < count)
            {
                int r = fs.Read(buf, got, count - got);
                if (r <= 0) throw new EndOfStreamException();
                got += r;
            }
        }

        // Restores the last 2 bytes of each sector of the record (NTFS "update sequence" protection).
        static bool Fixup(byte[] b, int o, int recSize)
        {
            int usaOff = U16(b, o + 4), usaCnt = U16(b, o + 6);
            if (usaCnt < 2 || usaOff + usaCnt * 2 > recSize) return false;
            int stride = recSize / (usaCnt - 1);
            ushort usn = U16(b, o + usaOff);
            for (int i = 1; i < usaCnt; i++)
            {
                int pos = o + i * stride - 2;
                if (U16(b, pos) != usn) return false;
                b[pos] = b[o + usaOff + 2 * i];
                b[pos + 1] = b[o + usaOff + 2 * i + 1];
            }
            return true;
        }

        // Lists (start LCN, cluster count) of the record's non-resident $DATA attribute.
        static List<KeyValuePair<long, long>> DataRuns(byte[] b, int recSize, out long realSize)
        {
            var runs = new List<KeyValuePair<long, long>>();
            realSize = 0;
            int a = U16(b, 0x14);
            while (a + 16 <= recSize)
            {
                uint type = U32(b, a);
                if (type == 0xFFFFFFFF) break;
                int len = (int)U32(b, a + 4);
                if (len <= 0) break;
                if (type == 0x80 && b[a + 8] != 0 && b[a + 9] == 0)
                {
                    realSize = I64(b, a + 0x30);
                    int p = a + U16(b, a + 0x20);
                    long lcn = 0;
                    while (p < a + len && b[p] != 0)
                    {
                        int lenSize = b[p] & 0xF, offSize = b[p] >> 4;
                        long runLen = 0, runOff = 0;
                        for (int i = 0; i < lenSize; i++) runLen |= (long)b[p + 1 + i] << (8 * i);
                        for (int i = 0; i < offSize; i++) runOff |= (long)b[p + 1 + lenSize + i] << (8 * i);
                        if (offSize > 0 && (b[p + lenSize + offSize] & 0x80) != 0) runOff -= 1L << (8 * offSize); // sign extend
                        p += 1 + lenSize + offSize;
                        if (offSize == 0) continue; // sparse run
                        lcn += runOff;
                        runs.Add(new KeyValuePair<long, long>(lcn, runLen));
                    }
                    break;
                }
                a += len;
            }
            return runs;
        }

        void Parse(byte[] b, int o, int idx)
        {
            if (b[o] != 'F' || b[o + 1] != 'I' || b[o + 2] != 'L' || b[o + 3] != 'E') return;
            if (!Fixup(b, o, recSize)) return;
            int flags = U16(b, o + 0x16);
            if ((flags & 1) == 0) return; // free record
            long baseRef = I64(b, o + 0x20) & 0xFFFFFFFFFFFFL;
            bool isBase = baseRef == 0;
            int target = isBase ? idx : (int)baseRef; // extension records add to their base record
            if (target < 0 || target >= Count) return;
            if (isBase) { InUse[idx] = true; IsDir[idx] = (flags & 2) != 0; }

            int a = o + U16(b, o + 0x14), end = o + recSize;
            while (a + 16 <= end)
            {
                uint type = U32(b, a);
                if (type == 0xFFFFFFFF) break;
                int len = (int)U32(b, a + 4);
                if (len <= 0 || a + len > end) break;
                byte nonRes = b[a + 8], nameLen = b[a + 9];
                if (type == 0x10 && nonRes == 0 && isBase)
                {
                    int co = a + U16(b, a + 0x14);
                    Modified[idx] = I64(b, co + 8); // last write time
                }
                else if (type == 0x30 && nonRes == 0)
                {
                    int co = a + U16(b, a + 0x14);
                    int nl = b[co + 0x40], ns = b[co + 0x41];
                    byte score = (byte)(ns == 2 ? 1 : 2); // prefer the long name over the DOS short name
                    if (score > nameScore[target] && co + 0x42 + nl * 2 <= end)
                    {
                        nameScore[target] = score;
                        Parent[target] = (int)(I64(b, co) & 0xFFFFFFFFFFFFL);
                        Name[target] = System.Text.Encoding.Unicode.GetString(b, co + 0x42, nl * 2);
                    }
                }
                else if (type == 0x80 && nameLen == 0)
                {
                    if (nonRes == 0) Size[target] += U32(b, a + 0x10);
                    else if (I64(b, a + 0x10) == 0) Size[target] += I64(b, a + 0x30); // only the first extent holds the size
                }
                a += len;
            }
        }
    }

    // Menu look (context and filter menus): card background, rounded corners, light blue highlight.
    class MenuRenderer : ToolStripProfessionalRenderer
    {
        static Color Disabled { get { return UI.DisabledFore; } }
        static Color Sep { get { return UI.Sep; } }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(UI.Card); }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var p = new Pen(UI.MenuBorder))
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(UI.Px(6), 1, e.Item.Width - UI.Px(10), e.Item.Height - 2);
            using (var path = UI.Round(r, UI.Px(6)))
            using (var b = new SolidBrush(UI.BlueSoft)) e.Graphics.FillPath(b, path);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var p = new Pen(Sep)) e.Graphics.DrawLine(p, UI.Px(14), y, e.Item.Width - UI.Px(14), y);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? e.Item.ForeColor : Disabled;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Image == null) return;
            var img = e.Item.Enabled ? e.Image : (Image)(e.Item.Tag as Image ?? e.Image);
            e.Graphics.DrawImage(img, e.ImageRectangle);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            using (var bmp = Glyph("", UI.Blue)) e.Graphics.DrawImage(bmp, e.ImageRectangle);
        }

        // Draws a Windows icon-font glyph as an image.
        public static Bitmap Glyph(string glyph, Color color)
        {
            int s = UI.Px(20);
            var bmp = new Bitmap(s, s);
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font(UI.IconFont(10f).FontFamily, UI.Px(16), GraphicsUnit.Pixel))
            using (var b = new SolidBrush(color))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(glyph, f, b, new RectangleF(0, 0, s, s), sf);
            }
            return bmp;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        // Styles a menu; icons get a gray version for disabled items.
        public static void Style(ToolStripDropDown menu)
        {
            menu.Renderer = new MenuRenderer();
            menu.Font = new Font("Segoe UI", 11f);
            menu.ForeColor = UI.Text;
            menu.BackColor = UI.Card;
            menu.Padding = new Padding(UI.Px(2), UI.Px(6), UI.Px(2), UI.Px(6));
            menu.ImageScalingSize = new Size(UI.Px(20), UI.Px(20));
            menu.DropShadowEnabled = true;
            foreach (ToolStripItem it in menu.Items)
                if (it is ToolStripMenuItem) it.Padding = new Padding(UI.Px(4), UI.Px(7), UI.Px(16), UI.Px(7));
            menu.HandleCreated += delegate {
                int round = 2; // DWMWCP_ROUND (Windows 11)
                try { DwmSetWindowAttribute(menu.Handle, 33, ref round, 4); } catch { }
            };
        }

        public static void SetIcon(ToolStripMenuItem item, string glyph, Color color)
        {
            item.Image = Glyph(glyph, color);
            item.Tag = Glyph(glyph, Disabled);
        }
    }

    // Dropdown in the app's style: rounded box with optional icon, text and chevron; opens a styled menu.
    class DropDown : Control
    {
        public readonly List<object> Items = new List<object>();
        public Func<object, string> TextOf = o => o == null ? "" : o.ToString();
        public Func<object, string> GlyphOf; // optional icon per item
        public event EventHandler SelectedIndexChanged;
        int index = -1;
        bool hover;
        ContextMenuStrip menu = new ContextMenuStrip();

        public DropDown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5f);
            Height = UI.Px(40);
            MenuRenderer.Style(menu);
        }

        public int SelectedIndex
        {
            get { return index; }
            set
            {
                if (value < -1 || value >= Items.Count || value == index) return;
                index = value; Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public object SelectedItem
        {
            get { return index >= 0 && index < Items.Count ? Items[index] : null; }
            set { SelectedIndex = Items.IndexOf(value); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnClick(EventArgs e) { base.OnClick(e); Open(); }

        public void Open()
        {
            menu.Items.Clear();
            for (int i = 0; i < Items.Count; i++)
            {
                int n = i;
                var mi = new ToolStripMenuItem(TextOf(Items[i])) { Checked = i == index };
                if (i == index) mi.Font = new Font(menu.Font, FontStyle.Bold);
                if (GlyphOf != null) MenuRenderer.SetIcon(mi, GlyphOf(Items[i]), UI.Muted);
                mi.Click += delegate { SelectedIndex = n; };
                menu.Items.Add(mi);
            }
            menu.MinimumSize = new Size(Width, 0);
            menu.Show(this, new Point(0, Height + UI.Px(4)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back = !Enabled ? UI.DisabledBack : hover ? UI.Hover : UI.Card;
            Color fore = Enabled ? UI.Text : UI.DisabledFore;
            using (var path = UI.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), UI.Px(6)))
            {
                using (var b = new SolidBrush(back)) g.FillPath(b, path);
                using (var p = new Pen(Enabled ? UI.BtnBorder : UI.DisabledBorder)) g.DrawPath(p, path);
            }
            int x = UI.Px(14);
            var item = SelectedItem;
            if (GlyphOf != null && item != null)
            {
                using (var f = UI.IconFont(13f))
                    TextRenderer.DrawText(g, GlyphOf(item), f, new Rectangle(x, 0, UI.Px(22), Height), Enabled ? UI.Muted : fore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                x += UI.Px(32);
            }
            int arrowW = UI.Px(34);
            TextRenderer.DrawText(g, TextOf(item), Font, new Rectangle(x, 0, Width - x - arrowW, Height), fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            using (var f = UI.IconFont(9f))
                TextRenderer.DrawText(g, UI.GDown, f, new Rectangle(Width - arrowW, 0, arrowW - UI.Px(8), Height), Enabled ? UI.Muted : fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        }
    }

    // Plain number field in the app's style (digits only, clamped to Minimum..Maximum).
    class NumberBox : Card
    {
        public int Minimum = 0, Maximum = int.MaxValue;
        readonly TextBox box = new TextBox();

        public NumberBox()
        {
            Height = UI.Px(40);
            Padding = new Padding(UI.Px(12), 0, UI.Px(10), 0);
            box.BorderStyle = BorderStyle.None; box.Font = new Font("Segoe UI", 10.5f);
            box.BackColor = UI.Card; box.ForeColor = UI.Text; box.TextAlign = HorizontalAlignment.Center;
            box.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            box.Leave += delegate { Value = Value; };
            Controls.Add(box);
            Resize += delegate { box.Left = Padding.Left; box.Width = Width - Padding.Horizontal; box.Top = (Height - box.Height) / 2; };
            Cursor = Cursors.IBeam;
            Click += delegate { box.Focus(); };
        }

        public int Value
        {
            get { int v; if (!int.TryParse(box.Text, out v)) v = Minimum; return Math.Max(Minimum, Math.Min(Maximum, v)); }
            set { box.Text = Math.Max(Minimum, Math.Min(Maximum, value)).ToString(); }
        }
    }

    class DriveItem
    {
        public string Label, Path; public bool IsFolder;
        public override string ToString() { return Label; }
    }

    static class Native
    {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();

        // Shell delete with the standard Windows progress dialog (speed, time left, Cancel).
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd; public uint wFunc; public string pFrom; public string pTo; public ushort fFlags;
            [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
            public IntPtr hNameMappings; public string lpszProgressTitle;
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref SHFILEOPSTRUCT op);

        /// <summary>Deletes all paths in one shell operation. Returns true when the user cancelled.</summary>
        public static bool ShellDelete(IntPtr owner, IEnumerable<string> paths, bool recycle)
        {
            const uint FO_DELETE = 3;
            const ushort FOF_NOCONFIRMATION = 0x10, FOF_ALLOWUNDO = 0x40, FOF_WANTNUKEWARNING = 0x4000;
            var op = new SHFILEOPSTRUCT
            {
                hwnd = owner, wFunc = FO_DELETE,
                pFrom = string.Join("\0", paths) + "\0\0",
                fFlags = (ushort)(FOF_NOCONFIRMATION | (recycle ? FOF_ALLOWUNDO | FOF_WANTNUKEWARNING : 0))
            };
            SHFileOperation(ref op);
            return op.fAnyOperationsAborted;
        }
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr h, string app, string id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        // Dark title bar (Windows 10 20H1+ / 11).
        public static void DarkTitle(IntPtr h) { int v = 1; try { DwmSetWindowAttribute(h, 20, ref v, 4); } catch { } }

        // Control theme: light ("explorer") or dark ("DarkMode_Explorer").
        public static void Theme(Control c)
        {
            c.HandleCreated += delegate {
                SetWindowTheme(c.Handle, !UI.Dark ? "explorer" : (c is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer"), null);
                var lv = c as ListView;
                if (lv != null && UI.Dark)
                {
                    IntPtr hdr = SendMessage(lv.Handle, 0x101F, IntPtr.Zero, IntPtr.Zero); // LVM_GETHEADER
                    if (hdr != IntPtr.Zero) SetWindowTheme(hdr, "DarkMode_ItemsView", null);
                }
            };
        }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(string path, uint attr, ref SHFILEINFO psfi, uint cb, uint flags);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon; public int iIcon; public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
        }

        // ---- Native folder listing ----
        public static readonly IntPtr INVALID = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WIN32_FIND_DATAW
        {
            public uint dwFileAttributes;
            public uint ftCreationLow, ftCreationHigh, ftAccessLow, ftAccessHigh, ftWriteLow, ftWriteHigh;
            public uint nFileSizeHigh, nFileSizeLow, dwReserved0, dwReserved1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string cFileName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string cAlternateFileName;
        }

        // infoLevel 1 = FindExInfoBasic; flags 2 = FIND_FIRST_EX_LARGE_FETCH
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindFirstFileExW(string name, int infoLevel, out WIN32_FIND_DATAW data, int searchOp, IntPtr filter, int flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool FindNextFileW(IntPtr h, out WIN32_FIND_DATAW data);
        [DllImport("kernel32.dll")] public static extern bool FindClose(IntPtr h);

        // The \\?\ prefix allows paths longer than 260 characters.
        public static string LongPath(string p)
        {
            if (p.StartsWith(@"\\?\")) return p;
            if (p.StartsWith(@"\\")) return @"\\?\UNC\" + p.Substring(2);
            return @"\\?\" + p;
        }

        public static DateTime FromFileTime(uint high, uint low) { return FromFileTime(((long)high << 32) | low); }
        public static DateTime FromFileTime(long ft)
        {
            if (ft <= 0 || ft > 2650467743999999999L) return DateTime.MinValue; // out of the valid range
            try { return DateTime.FromFileTime(ft); } catch { return DateTime.MinValue; }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr template);

        // Windows icon for a file type (by extension) or for a folder.
        public static Bitmap ShellIcon(string ext, bool isDir)
        {
            var info = new SHFILEINFO();
            uint attr = isDir ? 0x10u : 0x80u;
            string name = isDir ? "folder" : "file" + ext;
            SHGetFileInfo(name, attr, ref info, (uint)Marshal.SizeOf(info), 0x100 | 0x10); // ICON | USEFILEATTRIBUTES (large)
            if (info.hIcon == IntPtr.Zero) return null;
            using (var ic = Icon.FromHandle(info.hIcon))
            {
                var bmp = ic.ToBitmap();
                DestroyIcon(info.hIcon);
                return bmp;
            }
        }
    }
}
