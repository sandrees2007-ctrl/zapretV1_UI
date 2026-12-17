using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ZapretUI;

internal static class UiTheme
{
    // Palette — dark graphite with warm amber accents (see reference design)
    internal static readonly Color Bg = Color.FromArgb(9, 8, 14);
    internal static readonly Color Sidebar = Color.FromArgb(12, 10, 18);
    internal static readonly Color TopBar = Color.FromArgb(11, 9, 17);
    internal static readonly Color Card = Color.FromArgb(18, 16, 27);
    internal static readonly Color Card2 = Color.FromArgb(24, 21, 36);
    internal static readonly Color CardHover = Color.FromArgb(28, 24, 42);
    internal static readonly Color CardWarm = Color.FromArgb(30, 24, 50);
    internal static readonly Color Input = Color.FromArgb(14, 12, 22);
    internal static readonly Color Border = Color.FromArgb(46, 41, 66);
    internal static readonly Color BorderSoft = Color.FromArgb(32, 28, 47);
    internal static readonly Color BorderActive = Color.FromArgb(139, 92, 246);
    internal static readonly Color Text = Color.FromArgb(244, 242, 252);
    internal static readonly Color TextSoft = Color.FromArgb(208, 203, 224);
    internal static readonly Color Muted = Color.FromArgb(154, 150, 175);
    internal static readonly Color Dim = Color.FromArgb(108, 105, 128);
    internal static readonly Color Accent = Color.FromArgb(139, 92, 246);
    internal static readonly Color AccentHi = Color.FromArgb(196, 181, 253);
    internal static readonly Color AccentDeep = Color.FromArgb(109, 40, 217);
    internal static readonly Color AccentInk = Color.FromArgb(20, 11, 42);
    internal static readonly Color AccentSoft = Color.FromArgb(124, 58, 237);
    internal static readonly Color AccentBg = Color.FromArgb(35, 27, 62);
    internal static readonly Color Success = Color.FromArgb(74, 222, 128);
    internal static readonly Color SuccessBg = Color.FromArgb(17, 42, 31);
    internal static readonly Color SuccessBorder = Color.FromArgb(32, 86, 62);
    internal static readonly Color Warning = Color.FromArgb(251, 191, 36);
    internal static readonly Color WarningBg = Color.FromArgb(48, 36, 14);
    internal static readonly Color Danger = Color.FromArgb(255, 128, 128);
    internal static readonly Color DangerBg = Color.FromArgb(50, 23, 27);
    internal static readonly Color DangerBorder = Color.FromArgb(112, 48, 56);

    internal const string GlyphFont = "Segoe MDL2 Assets";
    internal const string UiFont = "Segoe UI";
    internal const string MonoFont = "Cascadia Mono";

    private static readonly Dictionary<(float, FontStyle), Font> FontCache = new();

    internal static Font Font(float size, FontStyle style = FontStyle.Regular)
    {
        var key = (size, style);
        if (!FontCache.TryGetValue(key, out var f))
        {
            f = new Font(UiFont, size, style, GraphicsUnit.Point);
            FontCache[key] = f;
        }
        return f;
    }

    internal static Font Glyph(float size) => Font(size, FontStyle.Regular);

    internal static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var d = Math.Max(1f, radius * 2f);
        if (bounds.Width <= 0 || bounds.Height <= 0) { path.AddRectangle(bounds); return path; }
        d = Math.Min(d, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static void FillRounded(Graphics g, RectangleF r, float radius, Color fill)
    {
        using var path = RoundedRect(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
    }

    internal static void DrawRounded(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderWidth = 1f)
    {
        var rr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, Math.Max(1f, r.Width - 1f), Math.Max(1f, r.Height - 1f));
        using var path = RoundedRect(rr, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
        if (borderWidth > 0)
        {
            using var p = new Pen(border, borderWidth);
            g.DrawPath(p, path);
        }
    }

    internal static void FillRoundedGradient(Graphics g, RectangleF r, float radius, Color c1, Color c2, float angle = 0f)
    {
        using var path = RoundedRect(r, radius);
        using var b = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), c1, c2, angle);
        g.FillPath(b, path);
    }

    internal static void DrawText(Graphics g, string? s, Font f, Color color, RectangleF bounds,
        StringAlignment hAlign = StringAlignment.Near, StringAlignment vAlign = StringAlignment.Center,
        bool wrap = false, bool ellipsis = true, float lineSpacing = 1f)
    {
        if (string.IsNullOrEmpty(s)) return;
        using var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = hAlign,
            LineAlignment = vAlign,
            Trimming = ellipsis && !wrap ? StringTrimming.EllipsisCharacter : StringTrimming.None,
            FormatFlags = wrap ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap | StringFormatFlags.NoClip,
            HotkeyPrefix = HotkeyPrefix.None
        };
        // GDI+ (GenericTypographic) measures from the top of the em box; add a small
        // baseline offset so text sits visually centred in its rect.
        var rect = bounds;
        if (vAlign == StringAlignment.Center) rect.Y += 0.5f;
        using var brush = new SolidBrush(color);
        g.DrawString(s, f, brush, rect, fmt);
    }

    internal static void TextGradient(Graphics g, string s, Font f, RectangleF bounds, Color c1, Color c2)
    {
        using var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
        };
        using var brush = new LinearGradientBrush(new RectangleF(bounds.X, bounds.Y, Math.Max(10, bounds.Width), Math.Max(10, bounds.Height)), c1, c2, 0f);
        g.DrawString(s, f, brush, bounds, fmt);
    }

    internal static Color WithAlpha(Color c, int a) => Color.FromArgb(Math.Clamp(a, 0, 255), c.R, c.G, c.B);

    internal static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    internal static void EnableDoubleBuffering(Control c)
    {
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)?.SetValue(c, true);
    }

    internal static void SetupGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }
}

internal enum ButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    Danger,
    AccentOutline
}

internal sealed class ModernButton : Button
{
    private bool _hover;
    private bool _pressed;
    private ButtonVariant _variant = ButtonVariant.Secondary;
    private int _corner = 10;

    internal ButtonVariant Variant
    {
        get => _variant;
        set { _variant = value; Invalidate(); }
    }

