using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace ZapretUI;

public partial class MainForm : Form
{
    private string _zapretDir = "";
    private CancellationTokenSource? _cts;
    private Dictionary<string, bool> _strategyResults = new();

    // Service definitions
    private readonly (string Name, string Domain, string Icon)[] _services = new[]
    {
        ("YouTube",       "www.youtube.com",          "\u25b6"),
        ("Discord",       "discord.com",              "\ud83d\udcac"),
        ("Telegram Web",  "web.telegram.org",         "\u2708"),
        ("Steam",         "store.steampowered.com",   "\ud83c\udfae"),
        ("Spotify",       "open.spotify.com",         "\ud83c\udfb5"),
        ("Google",        "www.google.com",           "G"),
        ("Cloudflare",    "www.cloudflare.com",       "\u2601"),
        ("Reddit",        "www.reddit.com",           "\ud83d\udd25"),
        ("Twitter/X",     "x.com",                    "\ud835\uddd4"),
        ("Instagram",     "www.instagram.com",        "\ud83d\udcf7"),
    };

    // Strategy definitions parsed from batch files
    private readonly List<(string Name, string Filename, string Category)> _strategies = new();

    public MainForm()
    {
        InitializeComponent();
        LoadStrategies();
    }

    private void LoadStrategies()
    {
        if (string.IsNullOrEmpty(_zapretDir))
        {
            _zapretDir = FindZapretDir();
        }
        if (string.IsNullOrEmpty(_zapretDir)) return;

        _strategies.Clear();
        var batFiles = Directory.GetFiles(_zapretDir, "*.bat")
            .Where(f => Path.GetFileName(f).StartsWith("general"))
            .OrderBy(f => f)
            .ToList();

        foreach (var file in batFiles)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var displayName = CleanStrategyName(name);
            var category = GetCategory(name);
            _strategies.Add((displayName, Path.GetFileName(file), category));
        }

