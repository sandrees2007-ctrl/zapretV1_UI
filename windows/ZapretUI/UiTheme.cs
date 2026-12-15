using System.Drawing.Drawing2D;

namespace ZapretUI;

internal static class UiTheme
{
    internal static readonly Color Background = Color.FromArgb(10, 15, 28);
    internal static readonly Color Card = Color.FromArgb(20, 28, 46);
    internal static readonly Color CardBorder = Color.FromArgb(40, 51, 75);
    internal static readonly Color Input = Color.FromArgb(13, 20, 35);
    internal static readonly Color Text = Color.FromArgb(241, 245, 249);
    internal static readonly Color Muted = Color.FromArgb(148, 163, 184);
    internal static readonly Color Accent = Color.FromArgb(124, 108, 255);
    internal static readonly Color AccentHover = Color.FromArgb(141, 126, 255);
    internal static readonly Color Secondary = Color.FromArgb(42, 54, 80);
    internal static readonly Color SecondaryHover = Color.FromArgb(54, 68, 98);
    internal static readonly Color Success = Color.FromArgb(52, 211, 153);
    internal static readonly Color Danger = Color.FromArgb(248, 113, 113);

    internal static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style, GraphicsUnit.Point);

    internal static Label Label(string text, float size, Color color, FontStyle style = FontStyle.Regular) =>
        new()
        {
            Text = text,
            Font = Font(size, style),
            ForeColor = color,
            BackColor = Color.Transparent,
            AutoSize = true,
            Margin = Padding.Empty
        };

    internal static void EnableDoubleBuffering(Control control)
    {
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)?.SetValue(control, true);
    }

    internal static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Max(2, radius * 2);
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal enum ButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    Danger
}

internal sealed class ModernButton : Button
{
    private bool _hover;
    private ButtonVariant _variant = ButtonVariant.Secondary;

    internal ButtonVariant Variant
    {
        get => _variant;
        set
        {
            _variant = value;
            ForeColor = value == ButtonVariant.Danger ? UiTheme.Danger : UiTheme.Text;
            Invalidate();
        }
    }

    internal ModernButton()
    {
        FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = UiTheme.Font(9.5f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        Height = 40;
        Margin = new Padding(0, 0, 0, 8);
        TextAlign = ContentAlignment.MiddleCenter;
        UseVisualStyleBackColor = false;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? UiTheme.Background);

        var fill = Variant switch
        {
            ButtonVariant.Primary => _hover ? UiTheme.AccentHover : UiTheme.Accent,
            ButtonVariant.Secondary => _hover ? UiTheme.SecondaryHover : UiTheme.Secondary,
            ButtonVariant.Danger => _hover ? Color.FromArgb(65, 38, 51) : Color.FromArgb(48, 31, 44),
            _ => Parent?.BackColor ?? UiTheme.Card
        };
        if (!Enabled) fill = Color.FromArgb(39, 47, 64);

        var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = UiTheme.RoundedRectangle(bounds, 8);
        using var brush = new SolidBrush(fill);
        e.Graphics.FillPath(brush, path);

        if (Variant == ButtonVariant.Ghost || Variant == ButtonVariant.Danger)
        {
            using var pen = new Pen(Variant == ButtonVariant.Danger ? Color.FromArgb(110, 57, 68) : UiTheme.CardBorder);
            e.Graphics.DrawPath(pen, path);
        }

        var textColor = Enabled ? ForeColor : UiTheme.Muted;
        TextRenderer.DrawText(e.Graphics, Text, Font, bounds, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            var focusBounds = Rectangle.Inflate(bounds, -4, -4);
            ControlPaint.DrawFocusRectangle(e.Graphics, focusBounds, textColor, fill);
        }
    }
}

internal sealed class CardPanel : Panel
{
    internal CardPanel()
    {
        BackColor = UiTheme.Card;
        Padding = new Padding(18);
        Margin = Padding.Empty;
        UiTheme.EnableDoubleBuffering(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = UiTheme.RoundedRectangle(bounds, 10);
        using var pen = new Pen(UiTheme.CardBorder);
        e.Graphics.DrawPath(pen, path);
    }
}