    internal int CornerRadius
    {
        get => _corner;
        set { _corner = value; Invalidate(); }
    }

    internal string? IconGlyph { get; set; }

    internal ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = UiTheme.Font(9.5f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        Height = 38;
        Margin = Padding.Empty;
        UseVisualStyleBackColor = false;
        TabStop = false;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(BackColor);
        var bounds = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 1), Math.Max(1, Height - 1));

        Color fill, border, textColor;
        bool gradient = false;
        switch (Variant)
        {
            case ButtonVariant.Primary:
                gradient = Enabled;
                fill = !Enabled ? Color.FromArgb(40, 35, 58) : (_pressed ? Color.FromArgb(109, 40, 217) : Color.FromArgb(139, 92, 246));
                border = Color.Transparent;
                textColor = !Enabled ? UiTheme.Dim : UiTheme.AccentInk;
                break;
            case ButtonVariant.Danger:
                fill = !Enabled ? Color.FromArgb(30, 27, 46) : (_hover ? Color.FromArgb(68, 30, 36) : UiTheme.DangerBg);
                border = !Enabled ? UiTheme.BorderSoft : UiTheme.DangerBorder;
                textColor = !Enabled ? UiTheme.Dim : UiTheme.Danger;
                break;
            case ButtonVariant.Ghost:
                fill = _hover ? Color.FromArgb(32, 28, 49) : UiTheme.Input;
                border = _hover ? Color.FromArgb(74, 66, 106) : UiTheme.Border;
                textColor = !Enabled ? UiTheme.Dim : UiTheme.TextSoft;
                break;
            case ButtonVariant.AccentOutline:
                fill = _hover ? Color.FromArgb(39, 30, 68) : Color.FromArgb(27, 21, 46);
                border = UiTheme.AccentSoft;
                textColor = !Enabled ? UiTheme.Dim : UiTheme.AccentHi;
                break;
            default: // Secondary
                fill = !Enabled ? Color.FromArgb(24, 22, 36) : (_hover ? Color.FromArgb(40, 35, 58) : Color.FromArgb(28, 25, 42));
                border = !Enabled ? UiTheme.BorderSoft : (_hover ? Color.FromArgb(82, 74, 116) : Color.FromArgb(50, 45, 76));
                textColor = !Enabled ? UiTheme.Dim : UiTheme.Text;
                break;
        }

        if (gradient)
        {
            var c1 = Color.FromArgb(196, 181, 253);
            var c2 = Color.FromArgb(139, 92, 246);
            UiTheme.FillRoundedGradient(g, bounds, CornerRadius, c1, c2, 0f);
        }
        else
        {
            UiTheme.FillRounded(g, bounds, CornerRadius, fill);
        }
        if (border != Color.Transparent && border.A > 0)
        {
            using var path = UiTheme.RoundedRect(bounds, CornerRadius);
            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);
        }

        var text = Text ?? "";
        var font = Font;
        if (!string.IsNullOrEmpty(IconGlyph))
        {
            using var gf = new Font(UiTheme.GlyphFont, Math.Max(8.5f, font.Size - 0.5f), FontStyle.Regular, GraphicsUnit.Point);
            var iconW = g.MeasureString(IconGlyph, gf, 200, StringFormat.GenericTypographic).Width;
            var textW = g.MeasureString(text, font, 1000, StringFormat.GenericTypographic).Width;
            var gap = 8f;
            var total = iconW + gap + textW;
            var startX = Math.Max(6f, (Width - total) / 2f);
            var boundsIcon = new RectangleF(startX, 0, iconW + 2, Height);
            UiTheme.DrawText(g, IconGlyph, gf, textColor, boundsIcon, StringAlignment.Near, StringAlignment.Center, false, false);
            var boundsText = new RectangleF(startX + iconW + gap, 0, textW + 4, Height);
            UiTheme.DrawText(g, text, font, textColor, boundsText, StringAlignment.Near, StringAlignment.Center, false, false);
        }
        else
        {
            UiTheme.DrawText(g, text, font, textColor, new RectangleF(4, 0, Width - 8, Height), StringAlignment.Center, StringAlignment.Center, false, true);
        }

        if (Focused && ShowFocusCues)
        {
            var fb = Rectangle.Inflate(new Rectangle(0, 0, Width, Height), -4, -4);
            ControlPaint.DrawFocusRectangle(g, fb, textColor, fill);
        }
    }
}

internal class CardPanel : Panel
{
    internal Color FillColor { get; set; } = UiTheme.Card;
    internal Color BorderColor { get; set; } = UiTheme.BorderSoft;
    internal float CornerRadius { get; set; } = 14f;
    internal bool Hoverable { get; set; }
    internal Color HoverBorderColor { get; set; } = Color.FromArgb(70, 72, 84);
    private bool _hover;

    internal CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = UiTheme.Card;
        Padding = new Padding(18);
        Margin = Padding.Empty;
    }

    internal void SetHover(bool value) { if (_hover != value) { _hover = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Bg);
        var fill = FillColor;
        var border = Hoverable && _hover ? HoverBorderColor : BorderColor;
        UiTheme.DrawRounded(g, new RectangleF(0, 0, Width, Height), CornerRadius, fill, border, 1f);
    }
}

internal sealed class PillBadge : Control
{
    internal Color FillColor { get; set; } = Color.FromArgb(22, 20, 32);
    internal Color BorderColor { get; set; } = UiTheme.Border;
    internal Color TextColor { get; set; } = UiTheme.TextSoft;
    internal Color? DotColor { get; set; }
    internal Color? IconColor { get; set; }
    internal string? IconGlyph { get; set; }
    internal float FontSize { get; set; } = 9f;
    internal FontStyle FontStyle { get; set; } = FontStyle.Bold;
    private bool _hover;

