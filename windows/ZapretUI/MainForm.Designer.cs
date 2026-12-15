using System.Drawing;

namespace ZapretUI;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;
    private TextBox txtOutput;
    private ListView lvStrategies;
    private CheckedListBox lstServices;
    private ModernButton btnAutoSelect;
    private ModernButton btnRunStrategy;
    private ModernButton btnInstallService;
    private ModernButton btnRemoveService;
    private ModernButton btnDiagnostics;
    private ModernButton btnUpdateHosts;
    private ModernButton btnUpdateIpset;
    private ModernButton btnCancelTest;
    private ModernButton btnClearOutput;
    private Label lblServiceStatus;
    private Label lblTitle;
    private ProgressBar progressBar1;
    private CheckBox chkAutoStart;
    private ModernButton btnSelectAll;
    private ModernButton btnClearSelection;
    private ModernButton btnOpenInExplorer;
    private TableLayoutPanel panelButtons;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "ZapretManager для Windows";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 760);
        ClientSize = new Size(1240, 840);
        BackColor = UiTheme.Background;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9f);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        Shown += MainForm_Shown;

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Background,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 4
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            BackColor = UiTheme.Background,
            Margin = Padding.Empty
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var logo = new Label
        {
            Text = "Z",
            Font = UiTheme.Font(18f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = UiTheme.Accent,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(44, 44),
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };
        header.Controls.Add(logo, 0, 0);

        var brand = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UiTheme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 2, 0, 0)
        };
        lblTitle = UiTheme.Label("ZapretManager", 18f, UiTheme.Text, FontStyle.Bold);
        brand.Controls.Add(lblTitle);
        brand.Controls.Add(UiTheme.Label("Управление подключением без лишней сложности", 9f, UiTheme.Muted));
        header.Controls.Add(brand, 1, 0);

        var headerStatus = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = UiTheme.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 12, 0, 0)
        };
        lblServiceStatus = UiTheme.Label("Проверка состояния…", 9.5f, UiTheme.Muted, FontStyle.Bold);
        lblServiceStatus.Margin = new Padding(0, 0, 18, 0);
        headerStatus.Controls.Add(lblServiceStatus);
        headerStatus.Controls.Add(UiTheme.Label("WINDOWS  ·  v1.0", 8.5f, UiTheme.Muted));
        header.Controls.Add(headerStatus, 2, 0);
        rootLayout.Controls.Add(header, 0, 0);

        var hero = new CardPanel { Dock = DockStyle.Fill };
        var heroContent = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Card,
            ColumnCount = 2
        };
        heroContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heroContent.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 282));

        var heroText = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UiTheme.Card,
            Padding = new Padding(0, 5, 16, 0),
            Margin = Padding.Empty
        };
        heroText.Controls.Add(UiTheme.Label("Найдите рабочую стратегию за один запуск", 14f, UiTheme.Text, FontStyle.Bold));
        var heroDescription = UiTheme.Label(
            "Проверим выбранные сервисы, покажем результат и поможем запустить подходящую конфигурацию.",
            9f, UiTheme.Muted);
        heroDescription.Margin = new Padding(0, 7, 0, 0);
        heroText.Controls.Add(heroDescription);
        heroContent.Controls.Add(heroText, 0, 0);

        var testActions = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, Margin = Padding.Empty };
        btnAutoSelect = CreateButton("Подобрать стратегию", ButtonVariant.Primary);
        btnAutoSelect.Dock = DockStyle.Fill;
        btnAutoSelect.Margin = Padding.Empty;
        btnAutoSelect.Click += BtnAutoSelect_Click;
        btnCancelTest = CreateButton("Остановить проверку", ButtonVariant.Danger);
        btnCancelTest.Dock = DockStyle.Fill;
        btnCancelTest.Margin = Padding.Empty;
        btnCancelTest.Visible = false;
        btnCancelTest.Click += BtnCancelTest_Click;
        testActions.Controls.Add(btnAutoSelect);
        testActions.Controls.Add(btnCancelTest);
        heroContent.Controls.Add(testActions, 1, 0);

        progressBar1 = new ProgressBar
        {
            Dock = DockStyle.Bottom,
            Height = 4,
            Style = ProgressBarStyle.Continuous,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.Accent,
            Margin = Padding.Empty
        };
        hero.Controls.Add(heroContent);
        hero.Controls.Add(progressBar1);
        rootLayout.Controls.Add(hero, 0, 1);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Background,
            ColumnCount = 3,
            Margin = new Padding(0, 12, 0, 12)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));

        var servicesCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        var servicesLayout = CreateCardLayout(4);
        servicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        servicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        servicesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        servicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        servicesLayout.Controls.Add(UiTheme.Label("Сервисы", 12f, UiTheme.Text, FontStyle.Bold), 0, 0);
        servicesLayout.Controls.Add(UiTheme.Label("Что проверяем при подборе", 8.5f, UiTheme.Muted), 0, 1);

        lstServices = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(9.5f),
            BackColor = UiTheme.Card,
            ForeColor = UiTheme.Text,
            BorderStyle = System.Windows.Forms.BorderStyle.None,
            IntegralHeight = false,
            CheckOnClick = true,
            Margin = new Padding(0, 6, 0, 10)
        };
        foreach (var service in _services) lstServices.Items.Add(service.Name, true);
        UiTheme.EnableDoubleBuffering(lstServices);
        servicesLayout.Controls.Add(lstServices, 0, 2);

        var selectionButtons = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = UiTheme.Card,
            Margin = Padding.Empty
        };
        selectionButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        selectionButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        btnSelectAll = CreateButton("Выбрать все", ButtonVariant.Ghost);
        btnSelectAll.Dock = DockStyle.Fill;
        btnSelectAll.Height = 32;
        btnSelectAll.Margin = new Padding(0, 0, 4, 0);
        btnSelectAll.Click += (s, e) => SelectAllServices();
        btnClearSelection = CreateButton("Сбросить", ButtonVariant.Ghost);
        btnClearSelection.Dock = DockStyle.Fill;
        btnClearSelection.Height = 32;
        btnClearSelection.Margin = new Padding(4, 0, 0, 0);
        btnClearSelection.Click += (s, e) => ClearServices();
        selectionButtons.Controls.Add(btnSelectAll, 0, 0);
        selectionButtons.Controls.Add(btnClearSelection, 1, 0);
        servicesLayout.Controls.Add(selectionButtons, 0, 3);
        servicesCard.Controls.Add(servicesLayout);
        mainLayout.Controls.Add(servicesCard, 0, 0);

        var strategiesCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
        var strategiesLayout = CreateCardLayout(4);
        strategiesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        strategiesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        strategiesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        strategiesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        strategiesLayout.Controls.Add(UiTheme.Label("Стратегии подключения", 12f, UiTheme.Text, FontStyle.Bold), 0, 0);
        strategiesLayout.Controls.Add(UiTheme.Label("Выберите строку для запуска или установки", 8.5f, UiTheme.Muted), 0, 1);

        lvStrategies = new ListView
        {
            Dock = DockStyle.Fill,
            Font = UiTheme.Font(9f),
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.Text,
            BorderStyle = System.Windows.Forms.BorderStyle.None,
            View = System.Windows.Forms.View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            HideSelection = false,
            MultiSelect = false,
            CheckBoxes = false,
            Sorting = SortOrder.None,
            Margin = new Padding(0, 6, 0, 10)
        };
        lvStrategies.Columns.Add("Стратегия", 220);
        lvStrategies.Columns.Add("Тип", 120);
        lvStrategies.Columns.Add("Тест", 90);
        UiTheme.EnableDoubleBuffering(lvStrategies);
        strategiesLayout.Controls.Add(lvStrategies, 0, 2);

        btnOpenInExplorer = CreateButton("Открыть папку Zapret", ButtonVariant.Ghost);
        btnOpenInExplorer.Dock = DockStyle.Fill;
        btnOpenInExplorer.Height = 34;
        btnOpenInExplorer.Margin = Padding.Empty;
        btnOpenInExplorer.Click += BtnOpenInExplorer_Click;
        strategiesLayout.Controls.Add(btnOpenInExplorer, 0, 3);
        strategiesCard.Controls.Add(strategiesLayout);
        mainLayout.Controls.Add(strategiesCard, 1, 0);

        var actionsCard = new CardPanel { Dock = DockStyle.Fill };
        panelButtons = CreateCardLayout(9);
        panelButtons.AutoScroll = true;
        for (var i = 0; i < 9; i++)
            panelButtons.RowStyles.Add(new RowStyle(SizeType.Absolute, i == 0 ? 34 : 42));
        panelButtons.Controls.Add(UiTheme.Label("Управление", 12f, UiTheme.Text, FontStyle.Bold), 0, 0);

        btnRunStrategy = CreateButton("Запустить стратегию", ButtonVariant.Primary);
        btnRunStrategy.Click += BtnRunStrategy_Click;
        panelButtons.Controls.Add(btnRunStrategy, 0, 1);

        btnInstallService = CreateButton("Установить как службу", ButtonVariant.Secondary);
        btnInstallService.Click += BtnInstallService_Click;
        panelButtons.Controls.Add(btnInstallService, 0, 2);

        chkAutoStart = new CheckBox
        {
            Text = "Автозапуск при входе в Windows",
            Font = UiTheme.Font(8.5f),
            ForeColor = UiTheme.Muted,
            BackColor = UiTheme.Card,
            Dock = DockStyle.Fill,
            Margin = new Padding(2, 5, 0, 0),
            Checked = false
        };
        chkAutoStart.CheckedChanged += (s, e) => ToggleAutoStart();
        panelButtons.Controls.Add(chkAutoStart, 0, 3);

        var maintenanceLabel = UiTheme.Label("ОБСЛУЖИВАНИЕ", 8f, UiTheme.Muted, FontStyle.Bold);
        maintenanceLabel.Margin = new Padding(0, 9, 0, 0);
        panelButtons.Controls.Add(maintenanceLabel, 0, 4);

        btnDiagnostics = CreateButton("Диагностика системы", ButtonVariant.Secondary);
        btnDiagnostics.Click += BtnDiagnostics_Click;
        panelButtons.Controls.Add(btnDiagnostics, 0, 5);

        btnUpdateIpset = CreateButton("Обновить список IPSet", ButtonVariant.Ghost);
        btnUpdateIpset.Click += BtnUpdateIpset_Click;
        panelButtons.Controls.Add(btnUpdateIpset, 0, 6);

        btnUpdateHosts = CreateButton("Обновить файл hosts", ButtonVariant.Ghost);
        btnUpdateHosts.Click += BtnUpdateHosts_Click;
        panelButtons.Controls.Add(btnUpdateHosts, 0, 7);

        btnRemoveService = CreateButton("Удалить службу Zapret", ButtonVariant.Danger);
        btnRemoveService.Click += BtnRemoveService_Click;
        panelButtons.Controls.Add(btnRemoveService, 0, 8);
        actionsCard.Controls.Add(panelButtons);
        mainLayout.Controls.Add(actionsCard, 2, 0);
        rootLayout.Controls.Add(mainLayout, 0, 2);

        var logCard = new CardPanel { Dock = DockStyle.Fill };
        var logLayout = CreateCardLayout(2);
        logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var logHeader = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Card, Margin = Padding.Empty };
        var logTitle = UiTheme.Label("Журнал событий", 10f, UiTheme.Text, FontStyle.Bold);
        logTitle.Location = new Point(0, 7);
        logHeader.Controls.Add(logTitle);
        btnClearOutput = CreateButton("Очистить", ButtonVariant.Ghost);
        btnClearOutput.Size = new Size(94, 30);
        btnClearOutput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClearOutput.Location = new Point(logHeader.Width - 94, 0);
        btnClearOutput.Dock = DockStyle.Right;
        btnClearOutput.Margin = Padding.Empty;
        btnClearOutput.Click += BtnClearOutput_Click;
        logHeader.Controls.Add(btnClearOutput);
        logLayout.Controls.Add(logHeader, 0, 0);

        var textHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            Padding = new Padding(12, 8, 12, 8),
            Margin = Padding.Empty
        };
        txtOutput = new TextBox
        {
            Font = new Font("Cascadia Mono", 9f, FontStyle.Regular, GraphicsUnit.Point),
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Input,
            ForeColor = UiTheme.Muted,
            ReadOnly = true,
            Multiline = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = System.Windows.Forms.BorderStyle.None,
            Margin = Padding.Empty
        };
        textHost.Controls.Add(txtOutput);
        logLayout.Controls.Add(textHost, 0, 1);
        logCard.Controls.Add(logLayout);
        rootLayout.Controls.Add(logCard, 0, 3);

        Controls.Add(rootLayout);
        UiTheme.EnableDoubleBuffering(rootLayout);
        UiTheme.EnableDoubleBuffering(mainLayout);
        ResumeLayout(false);
    }

    private static TableLayoutPanel CreateCardLayout(int rows) =>
        new()
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Card,
            ColumnCount = 1,
            RowCount = rows,
            Margin = Padding.Empty
        };

    private static ModernButton CreateButton(string text, ButtonVariant variant)
    {
        var button = new ModernButton
        {
            Text = text,
            Variant = variant,
            Dock = DockStyle.Fill,
            Height = 38,
            Margin = new Padding(0, 0, 0, 8)
        };
        return button;
    }

    private void SelectAllServices()
    {
        for (var i = 0; i < lstServices.Items.Count; i++) lstServices.SetItemChecked(i, true);
    }

    private void ClearServices()
    {
        for (var i = 0; i < lstServices.Items.Count; i++) lstServices.SetItemChecked(i, false);
    }
}
