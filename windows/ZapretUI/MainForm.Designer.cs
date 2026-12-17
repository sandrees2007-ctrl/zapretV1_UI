using System.Drawing.Drawing2D;

namespace ZapretUI;

partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    // Shell
    private Panel _sidebar = null!;
    private TableLayoutPanel _rootLayout = null!;
    private Panel _mainPanel = null!;
    private Panel _topBar = null!;
    private Panel _contentHost = null!;
    private LogoMark _logo = null!;
    private Label _brandTitle = null!;
    private PillBadge _versionPill = null!;
    private SegmentedToggle _viewToggle = null!;
    private NavButton _navHome = null!;
    private NavButton _navPresets = null!;
    private NavButton _navGames = null!;
    private NavButton _navDiagnostics = null!;
    private NavButton _navSettings = null!;
    private Label _modeKeyLabel = null!;
    private Label _modeValueLabel = null!;
    private Label _svcKeyLabel = null!;
    private Label _svcValueLabel = null!;
    private Label _pageTitleLabel = null!;
    private FlowLayoutPanel _topRight = null!;
    private PillBadge _adminPill = null!;
    private PillBadge _autostartPill = null!;
    private ModernButton _btnClearStuck = null!;
    private PillBadge _langPill = null!;
    private CaptionButton _btnMin = null!;
    private CaptionButton _btnMax = null!;
    private CaptionButton _btnClose = null!;
    private ResizeGrip _resizeGrip = null!;

    // Pages
    private Panel _pageHome = null!;
    private Panel _pagePresets = null!;
    private Panel _pageGames = null!;
    private Panel _pageDiagnostics = null!;
    private Panel _pageSettings = null!;

    // Home
    private HeroPanel _hero = null!;
    private QuickCard _quickYoutube = null!;
    private QuickCard _quickGames = null!;
    private QuickCard _quickAll = null!;
    private QuickCard _quickCustom = null!;
    private ModernButton _btnCheckServices = null!;
    private FlowLayoutPanel _servicesFlow = null!;
    private readonly List<ServiceCard> _serviceCards = new();
    private GlyphChip _strategyIcon = null!;
    private Label _strategyNameLabel = null!;
    private ModernButton _btnAutoPick = null!;
    private ModernButton _btnChangeStrategy = null!;
    private SlimProgress _autoProgress = null!;
    private ToggleSwitch _watchToggle = null!;
    private Label _watchSubtitle = null!;
    private Label _splitSubtitle = null!;
    private ModernButton _btnConfigureSplit = null!;

    // Presets
    private ModernButton _btnPresetRun = null!;
    private ModernButton _btnPresetService = null!;
    private Panel _strategyHost = null!;
    private OptionCard _ipsetLoaded = null!;
    private OptionCard _ipsetNone = null!;
    private OptionCard _ipsetAny = null!;
    private Label _ipsetStatusLabel = null!;
    private ModernButton _btnUpdateIpset = null!;
    private ModernButton _btnUpdateHosts = null!;
    private ModernButton _btnEditLists = null!;
    private ModernButton _btnFakes = null!;
    private Label _folderPathLabel = null!;
    private ModernButton _btnOpenFolder = null!;

    // Games & YouTube
    private OptionCard _gfDisabled = null!;
    private OptionCard _gfAll = null!;
    private OptionCard _gfTcp = null!;
    private OptionCard _gfUdp = null!;
    private TextBox _gfTcpBox = null!;
    private TextBox _gfUdpBox = null!;
    private ModernButton _btnGfSave = null!;
    private ModernButton _btnGfReset = null!;
    private Label _gfStatusLabel = null!;
    private OptionCard _wsDisabled = null!;
    private OptionCard _wsDisorder = null!;
    private OptionCard _wsDisorder2 = null!;
    private OptionCard _wsFake = null!;
    private Label _wsStatusLabel = null!;
    private Label _fakesStatusLabel = null!;
    private ModernButton _btnFakesDialog = null!;

    // Diagnostics
    private readonly DiagRow[] _diagRows = new DiagRow[10];
    private ModernButton _btnRunDiag = null!;
    private ModernButton _btnFixConflicts = null!;
    private ModernButton _btnRunTests = null!;
    private ModernButton _btnCheckUpdates = null!;
    private RichTextBox _logBox = null!;
    private ModernButton _btnClearLog = null!;

    // Settings
    private Label _svcStatusLine1 = null!;
    private Label _svcStatusLine2 = null!;
    private ModernButton _btnInstallService = null!;
    private ModernButton _btnStopService = null!;
    private ModernButton _btnRemoveService = null!;
    private ModernButton _btnRefreshStatus = null!;
    private ToggleSwitch _autoStartToggle = null!;
    private ToggleSwitch _watchdogSettingsToggle = null!;
    private ToggleSwitch _autoUpdateToggle = null!;
    private ModernButton _btnCheckUpdates2 = null!;
    private ModernButton _btnOpenServiceBat = null!;
    private ModernButton _btnOpenFolder2 = null!;
    private Label _aboutLine = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private static Label MakeLabel(string text, float size, Color color, bool bold = false,
        ContentAlignment align = ContentAlignment.MiddleLeft, bool wrap = false)
    {
        return new Label
        {
            Text = text,
            Font = UiTheme.Font(size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color,
            BackColor = Color.Transparent,
            AutoSize = false,
            Margin = Padding.Empty,
            UseMnemonic = false,
            TextAlign = align,
            AutoEllipsis = !wrap
        };
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "Zapret V1 UI — Центр управления";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        MinimumSize = new Size(1180, 760);
        Size = new Size(1320, 860);
        BackColor = UiTheme.Bg;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9.5f);
        AutoScaleMode = AutoScaleMode.None;
        KeyPreview = true;
        DoubleBuffered = true;
        Padding = Padding.Empty;

        _rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        _rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        UiTheme.EnableDoubleBuffering(_rootLayout);

        BuildSidebar();

        _mainPanel = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Margin = Padding.Empty };
        _topBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = UiTheme.TopBar };
        _topBar.Paint += (s, e) =>
        {
            using var pen = new Pen(UiTheme.BorderSoft, 1f);
            e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
        };
        BuildTopBar();

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Padding = new Padding(20, 10, 20, 14) };
        BuildHomePage();
        BuildPresetsPage();
        BuildGamesPage();
        BuildDiagnosticsPage();
        BuildSettingsPage();
        _contentHost.Controls.Add(_pageHome);
        _contentHost.Controls.Add(_pagePresets);
        _contentHost.Controls.Add(_pageGames);
        _contentHost.Controls.Add(_pageDiagnostics);
        _contentHost.Controls.Add(_pageSettings);
        foreach (Control c in _contentHost.Controls) c.Visible = false;
        _pageHome.Visible = true;

        _mainPanel.Controls.Add(_contentHost);
        _mainPanel.Controls.Add(_topBar);

        _rootLayout.Controls.Add(_sidebar, 0, 0);
        _rootLayout.Controls.Add(_mainPanel, 1, 0);
        Controls.Add(_rootLayout);

        _resizeGrip = new ResizeGrip();
        Controls.Add(_resizeGrip);
        _resizeGrip.BringToFront();

        Resize += (s, e) => OnFormResized();
        ResumeLayout(false);
        OnFormResized();
    }

    // ===================== SIDEBAR =====================
    private void BuildSidebar()
    {
        _sidebar = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Sidebar, Margin = Padding.Empty };
        _sidebar.Paint += (s, e) =>
        {
            using var pen = new Pen(UiTheme.BorderSoft, 1f);
            e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            e.Graphics.DrawLine(pen, 16, _sidebar.Height - 104, _sidebar.Width - 16, _sidebar.Height - 104);
        };

        _logo = new LogoMark { Location = new Point(16, 20), Size = new Size(38, 38) };

        _brandTitle = MakeLabel("Zapret V1 UI", 14.2f, UiTheme.Text, true);
        _brandTitle.AutoSize = false;
        _brandTitle.AutoEllipsis = false;
        _brandTitle.Location = new Point(58, 21);
        _brandTitle.Size = new Size(110, 26);
        _brandTitle.Font = UiTheme.Font(14.2f, FontStyle.Bold);

        _versionPill = new PillBadge
        {
            Text = "v1.0.0",
            FontSize = 7.4f,
            Height = 20,
            Width = 46,
            Location = new Point(172, 24),
            FillColor = Color.FromArgb(39, 29, 68),
            BorderColor = Color.FromArgb(110, 84, 190),
            TextColor = UiTheme.AccentHi
        };

        _viewToggle = new SegmentedToggle
        {
            Items = new[] { "Простой вид", "Эксперт" },
            Location = new Point(14, 76),
            Size = new Size(220, 34)
        };
        _viewToggle.SetSelectedSilent(1);

        _navHome = new NavButton { Glyph = "\uE80F", Text = "Главная", Subtitle = "Центр управления", Location = new Point(12, 126), Size = new Size(224, 62), Active = true };
        _navPresets = new NavButton { Glyph = "\uE81E", Text = "Пресеты и хосты", Subtitle = "Стратегии и списки", Location = new Point(12, 194), Size = new Size(224, 62) };
        _navGames = new NavButton { Glyph = "\uE7FC", Text = "Игры и YouTube", Subtitle = "Game Filter и WS", Location = new Point(12, 262), Size = new Size(224, 62) };
        _navDiagnostics = new NavButton { Glyph = "\uE9D9", Text = "Диагностика и логи", Subtitle = "Проверки и журнал", Location = new Point(12, 330), Size = new Size(224, 62) };
        _navSettings = new NavButton { Glyph = "\uE713", Text = "Настройки", Subtitle = "Служба и обновления", Location = new Point(12, 398), Size = new Size(224, 62) };

        _modeKeyLabel = MakeLabel("Режим:", 8.6f, UiTheme.Dim);
        _modeValueLabel = MakeLabel("Полный", 8.6f, UiTheme.TextSoft, true, ContentAlignment.MiddleRight);
        _svcKeyLabel = MakeLabel("Служба:", 8.6f, UiTheme.Dim);
        _svcValueLabel = MakeLabel("●  Не активна", 8.6f, UiTheme.Muted, true, ContentAlignment.MiddleRight);

        _sidebar.Controls.AddRange(new Control[]
        {
            _logo, _brandTitle, _versionPill, _viewToggle,
            _navHome, _navPresets, _navGames, _navDiagnostics, _navSettings,
            _modeKeyLabel, _modeValueLabel, _svcKeyLabel, _svcValueLabel
        });

        _sidebar.Resize += (s, e) => LayoutSidebar();
    }

    private void LayoutSidebar()
    {
        var w = _sidebar.Width;
        var h = _sidebar.Height;
        _viewToggle.Width = w - 28;
        foreach (var nav in new[] { _navHome, _navPresets, _navGames, _navDiagnostics, _navSettings })
            nav.Width = w - 24;
        _modeKeyLabel.SetBounds(20, h - 88, 90, 20);
        _modeValueLabel.SetBounds(w - 150, h - 88, 130, 20);
        _svcKeyLabel.SetBounds(20, h - 54, 90, 20);
        _svcValueLabel.SetBounds(w - 170, h - 54, 150, 20);
    }

    // ===================== TOP BAR =====================
    private void BuildTopBar()
    {
        _pageTitleLabel = MakeLabel("Центр управления", 12.5f, UiTheme.Text, true);
        _pageTitleLabel.AutoSize = false;
        _pageTitleLabel.Location = new Point(22, 16);
        _pageTitleLabel.Size = new Size(420, 26);
        _pageTitleLabel.Font = UiTheme.Font(12.5f, FontStyle.Bold);
        _topBar.Controls.Add(_pageTitleLabel);

        _topRight = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = UiTheme.TopBar,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        _adminPill = new PillBadge
        {
            Text = "Админ",
            IconGlyph = "\uE72E",
            FontSize = 8.3f,
            Height = 28,
            Width = 86,
            Margin = new Padding(0, 3, 8, 0),
            FillColor = UiTheme.SuccessBg,
            BorderColor = UiTheme.SuccessBorder,
            TextColor = UiTheme.Success,
            IconColor = UiTheme.Success
        };

        _autostartPill = new PillBadge
        {
            Text = "Автозапуск",
            DotColor = UiTheme.Dim,
            FontSize = 8.3f,
            Height = 28,
            Width = 122,
            Margin = new Padding(0, 3, 8, 0),
            Cursor = Cursors.Hand,
            FillColor = Color.FromArgb(24, 20, 38),
            BorderColor = Color.FromArgb(74, 56, 122),
            TextColor = UiTheme.AccentHi
        };

        _btnClearStuck = new ModernButton
        {
            Text = "Очистить зависшие",
            Variant = ButtonVariant.Secondary,
            Size = new Size(164, 28),
            Margin = new Padding(0, 3, 8, 0),
            CornerRadius = 14,
            Font = UiTheme.Font(8.3f, FontStyle.Bold)
        };

        _langPill = new PillBadge
        {
            Text = "RU",
            IconGlyph = "\uE774",
            FontSize = 8.3f,
            Height = 28,
            Width = 64,
            Margin = new Padding(0, 3, 14, 0),
            FillColor = Color.FromArgb(22, 20, 32),
            BorderColor = UiTheme.Border,
            TextColor = UiTheme.TextSoft,
            IconColor = UiTheme.Muted
        };

        _btnMin = new CaptionButton(CaptionButtonKind.Minimize) { Margin = new Padding(0, 0, 0, 0), Size = new Size(38, 34) };
        _btnMax = new CaptionButton(CaptionButtonKind.Maximize) { Margin = new Padding(0, 0, 0, 0), Size = new Size(38, 34) };
        _btnClose = new CaptionButton(CaptionButtonKind.Close) { Margin = new Padding(0, 0, 0, 0), Size = new Size(38, 34) };

        _topRight.Controls.AddRange(new Control[] { _adminPill, _autostartPill, _btnClearStuck, _langPill, _btnMin, _btnMax, _btnClose });
        _topBar.Controls.Add(_topRight);
        _topBar.Resize += (s, e) => LayoutTopBar();

        // drag window by top bar
        _topBar.MouseDown += TopBar_MouseDown;
        _topBar.DoubleClick += (s, e) => ToggleMaximize();
        _pageTitleLabel.MouseDown += TopBar_MouseDown;
        _pageTitleLabel.DoubleClick += (s, e) => ToggleMaximize();
    }

    private static void TopBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && sender is Control ctl)
        {
            var form = ctl.FindForm();
            if (form != null)
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(form.Handle, 0xA1, 0x2, 0);
            }
        }
    }

    private void LayoutTopBar()
    {
        if (_topRight == null) return;
        _topRight.Location = new Point(Math.Max(430, _topBar.Width - _topRight.Width - 8), (_topBar.Height - _topRight.Height) / 2);
        _pageTitleLabel.Location = new Point(22, (_topBar.Height - _pageTitleLabel.Height) / 2);
    }

    // ===================== HOME PAGE =====================
    private void BuildHomePage()
    {
        _pageHome = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg,
            ColumnCount = 1,
            RowCount = 12,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 178)); // hero
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 132)); // what to unblock
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));  // availability header
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 4));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 172)); // service cards
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));  // strategy card
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));  // bottom cards
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        UiTheme.EnableDoubleBuffering(layout);

        // --- Hero ---
        _hero = new HeroPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        layout.Controls.Add(_hero, 0, 0);

        // --- What do you want to unblock ---
        var whatCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 14) };
        var whatLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        whatLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        whatLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        whatLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        whatLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var whatTitle = MakeLabel("Что хотите разблокировать?", 10.2f, UiTheme.Text, true);
        whatTitle.Dock = DockStyle.Fill;
        whatLayout.Controls.Add(whatTitle, 0, 0);

        var quickGrid = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 4, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        for (var i = 0; i < 4; i++) quickGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        quickGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _quickYoutube = new QuickCard { Text = "YouTube", Glyph = "\uE768", AccentColor = Color.FromArgb(255, 92, 92), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Selected = true };
        _quickGames = new QuickCard { Text = "Discord и игры", Glyph = "\uE7FC", AccentColor = Color.FromArgb(139, 140, 255), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        _quickAll = new QuickCard { Text = "Всё сразу", Glyph = "\uE774", AccentColor = Color.FromArgb(52, 211, 153), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        _quickCustom = new QuickCard { Text = "Свой конфиг", Glyph = "\uE713", AccentColor = Color.FromArgb(167, 139, 250), Dock = DockStyle.Fill, Margin = Padding.Empty };
        quickGrid.Controls.Add(_quickYoutube, 0, 0);
        quickGrid.Controls.Add(_quickGames, 1, 0);
        quickGrid.Controls.Add(_quickAll, 2, 0);
        quickGrid.Controls.Add(_quickCustom, 3, 0);
        whatLayout.Controls.Add(quickGrid, 0, 2);
        whatCard.Controls.Add(whatLayout);
        layout.Controls.Add(whatCard, 0, 2);

        // --- Availability header ---
        var availHeader = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 4, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        availHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22));
        availHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        availHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        availHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176));
        availHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var availIcon = new Label
        {
            Text = "\uE9D9",
            Font = new Font(UiTheme.GlyphFont, 11f, FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = UiTheme.Accent,
            BackColor = UiTheme.Bg,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        var availTitle = MakeLabel("Доступность сервисов", 10.2f, UiTheme.Text, true);
        availTitle.AutoSize = true;
        availTitle.Dock = DockStyle.Fill;
        availTitle.Margin = new Padding(0, 0, 14, 0);
        var availHint = MakeLabel("Клик по карточке — выбрать сервисы для автоподбора", 8.1f, UiTheme.Dim);
        availHint.Dock = DockStyle.Fill;
        _btnCheckServices = new ModernButton
        {
            Text = "Проверить отклик",
            IconGlyph = "\uE72C",
            Variant = ButtonVariant.Ghost,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            CornerRadius = 9,
            Font = UiTheme.Font(8.6f, FontStyle.Bold)
        };
        availHeader.Controls.Add(availIcon, 0, 0);
        availHeader.Controls.Add(availTitle, 1, 0);
        availHeader.Controls.Add(availHint, 2, 0);
        availHeader.Controls.Add(_btnCheckServices, 3, 0);
        layout.Controls.Add(availHeader, 0, 4);

        // --- Service cards ---
        _servicesFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg,
            WrapContents = true,
            AutoScroll = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        var serviceDefs = new (string Name, string Monogram, Color Color)[]
        {
            ("YouTube", "YT", Color.FromArgb(255, 86, 86)),
            ("Discord", "DC", Color.FromArgb(124, 138, 255)),
            ("Telegram Web", "TG", Color.FromArgb(56, 189, 248)),
            ("Steam", "ST", Color.FromArgb(102, 192, 244)),
            ("Spotify", "SP", Color.FromArgb(30, 215, 96)),
            ("Google", "G", Color.FromArgb(251, 191, 36)),
            ("Cloudflare", "CF", Color.FromArgb(246, 130, 31)),
            ("Reddit", "RD", Color.FromArgb(255, 106, 61)),
            ("Twitter/X", "X", Color.FromArgb(226, 229, 235)),
            ("Instagram", "IG", Color.FromArgb(232, 121, 249))
        };
        foreach (var def in serviceDefs)
        {
            var card = new ServiceCard
            {
                Text = def.Name,
                Monogram = def.Monogram,
                AccentColor = def.Color,
                Size = new Size(190, 76),
                Margin = new Padding(0, 0, 10, 10),
                Selected = true
            };
            _serviceCards.Add(card);
            _servicesFlow.Controls.Add(card);
        }
        _servicesFlow.Resize += (s, e) => LayoutServiceCards();
        layout.Controls.Add(_servicesFlow, 0, 6);

        // --- Strategy card ---
        var strategyCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 14, 11) };
        _autoProgress = new SlimProgress { Dock = DockStyle.Bottom, Height = 4, Visible = false };
        var strategyLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        strategyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
        strategyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        strategyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        strategyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _strategyIcon = new GlyphChip { Glyph = "\uE945", AccentColor = UiTheme.Accent, Size = new Size(38, 38), Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        strategyLayout.Controls.Add(_strategyIcon, 0, 0);

        var stratText = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        stratText.RowStyles.Add(new RowStyle(SizeType.Absolute, 19));
        stratText.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var stratCaption = MakeLabel("Стратегия", 8.2f, UiTheme.Muted);
        stratCaption.Dock = DockStyle.Fill;
        _strategyNameLabel = MakeLabel("—", 12.8f, UiTheme.Text, true);
        _strategyNameLabel.Dock = DockStyle.Fill;
        _strategyNameLabel.Font = UiTheme.Font(12.8f, FontStyle.Bold);
        stratText.Controls.Add(stratCaption, 0, 0);
        stratText.Controls.Add(_strategyNameLabel, 0, 1);
        strategyLayout.Controls.Add(stratText, 1, 0);

        var stratButtons = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = UiTheme.Card,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _btnAutoPick = new ModernButton
        {
            Text = "Подобрать автоматически",
            IconGlyph = "\uE945",
            Variant = ButtonVariant.Primary,
            Size = new Size(232, 36),
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnChangeStrategy = new ModernButton
        {
            Text = "Сменить",
            Variant = ButtonVariant.Secondary,
            Size = new Size(100, 36),
            Margin = Padding.Empty
        };
        stratButtons.Controls.Add(_btnAutoPick);
        stratButtons.Controls.Add(_btnChangeStrategy);
        strategyLayout.Controls.Add(stratButtons, 2, 0);
        strategyCard.Controls.Add(strategyLayout);
        strategyCard.Controls.Add(_autoProgress);
        layout.Controls.Add(strategyCard, 0, 8);

        // --- Bottom row: watchdog + app split ---
        var bottomRow = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottomRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var watchCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(14, 10, 12, 10) };
        var watchLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        watchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        watchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        watchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        watchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var watchIcon = new GlyphChip { Glyph = "\uE895", AccentColor = Color.FromArgb(139, 140, 255), Size = new Size(34, 34), Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        var watchText = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        watchText.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        watchText.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var watchTitle = MakeLabel("Сторож соединения", 9.3f, UiTheme.Text, true);
        watchTitle.Dock = DockStyle.Fill;
        _watchSubtitle = MakeLabel("Сторож выключен", 8.1f, UiTheme.Muted);
        _watchSubtitle.Dock = DockStyle.Fill;
        watchText.Controls.Add(watchTitle, 0, 0);
        watchText.Controls.Add(_watchSubtitle, 0, 1);
        _watchToggle = new ToggleSwitch { Anchor = AnchorStyles.Right, Margin = new Padding(6, 0, 0, 0) };
        watchLayout.Controls.Add(watchIcon, 0, 0);
        watchLayout.Controls.Add(watchText, 1, 0);
        watchLayout.Controls.Add(_watchToggle, 2, 0);
        watchCard.Controls.Add(watchLayout);

        var splitCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(14, 10, 12, 10) };
        var splitLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        splitLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        splitLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        splitLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        splitLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var splitIcon = new GlyphChip { Glyph = "\uE71D", AccentColor = UiTheme.Accent, Size = new Size(34, 34), Anchor = AnchorStyles.Left, Margin = Padding.Empty };
        var splitText = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        splitText.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        splitText.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var splitTitle = MakeLabel("Разделение по приложениям", 9.3f, UiTheme.Text, true);
        splitTitle.Dock = DockStyle.Fill;
        _splitSubtitle = MakeLabel("Game Filter: выключено", 8.1f, UiTheme.Muted);
        _splitSubtitle.Dock = DockStyle.Fill;
        splitText.Controls.Add(splitTitle, 0, 0);
        splitText.Controls.Add(_splitSubtitle, 0, 1);
        _btnConfigureSplit = new ModernButton
        {
            Text = "Настроить",
            Variant = ButtonVariant.Ghost,
            Size = new Size(98, 32),
            Anchor = AnchorStyles.Right,
            CornerRadius = 9,
            Font = UiTheme.Font(8.4f, FontStyle.Bold),
            Margin = new Padding(6, 0, 0, 0)
        };
        splitLayout.Controls.Add(splitIcon, 0, 0);
        splitLayout.Controls.Add(splitText, 1, 0);
        splitLayout.Controls.Add(_btnConfigureSplit, 2, 0);
        splitCard.Controls.Add(splitLayout);

        bottomRow.Controls.Add(watchCard, 0, 0);
        bottomRow.Controls.Add(splitCard, 1, 0);
        layout.Controls.Add(bottomRow, 0, 10);

        _pageHome.Controls.Add(layout);
    }

    private void LayoutServiceCards()
    {
        if (_servicesFlow == null || _serviceCards.Count == 0) return;
        const int columns = 5;
        const int gap = 10;
        var w = _servicesFlow.ClientSize.Width;
        if (w <= 0) return;
        var cardWidth = (w - gap * columns) / columns;
        if (cardWidth < 120) cardWidth = 120;
        foreach (var card in _serviceCards)
            card.Size = new Size(cardWidth, 76);
    }

    // ===================== PRESETS PAGE =====================
    private void BuildPresetsPage()
    {
        _pagePresets = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // left
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 1, RowCount = 3, Margin = new Padding(0, 0, 12, 0), Padding = Padding.Empty };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var toolbar = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 12, 8) };
        var toolbarLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var tbText = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        tbText.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        tbText.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var presetsTitle = MakeLabel("Стратегии подключения", 10.2f, UiTheme.Text, true);
        presetsTitle.Dock = DockStyle.Fill;
        var presetsSub = MakeLabel("Клик — выбрать, двойной клик — запустить", 8.1f, UiTheme.Muted);
        presetsSub.Dock = DockStyle.Fill;
        tbText.Controls.Add(presetsTitle, 0, 0);
        tbText.Controls.Add(presetsSub, 0, 1);
        var presetsButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = UiTheme.Card, Anchor = AnchorStyles.Right, Margin = Padding.Empty, Padding = Padding.Empty };
        _btnPresetRun = new ModernButton { Text = "Запустить", IconGlyph = "\uE768", Variant = ButtonVariant.Primary, Size = new Size(120, 34), Margin = new Padding(8, 0, 0, 0) };
        _btnPresetService = new ModernButton { Text = "Установить службу", Variant = ButtonVariant.Secondary, Size = new Size(162, 34), Margin = new Padding(8, 0, 0, 0) };
        presetsButtons.Controls.Add(_btnPresetRun);
        presetsButtons.Controls.Add(_btnPresetService);
        toolbarLayout.Controls.Add(tbText, 0, 0);
        toolbarLayout.Controls.Add(presetsButtons, 1, 0);
        toolbar.Controls.Add(toolbarLayout);
        left.Controls.Add(toolbar, 0, 0);

        var listCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 10, 6, 10) };
        _strategyHost = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, AutoScroll = false, Margin = Padding.Empty };
        _strategyHost.Resize += (s, e) => LayoutStrategyCards();
        listCard.Controls.Add(_strategyHost);
        left.Controls.Add(listCard, 0, 2);
        layout.Controls.Add(left, 0, 0);

        // right
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));

        var listsCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 14, 16, 14) };
        var lists = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 10, Margin = Padding.Empty, Padding = Padding.Empty };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 4 * 34 + 3 * 6));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        lists.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        lists.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));

        var listsTitle = MakeLabel("Списки и IPSet", 10.2f, UiTheme.Text, true);
        listsTitle.Dock = DockStyle.Fill;
        var listsSub = MakeLabel("Фильтрация по IP-списку, hosts и пользовательские списки", 8.1f, UiTheme.Muted, false, ContentAlignment.MiddleLeft, true);
        listsSub.Dock = DockStyle.Fill;
        var ipsetCaption = MakeLabel("Режим IPSet", 8.3f, UiTheme.TextSoft, true);
        ipsetCaption.Dock = DockStyle.Fill;

        var ipsetGrid = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        for (var i = 0; i < 3; i++) ipsetGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        ipsetGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _ipsetLoaded = new OptionCard { Text = "Загружен", Dock = DockStyle.Fill, Height = 42, Margin = new Padding(0, 0, 6, 0), Font = UiTheme.Font(8.6f, FontStyle.Bold) };
        _ipsetNone = new OptionCard { Text = "Выкл", Dock = DockStyle.Fill, Height = 42, Margin = new Padding(0, 0, 6, 0), Font = UiTheme.Font(8.6f, FontStyle.Bold) };
        _ipsetAny = new OptionCard { Text = "Любой IP", Dock = DockStyle.Fill, Height = 42, Margin = Padding.Empty, Font = UiTheme.Font(8.6f, FontStyle.Bold) };
        ipsetGrid.Controls.Add(_ipsetLoaded, 0, 0);
        ipsetGrid.Controls.Add(_ipsetNone, 1, 0);
        ipsetGrid.Controls.Add(_ipsetAny, 2, 0);

        var listsButtons = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty, Padding = Padding.Empty };
        listsButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < 4; i++) listsButtons.RowStyles.Add(new RowStyle(SizeType.Absolute, i < 3 ? 40 : 34));
        _btnUpdateIpset = new ModernButton { Text = "Обновить IPSet", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), Height = 34 };
        _btnUpdateHosts = new ModernButton { Text = "Обновить hosts", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), Height = 34 };
        _btnEditLists = new ModernButton { Text = "Редактировать user-списки", Variant = ButtonVariant.Ghost, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), Height = 34 };
        _btnFakes = new ModernButton { Text = "Заменить активные фейки…", Variant = ButtonVariant.Ghost, Dock = DockStyle.Fill, Margin = Padding.Empty, Height = 34 };
        listsButtons.Controls.Add(_btnUpdateIpset, 0, 0);
        listsButtons.Controls.Add(_btnUpdateHosts, 0, 1);
        listsButtons.Controls.Add(_btnEditLists, 0, 2);
        listsButtons.Controls.Add(_btnFakes, 0, 3);

        _ipsetStatusLabel = MakeLabel("", 8.1f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _ipsetStatusLabel.Dock = DockStyle.Fill;
        _ipsetStatusLabel.Padding = new Padding(0, 4, 0, 0);

        lists.Controls.Add(listsTitle, 0, 0);
        lists.Controls.Add(listsSub, 0, 1);
        lists.Controls.Add(ipsetCaption, 0, 3);
        lists.Controls.Add(ipsetGrid, 0, 4);
        lists.Controls.Add(listsButtons, 0, 6);
        lists.Controls.Add(_ipsetStatusLabel, 0, 8);
        listsCard.Controls.Add(lists);
        right.Controls.Add(listsCard, 0, 0);

        var folderCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };
        var folderLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        folderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        folderLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        folderLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        var folderTitle = MakeLabel("Папка Zapret", 9.6f, UiTheme.Text, true);
        folderTitle.Dock = DockStyle.Fill;
        _folderPathLabel = MakeLabel("", 8.1f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _folderPathLabel.Dock = DockStyle.Fill;
        _folderPathLabel.Padding = new Padding(0, 2, 0, 0);
        _btnOpenFolder = new ModernButton { Text = "Открыть папку", Variant = ButtonVariant.Ghost, Size = new Size(150, 30), Anchor = AnchorStyles.Left, Margin = Padding.Empty, CornerRadius = 9, Font = UiTheme.Font(8.4f, FontStyle.Bold) };
        folderLayout.Controls.Add(folderTitle, 0, 0);
        folderLayout.Controls.Add(_folderPathLabel, 0, 1);
        folderLayout.Controls.Add(_btnOpenFolder, 0, 2);
        folderCard.Controls.Add(folderLayout);
        right.Controls.Add(folderCard, 0, 2);

        layout.Controls.Add(right, 1, 0);
        _pagePresets.Controls.Add(layout);
    }

    // ===================== GAMES & YOUTUBE PAGE =====================
    private void BuildGamesPage()
    {
        _pageGames = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Game filter card
        var gfCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(18, 15, 18, 14) };
        var gf = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 12, Margin = Padding.Empty, Padding = Padding.Empty };
        gf.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        for (var i = 0; i < 4; i++) gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        gf.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        gf.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var gfTitle = MakeLabel("Game Filter — разделение по приложениям", 10.4f, UiTheme.Text, true);
        gfTitle.Dock = DockStyle.Fill;
        var gfDesc = MakeLabel("Обход игрового трафика по диапазонам портов TCP/UDP независимо от остальных приложений.", 8.3f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        gfDesc.Dock = DockStyle.Fill;
        _gfDisabled = new OptionCard { Text = "Выключен", Subtitle = "Фильтр игр не используется", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _gfAll = new OptionCard { Text = "TCP и UDP", Subtitle = "Обрабатывать оба диапазона портов", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _gfTcp = new OptionCard { Text = "Только TCP", Subtitle = "Обрабатывать только TCP-диапазон", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _gfUdp = new OptionCard { Text = "Только UDP", Subtitle = "Обрабатывать только UDP-диапазон", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };

        var ranges = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        ranges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ranges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ranges.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ranges.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var tcpCap = MakeLabel("TCP порты (например 1024-65535)", 8f, UiTheme.Muted);
        tcpCap.Dock = DockStyle.Fill;
        var udpCap = MakeLabel("UDP порты (например 1024-65535)", 8f, UiTheme.Muted);
        udpCap.Dock = DockStyle.Fill;
        _gfTcpBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font(UiTheme.MonoFont, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = new Padding(0, 0, 8, 0)
        };
        _gfUdpBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font(UiTheme.MonoFont, 10f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = Padding.Empty
        };
        ranges.Controls.Add(tcpCap, 0, 0);
        ranges.Controls.Add(udpCap, 1, 0);
        ranges.Controls.Add(_gfTcpBox, 0, 1);
        ranges.Controls.Add(_gfUdpBox, 1, 1);

        var gfButtons = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        gfButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148));
        gfButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        gfButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _btnGfSave = new ModernButton { Text = "Сохранить", Variant = ButtonVariant.Primary, Dock = DockStyle.Fill, Height = 36, Margin = new Padding(0, 0, 10, 0) };
        _btnGfReset = new ModernButton { Text = "Сбросить", Variant = ButtonVariant.Ghost, Dock = DockStyle.Fill, Height = 36, Margin = Padding.Empty };
        gfButtons.Controls.Add(_btnGfSave, 0, 0);
        gfButtons.Controls.Add(_btnGfReset, 1, 0);

        _gfStatusLabel = MakeLabel("", 8.2f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _gfStatusLabel.Dock = DockStyle.Fill;
        _gfStatusLabel.Padding = new Padding(0, 10, 0, 0);

        gf.Controls.Add(gfTitle, 0, 0);
        gf.Controls.Add(gfDesc, 0, 1);
        gf.Controls.Add(_gfDisabled, 0, 3);
        gf.Controls.Add(_gfAll, 0, 4);
        gf.Controls.Add(_gfTcp, 0, 5);
        gf.Controls.Add(_gfUdp, 0, 6);
        gf.Controls.Add(ranges, 0, 8);
        gf.Controls.Add(gfButtons, 0, 10);
        gf.Controls.Add(_gfStatusLabel, 0, 11);
        gfCard.Controls.Add(gf);
        top.Controls.Add(gfCard, 0, 0);

        // YouTube WS card
        var wsCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(18, 15, 18, 14) };
        var ws = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 9, Margin = Padding.Empty, Padding = Padding.Empty };
        ws.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ws.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        ws.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        ws.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        for (var i = 0; i < 4; i++) ws.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        ws.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ws.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));

        var wsTitle = MakeLabel("YouTube WS — WebSocket для googlevideo.com", 10.4f, UiTheme.Text, true);
        wsTitle.Dock = DockStyle.Fill;
        var wsDesc = MakeLabel("Режим обхода WebSocket-трафика YouTube. Изменения применяются после перезапуска обхода или службы.", 8.3f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        wsDesc.Dock = DockStyle.Fill;
        _wsDisabled = new OptionCard { Text = "Выключен", Subtitle = "Профиль GooglevideoWS не добавляется в конфигурацию", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _wsDisorder = new OptionCard { Text = "WS Disorder (по умолчанию)", Subtitle = "multidisorder: pos=1,midsld-1:ip_id=zero", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _wsDisorder2 = new OptionCard { Text = "WS Disorder 2", Subtitle = "multidisorder: pos=1,sld+2,midsld+2,endhost-3", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _wsFake = new OptionCard { Text = "WS Fake", Subtitle = "fake (blob gz) + multidisorder с подменой ClientHello", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _wsStatusLabel = MakeLabel("", 8.2f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _wsStatusLabel.Dock = DockStyle.Fill;
        _wsStatusLabel.Padding = new Padding(0, 6, 0, 0);

        ws.Controls.Add(wsTitle, 0, 0);
        ws.Controls.Add(wsDesc, 0, 1);
        ws.Controls.Add(_wsDisabled, 0, 3);
        ws.Controls.Add(_wsDisorder, 0, 4);
        ws.Controls.Add(_wsDisorder2, 0, 5);
        ws.Controls.Add(_wsFake, 0, 6);
        ws.Controls.Add(_wsStatusLabel, 0, 7);
        wsCard.Controls.Add(ws);
        top.Controls.Add(wsCard, 1, 0);
        layout.Controls.Add(top, 0, 0);

        // Fakes summary card
        var fakesCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 16, 12) };
        var fakesLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        fakesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fakesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fakesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var fakesText = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        fakesText.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        fakesText.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var fakesTitle = MakeLabel("Активные фейки (Discord UDP и GameFilter UDP)", 10f, UiTheme.Text, true);
        fakesTitle.Dock = DockStyle.Fill;
        _fakesStatusLabel = MakeLabel("", 8.3f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _fakesStatusLabel.Dock = DockStyle.Fill;
        fakesText.Controls.Add(fakesTitle, 0, 0);
        fakesText.Controls.Add(_fakesStatusLabel, 0, 1);
        _btnFakesDialog = new ModernButton { Text = "Заменить…", Variant = ButtonVariant.Secondary, Size = new Size(130, 34), Anchor = AnchorStyles.Right, Margin = new Padding(12, 0, 0, 0) };
        fakesLayout.Controls.Add(fakesText, 0, 0);
        fakesLayout.Controls.Add(_btnFakesDialog, 1, 0);
        fakesCard.Controls.Add(fakesLayout);
        layout.Controls.Add(fakesCard, 0, 2);

        _pageGames.Controls.Add(layout);
    }

    // ===================== DIAGNOSTICS PAGE =====================
    private void BuildDiagnosticsPage()
    {
        _pageDiagnostics = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 348));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var diagCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(16, 12, 14, 10) };
        var diag = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 13, Margin = Padding.Empty, Padding = Padding.Empty };
        diag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 4));
        for (var i = 0; i < 10; i++) diag.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        var dTitle = MakeLabel("Проверка системы", 10.2f, UiTheme.Text, true);
        dTitle.Dock = DockStyle.Fill;
        var dSub = MakeLabel("Службы, драйверы, прокси, конфликты и пути", 8.1f, UiTheme.Muted);
        dSub.Dock = DockStyle.Fill;
        diag.Controls.Add(dTitle, 0, 0);
        diag.Controls.Add(dSub, 0, 1);
        var diagTitles = new[]
        {
            "Права администратора",
            "Файлы Zapret и драйвер WinDivert",
            "Base Filtering Engine (BFE)",
            "Системный прокси",
            "TCP timestamps",
            "AdGuard",
            "Killer и конфликтующие службы",
            "Сетевые фильтры и VPN-службы",
            "Путь установки (кириллица / OneDrive)",
            "Пользовательские списки"
        };
        for (var i = 0; i < 10; i++)
        {
            _diagRows[i] = new DiagRow { Text = diagTitles[i], State = DiagState.Info, Detail = "—", Dock = DockStyle.Fill, Height = 26 };
            diag.Controls.Add(_diagRows[i], 0, 3 + i);
        }
        diagCard.Controls.Add(diag);
        top.Controls.Add(diagCard, 0, 0);

        var actionsCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(16, 12, 16, 12) };
        var actions = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 8, Margin = Padding.Empty, Padding = Padding.Empty };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        actions.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var aTitle = MakeLabel("Быстрые действия", 10.2f, UiTheme.Text, true);
        aTitle.Dock = DockStyle.Fill;
        _btnRunDiag = new ModernButton { Text = "Запустить диагностику", IconGlyph = "\uE72C", Variant = ButtonVariant.Primary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        _btnFixConflicts = new ModernButton { Text = "Удалить конфликтующие службы", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
        _btnRunTests = new ModernButton { Text = "Запустить тесты Zapret", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
        _btnCheckUpdates = new ModernButton { Text = "Проверить обновления", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
        var aNote = MakeLabel("Диагностика проверяет BFE, системный прокси, TCP timestamps, AdGuard, конфликтующие службы и драйверы. Тесты Zapret откроются в отдельном окне PowerShell.", 8.1f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        aNote.Dock = DockStyle.Fill;
        aNote.Padding = new Padding(0, 4, 0, 0);
        actions.Controls.Add(aTitle, 0, 0);
        actions.Controls.Add(_btnRunDiag, 0, 2);
        actions.Controls.Add(_btnFixConflicts, 0, 3);
        actions.Controls.Add(_btnRunTests, 0, 4);
        actions.Controls.Add(_btnCheckUpdates, 0, 5);
        actions.Controls.Add(aNote, 0, 7);
        actionsCard.Controls.Add(actions);
        top.Controls.Add(actionsCard, 1, 0);
        layout.Controls.Add(top, 0, 0);

        var logCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 12) };
        var logLayout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        logLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var logHeader = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        logHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var logTitle = MakeLabel("Журнал событий", 10f, UiTheme.Text, true);
        logTitle.Dock = DockStyle.Fill;
        _btnClearLog = new ModernButton { Text = "Очистить", Variant = ButtonVariant.Ghost, Dock = DockStyle.Fill, Height = 26, Margin = Padding.Empty, CornerRadius = 8, Font = UiTheme.Font(8.2f, FontStyle.Bold) };
        logHeader.Controls.Add(logTitle, 0, 0);
        logHeader.Controls.Add(_btnClearLog, 1, 0);

        _logBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.TextSoft,
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            DetectUrls = false,
            Font = new Font(UiTheme.MonoFont, 8.8f, FontStyle.Regular, GraphicsUnit.Point),
            Margin = new Padding(0, 4, 0, 0),
            ScrollBars = RichTextBoxScrollBars.None
        };
        logLayout.Controls.Add(logHeader, 0, 0);
        logLayout.Controls.Add(_logBox, 0, 1);
        logCard.Controls.Add(logLayout);
        layout.Controls.Add(logCard, 0, 2);

        _pageDiagnostics.Controls.Add(layout);
    }

    // ===================== SETTINGS PAGE =====================
    private void BuildSettingsPage()
    {
        _pageSettings = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));

        var top = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // service card
        var svcCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(18, 15, 18, 14) };
        var svc = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 12, Margin = Padding.Empty, Padding = Padding.Empty };
        svc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 10));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        svc.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        svc.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        var svcTitle = MakeLabel("Служба Windows", 10.4f, UiTheme.Text, true);
        svcTitle.Dock = DockStyle.Fill;
        var svcDesc = MakeLabel("Служба zapret запускает выбранную стратегию автоматически при старте Windows и работает в фоне.", 8.3f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        svcDesc.Dock = DockStyle.Fill;
        _svcStatusLine1 = MakeLabel("Служба zapret: проверка…", 9.6f, UiTheme.Text, true);
        _svcStatusLine1.Dock = DockStyle.Fill;
        _svcStatusLine2 = MakeLabel("Стратегия службы: —", 8.3f, UiTheme.Muted);
        _svcStatusLine2.Dock = DockStyle.Fill;
        _btnInstallService = new ModernButton { Text = "Установить / переустановить службу", Variant = ButtonVariant.Primary, Dock = DockStyle.Fill, Height = 38, Margin = new Padding(0, 0, 0, 6) };
        _btnStopService = new ModernButton { Text = "Остановить службу", Variant = ButtonVariant.Secondary, Dock = DockStyle.Fill, Height = 34, Margin = new Padding(0, 0, 0, 6) };
        _btnRemoveService = new ModernButton { Text = "Удалить службу zapret", Variant = ButtonVariant.Danger, Dock = DockStyle.Fill, Height = 34, Margin = new Padding(0, 0, 0, 6) };
        _btnRefreshStatus = new ModernButton { Text = "Проверить статус", Variant = ButtonVariant.Ghost, Dock = DockStyle.Fill, Height = 32, Margin = Padding.Empty };

        svc.Controls.Add(svcTitle, 0, 0);
        svc.Controls.Add(svcDesc, 0, 1);
        svc.Controls.Add(_svcStatusLine1, 0, 3);
        svc.Controls.Add(_svcStatusLine2, 0, 4);
        svc.Controls.Add(_btnInstallService, 0, 6);
        svc.Controls.Add(_btnStopService, 0, 7);
        svc.Controls.Add(_btnRemoveService, 0, 8);
        svc.Controls.Add(_btnRefreshStatus, 0, 9);
        svcCard.Controls.Add(svc);
        top.Controls.Add(svcCard, 0, 0);

        // toggles card
        var setCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(18, 15, 18, 14) };
        var set = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 13, Margin = Padding.Empty, Padding = Padding.Empty };
        set.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        // header, gap, then for each toggle: row(title+toggle) + row(subtitle) ; gap ; buttons rows
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        set.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        set.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var setTitle = MakeLabel("Автозапуск и обновления", 10.4f, UiTheme.Text, true);
        setTitle.Dock = DockStyle.Fill;

        _autoStartToggle = new ToggleSwitch();
        _watchdogSettingsToggle = new ToggleSwitch();
        _autoUpdateToggle = new ToggleSwitch();

        TableLayoutPanel ToggleRow(string title, ToggleSwitch toggle)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var lbl = MakeLabel(title, 9.4f, UiTheme.TextSoft, true);
            lbl.Dock = DockStyle.Fill;
            toggle.Anchor = AnchorStyles.Right;
            toggle.Margin = Padding.Empty;
            row.Controls.Add(lbl, 0, 0);
            row.Controls.Add(toggle, 1, 0);
            return row;
        }

        var autoStartRow = ToggleRow("Автозапуск при входе в Windows", _autoStartToggle);
        var autoStartSub = MakeLabel("Плановая задача запускает выбранную стратегию при входе в систему", 8.1f, UiTheme.Muted);
        autoStartSub.Dock = DockStyle.Fill;
        var watchdogRow = ToggleRow("Сторож соединения", _watchdogSettingsToggle);
        var watchdogSub = MakeLabel("Проверка связи каждые 15 минут и автоподбор стратегии при обрыве", 8.1f, UiTheme.Muted);
        watchdogSub.Dock = DockStyle.Fill;
        var autoUpdateRow = ToggleRow("Проверять обновления при запуске", _autoUpdateToggle);
        var autoUpdateSub = MakeLabel("Файл utils\\check_updates.enabled — проверка новых версий Zapret", 8.1f, UiTheme.Muted);
        autoUpdateSub.Dock = DockStyle.Fill;

        var setButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, WrapContents = true, Margin = Padding.Empty, Padding = Padding.Empty };
        _btnCheckUpdates2 = new ModernButton { Text = "Проверить обновления", Variant = ButtonVariant.Secondary, Size = new Size(188, 34), Margin = new Padding(0, 0, 8, 8) };
        _btnOpenServiceBat = new ModernButton { Text = "Открыть service.bat", Variant = ButtonVariant.Ghost, Size = new Size(176, 34), Margin = new Padding(0, 0, 8, 8) };
        _btnOpenFolder2 = new ModernButton { Text = "Открыть папку Zapret", Variant = ButtonVariant.Ghost, Size = new Size(182, 34), Margin = new Padding(0, 0, 0, 8) };
        setButtons.Controls.Add(_btnCheckUpdates2);
        setButtons.Controls.Add(_btnOpenServiceBat);
        setButtons.Controls.Add(_btnOpenFolder2);

        set.Controls.Add(setTitle, 0, 0);
        set.Controls.Add(autoStartRow, 0, 2);
        set.Controls.Add(autoStartSub, 0, 3);
        set.Controls.Add(watchdogRow, 0, 5);
        set.Controls.Add(watchdogSub, 0, 6);
        set.Controls.Add(autoUpdateRow, 0, 8);
        set.Controls.Add(autoUpdateSub, 0, 9);
        set.Controls.Add(setButtons, 0, 11);
        setCard.Controls.Add(set);
        top.Controls.Add(setCard, 1, 0);
        layout.Controls.Add(top, 0, 0);

        var aboutCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 10, 18, 10) };
        var about = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty };
        about.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        about.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        about.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var aboutTitle = MakeLabel("Zapret V1 UI  ·  v1.0.0", 10f, UiTheme.Text, true);
        aboutTitle.Dock = DockStyle.Fill;
        _aboutLine = MakeLabel("", 8.2f, UiTheme.Muted, false, ContentAlignment.TopLeft, true);
        _aboutLine.Dock = DockStyle.Fill;
        about.Controls.Add(aboutTitle, 0, 0);
        about.Controls.Add(_aboutLine, 0, 1);
        aboutCard.Controls.Add(about);
        layout.Controls.Add(aboutCard, 0, 2);

        _pageSettings.Controls.Add(layout);
    }

    private void OnFormResized()
    {
        if (_resizeGrip != null)
            _resizeGrip.Location = new Point(ClientSize.Width - _resizeGrip.Width - 2, ClientSize.Height - _resizeGrip.Height - 2);
        LayoutSidebar();
        LayoutTopBar();
        LayoutServiceCards();
        LayoutStrategyCards();
        UpdateWindowRegion();
    }

    private void UpdateWindowRegion()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            Region = null;
            return;
        }
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
        using var path = UiTheme.RoundedRect(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 16f);
        Region = new Region(path);
    }
}