    internal PillBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = 28;
        Cursor = Cursors.Default;
    }

    internal void FitWidth(int horizontalPadding = 12, int minWidth = 0)
    {
        using var g = CreateGraphics();
        var tw = g.MeasureString(Text ?? "", UiTheme.Font(FontSize, FontStyle), 2000, StringFormat.GenericTypographic).Width;
        var extra = (DotColor.HasValue ? 12f : 0f) + (!string.IsNullOrEmpty(IconGlyph) ? 16f : 0f);
        Width = Math.Max(minWidth, (int)Math.Ceiling(tw + extra + horizontalPadding * 2));
    }

    internal void SetState(string text, Color fill, Color border, Color textColor, Color? dot = null)
    {
        Text = text; FillColor = fill; BorderColor = border; TextColor = textColor; DotColor = dot;
        FitWidth();
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnTextChanged(EventArgs e) { FitWidth(); base.OnTextChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Bg);
        var fill = _hover && Cursor == Cursors.Hand ? UiTheme.Blend(FillColor, Color.White, 0.06f) : FillColor;
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        UiTheme.DrawRounded(g, bounds, Height / 2f, fill, BorderColor, 1f);

        var font = UiTheme.Font(FontSize, FontStyle);
        var x = 12f;
        if (DotColor.HasValue)
        {
            using var db = new SolidBrush(DotColor.Value);
            g.FillEllipse(db, x, Height / 2f - 3f, 6f, 6f);
            x += 12f;
        }
        if (!string.IsNullOrEmpty(IconGlyph))
        {
            using var gf = new Font(UiTheme.GlyphFont, FontSize + 0.5f, FontStyle.Regular, GraphicsUnit.Point);
            UiTheme.DrawText(g, IconGlyph, gf, IconColor ?? TextColor, new RectangleF(x - 1, 0, 16, Height), StringAlignment.Near, StringAlignment.Center, false, false);
            x += 16f;
        }
        UiTheme.DrawText(g, Text, font, TextColor, new RectangleF(x, 0, Width - x - 8, Height), StringAlignment.Near, StringAlignment.Center, false, false);
    }
}

internal sealed class ToggleSwitch : Control
{
    private bool _checked;
    private bool _hover;

    internal bool Checked
    {
        get => _checked;
        set { if (_checked != value) { _checked = value; OnCheckedChanged(EventArgs.Empty); Invalidate(); } }
    }

    internal event EventHandler? CheckedChanged;

    internal ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(46, 24);
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
    }

    private void OnCheckedChanged(EventArgs e) => CheckedChanged?.Invoke(this, e);

    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var track = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        if (Checked)
        {
            UiTheme.FillRoundedGradient(g, track, Height / 2f,
                _hover ? Color.FromArgb(196, 181, 253) : Color.FromArgb(167, 139, 250),
                _hover ? Color.FromArgb(139, 92, 246) : Color.FromArgb(124, 58, 237), 0f);
        }
        else
        {
            UiTheme.DrawRounded(g, track, Height / 2f, _hover ? Color.FromArgb(48, 42, 72) : Color.FromArgb(34, 30, 52),
                _hover ? Color.FromArgb(90, 84, 126) : Color.FromArgb(54, 48, 82), 1f);
        }
        var knob = Height - 8f;
        var kx = Checked ? Width - knob - 4f : 4f;
        using var kb = new SolidBrush(Checked ? Color.FromArgb(22, 12, 46) : Color.FromArgb(204, 200, 222));
        g.FillEllipse(kb, kx, 4f, knob, knob);
        if (Checked)
        {
            using var kb2 = new SolidBrush(Color.FromArgb(245, 242, 255));
            g.FillEllipse(kb2, kx + 1.2f, 5.2f, knob - 2.4f, knob - 2.4f);
        }
    }
}

internal sealed class NavButton : Control
{
    private bool _hover;
    private bool _active;
    internal string Glyph { get; set; } = "";
    internal string Subtitle { get; set; } = "";
    internal string? BadgeText { get; set; }
    internal bool Active
    {
        get => _active;
        set { if (_active != value) { _active = value; Invalidate(); } }
    }

    internal NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Height = 62;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Sidebar);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        if (Active)
        {
            UiTheme.FillRoundedGradient(g, bounds, 12f, Color.FromArgb(32, 25, 56), Color.FromArgb(19, 16, 30), 0f);
            using var path = UiTheme.RoundedRect(bounds, 12f);
            using var pen = new Pen(Color.FromArgb(80, 62, 138), 1f);
            g.DrawPath(pen, path);
            // warm left accent bar
            using var bar = new SolidBrush(UiTheme.Accent);
            using var barPath = UiTheme.RoundedRect(new RectangleF(0f, Height / 2f - 13f, 3.2f, 26f), 1.6f);
            g.FillPath(bar, barPath);
        }
        else if (_hover)
        {
            UiTheme.FillRounded(g, bounds, 12f, Color.FromArgb(21, 18, 32));
        }

        var iconColor = Active ? UiTheme.AccentHi : (_hover ? UiTheme.TextSoft : Color.FromArgb(145, 141, 170));
        using var gf = new Font(UiTheme.GlyphFont, 14.5f, FontStyle.Regular, GraphicsUnit.Point);
        // icon circle backdrop
        var chip = new RectangleF(14f, Height / 2f - 15f, 30f, 30f);
        UiTheme.FillRounded(g, chip, 9f, Active ? Color.FromArgb(44, 33, 78) : Color.FromArgb(22, 19, 34));
        UiTheme.DrawText(g, Glyph, gf, iconColor, new RectangleF(chip.X, chip.Y, chip.Width, chip.Height - 0.5f), StringAlignment.Center, StringAlignment.Center, false, false);

        var titleColor = Active ? UiTheme.Text : (_hover ? UiTheme.Text : UiTheme.TextSoft);
        UiTheme.DrawText(g, Text, UiTheme.Font(10f, Active ? FontStyle.Bold : FontStyle.Regular), titleColor,
            new RectangleF(54f, Height / 2f - 17f, Width - 62f, 18f), StringAlignment.Near, StringAlignment.Center, false, true);
        UiTheme.DrawText(g, Subtitle, UiTheme.Font(8.2f, FontStyle.Regular), Active ? Color.FromArgb(172, 160, 212) : Color.FromArgb(108, 105, 128),
            new RectangleF(54f, Height / 2f + 2f, Width - 62f, 16f), StringAlignment.Near, StringAlignment.Center, false, true);

        if (!string.IsNullOrEmpty(BadgeText))
        {
            var bw = 38f;
            var br = new RectangleF(Width - bw - 12f, Height / 2f - 10f, bw, 20f);
            var on = BadgeText == "ON";
            UiTheme.FillRounded(g, br, 10f, on ? UiTheme.SuccessBg : Color.FromArgb(34, 30, 52));
            UiTheme.DrawText(g, BadgeText, UiTheme.Font(7.5f, FontStyle.Bold), on ? UiTheme.Success : UiTheme.Muted,
                new RectangleF(br.X, br.Y, br.Width, br.Height), StringAlignment.Center, StringAlignment.Center, false, false);
        }
    }
}