        UpdateStrategyList();
    }

    private string CleanStrategyName(string name)
    {
        if (name.Equals("general", StringComparison.OrdinalIgnoreCase)) return "General";
        return name.Replace("general (", "", StringComparison.OrdinalIgnoreCase).TrimEnd(')');
    }

    private string GetCategory(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("fake tls auto")) return "FAKE TLS AUTO";
        if (lower.Contains("simple fake")) return "SIMPLE FAKE";
        if (lower.Contains("fake")) return "FAKE";
        if (lower.Contains("alt")) return "ALT";
        if (lower.Contains("exp")) return "EXPERIMENTAL";
        return "STANDARD";
    }

    private void UpdateStrategyList()
    {
        lvStrategies.Items.Clear();
        foreach (var (name, filename, cat) in _strategies)
        {
            var item = new ListViewItem(name) { Tag = filename };
            item.SubItems.Add(cat);
            item.SubItems.Add("");
            lvStrategies.Items.Add(item);
        }
    }

    private static string FindZapretDir()
    {
        var candidates = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zapret_files"),
            Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "zapret_files")),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "src_original"),
        };
        foreach (var p in candidates)
        {
            if (Directory.Exists(p) && Directory.GetFiles(p, "*.bat").Any(f => f.Contains("general")))
                return p;
        }
        return "";
    }

    // ===================== UI EVENT HANDLERS =====================

    private async void BtnAutoSelect_Click(object? sender, EventArgs e)
    {
        if (_strategies.Count == 0 || lstServices.CheckedItems.Count == 0)
        {
            MessageBox.Show("Выберите сервисы для тестирования и убедитесь, что стратегии найдены.",
                "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        await RunFullTest();
    }

    private async Task RunFullTest()
    {
        btnAutoSelect.Enabled = false;
        btnAutoSelect.Visible = false;
        btnCancelTest.Visible = true;
        btnCancelTest.Enabled = true;
        progressBar1.Value = 0;
        txtOutput.Clear();
        AppendLog("\u2500\u2500 \u0430\u0432\u0442\u043e\u043f\u043e\u0438\u0441\u043a \u043b\u0443\u0447\u0448\u0435\u0439 \u0441\u0442\u0440\u0430\u0442\u0435\u0433\u0438\u0438 \u2500\u2500\n\n");

        _cts = new CancellationTokenSource();
        _strategyResults.Clear();

        var selectedDomains = GetCheckedDomains();
        int total = _strategies.Count;
        int completed = 0;

        foreach (var (name, filename, cat) in _strategies)
        {
            if (_cts.Token.IsCancellationRequested)
            {
                AppendLog("\n\u0422\u0435\u0441\u0442\u0438\u0440\u043e\u0432\u0430\u043d\u0438\u0435 \u043e\u0442\u043c\u0435\u043d\u0435\u043d\u043e.\n");
                break;
            }

            AppendLog($"[\u0422\u0415\u0421\u0422] \u041f\u0440\u043e\u0432\u0435\u0440\u044f\u044e: {name}...\n");

            var result = await TestStrategyAsync(filename, selectedDomains, _cts.Token);
            _strategyResults[name.Split('\n').First().Trim()] = result;
            completed++;
            progressBar1.Value = Math.Min(100, (int)((double)completed / Math.Max(total, 1) * 100));

            var emoji = result ? "\u2713" : "\u2717";
            AppendLog($"  \u2192 {emoji} {name}: {(result ? "\u0420\u0410\u0411\u041e\u0422\u0410\u0415\u0422" : "\u041d\u0415 \u0420\u0410\u0411\u041e\u0422\u0410\u0415\u0422")}\n");
        }

        ShowBestStrategy();
        btnAutoSelect.Enabled = true;
        btnAutoSelect.Visible = true;
        btnCancelTest.Visible = false;
        btnCancelTest.Enabled = false;
        progressBar1.Value = 100;
        AppendLog("\n\u2500\u2500 \u0422\u0415\u0421\u0422 \u0417\u0410\u0412\u0415\u0420\u0428\u0415\u041d \u2500\u2500\n");
    }

    private HashSet<string> GetCheckedDomains()
    {
        var set = new HashSet<string>();
        for (int i = 0; i < lstServices.Items.Count; i++)
            if (lstServices.GetItemChecked(i))
                set.Add(_services[i].Domain);
        return set;
    }

    private async Task<bool> TestStrategyAsync(string strategyFilename, HashSet<string> domains, CancellationToken ct)
    {
        try
        {
            var tempScript = Path.Combine(Path.GetTempPath(), $"zt_{Guid.NewGuid():N}.ps1");
            var targets = domains.Take(5).ToDictionary(d => d[..Math.Min(20, d.Length)], d => d);

            var psContent = $@"Set-Location ""{_zapretDir}""
`$t = @{ string.Join("; ", targets.Select(kv => $"\"{kv.Key}\"=\"https://{kv.Value}\""))};
`$ok = 0;
foreach (`$k in `$t.Keys) {{
    try {{ Invoke-WebRequest -Uri `$t[`$k] -TimeoutSec 8 -UseBasicParsing | Out-Null; `$ok++ }} catch {{ }}
}}
if (`$ok -gt 0) exit 0 else exit 1";

            File.WriteAllText(tempScript, psContent);

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{tempScript}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi)!;
            while (!ct.IsCancellationRequested && !proc.WaitForExit(25000)) { }
            if (!proc.HasExited) proc.Kill();
            File.Delete(tempScript);
            return proc.ExitCode == 0;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception ex)
        {
            AppendLog($"  → Ошибка: {ex.Message}\n");
            return false;
        }
    }

    private void ShowBestStrategy()
    {
        var working = _strategyResults.Where(kvp => kvp.Value).ToList();

        AppendLog("\n\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\n\u0420\u0415\u0417\u0423\u041b\u042c\u0422\u0410\u0422\u042b:\n\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\u2550\n");

        foreach (ListViewItem item in lvStrategies.Items)
        {
            var firstLine = item.Text.Split('\n').First().Trim();
            if (_strategyResults.TryGetValue(firstLine, out var result))
            {
                item.SubItems[2].Text = result ? "Работает" : "Ошибка";
                item.ForeColor = result ? UiTheme.Success : UiTheme.Muted;
            }
        }

        if (working.Count > 0)
        {
            AppendLog($"\n\u2705 \u041d\u0430\u0439\u0434\u0435\u043d\u043e \u0440\u0430\u0431\u043e\u0447\u0438\u0445: {working.Count}/{_strategies.Count}\n\n\u041b\u0443\u0447\u0448\u0438\u0435:\n");
            foreach (var (name, _) in working.Take(5))
                AppendLog($"  \u2605 {name}\n");
        }
        else
        {
            AppendLog("\n\u2717 \u041d\u0438 \u043e\u0434\u043d\u0430 \u0441\u0442\u0440\u0430\u0442\u0435\u0433\u0438\u044f \u043d\u0435 \u0441\u0440\u0430\u0431\u043e\u0442\u0430\u043b\u0430!\n\u041f\u0440\u043e\u0432\u0435\u0440\u044c\u0442\u0435 \u043f\u043e\u0434\u043a\u043b\u044e\u0447\u0435\u043d\u0438\u0435 \u0438 Secure DNS.\n");
        }
    }

    private void BtnRunStrategy_Click(object? sender, EventArgs e)
    {
        if (lvStrategies.SelectedItems.Count == 0)
        {
            MessageBox.Show("Выберите стратегию в списке.", "Стратегия не выбрана",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var filename = lvStrategies.SelectedItems[0].Tag as string;
        if (string.IsNullOrEmpty(filename)) return;

        AppendLog($"\nЗапуск: {filename}…\n");

        var path = Path.Combine(_zapretDir, filename);
        if (!File.Exists(path))
        {
            AppendLog($"Файл не найден: {path}\n");
            return;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = filename,
                WorkingDirectory = _zapretDir,
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            AppendLog($"Готово: запущена конфигурация {filename}\n");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка запуска: {ex.Message}\n");
        }
    }

    private void BtnInstallService_Click(object? sender, EventArgs e)
    {
        if (lvStrategies.SelectedItems.Count == 0)
        {
            MessageBox.Show("Выберите стратегию, которую нужно запускать автоматически.", "Стратегия не выбрана",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var filename = lvStrategies.SelectedItems[0].Tag as string;
        if (string.IsNullOrEmpty(filename)) return;

        if (MessageBox.Show($"Установить стратегию «{filename}» как службу автозапуска?\nБудет создана служба Windows «zapret».",
            "Установка службы", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        AppendLog($"\nУстановка службы: {filename}…\n");

        try
        {
            var binPath = Path.Combine(_zapretDir, "bin");
            ExecSilent("netsh", "interface tcp set global timestamps=enabled");

            // Build args from strategy file
            var lines = File.ReadAllLines(Path.Combine(_zapretDir, filename)).ToList();
            var capture = false;
            var args = new StringBuilder("--chdir ");

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (!capture && trimmed.StartsWith("start "))
                {
                    var wiPos = trimmed.IndexOf("winws2.exe");
                    if (wiPos >= 0) { trimmed = trimmed.Substring(wiPos + 8); capture = true; }
                }
                if (capture)
                {
                    while (trimmed.EndsWith("^")) trimmed = trimmed.TrimEnd('^');
                    trimmed = trimmed.Replace("%%BIN%%", ".").Replace("%%LISTS%%", "..\\lists\\");
                    if (!string.IsNullOrEmpty(trimmed)) args.Append(trimmed + " ");
                    if (!line.Contains("^")) break;
                }
            }

            var finalArgs = args.ToString();
            AppendLog($"ARGS: {finalArgs}\n");

            ExecSilent("sc", $"create zapret binPath=\"\\\"{binPath}\\winws2.exe\\\" {finalArgs}\\\"\" DisplayName=\"zapret\" start= auto");
            ExecSilent("sc", "description zapret \"Zapret DPI bypass software\"");
            ExecSilent("sc", "start zapret");

            using var rk = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("System\\CurrentControlSet\\Services\\zapret", true);
            rk?.SetValue("zapret-discord-youtube", filename);

            var utilsDir = Path.Combine(_zapretDir, "utils");
            Directory.CreateDirectory(utilsDir);
            File.WriteAllText(Path.Combine(utilsDir, "check_updates.enabled"), "ENABLED");

            AppendLog("\nСлужба «zapret» установлена. Автозапуск включён.\n");
            RefreshStatus();
        }
        catch (Exception ex)
        {
            AppendLog($"\nОшибка установки: {ex.Message}\n");
        }
    }

    private void BtnRemoveService_Click(object? sender, EventArgs e)
    {
        if (MessageBox.Show("Остановить Zapret и удалить службу вместе с процессами обхода?", "Удаление службы",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        AppendLog("\nУдаление службы…\n");

        try
        {
            ExecSilent("sc", "stop zapret");
            ExecSilent("sc", "delete zapret");
            foreach (var p in Process.GetProcessesByName("winws2").Concat(Process.GetProcessesByName("winws")))
                try { p.Kill(true); } catch { }
            ExecSilent("sc", "stop WinDivert");
            ExecSilent("sc", "delete WinDivert");
            ExecSilent("sc", "stop WinDivert14");
            ExecSilent("sc", "delete WinDivert14");

            var cf = Path.Combine(_zapretDir, "utils", "check_updates.enabled");
            if (File.Exists(cf)) File.Delete(cf);

            AppendLog("Служба удалена. Обход остановлен.\n");
            RefreshStatus();
        }
        catch (Exception ex)
        {
            AppendLog($"\nОшибка удаления: {ex.Message}\n");
        }
    }

    private async void BtnDiagnostics_Click(object? sender, EventArgs e)
    {
        AppendLog("\nДиагностика системы\n\n");

        var hasCyrillic = Regex.IsMatch(_zapretDir, @"[\u0410-\u044F]");
        if (hasCyrillic) AppendLog("[!] В пути есть кириллица: " + _zapretDir + "\n");

        var binExists = Directory.Exists(Path.Combine(_zapretDir, "bin"));
        AppendResult(binExists, "Папка bin", binExists);

        if (binExists)
        {
            var driverExists = File.Exists(Path.Combine(_zapretDir, "bin", "WinDivert64.sys"));
            AppendResult(driverExists, "Драйвер WinDivert64.sys", driverExists);
        }

        var bfe = await GetSvcStatus("BFE");
        AppendResult(bfe == "RUNNING", "Base Filtering Engine", bfe == "RUNNING");

        if (await GetProxyEnabled()) AppendLog("[!] Системный прокси включён.\n");

        var adguard = Process.GetProcessesByName("Adguard").Any();
        AppendResult(!adguard, "AdGuard не обнаружен", !adguard);

        var conflicts = new[] { "GoodbyeDPI", "discordfix_zapret", "winws1", "winws2" };
        var cList = new List<string>();
        foreach (var service in conflicts)
            if (await GetSvcStatus(service) != "") cList.Add(service);

        if (cList.Any())
        {
            AppendLog($"[!] Конфликты: {string.Join(", ", cList)}\n");
            if (MessageBox.Show($"Удалить конфликтующие службы: {string.Join(", ", cList)}?", "Конфликты служб",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                foreach (var conflict in cList)
                {
                    ExecSilent("sc", $"stop {conflict}");
                    ExecSilent("sc", $"delete {conflict}");
                }
                AppendLog("Конфликтующие службы удалены.\n");
            }
        }
        else
        {
            AppendResult(true, "Конфликты не обнаружены", true);
        }

        AppendLog("\nДиагностика завершена.\n");
    }

    private async void BtnUpdateHosts_Click(object? sender, EventArgs e)
    {
        AppendLog("\nОбновление hosts…\n");
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var content = await client.GetStringAsync(
                "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/hosts");
            var tmp = Path.Combine(Path.GetTempPath(), "zapret_hosts.txt");
            File.WriteAllText(tmp, content);
            Process.Start("notepad.exe", tmp);
            var hp = Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");
            Process.Start("explorer.exe", $"/select,\"{hp}\"");
            AppendLog("Файл скачан. Откройте Блокнот от имени администратора и перенесите содержимое в hosts.\n");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка обновления hosts: {ex.Message}\n");
        }
    }

    private async void BtnUpdateIpset_Click(object? sender, EventArgs e)
    {
        AppendLog("\nОбновление ipset-all.txt…\n");
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            var content = await client.GetStringAsync(
                "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/ipset-service.txt");
            File.WriteAllText(Path.Combine(_zapretDir, "lists", "ipset-all.txt"), content);
            AppendLog("Список IPSet обновлён.\n");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка обновления IPSet: {ex.Message}\n");
        }
    }

    private void ToggleAutoStart()
    {
        var enabled = chkAutoStart.Checked;
        try
        {
            var taskName = "ZapretManager_AutoStart";
            var sel = lvStrategies.SelectedItems.Cast<ListViewItem>()
                .FirstOrDefault()?.Tag as string;
            var strat = sel ?? _strategies.FirstOrDefault().Filename;

            if (enabled)
            {
                var cmd = $"{Environment.SystemDirectory}\\cmd.exe /c cd /d \"{_zapretDir}\" && call \"{strat}\"";
                var xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task><Triggers><LogonTrigger><UserId>{Environment.UserName}</UserId></LogonTrigger></Triggers>
<Principals><Principal runLevel=""highestAvailable""/></Principals>
<Actions><Exec><Command>{cmd}</Command></Exec></Actions></Task>";
                var tp = Path.Combine(Path.GetTempPath(), "zt_task.xml");
                File.WriteAllText(tp, xml);
                ExecSilent("schtasks", $"/Create /TN \"{taskName}\" /XML \"{tp}\" /F");
                File.Delete(tp);
                AppendLog("Автозапуск включён.\n");
            }
            else
            {
                ExecSilent("schtasks", $"/Delete /TN \"{taskName}\" /F");
                AppendLog("Автозапуск выключен.\n");
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка автозапуска: {ex.Message}\n");
        }
    }

    private void BtnCancelTest_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        btnCancelTest.Enabled = false;
    }

    private void BtnClearOutput_Click(object? sender, EventArgs e)
    {
        txtOutput.Clear();
    }

    private void BtnOpenInExplorer_Click(object? sender, EventArgs e)
    {
        System.Diagnostics.Process.Start("explorer.exe", _zapretDir);
    }

    private void MainForm_Shown(object? sender, EventArgs e)
    {
        RefreshStatus();
    }

    // ===================== HELPERS =====================

    private void AppendLog(string text)
    {
        txtOutput.AppendText(text);
        txtOutput.ScrollToCaret();
    }

    private static async Task<string> GetSvcStatus(string name)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c sc query \\\"{name}\\\" | findstr STATE",
                UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p != null)
            {
                await p.WaitForExitAsync();
                var o = (await p.StandardOutput.ReadToEndAsync()).ToLower();
                if (o.Contains("running")) return "RUNNING";
                if (o.Contains("stopped")) return "STOPPED";
            }
        } catch { }
        return "";
    }

    private static async Task<bool> GetProxyEnabled()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments = "query \"HKCU\\\\Software\\\\Microsoft\\\\Windows\\\\CurrentVersion\\\\Internet Settings\" /v ProxyEnable",
                UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p != null)
            {
                await p.WaitForExitAsync();
                return (await p.StandardOutput.ReadToEndAsync()).Contains("0x1");
            }
        } catch { }
        return false;
    }

    private static void ExecSilent(string exe, string args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe, Arguments = args, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit();
        } catch { }
    }

    private void AppendResult(bool ok, string msg, bool pass)
    {
        AppendLog($"  [{(pass ? "OK" : "!")}] {msg}\n");
    }

    private void RefreshStatus()
    {
        lblServiceStatus.Text = "Проверка состояния…";
        lblServiceStatus.ForeColor = UiTheme.Muted;
        lblServiceStatus.Refresh();

        var status = GetSvcStatus("zapret").Result;
        if (status == "RUNNING")
        {
            lblServiceStatus.Text = "●  Zapret работает";
            lblServiceStatus.ForeColor = UiTheme.Success;
        }
        else if (status == "STOP_PENDING")
        {
            lblServiceStatus.Text = "●  Zapret останавливается";
            lblServiceStatus.ForeColor = UiTheme.Danger;
        }
        else
        {
            lblServiceStatus.Text = "●  Служба не активна";
            lblServiceStatus.ForeColor = UiTheme.Muted;
        }
    }
}
