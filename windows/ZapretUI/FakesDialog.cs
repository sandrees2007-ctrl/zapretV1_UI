using System.Runtime.InteropServices;

namespace ZapretUI;

internal sealed class FakesDialog : Form
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly string _zapretDir;
    private readonly Action<string, string> _log;
    private readonly OptionCard _optDiscord;
    private readonly OptionCard _optGame;
    private readonly ListBox _list;
    private readonly Label _statusLabel;
    private string _activeFile = ZapretCore.DiscordActiveFile;

    internal FakesDialog(string zapretDir, Action<string, string> log)
    {
        _zapretDir = zapretDir;
        _log = log;

        Text = "Замена активных фейков";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(620, 486);
        BackColor = UiTheme.Bg;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9.5f);
        DoubleBuffered = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg,
            ColumnCount = 1,
            RowCount = 8,
            Padding = new Padding(20, 16, 20, 16),
            Margin = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var title = new Label
        {
            Text = "Замена активных фейков",
            Font = UiTheme.Font(13f, FontStyle.Bold),
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Bg,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        var desc = new Label
        {
            Text = "Выберите тип активного фейка (Discord UDP или GameFilter UDP) и файл .bin из папки bin, который нужно подставить вместо него. Изменения применятся после перезапуска обхода или службы.",
            Font = UiTheme.Font(8.4f),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Bg,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            Margin = Padding.Empty
        };

        _optDiscord = new OptionCard
        {
            Text = "Discord UDP  ·  ACTIVE_DISCORD_UDP.bin",
            Dock = DockStyle.Fill,
            Height = 58,
            Margin = new Padding(0, 0, 0, 8),
            Selected = true
        };
        _optGame = new OptionCard
        {
            Text = "GameFilter UDP  ·  ACTIVE_GAME_UDP.bin",
            Dock = DockStyle.Fill,
            Height = 58,
            Margin = new Padding(0, 0, 0, 8)
        };
        _optDiscord.Click += (s, e) => SelectType(ZapretCore.DiscordActiveFile);
        _optGame.Click += (s, e) => SelectType(ZapretCore.GameActiveFile);

        var listCaption = new Label
        {
            Text = "Доступные фейки (.bin в папке bin)",
            Font = UiTheme.Font(8.8f, FontStyle.Bold),
            ForeColor = UiTheme.TextSoft,
            BackColor = UiTheme.Bg,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        var listCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(6), Margin = Padding.Empty, FillColor = UiTheme.Input, BorderColor = UiTheme.Border };
        _list = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.TextSoft,
            BorderStyle = BorderStyle.None,
            Font = new Font(UiTheme.MonoFont, 9.2f, FontStyle.Regular, GraphicsUnit.Point),
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 24
        };
        _list.DrawItem += List_DrawItem;
        listCard.Controls.Add(_list);

        _statusLabel = new Label
        {
            Text = "",
            Font = UiTheme.Font(8.2f),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Bg,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        var btnApply = new ModernButton
        {
            Text = "Заменить",
            Variant = ButtonVariant.Primary,
            Size = new Size(150, 36),
            Margin = new Padding(8, 0, 0, 0)
        };
        var btnClose = new ModernButton
        {
            Text = "Закрыть",
            Variant = ButtonVariant.Secondary,
            Size = new Size(110, 36),
            Margin = Padding.Empty
        };
        btnApply.Click += (s, e) => ApplySelected();
        btnClose.Click += (s, e) => Close();
        buttons.Controls.Add(btnApply);
        buttons.Controls.Add(btnClose);

        root.Controls.Add(title, 0, 0);
        root.Controls.Add(desc, 0, 1);
        root.Controls.Add(_optDiscord, 0, 2);
        root.Controls.Add(_optGame, 0, 3);
        root.Controls.Add(listCaption, 0, 4);
        root.Controls.Add(listCard, 0, 5);
        root.Controls.Add(_statusLabel, 0, 6);
        root.Controls.Add(buttons, 0, 7);
        Controls.Add(root);

        LoadFakes();
        SelectType(ZapretCore.DiscordActiveFile);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var dark = 1;
            DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
            DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
        }
        catch { }
    }

    private void List_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var g = e.Graphics;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using (var bg = new SolidBrush(selected ? Color.FromArgb(39, 29, 68) : UiTheme.Input))
            g.FillRectangle(bg, e.Bounds);
        if (selected)
        {
            using var accent = new SolidBrush(UiTheme.Accent);
            g.FillRectangle(accent, e.Bounds.X, e.Bounds.Y + 3, 3, e.Bounds.Height - 6);
        }
        var item = _list.Items[e.Index]?.ToString() ?? "";
        UiTheme.DrawText(g, item, _list.Font, selected ? UiTheme.AccentHi : UiTheme.TextSoft,
            new RectangleF(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height), StringAlignment.Near, StringAlignment.Center, false, true);
    }

    private void LoadFakes()
    {
        _list.Items.Clear();
        foreach (var f in ZapretCore.ListFakeFiles(_zapretDir))
            _list.Items.Add(f);
        if (_list.Items.Count > 0) _list.SelectedIndex = 0;
    }

    private void SelectType(string activeFile)
    {
        _activeFile = activeFile;
        _optDiscord.Selected = activeFile == ZapretCore.DiscordActiveFile;
        _optGame.Selected = activeFile == ZapretCore.GameActiveFile;
        UpdateSubtitles();
    }

    private void UpdateSubtitles()
    {
        var discord = ZapretCore.GetActiveFakeName(_zapretDir, ZapretCore.DiscordActiveFile);
        var game = ZapretCore.GetActiveFakeName(_zapretDir, ZapretCore.GameActiveFile);
        _optDiscord.Subtitle = "Активный сейчас: " + discord;
        _optGame.Subtitle = "Активный сейчас: " + game;
        _optDiscord.Invalidate();
        _optGame.Invalidate();
    }

    private void ApplySelected()
    {
        if (_list.SelectedItem is not string source)
        {
            _statusLabel.Text = "Выберите файл .bin из списка.";
            _statusLabel.ForeColor = UiTheme.Warning;
            return;
        }
        var (ok, message) = ZapretCore.ApplyFake(_zapretDir, _activeFile, source);
        _statusLabel.Text = message;
        _statusLabel.ForeColor = ok ? UiTheme.Success : UiTheme.Danger;
        _log(message, ok ? "success" : "error");
        UpdateSubtitles();
    }
}