internal enum CaptionButtonKind { Minimize, Maximize, Close }

internal sealed class CaptionButton : Control
{
    private bool _hover;
    private readonly CaptionButtonKind _kind;
    internal CaptionButtonKind Kind => _kind;

    internal CaptionButton(CaptionButtonKind kind)
    {
        _kind = kind;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Size = new Size(42, 34);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.TopBar);
        if (_hover)
        {
            using var b = new SolidBrush(_kind == CaptionButtonKind.Close ? Color.FromArgb(196, 43, 28) : Color.FromArgb(35, 31, 52));
            g.FillRectangle(b, ClientRectangle);
        }
        var color = _hover && _kind == CaptionButtonKind.Close ? Color.White : Color.FromArgb(196, 196, 200);
        var glyph = _kind switch
        {
            CaptionButtonKind.Minimize => "\uE921",
            CaptionButtonKind.Maximize => "\uE922",
            _ => "\uE711"
        };
        using var gf = new Font(UiTheme.GlyphFont, 9f, FontStyle.Regular, GraphicsUnit.Point);
        UiTheme.DrawText(g, glyph, gf, color, new RectangleF(0, 0, Width, Height - 1f), StringAlignment.Center, StringAlignment.Center, false, false);
    }
}

internal sealed class LogoMark : Control
{
    internal LogoMark()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(38, 38);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Sidebar);
        var r = new RectangleF(2, 2, Width - 4, Height - 4);
        using (var glow = new SolidBrush(Color.FromArgb(26, 139, 92, 246)))
            g.FillEllipse(glow, 0, 0, Width, Height);
        using (var ring = new LinearGradientBrush(new RectangleF(1, 1, Width - 2, Height - 2), Color.FromArgb(196, 181, 253), Color.FromArgb(124, 58, 237), 45f))
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(r);
            using var pen = new Pen(ring, 2.2f);
            g.DrawPath(pen, path);
        }
        // lightning bolt
        var cx = Width / 2f; var cy = Height / 2f;
        var bolt = new[]
        {
            new PointF(cx + 3.5f, cy - 10f),
            new PointF(cx - 6.5f, cy + 1.5f),
            new PointF(cx - 0.8f, cy + 1.5f),
            new PointF(cx - 3.5f, cy + 10f),
            new PointF(cx + 6.5f, cy - 2f),
            new PointF(cx + 0.8f, cy - 2f)
        };
        using var bb = new SolidBrush(Color.FromArgb(216, 205, 255));
        g.FillPolygon(bb, bolt);
    }
}

internal sealed class SegmentedToggle : Control
{
    private int _selectedIndex;
    internal string[] Items { get; set; } = Array.Empty<string>();
    internal event EventHandler? SelectedIndexChanged;
    private int _hoverIndex = -1;

    internal int SelectedIndex
    {
        get => _selectedIndex;
        set { if (_selectedIndex != value) { _selectedIndex = value; SelectedIndexChanged?.Invoke(this, EventArgs.Empty); Invalidate(); } }
    }

    internal void SetSelectedSilent(int index) { _selectedIndex = index; Invalidate(); }

    internal SegmentedToggle()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 34;
        Cursor = Cursors.Hand;
    }

    private int HitTest(Point p)
    {
        if (Items.Length == 0) return -1;
        var seg = Width / (float)Items.Length;
        var i = (int)(p.X / seg);
        return Math.Clamp(i, 0, Items.Length - 1);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var i = HitTest(e.Location);
        if (i != _hoverIndex) { _hoverIndex = i; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            var i = HitTest(e.Location);
            if (i >= 0) SelectedIndex = i;
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Sidebar);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        UiTheme.DrawRounded(g, bounds, 10f, Color.FromArgb(17, 15, 26), UiTheme.BorderSoft, 1f);
        if (Items.Length == 0) return;
        var seg = Width / (float)Items.Length;
        for (var i = 0; i < Items.Length; i++)
        {
            var r = new RectangleF(i * seg + 3f, 3f, seg - 6f, Height - 6f);
            var active = i == _selectedIndex;
            if (active)
            {
                UiTheme.FillRounded(g, r, 8f, Color.FromArgb(39, 34, 58));
                using var path = UiTheme.RoundedRect(r, 8f);
                using var pen = new Pen(Color.FromArgb(74, 66, 106));
                g.DrawPath(pen, path);
            }
            else if (i == _hoverIndex)
            {
                UiTheme.FillRounded(g, r, 8f, Color.FromArgb(24, 21, 36));
            }
            UiTheme.DrawText(g, Items[i], UiTheme.Font(8.6f, active ? FontStyle.Bold : FontStyle.Regular),
                active ? UiTheme.Text : UiTheme.Muted, r, StringAlignment.Center, StringAlignment.Center, false, true);
        }
    }
}

internal sealed class QuickCard : Control
{
    private bool _hover;
    private bool _selected;
    internal string Glyph { get; set; } = "";
    internal Color AccentColor { get; set; } = UiTheme.Accent;

