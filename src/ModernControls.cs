using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JumpListCustomizerApp
{
    public class AppTheme
    {
        public bool IsDark { get; private set; }

        public Color WindowBg { get; private set; }
        public Color CardBg { get; private set; }
        public Color CardAltBg { get; private set; }
        public Color CardBorder { get; private set; }
        public Color Divider { get; private set; }

        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }

        public Color Accent { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentPressed { get; private set; }
        public Color AccentText { get; private set; }

        public Color SecondaryBtnBg { get; private set; }
        public Color SecondaryBtnHover { get; private set; }
        public Color SecondaryBtnBorder { get; private set; }

        public Color Danger { get; private set; }
        public Color DangerBg { get; private set; }
        public Color DangerHoverBg { get; private set; }

        public Color Success { get; private set; }
        public Color SuccessBg { get; private set; }
        public Color Warning { get; private set; }
        public Color WarningBg { get; private set; }

        public Color InputBg { get; private set; }
        public Color InputBorder { get; private set; }

        public Color ListRowHover { get; private set; }
        public Color ListRowSelected { get; private set; }
        public Color BadgeBg { get; private set; }
        public Color BadgeText { get; private set; }

        public Color ToggleOffBg { get; private set; }
        public Color ToggleOffBorder { get; private set; }
        public Color ToggleThumbOff { get; private set; }
        public Color ToggleThumbOn { get; private set; }

        public static bool SystemPrefersDark()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null) return Convert.ToInt32(val) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static AppTheme Create(bool dark)
        {
            if (dark)
            {
                return new AppTheme
                {
                    IsDark = true,
                    WindowBg = Color.FromArgb(24, 24, 27),
                    CardBg = Color.FromArgb(34, 34, 39),
                    CardAltBg = Color.FromArgb(40, 40, 46),
                    CardBorder = Color.FromArgb(56, 56, 64),
                    Divider = Color.FromArgb(52, 52, 60),

                    TextPrimary = Color.FromArgb(244, 244, 248),
                    TextSecondary = Color.FromArgb(182, 184, 196),
                    TextMuted = Color.FromArgb(132, 136, 150),

                    Accent = Color.FromArgb(76, 194, 255),
                    AccentHover = Color.FromArgb(106, 206, 255),
                    AccentPressed = Color.FromArgb(56, 174, 238),
                    AccentText = Color.FromArgb(14, 20, 28),

                    SecondaryBtnBg = Color.FromArgb(46, 46, 54),
                    SecondaryBtnHover = Color.FromArgb(58, 58, 68),
                    SecondaryBtnBorder = Color.FromArgb(72, 72, 84),

                    Danger = Color.FromArgb(255, 128, 134),
                    DangerBg = Color.FromArgb(62, 34, 38),
                    DangerHoverBg = Color.FromArgb(84, 42, 48),

                    Success = Color.FromArgb(108, 219, 148),
                    SuccessBg = Color.FromArgb(28, 58, 42),
                    Warning = Color.FromArgb(252, 198, 92),
                    WarningBg = Color.FromArgb(64, 52, 26),

                    InputBg = Color.FromArgb(28, 28, 33),
                    InputBorder = Color.FromArgb(68, 68, 78),

                    ListRowHover = Color.FromArgb(46, 48, 56),
                    ListRowSelected = Color.FromArgb(38, 62, 82),
                    BadgeBg = Color.FromArgb(52, 54, 64),
                    BadgeText = Color.FromArgb(204, 208, 220),

                    ToggleOffBg = Color.FromArgb(48, 48, 56),
                    ToggleOffBorder = Color.FromArgb(118, 120, 132),
                    ToggleThumbOff = Color.FromArgb(202, 204, 214),
                    ToggleThumbOn = Color.FromArgb(16, 22, 30)
                };
            }

            return new AppTheme
            {
                IsDark = false,
                WindowBg = Color.FromArgb(243, 245, 249),
                CardBg = Color.FromArgb(255, 255, 255),
                CardAltBg = Color.FromArgb(248, 250, 253),
                CardBorder = Color.FromArgb(224, 229, 238),
                Divider = Color.FromArgb(232, 236, 243),

                TextPrimary = Color.FromArgb(24, 28, 36),
                TextSecondary = Color.FromArgb(84, 92, 108),
                TextMuted = Color.FromArgb(128, 136, 152),

                Accent = Color.FromArgb(0, 103, 192),
                AccentHover = Color.FromArgb(18, 118, 206),
                AccentPressed = Color.FromArgb(0, 86, 162),
                AccentText = Color.White,

                SecondaryBtnBg = Color.FromArgb(248, 249, 252),
                SecondaryBtnHover = Color.FromArgb(236, 240, 248),
                SecondaryBtnBorder = Color.FromArgb(208, 214, 226),

                Danger = Color.FromArgb(196, 43, 28),
                DangerBg = Color.FromArgb(253, 240, 240),
                DangerHoverBg = Color.FromArgb(250, 224, 224),

                Success = Color.FromArgb(15, 123, 62),
                SuccessBg = Color.FromArgb(232, 247, 238),
                Warning = Color.FromArgb(157, 93, 0),
                WarningBg = Color.FromArgb(255, 244, 222),

                InputBg = Color.FromArgb(252, 253, 255),
                InputBorder = Color.FromArgb(202, 210, 224),

                ListRowHover = Color.FromArgb(242, 246, 252),
                ListRowSelected = Color.FromArgb(228, 240, 254),
                BadgeBg = Color.FromArgb(238, 242, 249),
                BadgeText = Color.FromArgb(68, 78, 96),

                ToggleOffBg = Color.FromArgb(240, 242, 246),
                ToggleOffBorder = Color.FromArgb(136, 144, 158),
                ToggleThumbOff = Color.FromArgb(92, 100, 114),
                ToggleThumbOn = Color.White
            };
        }
    }

    public static class DwmHelper
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        public static void ApplyWindowChrome(Form form, bool isDark)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int dark = isDark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
            }
            catch { }

            try
            {
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
            }
            catch { }
        }

        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Font CreateUiFont(float size, FontStyle style = FontStyle.Regular)
        {
            try
            {
                var f = new Font("Segoe UI Variable Text", size, style);
                if (f.Name.IndexOf("Segoe", StringComparison.OrdinalIgnoreCase) >= 0) return f;
                f.Dispose();
            }
            catch { }
            return new Font("Segoe UI", size, style);
        }

        public static Image ExtractIconFromPaths(string targetPath, string shortcutPath)
        {
            string[] candidates = new[] { targetPath, shortcutPath };
            foreach (var p in candidates)
            {
                if (!string.IsNullOrWhiteSpace(p) && File.Exists(p))
                {
                    try
                    {
                        using (var ico = Icon.ExtractAssociatedIcon(p))
                        {
                            if (ico != null) return ico.ToBitmap();
                        }
                    }
                    catch { }
                }
            }
            return null;
        }
    }

    public enum FluentButtonStyle
    {
        Primary,
        Secondary,
        Danger,
        Ghost
    }

    public class FluentCard : Panel
    {
        public int CornerRadius { get; set; }
        public Color CardBackColor { get; set; }
        public Color BorderColor { get; set; }

        public FluentCard()
        {
            CornerRadius = 10;
            CardBackColor = Color.White;
            BorderColor = Color.FromArgb(224, 229, 238);
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = this.Parent != null ? this.Parent.BackColor : SystemColors.Control;
            using (var b = new SolidBrush(parentBg))
            {
                e.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (var path = DwmHelper.CreateRoundedRect(rect, CornerRadius))
            using (var fill = new SolidBrush(CardBackColor))
            using (var pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public class FluentButton : Control
    {
        private bool isHovered;
        private bool isPressed;

        public FluentButtonStyle ButtonStyle { get; set; }
        public int CornerRadius { get; set; }
        public AppTheme Theme { get; set; }

        public FluentButton()
        {
            ButtonStyle = FluentButtonStyle.Secondary;
            CornerRadius = 7;
            Theme = AppTheme.Create(false);
            this.Cursor = Cursors.Hand;
            this.Size = new Size(130, 36);
            this.Font = DwmHelper.CreateUiFont(9.2f, FontStyle.Bold);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        }

        protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { isHovered = false; isPressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { isPressed = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (isPressed) { isPressed = false; Invalidate(); }
            base.OnMouseUp(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color parentBg = this.Parent != null
                ? (this.Parent is FluentCard ? ((FluentCard)this.Parent).CardBackColor : this.Parent.BackColor)
                : Theme.WindowBg;
            using (var bg = new SolidBrush(parentBg))
                g.FillRectangle(bg, this.ClientRectangle);

            Color fill;
            Color border = Color.Transparent;
            Color textColor;

            if (!this.Enabled)
            {
                fill = Theme.SecondaryBtnBg;
                border = Theme.CardBorder;
                textColor = Theme.TextMuted;
            }
            else if (ButtonStyle == FluentButtonStyle.Primary)
            {
                fill = isPressed ? Theme.AccentPressed : (isHovered ? Theme.AccentHover : Theme.Accent);
                textColor = Theme.AccentText;
            }
            else if (ButtonStyle == FluentButtonStyle.Danger)
            {
                fill = isPressed ? Theme.DangerHoverBg : (isHovered ? Theme.DangerHoverBg : Theme.DangerBg);
                border = Color.FromArgb(110, Theme.Danger);
                textColor = Theme.Danger;
            }
            else if (ButtonStyle == FluentButtonStyle.Ghost)
            {
                fill = isPressed ? Theme.SecondaryBtnHover : (isHovered ? Theme.SecondaryBtnBg : Color.Transparent);
                border = isHovered ? Theme.SecondaryBtnBorder : Color.Transparent;
                textColor = Theme.TextPrimary;
            }
            else
            {
                fill = isPressed ? Theme.SecondaryBtnHover : (isHovered ? Theme.SecondaryBtnHover : Theme.SecondaryBtnBg);
                border = Theme.SecondaryBtnBorder;
                textColor = Theme.TextPrimary;
            }

            var rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (var path = DwmHelper.CreateRoundedRect(rect, CornerRadius))
            {
                if (fill != Color.Transparent)
                {
                    using (var b = new SolidBrush(fill))
                        g.FillPath(b, path);
                }
                if (border != Color.Transparent)
                {
                    using (var p = new Pen(border, 1f))
                        g.DrawPath(p, path);
                }
            }

            TextRenderer.DrawText(
                g,
                this.Text,
                this.Font,
                this.ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
            );
        }
    }

    public class FluentToggleSwitch : Control
    {
        private bool isChecked;
        private bool isHovered;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                    var handler = CheckedChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public AppTheme Theme { get; set; }

        public FluentToggleSwitch()
        {
            Theme = AppTheme.Create(false);
            this.Cursor = Cursors.Hand;
            this.Font = DwmHelper.CreateUiFont(9.2f);
            this.Size = new Size(210, 26);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        }

        public int GetPreferredWidth()
        {
            Size sz = TextRenderer.MeasureText(this.Text ?? "", this.Font);
            return 44 + 10 + sz.Width + 6;
        }

        protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { isHovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            this.Checked = !this.Checked;
            base.OnClick(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                this.Checked = !this.Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = this.Parent != null
                ? (this.Parent is FluentCard ? ((FluentCard)this.Parent).CardBackColor : this.Parent.BackColor)
                : Theme.CardBg;
            using (var bg = new SolidBrush(parentBg))
                g.FillRectangle(bg, this.ClientRectangle);

            float trackW = 40f;
            float trackH = 20f;
            float trackY = (this.Height - trackH) / 2f;
            var trackRect = new RectangleF(1f, trackY, trackW, trackH);

            using (var trackPath = DwmHelper.CreateRoundedRect(trackRect, trackH / 2f))
            {
                if (isChecked)
                {
                    Color fill = isHovered ? Theme.AccentHover : Theme.Accent;
                    using (var b = new SolidBrush(fill))
                        g.FillPath(b, trackPath);
                }
                else
                {
                    using (var b = new SolidBrush(isHovered ? Theme.ListRowHover : Theme.ToggleOffBg))
                    using (var p = new Pen(Theme.ToggleOffBorder, 1.3f))
                    {
                        g.FillPath(b, trackPath);
                        g.DrawPath(p, trackPath);
                    }
                }
            }

            float thumbSize = isHovered ? 13.5f : 12.5f;
            float thumbX = isChecked ? (trackRect.Right - thumbSize - 3.5f) : (trackRect.Left + 3.5f);
            float thumbY = trackRect.Top + (trackH - thumbSize) / 2f;
            using (var tb = new SolidBrush(isChecked ? Theme.ToggleThumbOn : Theme.ToggleThumbOff))
            {
                g.FillEllipse(tb, thumbX, thumbY, thumbSize, thumbSize);
            }

            var textRect = new Rectangle((int)(trackW + 10), 0, Math.Max(10, this.Width - (int)trackW - 10), this.Height);
            TextRenderer.DrawText(
                g,
                this.Text,
                this.Font,
                textRect,
                this.Enabled ? Theme.TextPrimary : Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
            );
        }
    }

    public class FluentChipToggle : Control
    {
        private bool isChecked;
        private bool isHovered;

        public bool Checked
        {
            get { return isChecked; }
            set { isChecked = value; Invalidate(); }
        }

        public AppTheme Theme { get; set; }

        public FluentChipToggle()
        {
            Theme = AppTheme.Create(false);
            this.Cursor = Cursors.Hand;
            this.Font = DwmHelper.CreateUiFont(8.5f, FontStyle.Bold);
            this.Size = new Size(80, 26);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int GetPreferredWidth()
        {
            Size sz = TextRenderer.MeasureText(this.Text ?? "", this.Font);
            return sz.Width + 24;
        }

        protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { isHovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { this.Checked = !this.Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = this.Parent != null ? this.Parent.BackColor : Theme.CardBg;
            using (var bg = new SolidBrush(parentBg))
                g.FillRectangle(bg, this.ClientRectangle);

            var rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            Color fill = isChecked
                ? (isHovered ? Theme.AccentHover : Theme.Accent)
                : (isHovered ? Theme.SecondaryBtnHover : Theme.SecondaryBtnBg);
            Color border = isChecked ? fill : Theme.SecondaryBtnBorder;
            Color txt = isChecked ? Theme.AccentText : Theme.TextSecondary;

            using (var path = DwmHelper.CreateRoundedRect(rect, (this.Height - 2) / 2f))
            using (var fb = new SolidBrush(fill))
            using (var bp = new Pen(border, 1f))
            {
                g.FillPath(fb, path);
                g.DrawPath(bp, path);
            }

            string label = (isChecked ? "\u2713 " : "") + this.Text;
            TextRenderer.DrawText(g, label, this.Font, this.ClientRectangle, txt, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    public class FluentSearchBox : Panel
    {
        private readonly TextBox txt;
        private bool isFocused;
        private string placeholder = "Search...";
        public AppTheme Theme { get; set; }

        public event EventHandler SearchTextChanged;

        public string SearchText
        {
            get { return txt.Text; }
            set { txt.Text = value; }
        }

        public string PlaceholderText
        {
            get { return placeholder; }
            set { placeholder = value; ApplyCueBanner(); }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, string lp);
        private const int EM_SETCUEBANNER = 0x1501;

        public FluentSearchBox()
        {
            Theme = AppTheme.Create(false);
            this.Size = new Size(240, 34);
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            txt = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = DwmHelper.CreateUiFont(9.5f),
                Location = new Point(12, 8),
                Width = 216
            };
            txt.TextChanged += (s, e) =>
            {
                var h = SearchTextChanged;
                if (h != null) h(this, EventArgs.Empty);
            };
            txt.GotFocus += (s, e) => { isFocused = true; Invalidate(); };
            txt.LostFocus += (s, e) => { isFocused = false; Invalidate(); };
            txt.HandleCreated += (s, e) => ApplyCueBanner();

            this.Controls.Add(txt);
            this.Resize += (s, e) => LayoutInner();
            this.Click += (s, e) => txt.Focus();
            LayoutInner();
        }

        private void ApplyCueBanner()
        {
            if (txt.IsHandleCreated)
            {
                try { SendMessage(txt.Handle, EM_SETCUEBANNER, (IntPtr)1, placeholder); } catch { }
            }
        }

        private void LayoutInner()
        {
            int y = Math.Max(4, (this.Height - txt.Height) / 2);
            txt.Location = new Point(12, y);
            txt.Width = Math.Max(20, this.Width - 24);
        }

        public void ApplyTheme(AppTheme theme)
        {
            Theme = theme;
            txt.BackColor = theme.InputBg;
            txt.ForeColor = theme.TextPrimary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = this.Parent != null
                ? (this.Parent is FluentCard ? ((FluentCard)this.Parent).CardBackColor : this.Parent.BackColor)
                : Theme.CardBg;
            using (var bg = new SolidBrush(parentBg))
                g.FillRectangle(bg, this.ClientRectangle);

            var rect = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (var path = DwmHelper.CreateRoundedRect(rect, 7f))
            using (var fill = new SolidBrush(Theme.InputBg))
            using (var pen = new Pen(isFocused ? Theme.Accent : Theme.InputBorder, isFocused ? 1.6f : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }
    }
}
