using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ZapretUI;

internal static class NativeMethods
{
    [DllImport("user32.dll")]
    internal static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    [DllImport("user32.dll")]
    internal static extern bool DestroyIcon(IntPtr hIcon);
}

public partial class MainForm : Form
{
    private const string AppVersion = "1.0.0";

    private string _zapretDir = "";
    private readonly List<StrategyInfo> _strategies = new();
    private AppSettings _settings = new();
    private readonly Dictionary<string, StrategyCard> _strategyCards = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _serviceUrls = new()
    {
        ["YouTube"] = "https://www.youtube.com",
        ["Discord"] = "https://discord.com",
        ["Telegram Web"] = "https://web.telegram.org",
        ["Steam"] = "https://store.steampowered.com",
        ["Spotify"] = "https://open.spotify.com",
        ["Google"] = "https://www.google.com",
        ["Cloudflare"] = "https://www.cloudflare.com",
        ["Reddit"] = "https://www.reddit.com",
        ["Twitter/X"] = "https://x.com",
        ["Instagram"] = "https://www.instagram.com"
    };

    private CancellationTokenSource? _autoPickCts;
    private bool _autoPicking;
    private bool _bypassActive;
    private DateTime? _bypassSince;
    private bool _refreshing;
    private bool _suppressEvents = true;
    private bool _isAdmin;
    private bool _simpleMode;
    private string _currentPage = "home";
    private string _gfSelectedMode = "disabled";
    private DateTime _lastWatchdogCheck = DateTime.Now;
    private bool _watchdogBusy;
    private System.Windows.Forms.Timer? _timer;
    private int _tickCounter;
    private NotifyIcon? _trayIcon;
    private ContextMenuStrip? _trayMenu;
    private bool _exiting;
    private bool _trayHintShown;

    public MainForm()
    {
        InitializeComponent();

        _zapretDir = ZapretCore.FindZapretDir();
        _settings = ZapretCore.LoadSettings();
        _isAdmin = ZapretCore.IsAdmin();

        if (!string.IsNullOrEmpty(_zapretDir))
        {
            ZapretCore.EnsureUserLists(_zapretDir);
            _folderPathLabel.Text = _zapretDir;
        }
        else
        {
            _folderPathLabel.Text = "Папка zapret_files не найдена рядом с приложением.";
        }

        LoadStrategies();
        _aboutLine.Text = string.IsNullOrEmpty(_zapretDir)
            ? "Zapret не найден. Соберите приложение или положите папку zapret_files рядом с exe."
            : $"Zapret: v{ZapretCore.ServiceVersion(_zapretDir)}  ·  Стратегий: {_strategies.Count}  ·  Путь: {_zapretDir}";
        WireEvents();
        LoadInitialUiState();

        _suppressEvents = false;

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += async (s, e) => await TimerTickAsync();
        _timer.Start();

        InitializeTray();

        Shown += async (s, e) =>
        {
            AppendLog($"Zapret V1 UI v{AppVersion} запущен.", "accent");
            if (!string.IsNullOrEmpty(_zapretDir))
                AppendLog($"Папка Zapret: {_zapretDir}", "info");
            else
                AppendLog("Папка zapret_files не найдена рядом с приложением. Проверьте сборку/расположение файлов.", "error");
            AppendLog($"Найдено стратегий: {_strategies.Count}. Выбрана: {_settings.SelectedStrategy}", "info");
            await RefreshStateAsync();
            await RunDiagnosticsAsync(false);
        };
    }