    internal bool Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; Invalidate(); } }
    }

    internal QuickCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 64;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        var fill = Selected ? Color.FromArgb(30, 23, 52) : (_hover ? Color.FromArgb(27, 24, 41) : Color.FromArgb(21, 22, 27));
        var border = Selected ? UiTheme.BorderActive : (_hover ? Color.FromArgb(62, 56, 92) : Color.FromArgb(40, 36, 58));
        UiTheme.DrawRounded(g, bounds, 11f, fill, border, Selected ? 1.3f : 1f);

        var chip = new RectangleF(14f, Height / 2f - 13f, 26f, 26f);
        UiTheme.FillRounded(g, chip, 8f, UiTheme.WithAlpha(AccentColor, 40));
        using var gf = new Font(UiTheme.GlyphFont, 11.5f, FontStyle.Regular, GraphicsUnit.Point);
        UiTheme.DrawText(g, Glyph, gf, AccentColor, new RectangleF(chip.X, chip.Y - 0.3f, chip.Width, chip.Height), StringAlignment.Center, StringAlignment.Center, false, false);
        UiTheme.DrawText(g, Text, UiTheme.Font(9.5f, FontStyle.Bold), Selected ? UiTheme.Text : UiTheme.TextSoft,
            new RectangleF(50f, 0, Width - 58f, Height), StringAlignment.Near, StringAlignment.Center, false, true);
    }
}

internal enum ServiceStatus { Unknown, Checking, Available, Unavailable }

internal sealed class ServiceCard : Control
{
    private bool _hover;
    private bool _selected = true;
    private ServiceStatus _status = ServiceStatus.Unknown;

    internal string Monogram { get; set; } = "";
    internal Color AccentColor { get; set; } = UiTheme.Accent;
    internal ServiceStatus Status
    {
        get => _status;
        set { if (_status != value) { _status = value; Invalidate(); } }
    }
    internal bool Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; Invalidate(); } }
    }

    internal ServiceCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 76;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Bg);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        var fill = _hover ? UiTheme.CardHover : Color.FromArgb(21, 22, 27);
        var border = Selected ? Color.FromArgb(112, 88, 192) : (_hover ? Color.FromArgb(70, 63, 100) : Color.FromArgb(40, 36, 58));
        UiTheme.DrawRounded(g, bounds, 12f, fill, border, Selected ? 1.2f : 1f);

        var chip = new RectangleF(14f, Height / 2f - 15f, 30f, 30f);
        UiTheme.FillRounded(g, chip, 15f, UiTheme.WithAlpha(AccentColor, 36));
        using (var path = UiTheme.RoundedRect(chip, 15f))
        using (var pen = new Pen(UiTheme.WithAlpha(AccentColor, 110), 1f))
            g.DrawPath(pen, path);
        UiTheme.DrawText(g, Monogram, UiTheme.Font(8.3f, FontStyle.Bold), UiTheme.Blend(AccentColor, Color.White, 0.25f),
            new RectangleF(chip.X, chip.Y - 0.3f, chip.Width, chip.Height), StringAlignment.Center, StringAlignment.Center, false, false);

        UiTheme.DrawText(g, Text, UiTheme.Font(9.6f, FontStyle.Bold), UiTheme.Text,
            new RectangleF(52f, 15f, Width - 76f, 18f), StringAlignment.Near, StringAlignment.Center, false, true);

        var (stText, stColor) = Status switch
        {
            ServiceStatus.Checking => ("Проверка…", UiTheme.Warning),
            ServiceStatus.Available => ("Доступно", UiTheme.Success),
            ServiceStatus.Unavailable => ("Недоступно", Color.FromArgb(248, 113, 113)),
            _ => ("Не проверено", UiTheme.Dim)
        };
        using var dot = new SolidBrush(stColor);
        g.FillEllipse(dot, 52f, 47f, 6f, 6f);
        UiTheme.DrawText(g, stText, UiTheme.Font(8.4f, FontStyle.Regular), stColor,
            new RectangleF(63f, 40f, Width - 84f, 18f), StringAlignment.Near, StringAlignment.Center, false, true);

        if (Selected)
        {
            var chk = new RectangleF(Width - 24f, 10f, 14f, 14f);
            UiTheme.FillRounded(g, chk, 7f, UiTheme.Accent);
            using var cf = new Font(UiTheme.GlyphFont, 6.5f, FontStyle.Regular, GraphicsUnit.Point);
            UiTheme.DrawText(g, "\uE73E", cf, UiTheme.AccentInk, new RectangleF(chk.X, chk.Y - 0.4f, chk.Width, chk.Height), StringAlignment.Center, StringAlignment.Center, false, false);
        }
    }
}

internal sealed class StrategyCard : Control
{
    private bool _hover;
    private bool _selected;
    internal string Category { get; set; } = "";
    internal string Result { get; set; } = "";
    internal bool? ResultOk { get; set; }

    internal bool Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; Invalidate(); } }
    }

    internal StrategyCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.StandardDoubleClick, true);
        Height = 42;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        var fill = Selected ? Color.FromArgb(31, 24, 54) : (_hover ? Color.FromArgb(29, 26, 44) : Color.FromArgb(20, 18, 30));
        var border = Selected ? UiTheme.BorderActive : (_hover ? Color.FromArgb(70, 63, 100) : Color.FromArgb(40, 35, 58));
        UiTheme.DrawRounded(g, bounds, 10f, fill, border, Selected ? 1.25f : 1f);

        if (Selected)
        {
            using var b = new SolidBrush(UiTheme.Accent);
            g.FillEllipse(b, 12f, Height / 2f - 3f, 6f, 6f);
        }
        else
        {
            using var b = new SolidBrush(Color.FromArgb(72, 64, 102));
            g.FillEllipse(b, 13f, Height / 2f - 2f, 4f, 4f);
        }
        // category chip (measured so long names like FAKE TLS AUTO ALT2 fit)
        var catFont = UiTheme.Font(7.2f, FontStyle.Bold);
        var catW = Math.Min(150f, g.MeasureString(Category, catFont, 400, StringFormat.GenericTypographic).Width + 15f);
        var hasResult = !string.IsNullOrEmpty(Result);
        var resultW = hasResult ? 60f : 0f;
        var chip = new RectangleF(Width - 10f - resultW - catW, Height / 2f - 9f, catW, 18f);

        UiTheme.DrawText(g, Text, UiTheme.Font(9.3f, Selected ? FontStyle.Bold : FontStyle.Regular), Selected ? UiTheme.Text : UiTheme.TextSoft,
            new RectangleF(27f, 0, Math.Max(24f, chip.X - 34f), Height), StringAlignment.Near, StringAlignment.Center, false, true);

        UiTheme.FillRounded(g, chip, 9f, Color.FromArgb(32, 28, 49));
        UiTheme.DrawText(g, Category, catFont, UiTheme.Muted,
            new RectangleF(chip.X, chip.Y - 0.3f, chip.Width, chip.Height), StringAlignment.Center, StringAlignment.Center, false, false);

        if (hasResult)
        {
            var rc = ResultOk == true ? UiTheme.Success : (ResultOk == false ? UiTheme.Danger : UiTheme.Muted);
            UiTheme.DrawText(g, Result, UiTheme.Font(8.2f, FontStyle.Bold), rc,
                new RectangleF(Width - 68f, 0, 58f, Height), StringAlignment.Far, StringAlignment.Center, false, true);
        }
    }
}

