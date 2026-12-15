using System.Drawing;

namespace ZapretUI;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // --- Control declarations (shared between both .cs files) ---
    protected TextBox txtOutput;
    protected ListView lvStrategies;
    protected CheckedListBox lstServices;
    protected Button btnAutoSelect;
    protected Button btnRunStrategy;
    protected Button btnInstallService;
    protected Button btnRemoveService;
    protected Button btnDiagnostics;
    protected Button btnUpdateHosts;
    protected Button btnUpdateIpset;
    protected Button btnCancelTest;
    protected Button btnClearOutput;
    protected Label lblServiceStatus;
    protected Label lblTitle;
    protected ProgressBar progressBar1;
    protected CheckBox chkAutoStart;
    protected Button btnSelectAll;
    protected Button btnClearSelection;
    protected Button btnOpenInExplorer;
    protected SplitContainer splitContainer1;
    protected Panel panelButtons;
    protected Panel pnlBottom;
    protected TableLayoutPanel tableLayoutPanel1;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        // ========================================
        // Controls instantiation
        // ========================================
        txtOutput = new TextBox();
        lvStrategies = new ListView();
        lstServices = new CheckedListBox();
        btnAutoSelect = new Button();
        btnRunStrategy = new Button();
        btnInstallService = new Button();
        btnRemoveService = new Button();
        btnDiagnostics = new Button();
        btnUpdateHosts = new Button();
        btnUpdateIpset = new Button();
        btnCancelTest = new Button();
        btnClearOutput = new Button();
        lblServiceStatus = new Label();
        lblTitle = new Label();
        progressBar1 = new ProgressBar();
        chkAutoStart = new CheckBox();
        btnSelectAll = new Button();
        btnClearSelection = new Button();
        btnOpenInExplorer = new Button();
        splitContainer1 = new SplitContainer();
        panelButtons = new Panel();
        pnlBottom = new Panel();

        // ========================================
        // Main form
        // ========================================
        Text = "ZapretManager — Обход блокировок";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 600);
        Size = new Size(1100, 750);
        Shown += MainForm_Shown;

        // ========================================
        // Title bar
        // ========================================
        lblTitle = new Label
        {
            Text = "ZAPRET MANAGER v1.0",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            Location = new Point(12, 8),
            AutoSize = true,
            ForeColor = Color.FromArgb(0, 120, 215)
        };

        lblServiceStatus = new Label
        {
            Text = "● zapret — НЕ АКТИВНА",
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            Location = new Point(lblTitle.Right + 10, 14),
            ForeColor = Color.Gray,
            AutoSize = true
        };

        chkAutoStart = new CheckBox
        {
            Text = "Автозапуск при включении ПК",
            Font = new Font("Segoe UI", 9f),
            Location = new Point(lblTitle.Right + 10, 36),
            AutoSize = true,
            Checked = false
        };
        chkAutoStart.CheckedChanged += (s, ev) => ToggleAutoStart();

        // ========================================
        // Left: Services Selection
        // ========================================
        var lblServicesHeader = new Label
        {
            Text = "🔓 Разблокировать сервисы:",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(8, 4),
            AutoSize = true
        };

        lstServices = new CheckedListBox
        {
            Font = new Font("Consolas", 9f),
            Location = new Point(8, 26),
            Size = new Size(200, 180),
            IntegralHeight = true,
            CheckOnClick = true
        };

        for (int i = 0; i < _services.Length; i++)
        {
            lstServices.Items.Add($"{_services[i].Icon}  {_services[i].Domain}", true);
        }

        btnSelectAll = new Button
        {
            Text = "Выбрать все",
            Font = new Font("Segoe UI", 8f),
            Location = new Point(8, 212),
            Size = new Size(95, 26),
            TextAlign = ContentAlignment.MiddleCenter
        };
        btnSelectAll.Click += (s, ev) => _SelectAllServices();

        btnClearSelection = new Button
        {
            Text = "Очистить",
            Font = new Font("Segoe UI", 8f),
            Location = new Point(107, 212),
            Size = new Size(95, 26),
            TextAlign = ContentAlignment.MiddleCenter
        };
        btnClearSelection.Click += (s, ev) => _ClearServices();

        // ========================================
        // Center: Strategy List
        // ========================================
        var lblStrategyHeader = new Label
        {
            Text = "⚡ Стратегии:",
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(216, 4),
            AutoSize = true
        };

        lvStrategies = new ListView
        {
            Location = new Point(216, 26),
            Size = new Size(360, 240),
            View = View.List,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.None,
            HideSelection = false,
            MultiSelect = true,
            CheckBoxes = true,
            Sorting = SortOrder.Ascending
        };
        lvStrategies.Columns.Add("Стратегия", 260);
        lvStrategies.Columns.Add("Категория", 80);
        lvStrategies.Columns.Add("Результат", 40);
        lvStrategies.MouseClick += LvStrategies_MouseClick;

        // ========================================
        // Right: Buttons Panel
        // ========================================
        panelButtons = new Panel
        {
            Location = new Point(584, 4),
            Size = new Size(260, 300),
            BackColor = Color.FromArgb(245, 247, 250)
        };

        btnAutoSelect = new Button
        {
            Text = "🔍 Авто-поиск лучшей стратегии",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Location = new Point(6, 4),
            Size = new Size(248, 44),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderColor = Color.FromArgb(0, 100, 200) }
        };
        btnAutoSelect.FlatAppearance.BorderSize = 0;
        btnAutoSelect.Click += BtnAutoSelect_Click;

        btnCancelTest = new Button
        {
            Text = "⏹ Остановить тест",
            Font = new Font("Segoe UI", 9f),
            Location = new Point(6, 52),
            Size = new Size(248, 32),
            BackColor = Color.FromArgb(200, 50, 50),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Visible = false
        };
        btnCancelTest.FlatAppearance.BorderSize = 0;
        btnCancelTest.Click += BtnCancelTest_Click;

        var sep1 = new Label { Text = "─── ЗАПУСК ───", Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                               Location = new Point(6, 90), AutoSize = true, ForeColor = Color.DarkSlateGray };

        btnRunStrategy = new Button
        {
            Text = "▶ Запустить выбранную стратегию",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(6, 110),
            Size = new Size(248, 30),
            FlatStyle = FlatStyle.Flat
        };
        btnRunStrategy.FlatAppearance.BorderSize = 0;
        btnRunStrategy.Click += BtnRunStrategy_Click;

        btnInstallService = new Button
        {
            Text = "💾 Установить на автозапуск",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(6, 146),
            Size = new Size(248, 30),
            FlatStyle = FlatStyle.Flat
        };
        btnInstallService.FlatAppearance.BorderSize = 0;
        btnInstallService.Click += BtnInstallService_Click;

        btnRemoveService = new Button
        {
            Text = "🗑 Удалить службу zapret",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(6, 182),
            Size = new Size(248, 30),
            BackColor = Color.LightYellow,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.DarkOrange
        };
        btnRemoveService.FlatAppearance.BorderSize = 0;
        btnRemoveService.Click += BtnRemoveService_Click;

        var sep2 = new Label { Text = "─── ОБНОВЛЕНИЕ ───", Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                               Location = new Point(6, 220), AutoSize = true, ForeColor = Color.DarkSlateGray };

        btnUpdateIpset = new Button
        {
            Text = "📋 Обновить IPSet список",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(6, 240),
            Size = new Size(248, 30),
            FlatStyle = FlatStyle.Flat
        };
        btnUpdateIpset.FlatAppearance.BorderSize = 0;
        btnUpdateIpset.Click += BtnUpdateIpset_Click;

        btnUpdateHosts = new Button
        {
            Text = "📄 Обновить hosts файл",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(6, 276),
            Size = new Size(248, 30),
            FlatStyle = FlatStyle.Flat
        };
        btnUpdateHosts.FlatAppearance.BorderSize = 0;
        btnUpdateHosts.Click += BtnUpdateHosts_Click;

        panelButtons.Controls.AddRange(new Control[]
        { btnAutoSelect, btnCancelTest, sep1, btnRunStrategy, btnInstallService,
          btnRemoveService, sep2, btnUpdateIpset, btnUpdateHosts });

        // ========================================
        // Bottom: Progress & Output
        // ========================================
        progressBar1 = new ProgressBar
        {
            Location = new Point(8, 284),
            Size = panelButtons.Width - 12,
            Style = ProgressBarStyle.Continuous,
            Margin = new Padding(6, 0, 6, 0)
        };

        btnClearOutput = new Button
        {
            Text = "Очистить",
            Font = new Font("Segoe UI", 8f),
            Dock = DockStyle.Right,
            Size = new Size(70, 26),
            FlatStyle = FlatStyle.Flat
        };
        btnClearOutput.FlatAppearance.BorderSize = 0;
        btnClearOutput.Click += BtnClearOutput_Click;

        btnOpenInExplorer = new Button
        {
            Text = "📂 Открыть папку",
            Font = new Font("Segoe UI", 8.5f),
            Location = new Point(8, 244),
            Size = new Size(200, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(230, 240, 255)
        };
        btnOpenInExplorer.FlatAppearance.BorderSize = 0;
        btnOpenInExplorer.Click += BtnOpenInExplorer_Click;

        // ========================================
        // Layout assembly
        // ========================================
        splitContainer1 = new SplitContainer
        {
            Orientation = Orientation.Horizontal,
            Dock = DockStyle.Fill,
            SplitterDistance = 330
        };

        // Top part: services list | strategy tree | buttons
        var topPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 40, 0, 0) };
        topPanel.Controls.Add(lblTitle);
        topPanel.Controls.Add(lblServiceStatus);
        topPanel.Controls.Add(chkAutoStart);

        var centerPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        centerPanel.Controls.Add(lblServicesHeader);
        centerPanel.Controls.Add(lstServices);
        centerPanel.Controls.Add(btnSelectAll);
        centerPanel.Controls.Add(btnClearSelection);
        centerPanel.Controls.Add(btnDiagnostics);
        centerPanel.Controls.Add(btnOpenInExplorer);
        centerPanel.Controls.Add(lblStrategyHeader);
        centerPanel.Controls.Add(lvStrategies);
        centerPanel.Controls.Add(panelButtons);

        splitContainer1.Panel1.Controls.Add(topPanel);
        splitContainer1.Panel1.Controls.Add(centerPanel);

        // Bottom part: output log
        pnlBottom = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 25)
        };

        txtOutput = new TextBox
        {
            Font = new Font("Consolas", 9f),
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 25),
            ForeColor = Color.LightGreen,
            ReadOnly = true,
            Multiline = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(6)
        };

        pnlBottom.Controls.Add(txtOutput);
        pnlBottom.Controls.Add(btnClearOutput);
        splitContainer1.Panel2.Controls.Add(pnlBottom);
        splitContainer1.Panel2.Padding = new Padding(6, 0, 0, 0);

        Controls.Add(splitContainer1);

        ResumeLayout(false);
    }

    // ========================================
    // Layout helpers
    // ========================================
    private void _SelectAllServices() =>
        for (int i = 0; i < lstServices.Items.Count; i++) lstServices.SetItemChecked(i, true);

    private void _ClearServices() =>
        for (int i = 0; i < lstServices.Items.Count; i++) lstServices.SetItemChecked(i, false);
}
