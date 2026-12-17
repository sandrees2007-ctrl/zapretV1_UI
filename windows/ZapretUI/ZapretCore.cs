using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ZapretUI;

internal sealed record StrategyInfo(string DisplayName, string FileName, string Category);

internal sealed class GameFilterSettings
{
    public string Mode { get; set; } = "disabled"; // disabled | all | tcp | udp
    public string TcpRange { get; set; } = "1024-65535";
    public string UdpRange { get; set; } = "1024-65535";

    public string EffectiveTcp => Mode is "all" or "tcp" ? TcpRange : "12";
    public string EffectiveUdp => Mode is "all" or "udp" ? UdpRange : "12";
    public string StatusText => Mode switch
    {
        "all" => $"включено (TCP и UDP: {TcpRange} / {UdpRange})",
        "tcp" => $"включено (TCP: {TcpRange})",
        "udp" => $"включено (UDP: {UdpRange})",
        _ => "выключено"
    };
}

internal sealed class AppSettings
{
    public string SelectedStrategy { get; set; } = "general.bat";
    public bool Watchdog { get; set; }
}

internal static class ZapretCore
{
    public const string DiscordActiveFile = "ACTIVE_DISCORD_UDP.bin";
    public const string GameActiveFile = "ACTIVE_GAME_UDP.bin";
    public const string AutoStartTask = "ZapretManager_AutoStart";
    public const string UpdateVersionUrl = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/version.txt";
    public const string IpSetUrl = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/ipset-service.txt";
    public const string HostsUrl = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/hosts";
    public const string ReleaseLatestUrl = "https://github.com/Flowseal/zapret-discord-youtube/releases/latest";

    private static readonly HttpClient Http = CreateHttp();
    private static readonly Encoding OemEncoding = CreateOemEncoding();