internal sealed class OptionCard : Control
{
    private bool _hover;
    private bool _selected;
    internal string Subtitle { get; set; } = "";

    internal bool Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; Invalidate(); } }
    }

    internal OptionCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 52;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        var fill = Selected ? Color.FromArgb(31, 24, 54) : (_hover ? Color.FromArgb(28, 25, 42) : Color.FromArgb(20, 18, 30));
        var border = Selected ? UiTheme.BorderActive : (_hover ? Color.FromArgb(64, 58, 94) : Color.FromArgb(40, 36, 58));
        UiTheme.DrawRounded(g, bounds, 10f, fill, border, Selected ? 1.25f : 1f);

        var cy = Height / 2f;
        var radio = new RectangleF(14f, cy - 8f, 16f, 16f);
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(radio);
            using var pen = new Pen(Selected ? UiTheme.Accent : Color.FromArgb(88, 82, 122), 1.5f);
            g.DrawPath(pen, path);
        }
        if (Selected)
        {
            using var db = new SolidBrush(UiTheme.Accent);
            g.FillEllipse(db, radio.X + 4.5f, radio.Y + 4.5f, 7f, 7f);
        }

        var hasSub = !string.IsNullOrEmpty(Subtitle);
        if (hasSub)
        {
            UiTheme.DrawText(g, Text, UiTheme.Font(9.4f, FontStyle.Bold), Selected ? UiTheme.Text : UiTheme.TextSoft,
                new RectangleF(42f, 7f, Width - 54f, 18f), StringAlignment.Near, StringAlignment.Center, false, true);
            UiTheme.DrawText(g, Subtitle, UiTheme.Font(8.1f, FontStyle.Regular), UiTheme.Muted,
                new RectangleF(42f, 24f, Width - 54f, 17f), StringAlignment.Near, StringAlignment.Center, false, true);
        }
        else
        {
            UiTheme.DrawText(g, Text, UiTheme.Font(9f, Selected ? FontStyle.Bold : FontStyle.Regular), Selected ? UiTheme.Text : UiTheme.TextSoft,
                new RectangleF(42f, 0, Width - 52f, Height), StringAlignment.Near, StringAlignment.Center, false, true);
        }
    }
}

internal static class PowerRenderer
{
    internal static void Draw(Graphics g, RectangleF bounds, bool active, bool hover)
    {
        var center = new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
        var radius = Math.Min(bounds.Width, bounds.Height) / 2f - 4f;
        if (hover) radius += 1.5f;

        if (active)
        {
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(center.X - radius - 8f, center.Y - radius - 8f, (radius + 8f) * 2f, (radius + 8f) * 2f);
                using var pgb = new PathGradientBrush(glow)
                {
                    CenterColor = Color.FromArgb(70, 139, 92, 246),
                    SurroundColors = new[] { Color.FromArgb(0, 124, 80, 220) },
                    CenterPoint = center
                };
                g.FillPath(pgb, glow);
            }
            using var circle = new GraphicsPath();
            circle.AddEllipse(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            using var pgbActive = new PathGradientBrush(circle)
            {
                CenterColor = Color.FromArgb(196, 181, 253),
                SurroundColors = new[] { Color.FromArgb(109, 40, 217) },
                CenterPoint = new PointF(center.X - radius * 0.25f, center.Y - radius * 0.3f)
            };
            g.FillPath(pgbActive, circle);
            using var rim = new Pen(Color.FromArgb(221, 214, 254), 1.6f);
            g.DrawEllipse(rim, center.X - radius + 1f, center.Y - radius + 1f, radius * 2f - 2f, radius * 2f - 2f);
        }
        else
        {
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(center.X - radius - 6f, center.Y - radius - 6f, (radius + 6f) * 2f, (radius + 6f) * 2f);
                using var pgb = new PathGradientBrush(glow)
                {
                    CenterColor = Color.FromArgb(32, 139, 92, 246),
                    SurroundColors = new[] { Color.FromArgb(0, 139, 92, 246) },
                    CenterPoint = center
                };
                g.FillPath(pgb, glow);
            }
            using var circle = new GraphicsPath();
            circle.AddEllipse(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            using var pgbIdle = new PathGradientBrush(circle)
            {
                CenterColor = hover ? Color.FromArgb(52, 42, 86) : Color.FromArgb(40, 33, 66),
                SurroundColors = new[] { Color.FromArgb(22, 18, 38) },
                CenterPoint = new PointF(center.X - radius * 0.25f, center.Y - radius * 0.3f)
            };
            g.FillPath(pgbIdle, circle);
            using var rim = new Pen(Color.FromArgb(96, 82, 156), 1.6f);
            g.DrawEllipse(rim, center.X - radius + 1f, center.Y - radius + 1f, radius * 2f - 2f, radius * 2f - 2f);
        }

        // shield with check
        var s = radius * 0.52f;
        var cx = center.X; var cy = center.Y;
        using var shield = new GraphicsPath();
        shield.AddLines(new[]
        {
            new PointF(cx, cy - s),
            new PointF(cx + s * 0.82f, cy - s * 0.62f),
            new PointF(cx + s * 0.78f, cy + s * 0.15f),
            new PointF(cx + s * 0.48f, cy + s * 0.62f),
            new PointF(cx, cy + s * 0.95f),
            new PointF(cx - s * 0.48f, cy + s * 0.62f),
            new PointF(cx - s * 0.78f, cy + s * 0.15f),
            new PointF(cx - s * 0.82f, cy - s * 0.62f)
        });
        shield.CloseFigure();
        using (var pen = new Pen(active ? Color.FromArgb(32, 16, 66) : Color.FromArgb(150, 132, 224), Math.Max(2.4f, s * 0.18f)))
        {
            pen.LineJoin = LineJoin.Round;
            g.DrawPath(pen, shield);
        }
        using (var checkPen = new Pen(active ? Color.FromArgb(32, 16, 66) : Color.FromArgb(150, 132, 224), Math.Max(2.4f, s * 0.18f)))
        {
            checkPen.StartCap = LineCap.Round; checkPen.EndCap = LineCap.Round; checkPen.LineJoin = LineJoin.Round;
            g.DrawLines(checkPen, new[]
            {
                new PointF(cx - s * 0.32f, cy + s * 0.02f),
                new PointF(cx - s * 0.06f, cy + s * 0.28f),
                new PointF(cx + s * 0.38f, cy - s * 0.24f)
            });
        }
    }
}