    // ===================== SYSTEM TRAY =====================
    private static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var bg = new SolidBrush(UiTheme.Accent);
            using var path = UiTheme.RoundedRect(new RectangleF(1, 1, 30, 30), 8f);
            g.FillPath(bg, path);
            using var border = new Pen(UiTheme.AccentHi, 1.4f);
            g.DrawPath(border, path);
            using var font = new Font(UiTheme.UiFont, 17f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fmt = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString("Z", font, Brushes.White, new RectangleF(0, 0, 32, 32), fmt);
        }
        var hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    private void InitializeTray()
    {
        _trayMenu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Открыть Zapret V1 UI")
        {
            Font = new Font(UiTheme.UiFont, 9.5f, FontStyle.Bold)
        };
        openItem.Click += (s, e) => RestoreFromTray();
        var exitItem = new ToolStripMenuItem("Выход")
        {
            Font = new Font(UiTheme.UiFont, 9.5f)
        };
        exitItem.Click += (s, e) => ExitApplication();
        _trayMenu.Items.Add(openItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = CreateTrayIcon(),
            Text = "Zapret V1 UI",
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        _trayIcon.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left) RestoreFromTray();
        };
        _trayIcon.DoubleClick += (s, e) => RestoreFromTray();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_exiting && e.CloseReason != CloseReason.WindowsShutDown &&
            e.CloseReason != CloseReason.TaskManagerClosing && e.CloseReason != CloseReason.ApplicationExitCall)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayMenu?.Dispose();
            _trayMenu = null;
        }
        catch { }
        base.OnFormClosed(e);
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        if (_trayIcon != null)
        {
            _trayIcon.Visible = true;
            if (!_trayHintShown)
            {
                _trayHintShown = true;
                try
                {
                    _trayIcon.ShowBalloonTip(3500, "Zapret V1 UI",
                        "Приложение свёрнуто в трей и продолжает работать. Нажмите на значок или пункт «Открыть Zapret V1 UI», чтобы развернуть окно.",
                        ToolTipIcon.Info);
                }
                catch { }
            }
        }
    }

    private void RestoreFromTray()
    {
        if (_exiting) return;
        ShowInTaskbar = true;
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
        UpdateWindowRegion();
    }

    private void ExitApplication()
    {
        _exiting = true;
        try
        {
            if (_trayIcon != null) _trayIcon.Visible = false;
        }
        catch { }
        Close();
    }

    // ===================== INITIALIZATION =====================
    private void LoadStrategies()
    {
        _strategies.Clear();
        if (!string.IsNullOrEmpty(_zapretDir))
            _strategies.AddRange(ZapretCore.LoadStrategies(_zapretDir));

        _strategyHost.SuspendLayout();
        foreach (var old in _strategyHost.Controls.Cast<Control>().ToList())
        {
            _strategyHost.Controls.Remove(old);
            old.Dispose();
        }
        _strategyCards.Clear();

        foreach (var s in _strategies)
        {
            var card = new StrategyCard
            {
                Text = s.DisplayName,
                Category = s.Category,
                Selected = s.FileName.Equals(_settings.SelectedStrategy, StringComparison.OrdinalIgnoreCase)
            };
            var captured = s;
            card.Click += (sender, e) => SelectStrategy(captured.FileName, true);
            card.DoubleClick += async (sender, e) =>
            {
                SelectStrategy(captured.FileName, false);
                await StartStrategyAsync(captured.FileName);
            };
            _strategyCards[s.FileName] = card;
            _strategyHost.Controls.Add(card);
        }
        _strategyHost.ResumeLayout();

        if (_strategies.Count > 0 && !_strategyCards.ContainsKey(_settings.SelectedStrategy))
        {
            _settings.SelectedStrategy = _strategies[0].FileName;
            ZapretCore.SaveSettings(_settings);
        }
        SelectStrategy(_settings.SelectedStrategy, false);
        LayoutStrategyCards();
    }

    private void LayoutStrategyCards()
    {
        if (_strategyHost == null || _strategyCards.Count == 0) return;
        var width = _strategyHost.ClientSize.Width;
        if (width <= 0) return;
        var cols = width >= 500 ? 2 : 1;
        const int gap = 8;
        const int cardH = 40;
        const int rowGap = 6;
        var cardW = Math.Max(140, (width - gap * (cols - 1) - 2) / cols);
        for (var i = 0; i < _strategies.Count; i++)
        {
            if (!_strategyCards.TryGetValue(_strategies[i].FileName, out var card)) continue;
            var col = i % cols;
            var row = i / cols;
            card.SetBounds(col * (cardW + gap), row * (cardH + rowGap), cardW, cardH);
        }
    }

    private void WireEvents()
    {
        // sidebar
        _viewToggle.SelectedIndexChanged += (s, e) => SetSimpleMode(_viewToggle.SelectedIndex == 0);
        _navHome.Click += (s, e) => Navigate("home");
        _navPresets.Click += (s, e) => Navigate("presets");
        _navGames.Click += (s, e) => Navigate("games");
        _navDiagnostics.Click += (s, e) => Navigate("diagnostics");
        _navSettings.Click += (s, e) => Navigate("settings");

        // top bar
        _btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
        _btnMax.Click += (s, e) => ToggleMaximize();
        _btnClose.Click += (s, e) => Close();
        _autostartPill.Click += async (s, e) => await ToggleAutoStartAsync();
        _btnClearStuck.Click += async (s, e) => await ClearStuckAsync();

        // home
        _hero.PowerClicked += async (s, e) => await ToggleBypassAsync();
        _quickYoutube.Click += (s, e) => ApplyQuickPreset("youtube");
        _quickGames.Click += (s, e) => ApplyQuickPreset("games");
        _quickAll.Click += (s, e) => ApplyQuickPreset("all");
        _quickCustom.Click += (s, e) =>
        {
            UpdateQuickSelection("custom");
            Navigate("presets");
        };
        foreach (var card in _serviceCards)
        {
            card.Click += (s, e) =>
            {
                card.Selected = !card.Selected;
                UpdateQuickSelectionFromCards();
            };
        }
        _btnCheckServices.Click += async (s, e) => await CheckServicesAsync();
        _btnAutoPick.Click += async (s, e) =>
        {
            if (_autoPicking) CancelAutoPick();
            else await RunAutoPickAsync();
        };
        _btnChangeStrategy.Click += (s, e) => Navigate("presets");
        _watchToggle.CheckedChanged += (s, e) => SetWatchdog(_watchToggle.Checked);
        _btnConfigureSplit.Click += (s, e) => Navigate("games");

        // presets
        _btnPresetRun.Click += async (s, e) => await StartSelectedStrategyAsync();
        _btnPresetService.Click += async (s, e) => await InstallServiceAsync();
        _ipsetLoaded.Click += (s, e) => SwitchIpSetMode("loaded");
        _ipsetNone.Click += (s, e) => SwitchIpSetMode("none");
        _ipsetAny.Click += (s, e) => SwitchIpSetMode("any");
        _btnUpdateIpset.Click += async (s, e) => await UpdateIpsetAsync();
        _btnUpdateHosts.Click += async (s, e) => await UpdateHostsAsync();
        _btnEditLists.Click += (s, e) => EditUserLists();
        _btnFakes.Click += (s, e) => OpenFakesDialog();
        _btnOpenFolder.Click += (s, e) => OpenZapretFolder();
        _btnOpenFolder2.Click += (s, e) => OpenZapretFolder();

        // games & youtube
        _gfDisabled.Click += (s, e) => SelectGameFilterMode("disabled");
        _gfAll.Click += (s, e) => SelectGameFilterMode("all");
        _gfTcp.Click += (s, e) => SelectGameFilterMode("tcp");
        _gfUdp.Click += (s, e) => SelectGameFilterMode("udp");
        _btnGfSave.Click += (s, e) => SaveGameFilterFromUi();
        _btnGfReset.Click += (s, e) => { LoadGameFilterToUi(); AppendLog("Настройки Game Filter сброшены к сохранённым.", "info"); };
        _wsDisabled.Click += (s, e) => SelectYoutubeWsMode("disabled");
        _wsDisorder.Click += (s, e) => SelectYoutubeWsMode("ws-disorder");
        _wsDisorder2.Click += (s, e) => SelectYoutubeWsMode("ws-disorder2");
        _wsFake.Click += (s, e) => SelectYoutubeWsMode("ws-fake");
        _btnFakesDialog.Click += (s, e) => OpenFakesDialog();

        // diagnostics
        _btnRunDiag.Click += async (s, e) => await RunDiagnosticsAsync(true);
        _btnFixConflicts.Click += async (s, e) => await FixConflictsAsync();
        _btnRunTests.Click += (s, e) => RunTests();
        _btnCheckUpdates.Click += async (s, e) => await CheckUpdatesAsync();
        _btnClearLog.Click += (s, e) => _logBox.Clear();

        // settings
        _btnInstallService.Click += async (s, e) => await InstallServiceAsync();
        _btnStopService.Click += async (s, e) => await StopServiceAsync();
        _btnRemoveService.Click += async (s, e) => await RemoveServiceAsync();
        _btnRefreshStatus.Click += async (s, e) => { await RefreshStateAsync(); AppendLog("Статус обновлён.", "info"); };
        _autoStartToggle.CheckedChanged += async (s, e) =>
        {
            if (_suppressEvents) return;
            await ToggleAutoStartAsync(_autoStartToggle.Checked);
        };
        _watchdogSettingsToggle.CheckedChanged += (s, e) => SetWatchdog(_watchdogSettingsToggle.Checked);
        _autoUpdateToggle.CheckedChanged += (s, e) => SetAutoUpdate(_autoUpdateToggle.Checked);
        _btnCheckUpdates2.Click += async (s, e) => await CheckUpdatesAsync();
        _btnOpenServiceBat.Click += (s, e) => OpenServiceBat();
    }

    private void LoadInitialUiState()
    {
        // admin pill
        if (_isAdmin)
        {
            _adminPill.Text = "Админ";
            _adminPill.IconGlyph = "\uE72E";
            _adminPill.FillColor = UiTheme.SuccessBg;
            _adminPill.BorderColor = UiTheme.SuccessBorder;
            _adminPill.TextColor = UiTheme.Success;
            _adminPill.IconColor = UiTheme.Success;
        }
        else
        {
            _adminPill.Text = "Не админ";
            _adminPill.IconGlyph = "\uE72E";
            _adminPill.FillColor = UiTheme.DangerBg;
            _adminPill.BorderColor = UiTheme.DangerBorder;
            _adminPill.TextColor = UiTheme.Danger;
            _adminPill.IconColor = UiTheme.Danger;
        }
        _adminPill.FitWidth();

        _versionPill.FitWidth();
        _langPill.FitWidth();
        _autoStartPillPlaceholder();
        LoadGameFilterToUi();
        UpdateYoutubeWsUi();
        RefreshIpSetUi();
        RefreshFakesUi();
        LoadAutoUpdateUi();
        SyncWatchdogToggles(_settings.Watchdog);
        UpdateWatchdogUi();
        UpdateAutostartUi(false);
        UpdateQuickSelectionFromCards();
        Navigate("home");
        _pageTitleLabel.Text = "Центр управления";
    }

    private void _autoStartPillPlaceholder()
    {
        _autostartPill.Cursor = Cursors.Hand;
        _autostartPill.FitWidth(12, 120);
    }

    // ===================== LOGGING =====================
    private void AppendLog(string text, string kind = "info")
    {
        if (_logBox == null || _logBox.IsDisposed) return;
        var color = kind switch
        {
            "success" => UiTheme.Success,
            "error" => UiTheme.Danger,
            "warn" => UiTheme.Warning,
            "accent" => UiTheme.AccentHi,
            _ => UiTheme.TextSoft
        };
        var line = $"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}";
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionLength = 0;
        _logBox.SelectionColor = color;
        _logBox.AppendText(line);
        _logBox.SelectionColor = _logBox.ForeColor;
        _logBox.ScrollToCaret();
    }

    // ===================== NAVIGATION =====================
    private void Navigate(string page)
    {
        if (_simpleMode && (page == "presets" || page == "games"))
        {
            _simpleMode = false;
            _viewToggle.SetSelectedSilent(1);
            _modeValueLabel.Text = "Полный";
        }
        ApplyViewMode();

        _currentPage = page;
        _pageHome.Visible = page == "home";
        _pagePresets.Visible = page == "presets";
        _pageGames.Visible = page == "games";
        _pageDiagnostics.Visible = page == "diagnostics";
        _pageSettings.Visible = page == "settings";

        _navHome.Active = page == "home";
        _navPresets.Active = page == "presets";
        _navGames.Active = page == "games";
        _navDiagnostics.Active = page == "diagnostics";
        _navSettings.Active = page == "settings";

        _pageTitleLabel.Text = page switch
        {
            "presets" => "Пресеты и хосты",
            "games" => "Игры и YouTube",
            "diagnostics" => "Диагностика и логи",
            "settings" => "Настройки",
            _ => "Центр управления"
        };
    }

    private void SetSimpleMode(bool simple)
    {
        _simpleMode = simple;
        _modeValueLabel.Text = simple ? "Простой" : "Полный";
        if (simple && (_currentPage == "presets" || _currentPage == "games"))
            Navigate("home");
        else
            ApplyViewMode();
    }

    private void ApplyViewMode()
    {
        _navPresets.Visible = !_simpleMode;
        _navGames.Visible = !_simpleMode;
        _modeValueLabel.Text = _simpleMode ? "Простой" : "Полный";
        if (_simpleMode)
        {
            _navHome.Location = new Point(12, 126);
            _navDiagnostics.Location = new Point(12, 194);
            _navSettings.Location = new Point(12, 262);
        }
        else
        {
            _navHome.Location = new Point(12, 126);
            _navPresets.Location = new Point(12, 194);
            _navGames.Location = new Point(12, 262);
            _navDiagnostics.Location = new Point(12, 330);
            _navSettings.Location = new Point(12, 398);
        }
    }

    // ===================== WINDOW CHROME =====================
    private void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
        }
        else
        {
            MaximizedBounds = Screen.FromControl(this).WorkingArea;
            WindowState = FormWindowState.Maximized;
        }
        UpdateWindowRegion();
    }

    // ===================== HOME: SERVICES =====================
    private void UpdateQuickSelection(string key)
    {
        _quickYoutube.Selected = key == "youtube";
        _quickGames.Selected = key == "games";
        _quickAll.Selected = key == "all";
        _quickCustom.Selected = key == "custom";
    }

    private void UpdateQuickSelectionFromCards()
    {
        var selected = _serviceCards.Where(c => c.Selected).Select(c => c.Text).ToHashSet();
        var youtubeSet = new HashSet<string> { "YouTube", "Google", "Cloudflare" };
        var gamesSet = new HashSet<string> { "Discord", "Steam" };
        var allSet = _serviceCards.Select(c => c.Text).ToHashSet();
        string key;
        if (selected.SetEquals(youtubeSet)) key = "youtube";
        else if (selected.SetEquals(gamesSet)) key = "games";
        else if (selected.SetEquals(allSet)) key = "all";
        else key = "custom";
        UpdateQuickSelection(key);
    }

    private void ApplyQuickPreset(string key)
    {
        HashSet<string> set = key switch
        {
            "youtube" => new HashSet<string> { "YouTube", "Google", "Cloudflare" },
            "games" => new HashSet<string> { "Discord", "Steam" },
            "all" => _serviceCards.Select(c => c.Text).ToHashSet(),
            _ => new HashSet<string>()
        };
        if (key == "custom")
        {
            UpdateQuickSelection("custom");
            Navigate("presets");
            return;
        }
        foreach (var card in _serviceCards)
            card.Selected = set.Contains(card.Text);
        UpdateQuickSelection(key);
        var title = key switch { "youtube" => "YouTube", "games" => "Discord и игры", _ => "Всё сразу" };
        AppendLog($"Выбран набор сервисов: {title}.", "info");
    }

    private List<ServiceCard> SelectedServiceCards() => _serviceCards.Where(c => c.Selected).ToList();

    private string GetServiceUrl(string name) => _serviceUrls.TryGetValue(name, out var url) ? url : "https://www.google.com";

    private async Task CheckServicesAsync()
    {
        if (_autoPicking) return;
        var selected = SelectedServiceCards();
        if (selected.Count == 0)
        {
            AppendLog("Выберите хотя бы один сервис (клик по карточке).", "warn");
            return;
        }
        _btnCheckServices.Enabled = false;
        foreach (var c in selected) c.Status = ServiceStatus.Checking;
        AppendLog($"Проверка отклика: {string.Join(", ", selected.Select(c => c.Text))}…", "info");
        try
        {
            await Task.WhenAll(selected.Select(async c =>
            {
                var ok = await ZapretCore.ProbeAsync(GetServiceUrl(c.Text), 4500);
                c.Status = ok ? ServiceStatus.Available : ServiceStatus.Unavailable;
            }));
            var okCount = selected.Count(c => c.Status == ServiceStatus.Available);
            AppendLog($"Проверка отклика завершена: доступно {okCount} из {selected.Count}.", okCount > 0 ? "success" : "warn");
        }
        finally
        {
            _btnCheckServices.Enabled = true;
        }
    }

    // ===================== STATE REFRESH =====================
    private async Task TimerTickAsync()
    {
        UpdateUptime();
        _tickCounter++;
        if (_tickCounter % 3 == 0)
            await RefreshStateAsync();

        if (_settings.Watchdog && _bypassActive && !_autoPicking && !_watchdogBusy &&
            (DateTime.Now - _lastWatchdogCheck).TotalMinutes >= 15)
        {
            _lastWatchdogCheck = DateTime.Now;
            _watchdogBusy = true;
            try
            {
                var card = _serviceCards.FirstOrDefault(c => c.Selected) ?? _serviceCards[0];
                var ok = await ZapretCore.ProbeAsync(GetServiceUrl(card.Text), 6000);
                if (ok)
                {
                    AppendLog("Сторож: связь в норме.", "info");
                }
                else
                {
                    AppendLog($"Сторож: сервис {card.Text} не отвечает — запускаю автоподбор стратегии…", "warn");
                    await RunAutoPickAsync();
                }
            }
            finally { _watchdogBusy = false; }
        }
    }

    private void UpdateUptime()
    {
        if (_bypassActive && _bypassSince.HasValue)
        {
            var d = DateTime.Now - _bypassSince.Value;
            if (d < TimeSpan.Zero) d = TimeSpan.Zero;
            _hero.Uptime = d.TotalHours >= 1
                ? $"{(int)d.TotalHours}ч {d.Minutes:00}м {d.Seconds:00}с"
                : (d.TotalMinutes >= 1 ? $"{d.Minutes}м {d.Seconds:00}с" : $"{d.Seconds}с");
        }
        else
        {
            _hero.Uptime = "—";
        }
    }

    private async Task RefreshStateAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var data = await Task.Run(() =>
            {
                var svcState = ZapretCore.GetServiceState("zapret");
                var proc = ZapretCore.CountProcess("winws2") > 0 || ZapretCore.CountProcess("winws") > 0;
                var start = proc ? ZapretCore.GetWinwsStartTime() : null;
                var installed = ZapretCore.GetInstalledStrategy("");
                var autoStart = ZapretCore.IsAutoStartEnabled();
                return (svcState, proc, start, installed, autoStart);
            });

            var active = data.proc || data.svcState == "RUNNING";
            if (active)
            {
                if (!_bypassActive)
                {
                    _bypassSince = data.start ?? DateTime.Now;
                    if (_bypassSince < DateTime.Now.AddDays(-30)) _bypassSince = DateTime.Now;
                }
            }
            else
            {
                _bypassSince = null;
            }
            _bypassActive = active;
            _hero.Active = active;
            UpdateUptime();

            _svcValueLabel.Text = active ? "●  Активна" : "●  Не активна";
            _svcValueLabel.ForeColor = active ? UiTheme.Success : UiTheme.Muted;
            _navHome.BadgeText = active ? "ON" : null;
            _navHome.Invalidate();

            UpdateAutostartUi(data.autoStart);

            var stateRu = data.svcState switch
            {
                "RUNNING" => "работает",
                "STOPPED" => "остановлена",
                "STOP_PENDING" => "останавливается",
                "START_PENDING" => "запускается",
                "PAUSED" => "приостановлена",
                _ => "не установлена"
            };
            _svcStatusLine1.Text = $"Служба zapret: {stateRu}";
            _svcStatusLine1.ForeColor = data.svcState == "RUNNING" ? UiTheme.Success : UiTheme.Text;
            _svcStatusLine2.Text = string.IsNullOrEmpty(data.installed)
                ? "Стратегия службы: —"
                : $"Стратегия службы: {data.installed}";
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void UpdateAutostartUi(bool enabled)
    {
        var prev = _suppressEvents;
        _suppressEvents = true;
        try
        {
            _autoStartToggle.Checked = enabled;
        }
        finally { _suppressEvents = prev; }

        _autostartPill.FillColor = enabled ? Color.FromArgb(39, 29, 68) : Color.FromArgb(22, 20, 32);
        _autostartPill.BorderColor = enabled ? Color.FromArgb(110, 84, 190) : UiTheme.Border;
        _autostartPill.TextColor = enabled ? UiTheme.AccentHi : UiTheme.Muted;
        _autostartPill.DotColor = enabled ? UiTheme.Accent : UiTheme.Dim;
        _autostartPill.FitWidth(12, 120);
        _autostartPill.Invalidate();
    }

    // ===================== STRATEGIES & BYPASS =====================
    private void SelectStrategy(string filename, bool log)
    {
        if (_strategies.Count == 0) return;
        var info = _strategies.FirstOrDefault(s => s.FileName.Equals(filename, StringComparison.OrdinalIgnoreCase));
        if (info == null) return;

        if (!_settings.SelectedStrategy.Equals(info.FileName, StringComparison.OrdinalIgnoreCase))
        {
            _settings.SelectedStrategy = info.FileName;
            ZapretCore.SaveSettings(_settings);
        }
        foreach (var kv in _strategyCards)
            kv.Value.Selected = kv.Key.Equals(info.FileName, StringComparison.OrdinalIgnoreCase);
        _strategyNameLabel.Text = "Zapret V1 UI " + info.DisplayName;
        if (log)
            AppendLog($"Выбрана стратегия: {info.FileName}", "info");
    }

    private bool StartStrategyBat(string filename)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c call \"{filename}\"",
                WorkingDirectory = _zapretDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            var proc = Process.Start(psi);
            try { proc?.StandardInput.Close(); } catch { }
            return true;
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка запуска {filename}: {ex.Message}", "error");
            return false;
        }
    }

    private async Task StartSelectedStrategyAsync()
    {
        await StartStrategyAsync(_settings.SelectedStrategy);
    }

    private async Task StartStrategyAsync(string filename)
    {
        if (_autoPicking)
        {
            AppendLog("Идёт автоподбор — дождитесь завершения или остановите его.", "warn");
            return;
        }
        if (string.IsNullOrEmpty(_zapretDir))
        {
            AppendLog("Папка zapret_files не найдена.", "error");
            return;
        }
        SelectStrategy(filename, false);

        var svcState = await Task.Run(() => ZapretCore.GetServiceState("zapret"));
        if (svcState == "RUNNING")
        {
            AppendLog("Останавливаю службу zapret перед ручным запуском стратегии…", "warn");
            await Task.Run(() => ZapretCore.Run("sc.exe", "stop zapret", 10000));
            for (var i = 0; i < 12; i++)
            {
                if (await Task.Run(() => ZapretCore.GetServiceState("zapret")) != "RUNNING") break;
                await Task.Delay(350);
            }
        }

        AppendLog($"Запуск стратегии: {filename}…", "info");
        ZapretCore.KillWinws();
        await Task.Delay(200);
        if (!StartStrategyBat(filename)) return;

        var running = false;
        for (var i = 0; i < 25; i++)
        {
            await Task.Delay(200);
            if (ZapretCore.CountProcess("winws2") > 0 || ZapretCore.CountProcess("winws") > 0) { running = true; break; }
        }
        if (running)
            AppendLog($"Запущена стратегия: {filename}", "success");
        else
            AppendLog($"Стратегия {filename} не запустилась (winws2 не найден). Откройте «Диагностика и логи».", "error");

        await RefreshStateAsync();
    }

    private async Task ToggleBypassAsync()
    {
        if (_autoPicking)
        {
            AppendLog("Идёт автоподбор — дождитесь завершения или остановите его.", "warn");
            return;
        }
        if (_bypassActive)
            await StopBypassInternalAsync(true, true);
        else
            await StartSelectedStrategyAsync();
    }

    private async Task StopBypassInternalAsync(bool deleteWinDivert, bool refresh)
    {
        AppendLog("Остановка обхода…", "info");
        await Task.Run(() =>
        {
            var st = ZapretCore.GetServiceState("zapret");
            if (!string.IsNullOrEmpty(st))
            {
                ZapretCore.Run("sc.exe", "stop zapret", 10000);
                for (var i = 0; i < 12; i++)
                {
                    var s = ZapretCore.GetServiceState("zapret");
                    if (s is "STOPPED" or "") break;
                    Thread.Sleep(350);
                }
            }
            ZapretCore.KillWinws();
            ZapretCore.Run("sc.exe", "stop WinDivert", 5000);
            if (deleteWinDivert) ZapretCore.Run("sc.exe", "delete WinDivert", 5000);
            ZapretCore.Run("sc.exe", "stop WinDivert14", 5000);
            if (deleteWinDivert) ZapretCore.Run("sc.exe", "delete WinDivert14", 5000);
        });
        if (refresh)
        {
            await RefreshStateAsync();
            AppendLog("Обход остановлен.", "success");
        }
    }

    private async Task ClearStuckAsync()
    {
        if (_autoPicking)
        {
            CancelAutoPick();
            await Task.Delay(300);
        }
        AppendLog("Очистка зависших процессов и служб WinDivert…", "info");
        await Task.Run(() =>
        {
            ZapretCore.KillWinws();
            var st = ZapretCore.GetServiceState("WinDivert");
            if (st is "RUNNING" or "STOP_PENDING") ZapretCore.Run("sc.exe", "stop WinDivert", 6000);
            ZapretCore.Run("sc.exe", "delete WinDivert", 6000);
            ZapretCore.Run("sc.exe", "stop WinDivert14", 6000);
            ZapretCore.Run("sc.exe", "delete WinDivert14", 6000);
            if (ZapretCore.GetServiceState("zapret") == "STOP_PENDING")
                ZapretCore.Run("sc.exe", "stop zapret", 6000);
        });
        await RefreshStateAsync();
        AppendLog("Зависшие процессы winws/winws2 остановлены, службы WinDivert очищены.", "success");
    }

    // ===================== AUTO PICK =====================
    private void CancelAutoPick()
    {
        if (_autoPicking)
        {
            AppendLog("Остановка автоподбора…", "warn");
            _autoPickCts?.Cancel();
            _btnAutoPick.Enabled = false;
        }
    }

    private void UpdateStrategyResult(string filename, bool? ok, string text)
    {
        if (_strategyCards.TryGetValue(filename, out var card))
        {
            card.Result = text;
            card.ResultOk = ok;
            card.Invalidate();
        }
    }

    private async Task RunAutoPickAsync()
    {
        if (_autoPicking) return;
        if (string.IsNullOrEmpty(_zapretDir))
        {
            AppendLog("Папка zapret_files не найдена.", "error");
            return;
        }
        var selected = SelectedServiceCards();
        if (selected.Count == 0)
        {
            AppendLog("Выберите хотя бы один сервис для автоподбора (клик по карточкам).", "warn");
            return;
        }
        if (_strategies.Count == 0)
        {
            AppendLog("Стратегии general*.bat не найдены.", "error");
            return;
        }

        _autoPicking = true;
        _autoPickCts = new CancellationTokenSource();
        var ct = _autoPickCts.Token;
        _suppressEvents = true;
        _btnAutoPick.Text = "Остановить подбор";
        _btnAutoPick.IconGlyph = null;
        _btnAutoPick.Variant = ButtonVariant.Danger;
        _btnAutoPick.Enabled = true;
        _btnAutoPick.Invalidate();
        _btnChangeStrategy.Enabled = false;
        _autoProgress.Visible = true;
        _autoProgress.Value = 0;
        _suppressEvents = false;

        foreach (var card in _strategyCards.Values)
        {
            card.Result = "";
            card.ResultOk = null;
            card.Invalidate();
        }
        foreach (var c in _serviceCards) c.Status = ServiceStatus.Unknown;

        AppendLog("── Автоподбор лучшей стратегии ──", "accent");
        AppendLog($"Проверяемые сервисы: {string.Join(", ", selected.Select(c => c.Text))}", "info");

        var keepRunning = false;
        int need = Math.Max(1, (selected.Count + 1) / 2);
        try
        {
            await StopBypassInternalAsync(false, false);

            var results = new List<(StrategyInfo Info, int Ok)>();
            var total = _strategies.Count;
            var completed = 0;

            foreach (var strat in _strategies)
            {
                if (ct.IsCancellationRequested) break;
                completed++;
                _btnAutoPick.Text = $"Остановить ({completed}/{total})";
                _btnAutoPick.Invalidate();
                AppendLog($"[{completed}/{total}] Проверяю: {strat.FileName}…", "info");
                UpdateStrategyResult(strat.FileName, null, "Проверка");

                ZapretCore.KillWinws();
                await Task.Delay(150, ct);

                var launched = await Task.Run(() => StartStrategyBat(strat.FileName));
                if (!launched)
                {
                    UpdateStrategyResult(strat.FileName, false, "Ошибка");
                    continue;
                }

                var running = false;
                for (var i = 0; i < 20; i++)
                {
                    if (ct.IsCancellationRequested) break;
                    if (ZapretCore.CountProcess("winws2") > 0 || ZapretCore.CountProcess("winws") > 0) { running = true; break; }
                    await Task.Delay(200, ct);
                }
                if (ct.IsCancellationRequested) break;
                if (!running)
                {
                    AppendLog("  winws2 не запустился", "error");
                    UpdateStrategyResult(strat.FileName, false, "Ошибка");
                    ZapretCore.KillWinws();
                    continue;
                }

                await Task.Delay(750, ct);
                var okCount = 0;
                await Task.WhenAll(selected.Select(async c =>
                {
                    var ok = await ZapretCore.ProbeAsync(GetServiceUrl(c.Text), 4500, ct);
                    if (ok) Interlocked.Increment(ref okCount);
                }));
                if (ct.IsCancellationRequested) break;

                var works = okCount >= need;
                results.Add((strat, okCount));
                UpdateStrategyResult(strat.FileName, works, works ? "Работает" : "Ошибка");
                AppendLog($"  → {(works ? "✓ РАБОТАЕТ" : "✗ не работает")} ({okCount}/{selected.Count})", works ? "success" : "error");

                ZapretCore.KillWinws();
                await Task.Delay(250, ct);
                _autoProgress.Value = (int)(completed * 100.0 / total);
            }

            if (ct.IsCancellationRequested)
            {
                AppendLog("Автоподбор отменён.", "warn");
            }
            else
            {
                var best = results.Where(r => r.Ok >= need).OrderByDescending(r => r.Ok).FirstOrDefault();
                if (best.Info != null)
                {
                    SelectStrategy(best.Info.FileName, false);
                    AppendLog($"Лучшая стратегия: {best.Info.FileName} ({best.Ok}/{selected.Count} сервисов). Запускаю…", "success");
                    ZapretCore.KillWinws();
                    await Task.Delay(250);
                    StartStrategyBat(best.Info.FileName);
                    for (var i = 0; i < 20; i++)
                    {
                        await Task.Delay(200);
                        if (ZapretCore.CountProcess("winws2") > 0 || ZapretCore.CountProcess("winws") > 0)
                        {
                            keepRunning = true;
                            break;
                        }
                    }
                    if (keepRunning) AppendLog("Обход запущен на выбранной стратегии.", "success");
                    else AppendLog("Не удалось запустить выбранную стратегию.", "error");
                }
                else
                {
                    AppendLog("Ни одна стратегия не прошла проверку. Проверьте подключение и диагностику.", "error");
                }
            }
        }
        catch (OperationCanceledException)
        {
            AppendLog("Автоподбор остановлен.", "warn");
        }
        catch (Exception ex)
        {
            AppendLog("Ошибка автоподбора: " + ex.Message, "error");
        }
        finally
        {
            if (!keepRunning) ZapretCore.KillWinws();
            _autoPicking = false;
            _btnAutoPick.Text = "Подобрать автоматически";
            _btnAutoPick.IconGlyph = "\uE945";
            _btnAutoPick.Variant = ButtonVariant.Primary;
            _btnAutoPick.Enabled = true;
            _btnAutoPick.Invalidate();
            _btnChangeStrategy.Enabled = true;
            _autoProgress.Visible = false;
            _autoProgress.Value = 0;
            _autoProgress.Invalidate();
            _autoPickCts?.Dispose();
            _autoPickCts = null;
            await RefreshStateAsync();
        }
    }

    // ===================== WATCHDOG =====================
    private void SetWatchdog(bool enabled)
    {
        if (_suppressEvents) return;
        if (_settings.Watchdog == enabled)
        {
            SyncWatchdogToggles(enabled);
            return;
        }
        _settings.Watchdog = enabled;
        ZapretCore.SaveSettings(_settings);
        SyncWatchdogToggles(enabled);
        UpdateWatchdogUi();
        _lastWatchdogCheck = DateTime.Now;
        AppendLog(enabled ? "Сторож соединения включён (проверка каждые 15 мин)." : "Сторож соединения выключен.", "info");
    }

    private void SyncWatchdogToggles(bool enabled)
    {
        var prev = _suppressEvents;
        _suppressEvents = true;
        _watchToggle.Checked = enabled;
        _watchdogSettingsToggle.Checked = enabled;
        _suppressEvents = prev;
    }

    private void UpdateWatchdogUi()
    {
        _watchSubtitle.Text = _settings.Watchdog
            ? "Сторож включён: проверка связи каждые 15 мин"
            : "Сторож выключен: автопроверка связи отключена";
        _watchSubtitle.ForeColor = _settings.Watchdog ? Color.FromArgb(188, 176, 226) : UiTheme.Muted;
    }

    // ===================== GAME FILTER =====================
    private void LoadGameFilterToUi()
    {
        var s = string.IsNullOrEmpty(_zapretDir) ? new GameFilterSettings() : ZapretCore.ReadGameFilter(_zapretDir);
        _gfSelectedMode = s.Mode;
        SelectGameFilterMode(s.Mode, false);
        _gfTcpBox.Text = s.TcpRange;
        _gfUdpBox.Text = s.UdpRange;
        _gfStatusLabel.Text = $"Сохранённый режим: {s.StatusText}. Изменения применятся после перезапуска обхода или службы.";
        _splitSubtitle.Text = "Game Filter: " + s.StatusText;
    }

    private void SelectGameFilterMode(string mode, bool updateStatus = true)
    {
        _gfSelectedMode = mode;
        _gfDisabled.Selected = mode == "disabled";
        _gfAll.Selected = mode == "all";
        _gfTcp.Selected = mode == "tcp";
        _gfUdp.Selected = mode == "udp";
        if (updateStatus)
        {
            var text = mode switch
            {
                "all" => "включено (TCP и UDP)",
                "tcp" => "включено (TCP)",
                "udp" => "включено (UDP)",
                _ => "выключено"
            };
            _gfStatusLabel.Text = $"Выбран режим: {text}. Нажмите «Сохранить», чтобы записать настройки.";
        }
    }

    private void SaveGameFilterFromUi()
    {
        if (string.IsNullOrEmpty(_zapretDir))
        {
            AppendLog("Папка zapret_files не найдена.", "error");
            return;
        }
        if (!ZapretCore.ValidateRange(_gfTcpBox.Text, out var tcp))
        {
            AppendLog("Некорректный диапазон TCP портов. Пример: 1024-65535 или 1024-1934,1936-65535", "error");
            return;
        }
        if (!ZapretCore.ValidateRange(_gfUdpBox.Text, out var udp))
        {
            AppendLog("Некорректный диапазон UDP портов. Пример: 1024-65535 или 1024-1934,1936-65535", "error");
            return;
        }
        var s = new GameFilterSettings { Mode = _gfSelectedMode, TcpRange = tcp, UdpRange = udp };
        ZapretCore.SaveGameFilter(_zapretDir, s);
        _gfTcpBox.Text = tcp;
        _gfUdpBox.Text = udp;
        _gfStatusLabel.Text = $"Сохранённый режим: {s.StatusText}. Изменения применятся после перезапуска обхода или службы.";
        _splitSubtitle.Text = "Game Filter: " + s.StatusText;
        AppendLog($"Game Filter сохранён: {s.StatusText}. Изменения применятся после перезапуска обхода или службы.", "success");
    }

    // ===================== YOUTUBE WS =====================
    private void UpdateYoutubeWsUi()
    {
        var mode = string.IsNullOrEmpty(_zapretDir) ? "ws-disorder" : ZapretCore.ReadYoutubeWs(_zapretDir);
        _wsDisabled.Selected = mode == "disabled";
        _wsDisorder.Selected = mode == "ws-disorder";
        _wsDisorder2.Selected = mode == "ws-disorder2";
        _wsFake.Selected = mode == "ws-fake";
        var title = ZapretCore.YoutubeWsModes.FirstOrDefault(m => m.Mode == mode).Title ?? mode;
        _wsStatusLabel.Text = $"Текущий режим: {title} ({mode}). Изменения применяются после перезапуска обхода или службы.\r\n" +
                              "Подсказка: начните с WS Disorder; если YouTube медленно открывается — попробуйте WS Disorder 2 или WS Fake.";
    }

    private void SelectYoutubeWsMode(string mode)
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        ZapretCore.SaveYoutubeWs(_zapretDir, mode);
        UpdateYoutubeWsUi();
        var title = ZapretCore.YoutubeWsModes.FirstOrDefault(m => m.Mode == mode).Title ?? mode;
        AppendLog($"YouTube WS: {title} ({mode}). Изменения применятся после перезапуска обхода или службы.", "success");
    }

    // ===================== IPSET / HOSTS / LISTS =====================
    private void RefreshIpSetUi()
    {
        var status = string.IsNullOrEmpty(_zapretDir) ? "any" : ZapretCore.GetIpSetStatus(_zapretDir);
        _ipsetLoaded.Selected = status == "loaded";
        _ipsetNone.Selected = status == "none";
        _ipsetAny.Selected = status == "any";
        if (string.IsNullOrEmpty(_zapretDir))
        {
            _ipsetStatusLabel.Text = "Папка zapret_files не найдена.";
            return;
        }
        var lines = 0;
        try
        {
            var p = ZapretCore.IpSetPath(_zapretDir);
            if (File.Exists(p)) lines = File.ReadAllLines(p).Length;
        }
        catch { }
        var text = status switch { "loaded" => "Загружен", "none" => "Выключен", _ => "Любой IP" };
        _ipsetStatusLabel.Text = $"Текущий режим: {text}. Файл lists\\ipset-all.txt: {lines} строк. Переключение режима применяется после перезапуска обхода или службы.";
    }

    private void SwitchIpSetMode(string mode)
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        var (ok, message) = ZapretCore.SwitchIpSet(_zapretDir, mode);
        AppendLog(message, ok ? "success" : "error");
        RefreshIpSetUi();
    }

    private async Task UpdateIpsetAsync()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        _btnUpdateIpset.Enabled = false;
        AppendLog("Обновление списка IPSet…", "info");
        try
        {
            var (ok, message) = await ZapretCore.UpdateIpSetAsync(_zapretDir);
            AppendLog(message + (ok ? ". Режим IPSet: Загружен." : ""), ok ? "success" : "error");
            RefreshIpSetUi();
        }
        finally { _btnUpdateIpset.Enabled = true; }
    }

    private async Task UpdateHostsAsync()
    {
        _btnUpdateHosts.Enabled = false;
        AppendLog("Обновление файла hosts…", "info");
        try
        {
            var (ok, needsUpdate, message) = await ZapretCore.UpdateHostsAsync();
            AppendLog(message, ok ? (needsUpdate ? "warn" : "success") : "error");
            if (ok && needsUpdate)
            {
                var temp = Path.Combine(Path.GetTempPath(), "zapret_hosts.txt");
                try { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{temp}\"") { UseShellExecute = true }); } catch { }
                try
                {
                    var hp = Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{hp}\"") { UseShellExecute = true });
                }
                catch { }
            }
        }
        finally { _btnUpdateHosts.Enabled = true; }
    }

    private void EditUserLists()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        ZapretCore.EnsureUserLists(_zapretDir);
        var lists = Path.Combine(_zapretDir, "lists");
        foreach (var f in ZapretCore.UserListFiles)
        {
            var path = Path.Combine(lists, f);
            if (!File.Exists(path)) continue;
            try { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true }); } catch { }
        }
        AppendLog("Открыты пользовательские списки: list-general-user.txt, list-exclude-user.txt, ipset-exclude-user.txt.", "info");
    }

    // ===================== FAKES =====================
    private void RefreshFakesUi()
    {
        if (string.IsNullOrEmpty(_zapretDir))
        {
            _fakesStatusLabel.Text = "Папка zapret_files не найдена.";
            return;
        }
        var discord = ZapretCore.GetActiveFakeName(_zapretDir, ZapretCore.DiscordActiveFile);
        var game = ZapretCore.GetActiveFakeName(_zapretDir, ZapretCore.GameActiveFile);
        _fakesStatusLabel.Text = $"Discord UDP: {discord}   ·   GameFilter UDP: {game}";
    }

    private void OpenFakesDialog()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        using var dlg = new FakesDialog(_zapretDir, (msg, kind) => AppendLog(msg, kind));
        dlg.ShowDialog(this);
        RefreshFakesUi();
    }

    // ===================== FOLDER / SERVICE.BAT =====================
    private void OpenZapretFolder()
    {
        if (string.IsNullOrEmpty(_zapretDir) || !Directory.Exists(_zapretDir))
        {
            AppendLog("Папка Zapret не найдена.", "error");
            return;
        }
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_zapretDir}\"") { UseShellExecute = true }); }
        catch (Exception ex) { AppendLog("Не удалось открыть папку: " + ex.Message, "error"); }
    }

    private void OpenServiceBat()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        var bat = Path.Combine(_zapretDir, "service.bat");
        if (!File.Exists(bat))
        {
            AppendLog("Файл service.bat не найден в папке Zapret.", "error");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/k call service.bat",
                WorkingDirectory = _zapretDir,
                UseShellExecute = true
            });
            AppendLog("Открыт консольный менеджер service.bat.", "info");
        }
        catch (Exception ex)
        {
            AppendLog("Не удалось запустить service.bat: " + ex.Message, "error");
        }
    }

    // ===================== SERVICE MANAGEMENT =====================
    private async Task InstallServiceAsync()
    {
        if (_autoPicking)
        {
            AppendLog("Идёт автоподбор — дождитесь завершения.", "warn");
            return;
        }
        if (string.IsNullOrEmpty(_zapretDir)) return;
        var file = _settings.SelectedStrategy;
        if (MessageBox.Show(
                $"Установить стратегию «{file}» как службу Windows «zapret»?\n\nСлужба будет запускаться автоматически при старте системы, а текущая служба (если есть) будет переустановлена.",
                "Установка службы", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        if (!ZapretCore.BuildServiceArgs(_zapretDir, file, out var args, out var error))
        {
            AppendLog(error, "error");
            return;
        }

        AppendLog($"Установка службы: {file}…", "info");
        var (ok, message) = await Task.Run(() =>
        {
            ZapretCore.KillWinws();
            ZapretCore.Run("netsh.exe", "interface tcp set global timestamps=enabled", 10000);
            ZapretCore.Run("sc.exe", "stop zapret", 8000);
            ZapretCore.Run("sc.exe", "delete zapret", 8000);
            Thread.Sleep(500);

            var binPath = Path.Combine(_zapretDir, "bin");
            var exePath = Path.Combine(binPath, "winws2.exe");
            if (!File.Exists(exePath))
                return (false, "Не найден bin\\winws2.exe — проверьте сборку/файлы Zapret.");
            var argsEscaped = args.Replace("\"", "\\\"");
            var createArgs = $"create zapret binPath= \"\\\"{exePath}\\\" {argsEscaped}\" DisplayName= \"zapret\" start= auto";
            var (c1, o1) = ZapretCore.Run("sc.exe", createArgs, 20000);
            if (c1 != 0)
                return (false, "sc create завершился с ошибкой: " + o1.Trim());
            ZapretCore.Run("sc.exe", "description zapret \"Zapret DPI bypass software\"", 10000);
            var (c2, o2) = ZapretCore.Run("sc.exe", "start zapret", 20000);
            try
            {
                using var rk = Registry.LocalMachine.OpenSubKey(@"System\CurrentControlSet\Services\zapret", true);
                rk?.SetValue("zapret-discord-youtube", Path.GetFileNameWithoutExtension(file));
            }
            catch (Exception ex)
            {
                return (false, "Служба создана, но не удалось записать стратегию в реестр: " + ex.Message);
            }
            var cu = ZapretCore.CheckUpdatesPath(_zapretDir);
            if (!File.Exists(cu)) File.WriteAllText(cu, "ENABLED");
            if (c2 != 0)
                return (false, "Служба создана, но не запустилась: " + o2.Trim());
            return (true, "Служба «zapret» установлена и запущена.");
        });

        AppendLog(message, ok ? "success" : "error");
        await Task.Delay(800);
        await RefreshStateAsync();
    }

    private async Task StopServiceAsync()
    {
        AppendLog("Остановка службы zapret…", "info");
        var state = await Task.Run(() =>
        {
            var st = ZapretCore.GetServiceState("zapret");
            if (string.IsNullOrEmpty(st)) return "Служба zapret не установлена.";
            ZapretCore.Run("sc.exe", "stop zapret", 10000);
            for (var i = 0; i < 12; i++)
            {
                if (ZapretCore.GetServiceState("zapret") is "STOPPED" or "") break;
                Thread.Sleep(350);
            }
            ZapretCore.KillWinws();
            return "Служба zapret остановлена.";
        });
        AppendLog(state, "success");
        await RefreshStateAsync();
    }

    private async Task RemoveServiceAsync()
    {
        if (MessageBox.Show("Остановить Zapret и удалить службу вместе с процессами обхода?",
                "Удаление службы", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        AppendLog("Удаление службы…", "info");
        await Task.Run(() =>
        {
            ZapretCore.Run("sc.exe", "stop zapret", 10000);
            ZapretCore.Run("sc.exe", "delete zapret", 10000);
            ZapretCore.KillWinws();
            ZapretCore.Run("sc.exe", "stop WinDivert", 6000);
            ZapretCore.Run("sc.exe", "delete WinDivert", 6000);
            ZapretCore.Run("sc.exe", "stop WinDivert14", 6000);
            ZapretCore.Run("sc.exe", "delete WinDivert14", 6000);
        });
        await Task.Delay(500);
        await RefreshStateAsync();
        AppendLog("Служба удалена. Обход остановлен.", "success");
    }

    // ===================== AUTOSTART / AUTO UPDATE =====================
    private static string XmlEscape(string s) => SecurityElement.Escape(s) ?? s;

    private async Task ToggleAutoStartAsync(bool? desired = null)
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        var current = await Task.Run(() => ZapretCore.IsAutoStartEnabled());
        var target = desired ?? !current;
        if (desired.HasValue && desired.Value == current)
        {
            UpdateAutostartUi(current);
            return;
        }

        if (target)
        {
            var strat = _settings.SelectedStrategy;
            var tempXml = Path.Combine(Path.GetTempPath(), "zapret_manager_task.xml");
            var userId = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            var args = $"/c cd /d \"{_zapretDir}\" && call \"{strat}\"";
            var xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo><Description>Zapret V1 UI autostart ({XmlEscape(strat)})</Description></RegistrationInfo>
  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{XmlEscape(userId)}</UserId></LogonTrigger></Triggers>
  <Principals><Principal id=""Author""><UserId>{XmlEscape(userId)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Enabled>true</Enabled>
  </Settings>
  <Actions Context=""Author""><Exec><Command>cmd.exe</Command><Arguments>{XmlEscape(args)}</Arguments></Exec></Actions>
</Task>";
            try
            {
                File.WriteAllText(tempXml, xml, Encoding.Unicode);
                var (code, output) = await ZapretCore.RunAsync("schtasks.exe", $"/Create /TN \"{ZapretCore.AutoStartTask}\" /XML \"{tempXml}\" /F", 15000);
                try { File.Delete(tempXml); } catch { }
                if (code == 0)
                    AppendLog($"Автозапуск включён: стратегия {strat} будет запускаться при входе в Windows.", "success");
                else
                    AppendLog("Не удалось включить автозапуск: " + output.Trim(), "error");
            }
            catch (Exception ex)
            {
                AppendLog("Ошибка автозапуска: " + ex.Message, "error");
            }
        }
        else
        {
            var (code, output) = await ZapretCore.RunAsync("schtasks.exe", $"/Delete /TN \"{ZapretCore.AutoStartTask}\" /F", 15000);
            if (code == 0) AppendLog("Автозапуск выключен.", "success");
            else AppendLog("Не удалось выключить автозапуск: " + output.Trim(), "error");
        }

        var nowEnabled = await Task.Run(() => ZapretCore.IsAutoStartEnabled());
        UpdateAutostartUi(nowEnabled);
    }

    private void LoadAutoUpdateUi()
    {
        var enabled = !string.IsNullOrEmpty(_zapretDir) && File.Exists(ZapretCore.CheckUpdatesPath(_zapretDir));
        var prev = _suppressEvents;
        _suppressEvents = true;
        _autoUpdateToggle.Checked = enabled;
        _suppressEvents = prev;
    }

    private void SetAutoUpdate(bool enabled)
    {
        if (_suppressEvents || string.IsNullOrEmpty(_zapretDir)) return;
        try
        {
            var path = ZapretCore.CheckUpdatesPath(_zapretDir);
            if (enabled)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "ENABLED");
                AppendLog("Проверка обновлений при запуске включена.", "success");
            }
            else
            {
                if (File.Exists(path)) File.Delete(path);
                AppendLog("Проверка обновлений при запуске выключена.", "info");
            }
        }
        catch (Exception ex)
        {
            AppendLog("Ошибка изменения настройки обновлений: " + ex.Message, "error");
        }
    }

    // ===================== DIAGNOSTICS =====================
    private static readonly string[] ConflictServiceNames = { "GoodbyeDPI", "discordfix_zapret", "winws1", "winws2", "Killer", "KillerNetworkService" };

    private static readonly (string Label, bool IsError)[] DiagSummaries =
    {
        ("Права администратора", true),
        ("Файлы Zapret и драйвер WinDivert", true),
        ("Base Filtering Engine (BFE)", true),
        ("Системный прокси", false),
        ("TCP timestamps", false),
        ("AdGuard", false),
        ("Killer и конфликтующие службы", false),
        ("Сетевые фильтры и VPN-службы", false),
        ("Путь установки (кириллица / OneDrive)", false),
        ("Пользовательские списки", false)
    };

    private async Task RunDiagnosticsAsync(bool logToPanel)
    {
        if (string.IsNullOrEmpty(_zapretDir))
        {
            AppendLog("Папка zapret_files не найдена — диагностика невозможна.", "error");
            return;
        }
        if (logToPanel) AppendLog("── Диагностика системы ──", "accent");

        var results = await Task.Run(() =>
        {
            var list = new List<(DiagState State, string Detail)>();

            // 0 admin
            list.Add(ZapretCore.IsAdmin() ? (DiagState.Ok, "да") : (DiagState.Warn, "нет прав администратора"));

            // 1 files
            var bin = Path.Combine(_zapretDir, "bin");
            var exe = Path.Combine(bin, "winws2.exe");
            var sys = Path.Combine(bin, "WinDivert64.sys");
            var filesOk = Directory.Exists(bin) && File.Exists(exe) && File.Exists(sys);
            list.Add(filesOk ? (DiagState.Ok, "в порядке") : (DiagState.Error, "нет файлов"));

            // 2 BFE
            var bfe = ZapretCore.GetServiceState("BFE");
            list.Add(bfe == "RUNNING" ? (DiagState.Ok, "работает") : (DiagState.Error, "не запущена"));

            // 3 proxy
            var proxyEnabled = false;
            var proxyServer = "";
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
                if (key?.GetValue("ProxyEnable") is int pe && pe == 1)
                {
                    proxyEnabled = true;
                    proxyServer = key.GetValue("ProxyServer") as string ?? "";
                }
            }
            catch { }
            list.Add(proxyEnabled
                ? (DiagState.Warn, "включён" + (string.IsNullOrWhiteSpace(proxyServer) ? "" : " " + proxyServer))
                : (DiagState.Ok, "выключен"));

            // 4 TCP timestamps (try to enable automatically like service.bat diagnostics)
            var ts = ZapretCore.Run("netsh.exe", "interface tcp show global", 8000).Output;
            var tsEnabled = Regex.IsMatch(ts, @"timestamps[^\r\n]*enabled", RegexOptions.IgnoreCase);
            var tsFixed = false;
            if (!tsEnabled)
            {
                ZapretCore.Run("netsh.exe", "interface tcp set global timestamps=enabled", 8000);
                var ts2 = ZapretCore.Run("netsh.exe", "interface tcp show global", 8000).Output;
                tsEnabled = Regex.IsMatch(ts2, @"timestamps[^\r\n]*enabled", RegexOptions.IgnoreCase);
                tsFixed = tsEnabled;
            }
            list.Add(tsEnabled ? (DiagState.Ok, tsFixed ? "включены (исправлено)" : "включены") : (DiagState.Warn, "выключены"));

            // 5 AdGuard
            var adguard = ZapretCore.CountProcess("AdguardSvc") > 0 || ZapretCore.CountProcess("Adguard") > 0;
            list.Add(adguard ? (DiagState.Warn, "обнаружен") : (DiagState.Ok, "не обнаружен"));

            // 6 Killer & conflicts
            var services = ZapretCore.QueryServiceNames();
            var conflicts = services.Where(n => ConflictServiceNames.Any(c => n.Equals(c, StringComparison.OrdinalIgnoreCase))).ToList();
            list.Add(conflicts.Any()
                ? (DiagState.Warn, conflicts.Count > 2 ? $"найдено: {conflicts.Count}" : "найдено: " + string.Join(", ", conflicts))
                : (DiagState.Ok, "не обнаружены"));

            // 7 network filters / VPN
            var netfilters = services.Where(n =>
                n.Contains("SmartByte", StringComparison.OrdinalIgnoreCase) ||
                n.Contains("TracSrvWrapper", StringComparison.OrdinalIgnoreCase) ||
                n.Contains("EPWD", StringComparison.OrdinalIgnoreCase) ||
                n.Contains("VPN HappService", StringComparison.OrdinalIgnoreCase) ||
                (n.Contains("Intel", StringComparison.OrdinalIgnoreCase) && n.Contains("Connectivity", StringComparison.OrdinalIgnoreCase) && n.Contains("Network", StringComparison.OrdinalIgnoreCase))
            ).ToList();
            list.Add(netfilters.Any()
                ? (DiagState.Warn, "найдено: " + string.Join(", ", netfilters.Take(2)))
                : (DiagState.Ok, "не обнаружены"));

            // 8 path
            var nonAscii = Regex.IsMatch(_zapretDir, @"[^\x00-\x7F]");
            var oneDrive = _zapretDir.Contains("OneDrive", StringComparison.OrdinalIgnoreCase);
            if (nonAscii || oneDrive)
                list.Add((DiagState.Warn, nonAscii && oneDrive ? "кириллица + OneDrive" : (nonAscii ? "есть кириллица" : "путь в OneDrive")));
            else
                list.Add((DiagState.Ok, "корректный"));

            // 9 user lists
            var listsDir = Path.Combine(_zapretDir, "lists");
            var missing = ZapretCore.UserListFiles.Where(f => !File.Exists(Path.Combine(listsDir, f))).ToList();
            if (missing.Any())
            {
                ZapretCore.EnsureUserLists(_zapretDir);
                list.Add((DiagState.Warn, "созданы отсутствующие"));
            }
            else list.Add((DiagState.Ok, "на месте"));

            return list;
        });

        for (var i = 0; i < _diagRows.Length && i < results.Count; i++)
        {
            var row = _diagRows[i];
            row.State = results[i].State;
            row.Detail = results[i].Detail;
            row.Invalidate();
            if (logToPanel)
            {
                var prefix = results[i].State switch { DiagState.Ok => "[OK]", DiagState.Warn => "[!]", DiagState.Error => "[X]", _ => "[i]" };
                var kind = results[i].State switch { DiagState.Ok => "success", DiagState.Warn => "warn", DiagState.Error => "error", _ => "info" };
                AppendLog($"{prefix} {row.Text}: {results[i].Detail}", kind);
            }
        }
        if (logToPanel) AppendLog("Диагностика завершена.", "info");
    }

    private async Task FixConflictsAsync()
    {
        var services = await Task.Run(() =>
        {
            var names = ZapretCore.QueryServiceNames();
            return names.Where(n => ConflictServiceNames.Any(c => n.Equals(c, StringComparison.OrdinalIgnoreCase))).ToList();
        });
        if (services.Count == 0)
        {
            AppendLog("Конфликтующие службы не найдены.", "success");
            return;
        }
        if (MessageBox.Show($"Удалить конфликтующие службы: {string.Join(", ", services)}?",
                "Конфликты служб", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        await Task.Run(() =>
        {
            foreach (var s in services)
            {
                ZapretCore.Run("sc.exe", $"stop \"{s}\"", 8000);
                ZapretCore.Run("sc.exe", $"delete \"{s}\"", 8000);
            }
        });
        AppendLog("Конфликтующие службы удалены: " + string.Join(", ", services), "success");
        await RunDiagnosticsAsync(false);
    }

    private void RunTests()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        var script = Path.Combine(_zapretDir, "utils", "test zapret.ps1");
        if (!File.Exists(script))
        {
            AppendLog("Не найден utils\\test zapret.ps1.", "error");
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\"",
                WorkingDirectory = _zapretDir,
                UseShellExecute = true
            });
            AppendLog("Тесты Zapret запущены в отдельном окне PowerShell.", "info");
        }
        catch (Exception ex)
        {
            AppendLog("Не удалось запустить тесты: " + ex.Message, "error");
        }
    }

    private async Task CheckUpdatesAsync()
    {
        if (string.IsNullOrEmpty(_zapretDir)) return;
        AppendLog("Проверка обновлений Zapret…", "info");
        var (ok, local, remote, message) = await ZapretCore.CheckUpdatesAsync(_zapretDir);
        if (ok)
        {
            var same = string.Equals(local.Trim(), remote, StringComparison.OrdinalIgnoreCase);
            AppendLog(message, same ? "success" : "accent");
            if (!same)
            {
                try { Process.Start(new ProcessStartInfo(ZapretCore.ReleaseLatestUrl) { UseShellExecute = true }); } catch { }
            }
        }
        else
        {
            AppendLog(message, "error");
        }
    }
}