    private static Encoding CreateOemEncoding()
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        }
        catch
        {
            return Encoding.UTF8;
        }
    }

    private static HttpClient CreateHttp()
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = true,
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectTimeout = TimeSpan.FromSeconds(5)
        };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("ZapretManager/2.0");
        c.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        return c;
    }

    // ===================== SETTINGS =====================
    private static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZapretManager", "settings.json");

    public static AppSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (s != null) return s;
            }
        }
        catch { }
        return new AppSettings();
    }

    public static void SaveSettings(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    // ===================== ENVIRONMENT =====================
    public static string FindZapretDir()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "zapret_files"),
            Path.Combine(baseDir, "windows", "zapret_files"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "zapret_files")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "windows", "zapret_files")),
            Path.Combine(baseDir, "src_original"),
        };
        foreach (var p in candidates)
        {
            if (Directory.Exists(p) && Directory.GetFiles(p, "*.bat").Any(f => Path.GetFileName(f).StartsWith("general", StringComparison.OrdinalIgnoreCase)))
                return p;
        }
        return "";
    }

    public static bool IsAdmin()
    {
        try
        {
            using var id = System.Security.Principal.WindowsIdentity.GetCurrent();
            var p = new System.Security.Principal.WindowsPrincipal(id);
            return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    public static string ServiceVersion(string zapretDir)
    {
        try
        {
            var p = Path.Combine(zapretDir, ".service", "version.txt");
            if (File.Exists(p)) return File.ReadAllText(p).Trim();
        }
        catch { }
        return "—";
    }

    // ===================== PROCESS HELPERS =====================
    public static (int Code, string Output) Run(string file, string args, int timeoutMs = 20000)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = file,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = OemEncoding,
                StandardErrorEncoding = OemEncoding
            };
            using var p = Process.Start(psi);
            if (p == null) return (-1, "");
            var outTask = p.StandardOutput.ReadToEndAsync();
            var errTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs))
            {
                try { p.Kill(true); } catch { }
                return (-1, outTask.IsCompleted ? outTask.Result : "");
            }
            var text = outTask.Result + errTask.Result;
            return (p.ExitCode, text);
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }

    public static Task<(int Code, string Output)> RunAsync(string file, string args, int timeoutMs = 20000) =>
        Task.Run(() => Run(file, args, timeoutMs));

    public static void StartDetached(string file, string args, bool admin = false)
    {
        var psi = new ProcessStartInfo
        {
            FileName = file,
            Arguments = args,
            UseShellExecute = true
        };
        if (admin) psi.Verb = "runas";
        Process.Start(psi);
    }

    public static int CountProcess(string name)
    {
        try { return Process.GetProcessesByName(name).Length; } catch { return 0; }
    }

    public static DateTime? GetWinwsStartTime()
    {
        try
        {
            foreach (var n in new[] { "winws2", "winws" })
            {
                foreach (var p in Process.GetProcessesByName(n))
                {
                    try { return p.StartTime; } catch { } finally { p.Dispose(); }
                }
            }
        }
        catch { }
        return null;
    }

    public static void KillWinws()
    {
        foreach (var n in new[] { "winws2", "winws" })
        {
            foreach (var p in Process.GetProcessesByName(n))
            {
                try { p.Kill(true); } catch { } finally { p.Dispose(); }
            }
        }
    }

    // ===================== WINDOWS SERVICES =====================
    public static string ParseScState(string output)
    {
        if (string.IsNullOrEmpty(output)) return "";
        var u = output.ToUpperInvariant();
        if (u.Contains("STOP_PENDING")) return "STOP_PENDING";
        if (u.Contains("START_PENDING")) return "START_PENDING";
        if (u.Contains("PAUSE_PENDING")) return "PAUSE_PENDING";
        if (u.Contains("RUNNING")) return "RUNNING";
        if (u.Contains("STOPPED")) return "STOPPED";
        if (u.Contains("PAUSED")) return "PAUSED";
        return "";
    }

    public static string GetServiceState(string name)
    {
        var (code, output) = Run("sc.exe", $"query \"{name}\"", 8000);
        var state = ParseScState(output);
        if (state.Length > 0) return state;
        return "";
    }

    public static bool ServiceExists(string name)
    {
        var (code, output) = Run("sc.exe", $"query \"{name}\"", 8000);
        return code == 0 || output.Contains("SERVICE_NAME", StringComparison.OrdinalIgnoreCase);
    }

    public static List<string> QueryServiceNames()
    {
        var names = new List<string>();
        var (_, output) = Run("sc.exe", "query", 12000);
        foreach (var line in output.Split('\n'))
        {
            var t = line.Trim();
            if (t.StartsWith("SERVICE_NAME:", StringComparison.OrdinalIgnoreCase))
                names.Add(t.Substring("SERVICE_NAME:".Length).Trim());
        }
        return names;
    }

    public static string GetInstalledStrategy(string zapretDir)
    {
        try
        {
            using var rk = Registry.LocalMachine.OpenSubKey(@"System\CurrentControlSet\Services\zapret");
            if (rk?.GetValue("zapret-discord-youtube") is string s && !string.IsNullOrWhiteSpace(s))
            {
                if (!s.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)) s += ".bat";
                return s;
            }
        }
        catch { }
        return "";
    }

    public static bool IsAutoStartEnabled()
    {
        var (code, _) = Run("schtasks.exe", $"/Query /TN \"{AutoStartTask}\"", 8000);
        return code == 0;
    }

    // ===================== STRATEGIES =====================
    public static List<StrategyInfo> LoadStrategies(string zapretDir)
    {
        var list = new List<StrategyInfo>();
        if (string.IsNullOrEmpty(zapretDir) || !Directory.Exists(zapretDir)) return list;
        var files = Directory.GetFiles(zapretDir, "*.bat")
            .Where(f => Path.GetFileName(f).StartsWith("general", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => NaturalSortKey(Path.GetFileName(f)), StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var stem = Path.GetFileNameWithoutExtension(file);
            var display = CleanStrategyName(stem);
            list.Add(new StrategyInfo(display, name, GetStrategyCategory(stem)));
        }
        return list;
    }

    private static string NaturalSortKey(string name) =>
        Regex.Replace(name, @"\d+", m => m.Value.PadLeft(8, '0'));

    public static string CleanStrategyName(string stem)
    {
        if (stem.Equals("general", StringComparison.OrdinalIgnoreCase)) return "General";
        var s = stem;
        if (s.StartsWith("general (", StringComparison.OrdinalIgnoreCase)) s = s.Substring("general (".Length);
        if (s.EndsWith(")")) s = s[..^1];
        return s.Trim();
    }

    public static string GetStrategyCategory(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("fake tls auto")) return "FAKE TLS AUTO";
        if (lower.Contains("simple fake")) return "SIMPLE FAKE";
        if (lower.Contains("fake")) return "FAKE";
        if (lower.Contains("exp")) return "EXPERIMENTAL";
        if (lower.Contains("alt")) return "ALT";
        return "STANDARD";
    }

    // ===================== GAME FILTER =====================
    public static string GameFilterPath(string zapretDir) => Path.Combine(zapretDir, "utils", "game_filter.enabled");
    public static string YoutubeWsPath(string zapretDir) => Path.Combine(zapretDir, "utils", "youtube_ws.enabled");
    public static string CheckUpdatesPath(string zapretDir) => Path.Combine(zapretDir, "utils", "check_updates.enabled");
    public static string IpSetPath(string zapretDir) => Path.Combine(zapretDir, "lists", "ipset-all.txt");

    public static GameFilterSettings ReadGameFilter(string zapretDir)
    {
        var s = new GameFilterSettings();
        try
        {
            var path = GameFilterPath(zapretDir);
            if (!File.Exists(path)) return s;
            string? tcpCand = null, udpCand = null;
            foreach (var raw in File.ReadAllLines(path))
            {
                var idx = raw.IndexOf('=');
                if (idx < 0) continue;
                var key = raw[..idx].Trim().ToLowerInvariant();
                var val = raw[(idx + 1)..].Trim();
                if (key == "mode") s.Mode = val.ToLowerInvariant();
                else if (key == "all") s.Mode = "all";
                else if (key == "tcp") tcpCand = val;
                else if (key == "udp") udpCand = val;
            }
            if (ValidateRange(tcpCand, out var tcp)) s.TcpRange = tcp;
            if (ValidateRange(udpCand, out var udp)) s.UdpRange = udp;
            if (s.Mode is not ("all" or "tcp" or "udp" or "disabled")) s.Mode = "disabled";
        }
        catch { }
        return s;
    }

    public static void SaveGameFilter(string zapretDir, GameFilterSettings s)
    {
        var path = GameFilterPath(zapretDir);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"mode={s.Mode}\r\ntcp={s.TcpRange}\r\nudp={s.UdpRange}\r\n");
    }

    public static bool ValidateRange(string? input, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(input)) return false;
        var clean = input.Replace(" ", "").Replace("\t", "");
        if (clean.Length == 0) return false;
        foreach (var item in clean.Split(','))
        {
            if (!Regex.IsMatch(item, @"^[1-9][0-9]*(-[1-9][0-9]*)?$")) return false;
            var parts = item.Split('-');
            if (parts.Length > 2) return false;
            if (!int.TryParse(parts[0], out var start) || start > 65535) return false;
            var end = start;
            if (parts.Length == 2 && (!int.TryParse(parts[1], out end) || end > 65535)) return false;
            if (start > end) return false;
        }
        normalized = clean;
        return true;
    }

    // ===================== YOUTUBE WS =====================
    public static readonly (string Mode, string Title, string Description)[] YoutubeWsModes =
    {
        ("disabled", "Выключен", "Профиль GooglevideoWS не добавляется в конфигурацию"),
        ("ws-disorder", "WS Disorder", "Рекомендуемый режим: multidisorder для WebSocket (по умолчанию)"),
        ("ws-disorder2", "WS Disorder 2", "Расширенный multidisorder: pos=1,sld+2,midsld+2,endhost-3"),
        ("ws-fake", "WS Fake", "Fake + multidisorder с подменой ClientHello (blob gz)")
    };

    public static string ReadYoutubeWs(string zapretDir)
    {
        try
        {
            var path = YoutubeWsPath(zapretDir);
            if (!File.Exists(path))
            {
                SaveYoutubeWs(zapretDir, "ws-disorder");
                return "ws-disorder";
            }
            foreach (var raw in File.ReadAllLines(path))
            {
                var idx = raw.IndexOf('=');
                if (idx < 0) continue;
                if (raw[..idx].Trim().Equals("mode", StringComparison.OrdinalIgnoreCase))
                {
                    var val = raw[(idx + 1)..].Trim().ToLowerInvariant();
                    if (YoutubeWsModes.Any(m => m.Mode == val)) return val;
                }
            }
        }
        catch { }
        return "ws-disorder";
    }

    public static void SaveYoutubeWs(string zapretDir, string mode)
    {
        var path = YoutubeWsPath(zapretDir);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"mode={mode}\r\n");
    }

    // ===================== USER LISTS =====================
    public static void EnsureUserLists(string zapretDir)
    {
        try
        {
            var lists = Path.Combine(zapretDir, "lists");
            Directory.CreateDirectory(lists);
            var ipsetEx = Path.Combine(lists, "ipset-exclude-user.txt");
            if (!File.Exists(ipsetEx)) File.WriteAllText(ipsetEx, "203.0.113.113/32\r\n");
            var general = Path.Combine(lists, "list-general-user.txt");
            if (!File.Exists(general)) File.WriteAllText(general, "# Never leave this file empty\r\ndomain.example.abc\r\n");
            var exclude = Path.Combine(lists, "list-exclude-user.txt");
            if (!File.Exists(exclude)) File.WriteAllText(exclude, "domain.example.abc\r\n");
        }
        catch { }
    }

    public static readonly string[] UserListFiles = { "list-general-user.txt", "list-exclude-user.txt", "ipset-exclude-user.txt" };

    // ===================== IPSET =====================
    public static string GetIpSetStatus(string zapretDir)
    {
        try
        {
            var path = IpSetPath(zapretDir);
            if (!File.Exists(path)) return "any";
            var raw = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(raw)) return "any";
            if (raw.Contains("203.0.113.113/32")) return "none";
            return "loaded";
        }
        catch { return "any"; }
    }

    public static string GetIpSetStatusText(string zapretDir) => GetIpSetStatus(zapretDir) switch
    {
        "loaded" => "Загружен",
        "none" => "Выключен",
        _ => "Любой IP"
    };

    public static (bool Ok, string Message) SwitchIpSet(string zapretDir, string targetMode)
    {
        try
        {
            var listFile = IpSetPath(zapretDir);
            var backup = listFile + ".backup";
            Directory.CreateDirectory(Path.GetDirectoryName(listFile)!);
            var current = GetIpSetStatus(zapretDir);
            if (current == targetMode) return (true, $"Режим IPSet уже установлен: {GetIpSetStatusText(zapretDir)}");
            switch (targetMode)
            {
                case "none":
                    if (!File.Exists(backup))
                    {
                        if (File.Exists(listFile)) File.Move(listFile, backup);
                    }
                    else
                    {
                        File.Delete(backup);
                        if (File.Exists(listFile)) File.Move(listFile, backup);
                    }
                    File.WriteAllText(listFile, "203.0.113.113/32\r\n");
                    return (true, "IPSet переключён в режим «Выключен»");
                case "any":
                    File.WriteAllText(listFile, "");
                    return (true, "IPSet переключён в режим «Любой IP»");
                case "loaded":
                    if (File.Exists(backup))
                    {
                        if (File.Exists(listFile)) File.Delete(listFile);
                        File.Move(backup, listFile);
                        return (true, "IPSet переключён в режим «Загружен» (восстановлен из резервной копии)");
                    }
                    return (false, "Нет резервной копии списка — сначала нажмите «Обновить IPSet»");
            }
            return (false, "Неизвестный режим IPSet");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка переключения IPSet: " + ex.Message);
        }
    }

    public static async Task<(bool Ok, string Message)> UpdateIpSetAsync(string zapretDir)
    {
        try
        {
            var content = await Http.GetStringAsync(IpSetUrl);
            if (string.IsNullOrWhiteSpace(content)) return (false, "Получен пустой список IPSet");
            var path = IpSetPath(zapretDir);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, content);
            return (true, "Список IPSet обновлён");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка обновления IPSet: " + ex.Message);
        }
    }

    // ===================== HOSTS =====================
    public static async Task<(bool Ok, bool NeedsUpdate, string Message)> UpdateHostsAsync()
    {
        try
        {
            var url = HostsUrl + "?t=" + Guid.NewGuid().ToString("N");
            var content = await Http.GetStringAsync(url);
            if (string.IsNullOrWhiteSpace(content)) return (false, false, "Получен пустой файл hosts");
            var temp = Path.Combine(Path.GetTempPath(), "zapret_hosts.txt");
            await File.WriteAllTextAsync(temp, content);
            var lines = content.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
            var first = lines.FirstOrDefault()?.Trim() ?? "";
            var last = lines.LastOrDefault()?.Trim() ?? "";
            var hostsPath = Path.Combine(Environment.SystemDirectory, "drivers", "etc", "hosts");
            var hostsText = "";
            try { hostsText = File.ReadAllText(hostsPath); } catch { }
            var needsUpdate = true;
            if (!string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(last) && hostsText.Contains(first) && hostsText.Contains(last))
                needsUpdate = false;
            if (!needsUpdate)
                return (true, false, "Файл hosts не требует обновления");
            return (true, true, $"Файл hosts скачан: {temp}. Скопируйте его содержимое в системный hosts (открыт в Блокноте и Проводнике).");
        }
        catch (Exception ex)
        {
            return (false, false, "Ошибка обновления hosts: " + ex.Message);
        }
    }

    // ===================== UPDATE CHECK =====================
    public static async Task<(bool Ok, string Local, string Remote, string Message)> CheckUpdatesAsync(string zapretDir)
    {
        var local = ServiceVersion(zapretDir);
        try
        {
            var url = UpdateVersionUrl + "?t=" + Guid.NewGuid().ToString("N");
            var remote = (await Http.GetStringAsync(url)).Trim();
            if (string.IsNullOrEmpty(remote)) return (false, local, "", "Не удалось получить версию с GitHub");
            if (string.Equals(local.Trim(), remote, StringComparison.OrdinalIgnoreCase))
                return (true, local, remote, $"Установлена последняя версия: {local}");
            return (true, local, remote, $"Доступна новая версия: {remote} (установлена {local}). Открываю страницу загрузки…");
        }
        catch (Exception ex)
        {
            return (false, local, "", "Ошибка проверки обновлений: " + ex.Message);
        }
    }

    // ===================== FAKES =====================
    public static List<string> ListFakeFiles(string zapretDir)
    {
        var bin = Path.Combine(zapretDir, "bin");
        if (!Directory.Exists(bin)) return new List<string>();
        return Directory.GetFiles(bin, "*.bin")
            .Select(Path.GetFileName)
            .Where(n => !string.IsNullOrEmpty(n) && !n!.StartsWith("ACTIVE_", StringComparison.OrdinalIgnoreCase))
            .Select(n => n!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string GetActiveFakeName(string zapretDir, string activeFile)
    {
        try
        {
            var bin = Path.Combine(zapretDir, "bin");
            var activePath = Path.Combine(bin, activeFile);
            if (!File.Exists(activePath)) return "(не найден)";
            var activeHash = HashFile(activePath);
            foreach (var name in ListFakeFiles(zapretDir))
            {
                var h = HashFile(Path.Combine(bin, name));
                if (h == activeHash) return name;
            }
            return "(не найден среди .bin)";
        }
        catch { return "(ошибка)"; }
    }

    private static string HashFile(string path)
    {
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(sha.ComputeHash(fs));
    }

    public static (bool Ok, string Message) ApplyFake(string zapretDir, string activeFile, string sourceFile)
    {
        try
        {
            var bin = Path.Combine(zapretDir, "bin");
            var activePath = Path.Combine(bin, activeFile);
            var sourcePath = Path.Combine(bin, sourceFile);
            if (!File.Exists(sourcePath)) return (false, "Исходный файл не найден: " + sourceFile);
            if (File.Exists(activePath)) File.Delete(activePath);
            File.Copy(sourcePath, activePath);
            return (true, $"Активный фейк {activeFile} заменён на {sourceFile}");
        }
        catch (Exception ex)
        {
            return (false, "Ошибка замены фейка: " + ex.Message);
        }
    }

    // ===================== SERVICE ARGS =====================
    public static string BuildYoutubeWsOptions()
    {
        return "--wf-tcp-empty=1 --ipcache-hostname=1 --lua-init=@\"..\\lua\\wssize-compensate.lua\" --lua-init=@\"..\\lua\\wssize-retry.lua\"";
    }

    public static string BuildYoutubeWsProfile(string mode)
    {
        if (mode == "disabled") return "";
        var actions = mode switch
        {
            "ws-fake" => "--lua-desync=fake:blob=gz:tcp_seq=-10000:tcp_ack=-66000:ip_id=zero:repeats=5 --lua-desync=multidisorder:pos=1,midsld:ip_id=zero",
            "ws-disorder2" => "--lua-desync=multidisorder:pos=1,sld+2,midsld+2,endhost-3:ip_id=zero",
            _ => "--lua-desync=multidisorder:pos=1,midsld-1:ip_id=zero"
        };
        return "--name=GooglevideoWS --filter-tcp=443 --hostlist-domains=googlevideo.com --payload=all --in-range=-s1 --lua-desync=wssize_first_retry --lua-desync=wssize_compensate --in-range=x --lua-desync=wssize:wsize=1:scale=1 --payload=tls_client_hello " + actions + " --new";
    }

    public static bool BuildServiceArgs(string zapretDir, string strategyFile, out string arguments, out string error)
    {
        arguments = "";
        error = "";
        try
        {
            var gf = ReadGameFilter(zapretDir);
            var wsMode = ReadYoutubeWs(zapretDir);
            var wsOptions = wsMode == "disabled" ? "" : BuildYoutubeWsOptions();
            var wsProfile = BuildYoutubeWsProfile(wsMode);

            var path = Path.Combine(zapretDir, strategyFile);
            if (!File.Exists(path)) { error = "Файл стратегии не найден: " + strategyFile; return false; }

            var lines = File.ReadAllLines(path);
            var sb = new StringBuilder("--chdir");
            var capture = 0;
            foreach (var rawLine in lines)
            {
                var line = rawLine;
                if (capture == 0 && line.StartsWith("start ", StringComparison.OrdinalIgnoreCase))
                {
                    var wiPos = line.IndexOf("winws2.exe", StringComparison.OrdinalIgnoreCase);
                    if (wiPos >= 0)
                    {
                        line = line[(wiPos + "winws2.exe".Length)..];
                        capture = 1;
                    }
                }
                if (capture != 1) continue;

                line = line.Trim();
                if (line.Length == 0) continue;
                if (line.EndsWith("^"))
                {
                    line = line[..^1].Trim();
                }
                else
                {
                    capture = 2;
                }
                if (line.Length == 0) continue;
                line = line.Replace("%BIN%", ".\\")
                    .Replace("%LISTS%", "..\\lists\\")
                    .Replace("%LUA%", "..\\lua\\")
                    .Replace("%GameFilterTCP%", gf.EffectiveTcp)
                    .Replace("%GameFilterUDP%", gf.EffectiveUdp)
                    .Replace("%GameFilter%", gf.EffectiveTcp)
                    .Replace("%YoutubeWSOptions%", wsOptions)
                    .Replace("%YoutubeWSProfile%", wsProfile);
                if (line.Length > 0) sb.Append(' ').Append(line);
            }
            if (capture != 2 || sb.Length <= "--chdir".Length)
            {
                error = $"Не удалось прочитать команду winws2 из «{strategyFile}»";
                return false;
            }
            arguments = sb.ToString();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    // ===================== NETWORK PROBES =====================
    public static async Task<bool> ProbeAsync(string url, int timeoutMs = 5000, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeoutMs);
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch { return false; }
    }

    public static async Task<string> DownloadStringAsync(string url, int timeoutSec = 15)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSec));
        return await Http.GetStringAsync(url, cts.Token);
    }
}