internal sealed class PowerButton : Control
{
    private bool _hover;
    private bool _active;

    internal bool Active
    {
        get => _active;
        set { if (_active != value) { _active = value; Invalidate(); } }
    }

    internal PowerButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Size = new Size(118, 118);
        Cursor = Cursors.Hand;
        BackColor = UiTheme.Card;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        e.Graphics.Clear(Parent?.BackColor ?? UiTheme.Card);
        PowerRenderer.Draw(e.Graphics, new RectangleF(0, 0, Width, Height), _active, _hover);
    }
}

internal sealed class SlimProgress : Control
{
    private int _value;
    internal int Value
    {
        get => _value;
        set { _value = Math.Clamp(value, 0, 100); Invalidate(); }
    }

    internal SlimProgress()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 4;
        BackColor = UiTheme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var track = new RectangleF(0, 0, Width, Height);
        UiTheme.FillRounded(g, track, Height / 2f, Color.FromArgb(42, 37, 62));
        if (_value > 0)
        {
            var w = Math.Max(6f, Width * (_value / 100f));
            UiTheme.FillRoundedGradient(g, new RectangleF(0, 0, w, Height), Height / 2f,
                Color.FromArgb(196, 181, 253), Color.FromArgb(124, 58, 237), 0f);
        }
    }
}

internal enum DiagState { Info, Ok, Warn, Error }

internal sealed class DiagRow : Control
{
    internal DiagState State { get; set; } = DiagState.Info;
    internal string Detail { get; set; } = "";
    private bool _hover;

    internal DiagRow()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Height = 30;
        BackColor = UiTheme.Card;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        if (_hover)
        {
            UiTheme.FillRounded(g, new RectangleF(0, 1, Width, Height - 2), 7f, Color.FromArgb(25, 22, 38));
        }
        var color = State switch
        {
            DiagState.Ok => UiTheme.Success,
            DiagState.Warn => UiTheme.Warning,
            DiagState.Error => UiTheme.Danger,
            _ => UiTheme.Muted
        };
        var cy = Height / 2f;
        using (var glow = new SolidBrush(UiTheme.WithAlpha(color, 45)))
            g.FillEllipse(glow, 4, cy - 6.5f, 13, 13);
        using (var dot = new SolidBrush(color))
            g.FillEllipse(dot, 7, cy - 3.5f, 7, 7);

        var detail = Detail;
        var hasDetail = !string.IsNullOrEmpty(detail);
        var titleW = Width - (hasDetail ? 170f : 28f) - 28f;
        UiTheme.DrawText(g, Text, UiTheme.Font(9.3f, FontStyle.Regular), UiTheme.TextSoft,
            new RectangleF(24f, 0, Math.Max(40f, titleW), Height), StringAlignment.Near, StringAlignment.Center, false, true);
        if (hasDetail)
        {
            UiTheme.DrawText(g, detail, UiTheme.Font(8.3f, FontStyle.Bold), color,
                new RectangleF(Width - 178f, 0, 164f, Height), StringAlignment.Far, StringAlignment.Center, false, true);
        }
    }
}

internal sealed class GlyphChip : Control
{
    internal string Glyph { get; set; } = "";
    internal Color AccentColor { get; set; } = UiTheme.Accent;

    internal GlyphChip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        Size = new Size(36, 36);
        BackColor = UiTheme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Card);
        var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        UiTheme.FillRounded(g, r, 10f, UiTheme.WithAlpha(AccentColor, 34));
        using var path = UiTheme.RoundedRect(r, 10f);
        using var pen = new Pen(UiTheme.WithAlpha(AccentColor, 95), 1f);
        g.DrawPath(pen, path);
        using var gf = new Font(UiTheme.GlyphFont, 13f, FontStyle.Regular, GraphicsUnit.Point);
        UiTheme.DrawText(g, Glyph, gf, UiTheme.Blend(AccentColor, Color.White, 0.2f), new RectangleF(0, -0.5f, Width, Height), StringAlignment.Center, StringAlignment.Center, false, false);
    }
}

internal sealed class HeroPanel : Control
{
    private bool _active;
    private bool _powerHover;
    private string _uptime = "—";

    internal event EventHandler? PowerClicked;

    internal bool Active
    {
        get => _active;
        set { if (_active != value) { _active = value; Invalidate(); } }
    }

    internal string Uptime
    {
        get => _uptime;
        set { if (_uptime != value) { _uptime = value; Invalidate(); } }
    }

    internal HeroPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        BackColor = UiTheme.Bg;
    }

    private RectangleF PowerRect()
    {
        var x = Math.Max(24, Width - 110 - 62);
        var y = Math.Max(8, (Height - 110) / 2 - 9);
        return new RectangleF(x, y, 110, 110);
    }

    private bool HitPower(Point p)
    {
        var r = PowerRect();
        var cx = r.X + r.Width / 2f;
        var cy = r.Y + r.Height / 2f;
        var dx = p.X - cx;
        var dy = p.Y - cy;
        var rad = r.Width / 2f + 4f;
        return dx * dx + dy * dy <= rad * rad;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var over = HitPower(e.Location);
        if (over != _powerHover)
        {
            _powerHover = over;
            Cursor = over ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (_powerHover)
        {
            _powerHover = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && HitPower(e.Location))
            PowerClicked?.Invoke(this, EventArgs.Empty);
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Bg);
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        UiTheme.FillRoundedGradient(g, bounds, 16f, Color.FromArgb(24, 21, 36), Color.FromArgb(14, 12, 22), 90f);

        var pr = PowerRect();
        var cx = pr.X + pr.Width / 2f;
        var cy = pr.Y + pr.Height / 2f;

        // soft amber glow behind the power button
        var glowRect = new RectangleF(cx - 175f, cy - 150f, 350f, 300f);
        if (glowRect.Width > 4 && glowRect.Height > 4)
        {
            using var glowPath = new GraphicsPath();
            glowPath.AddEllipse(glowRect);
            using var pgb = new PathGradientBrush(glowPath)
            {
                CenterColor = Color.FromArgb(_active ? 62 : 26, 255, 142, 48),
                SurroundColors = new[] { Color.FromArgb(0, 124, 80, 220) },
                CenterPoint = new PointF(cx, cy)
            };
            g.FillPath(pgb, glowPath);
        }

        using (var path = UiTheme.RoundedRect(bounds, 16f))
        using (var pen = new Pen(_active ? Color.FromArgb(74, 56, 126) : UiTheme.Border, 1f))
            g.DrawPath(pen, path);

        // status badge
        var badgeText = _active ? "ОБХОД АКТИВЕН" : "ОБХОД ВЫКЛЮЧЕН";
        var badgeFont = UiTheme.Font(8.2f, FontStyle.Bold);
        var tw = g.MeasureString(badgeText, badgeFont, 500, StringFormat.GenericTypographic).Width;
        var badgeRect = new RectangleF(24f, 18f, tw + 40f, 26f);
        UiTheme.FillRounded(g, badgeRect, 13f, _active ? Color.FromArgb(40, 29, 74) : Color.FromArgb(32, 28, 48));
        using (var bp = UiTheme.RoundedRect(badgeRect, 13f))
        using (var bpen = new Pen(_active ? Color.FromArgb(124, 98, 205) : Color.FromArgb(54, 48, 82), 1f))
            g.DrawPath(bpen, bp);
        using (var dot = new SolidBrush(_active ? UiTheme.AccentHi : UiTheme.Dim))
            g.FillEllipse(dot, 37f, badgeRect.Y + 10f, 6f, 6f);
        UiTheme.DrawText(g, badgeText, badgeFont, _active ? UiTheme.AccentHi : UiTheme.Muted,
            new RectangleF(50f, badgeRect.Y - 0.5f, badgeRect.Width - 56f, badgeRect.Height), StringAlignment.Near, StringAlignment.Center, false, false);

        var title = _active ? "Обход работает" : "Обход не запущен";
        var titleBounds = new RectangleF(24f, 50f, Width - 290f, 40f);
        if (_active)
            UiTheme.TextGradient(g, title, UiTheme.Font(23f, FontStyle.Bold), titleBounds, Color.FromArgb(221, 214, 254), Color.FromArgb(139, 92, 246));
        else
            UiTheme.DrawText(g, title, UiTheme.Font(23f, FontStyle.Bold), UiTheme.Text, titleBounds, StringAlignment.Near, StringAlignment.Center, false, true);

        var desc = _active
            ? "YouTube, Discord, Telegram и другие заблокированные сайты сейчас открываются через обход. Банки, Госуслуги и остальные сайты работают как обычно."
            : "Выберите подходящую стратегию или нажмите «Подобрать автоматически» — Zapret проверит конфигурации и включит рабочую.";
        UiTheme.DrawText(g, desc, UiTheme.Font(9.2f, FontStyle.Regular), Color.FromArgb(188, 182, 210),
            new RectangleF(24f, 96f, Math.Max(120f, Width - 316f), 42f), StringAlignment.Near, StringAlignment.Near, true, false);

        UiTheme.DrawText(g, $"Время работы: {_uptime}", UiTheme.Font(8.4f, FontStyle.Regular), Color.FromArgb(148, 143, 170),
            new RectangleF(24f, Height - 30f, 280f, 18f), StringAlignment.Near, StringAlignment.Center, false, true);

        PowerRenderer.Draw(g, pr, _active, _powerHover);

        var capRect = new RectangleF(cx - 110f, pr.Bottom + 4f, 220f, 18f);
        UiTheme.DrawText(g, _active ? "ОСТАНОВИТЬ ОБХОД" : "ЗАПУСТИТЬ ОБХОД", UiTheme.Font(8.2f, FontStyle.Bold),
            _active ? Color.FromArgb(196, 181, 253) : Color.FromArgb(176, 168, 206), capRect, StringAlignment.Center, StringAlignment.Center, false, false);
    }
}

internal sealed class ResizeGrip : Control
{
    private bool _dragging;
    private Point _startScreen;
    private Size _startSize;
    internal ResizeGrip()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Size = new Size(18, 18);
        Cursor = Cursors.SizeNWSE;
        BackColor = UiTheme.Bg;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _startScreen = Cursor.Position;
            _startSize = FindForm()?.Size ?? Size.Empty;
            Capture = true;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging)
        {
            var f = FindForm();
            if (f != null)
            {
                var d = Cursor.Position;
                var nw = Math.Max(f.MinimumSize.Width, _startSize.Width + (d.X - _startScreen.X));
                var nh = Math.Max(f.MinimumSize.Height, _startSize.Height + (d.Y - _startScreen.Y));
                f.Size = new Size(nw, nh);
            }
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _dragging = false;
        Capture = false;
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        UiTheme.SetupGraphics(e.Graphics);
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? UiTheme.Bg);
        using var pen = new Pen(Color.FromArgb(96, 90, 132), 1.4f);
        for (var i = 0; i < 3; i++)
        {
            var off = 5 + i * 4;
            g.DrawLine(pen, Width - 1 - off, Height - 3, Width - 3, Height - 1 - off);
        }
    }
}
