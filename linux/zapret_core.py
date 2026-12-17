#!/usr/bin/env python3
"""
ZapretCore — Linux backend for Zapret V1 UI.

Mirrors windows/ZapretUI/ZapretCore.cs where possible and adapts
Windows-specific operations (services, winws2, WinDivert) to Linux.
"""

from __future__ import annotations

import hashlib
import json
import os
import re
import shlex
import shutil
import signal
import subprocess
import sys
import time
import urllib.request
from dataclasses import dataclass
from datetime import datetime
from pathlib import Path
from typing import List, Optional, Sequence, Tuple

APP_NAME = "Zapret V1 UI"
APP_VERSION = "1.0.0"

DISCORD_ACTIVE_FILE = "ACTIVE_DISCORD_UDP.bin"
GAME_ACTIVE_FILE = "ACTIVE_GAME_UDP.bin"

UPDATE_VERSION_URL = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/version.txt"
IPSET_URL = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/ipset-service.txt"
HOSTS_URL = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/refs/heads/main/.service/hosts"
RELEASE_LATEST_URL = "https://github.com/Flowseal/zapret-discord-youtube/releases/latest"

LINUX_SERVICE_NAME = "zapret-v1-ui.service"
LINUX_SERVICE_PATH = Path("/etc/systemd/system") / LINUX_SERVICE_NAME
AUTOSTART_FILE_NAME = "zapret-v1-ui.desktop"
USER_AGENT = "ZapretManager/2.0 (Linux)"
HTTP_TIMEOUT = 15
QUEUE_NUM = 200


# ============================================================
# SETTINGS
# ============================================================

def config_dir() -> Path:
    base = os.environ.get("XDG_CONFIG_HOME") or str(Path.home() / ".config")
    return Path(base) / "ZapretManager"


def settings_path() -> Path:
    return config_dir() / "settings.json"


DEFAULT_SETTINGS = {
    "selected_strategy": "general.bat",
    "watchdog": False,
    "service_strategy": "",
}


def load_settings() -> dict:
    data = dict(DEFAULT_SETTINGS)
    try:
        path = settings_path()
        if path.exists():
            loaded = json.loads(path.read_text(encoding="utf-8"))
            if isinstance(loaded, dict):
                data.update(loaded)
    except Exception:
        pass
    return data


def save_settings(settings: dict) -> None:
    try:
        path = settings_path()
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(settings, ensure_ascii=False, indent=2), encoding="utf-8")
    except Exception:
        pass


# ============================================================
# ENVIRONMENT
# ============================================================

def find_zapret_dir() -> str:
    base = Path(__file__).resolve().parent
    candidates = [
        base / "zapret_files",
        base.parent / "windows" / "zapret_files",
        base.parent / "src_original",
        Path.cwd() / "zapret_files",
        Path.cwd() / "windows" / "zapret_files",
        Path.home() / "zapret",
        Path.home() / "Documents" / "zapret",
    ]
    for p in candidates:
        try:
            if p.is_dir() and any(
                f.is_file() and f.suffix.lower() == ".bat" and f.name.lower().startswith("general")
                for f in p.iterdir()
            ):
                return str(p.resolve())
        except Exception:
            continue
    return ""


def is_admin() -> bool:
    try:
        return os.geteuid() == 0
    except Exception:
        return False


def service_version(zapret_dir: str) -> str:
    try:
        p = Path(zapret_dir) / ".service" / "version.txt"
        if p.exists():
            return p.read_text(encoding="utf-8", errors="replace").strip()
    except Exception:
        pass
    return "—"


# ============================================================
# PROCESS HELPERS
# ============================================================

def run(cmd: Sequence[str], timeout: int = 20) -> Tuple[int, str]:
    try:
        proc = subprocess.run(
            list(cmd),
            capture_output=True,
            text=True,
            errors="replace",
            timeout=timeout,
            stdin=subprocess.DEVNULL,
        )
        return proc.returncode, (proc.stdout or "") + (proc.stderr or "")
    except subprocess.TimeoutExpired as e:
        out = ""
        if e.stdout:
            out += e.stdout if isinstance(e.stdout, str) else e.stdout.decode(errors="replace")
        return -1, out + "\nТаймаут выполнения команды"
    except FileNotFoundError:
        return -1, f"Команда не найдена: {cmd[0]}"
    except Exception as e:
        return -1, str(e)


def _iter_pids(names: Sequence[str]) -> List[int]:
    wanted = set(names)
    pids: List[int] = []
    try:
        entries = os.listdir("/proc")
    except Exception:
        return pids
    for entry in entries:
        if not entry.isdigit():
            continue
        pid = int(entry)
        if pid == os.getpid():
            continue
        comm = ""
        try:
            comm = Path(f"/proc/{entry}/comm").read_text(encoding="utf-8", errors="replace").strip()
        except Exception:
            pass
        if comm in wanted:
            pids.append(pid)
            continue
        # comm is truncated to 15 chars; fall back to cmdline basename
        try:
            raw = Path(f"/proc/{entry}/cmdline").read_bytes()
            if raw:
                argv0 = raw.split(b"\0")[0].decode(errors="replace")
                if os.path.basename(argv0) in wanted:
                    pids.append(pid)
        except Exception:
            pass
    return pids


def count_process(name: str) -> int:
    return len(_iter_pids([name]))


def get_process_start_time(names: Sequence[str]) -> Optional[datetime]:
    pids = _iter_pids(names)
    if not pids:
        return None
    try:
        stat = Path(f"/proc/{pids[0]}/stat").read_text(encoding="utf-8", errors="replace")
        parts = stat.rsplit(")", 1)[-1].split()
        start_ticks = int(parts[19])
        hz = os.sysconf(os.sysconf_names["SC_CLK_TCK"])
        btime = 0
        for line in Path("/proc/stat").read_text().splitlines():
            if line.startswith("btime "):
                btime = int(line.split()[1])
                break
        return datetime.fromtimestamp(btime + start_ticks / hz)
    except Exception:
        return None


BYPASS_PROCESS_NAMES = ("nfqws", "tpws", "nfqws2")


def kill_bypass_processes() -> None:
    for pid in _iter_pids(list(BYPASS_PROCESS_NAMES)):
        try:
            os.kill(pid, signal.SIGTERM)
        except Exception:
            pass


# ============================================================
# LINUX ENGINE (nfqws + nftables)
# ============================================================

def find_nfqws(zapret_dir: str) -> str:
    candidates = [
        shutil.which("nfqws"),
        shutil.which("nfqws2"),
        str(Path(zapret_dir) / "bin" / "nfqws") if zapret_dir else "",
        str(Path(zapret_dir) / "bin" / "nfqws2") if zapret_dir else "",
        str(Path(__file__).resolve().parent / "bin" / "nfqws") if zapret_dir else "",
        "/opt/zapret/nfqws",
        "/opt/zapret/nfqws2",
        "/usr/local/bin/nfqws",
        "/usr/local/sbin/nfqws",
    ]
    for c in candidates:
        if c and Path(c).is_file() and os.access(c, os.X_OK):
            return c
    return ""


def _runner_script() -> Path:
    return Path(__file__).resolve().parent / "zapret_runner.py"


def _privileged_prefix() -> List[str]:
    if is_admin():
        return []
    if shutil.which("pkexec"):
        return ["pkexec"]
    if shutil.which("sudo"):
        return ["sudo", "-n"]
    return []


def start_strategy(zapret_dir: str, strategy_file: str) -> Tuple[bool, str]:
    if not zapret_dir:
        return False, "Папка zapret_files не найдена."
    if not find_nfqws(zapret_dir):
        return False, (
            "Linux-движок Zapret (nfqws) не найден. Windows-компоненты winws2.exe и WinDivert "
            "не работают на Linux. Установите Linux-сборку zapret (nfqws) и повторите запуск."
        )
    prefix = _privileged_prefix()
    if not prefix and not is_admin():
        return False, "Для запуска обхода нужны права root (установите pkexec или запустите от root)."
    script = _runner_script()
    if not script.exists():
        return False, "Не найден вспомогательный скрипт zapret_runner.py."
    python = _root_python()
    cmd = prefix + [python, str(script), "start", zapret_dir, strategy_file]
    code, output = run(cmd, timeout=90)
    out = output.strip()
    if code == 0:
        return True, out or f"Запущена стратегия: {strategy_file}"
    return False, out or f"Не удалось запустить стратегию {strategy_file} (код {code})."


def _root_python() -> str:
    if is_admin() and sys.executable:
        return sys.executable
    for candidate in ("/usr/bin/python3", shutil.which("python3"), sys.executable):
        if candidate and Path(candidate).exists():
            return candidate
    return "python3"


def stop_strategy() -> Tuple[bool, str]:
    prefix = _privileged_prefix()
    script = _runner_script()
    if prefix and script.exists():
        cmd = prefix + [_root_python(), str(script), "stop"]
        code, output = run(cmd, timeout=60)
        if code == 0:
            return True, output.strip() or "Обход остановлен."
        # fall through to best-effort local kill
    kill_bypass_processes()
    return True, "Обход остановлен."


def parse_service_args_linux(zapret_dir: str, strategy_file: str) -> Tuple[List[str], str, str, str]:
    """Parse a Windows .bat strategy and return nfqws-compatible tokens.

    Returns (args, tcp_ports, udp_ports, error).
    """
    if not zapret_dir:
        return [], "", "", "Папка zapret_files не найдена."
    path = Path(zapret_dir) / strategy_file
    if not path.exists():
        return [], "", "", f"Файл стратегии не найден: {strategy_file}"
    try:
        gf = read_game_filter(zapret_dir)
        ws_mode = read_youtube_ws(zapret_dir)
        ws_options = "" if ws_mode == "disabled" else build_youtube_ws_options()
        ws_profile = build_youtube_ws_profile(ws_mode)

        lines = path.read_text(encoding="utf-8", errors="replace").splitlines()
        capture = 0
        raw_parts: List[str] = []
        for raw_line in lines:
            line = raw_line.rstrip("\r\n")
            if capture == 0 and line.lower().startswith("start "):
                pos = line.lower().find("winws2.exe")
                if pos >= 0:
                    line = line[pos + len("winws2.exe"):]
                    line = line.lstrip()
                    if line.startswith('"'):
                        line = line[1:]
                    capture = 1
            if capture != 1:
                continue
            stripped = line.strip()
            if not stripped:
                continue
            if stripped.endswith("^"):
                stripped = stripped[:-1].strip()
            else:
                capture = 2
            if not stripped:
                continue
            stripped = (
                stripped.replace("%BIN%", "./")
                .replace("%LISTS%", "../lists/")
                .replace("%LUA%", "../lua/")
                .replace("%GameFilterTCP%", gf["effective_tcp"])
                .replace("%GameFilterUDP%", gf["effective_udp"])
                .replace("%GameFilter%", gf["effective_tcp"])
                .replace("%YoutubeWSOptions%", ws_options)
                .replace("%YoutubeWSProfile%", ws_profile)
            )
            raw_parts.append(stripped)
        if capture != 2 or not raw_parts:
            return [], "", "", f"Не удалось прочитать команду winws2 из «{strategy_file}»"

        joined = " ".join(raw_parts)
        try:
            tokens = shlex.split(joined, posix=True)
        except ValueError as e:
            return [], "", "", f"Ошибка разбора аргументов стратегии: {e}"

        args: List[str] = []
        tcp_ports = ""
        udp_ports = ""
        skip_next = False
        for i, tok in enumerate(tokens):
            if skip_next:
                skip_next = False
                continue
            if tok == "--chdir":
                continue
            if tok.startswith("--wf-tcp-out="):
                tcp_ports = tok.split("=", 1)[1]
                continue
            if tok.startswith("--wf-udp-out="):
                udp_ports = tok.split("=", 1)[1]
                continue
            if tok == "--wf-tcp-out" and i + 1 < len(tokens):
                tcp_ports = tokens[i + 1]
                skip_next = True
                continue
            if tok == "--wf-udp-out" and i + 1 < len(tokens):
                udp_ports = tokens[i + 1]
                skip_next = True
                continue
            if tok.startswith("--wf-"):
                continue
            args.append(tok)
        if not any(a.startswith("--qnum") for a in args):
            args.insert(0, f"--qnum={QUEUE_NUM}")
        return args, tcp_ports, udp_ports, ""
    except Exception as e:
        return [], "", "", str(e)


# ============================================================
# LINUX SYSTEMD SERVICE / AUTOSTART
# ============================================================

def get_service_state() -> str:
    code, out = run(["systemctl", "is-active", LINUX_SERVICE_NAME], timeout=5)
    value = out.strip().splitlines()[0] if out.strip() else ""
    mapping = {
        "active": "RUNNING",
        "activating": "START_PENDING",
        "deactivating": "STOP_PENDING",
        "inactive": "STOPPED",
        "failed": "STOPPED",
    }
    if value in mapping:
        if value in ("inactive", "failed") and not service_exists():
            return ""
        return mapping[value]
    return ""


def service_exists() -> bool:
    try:
        if LINUX_SERVICE_PATH.exists():
            return True
    except Exception:
        pass
    code, _ = run(["systemctl", "cat", LINUX_SERVICE_NAME], timeout=5)
    return code == 0


def install_service(zapret_dir: str, strategy_file: str) -> Tuple[bool, str]:
    if not zapret_dir:
        return False, "Папка zapret_files не найдена."
    if not find_nfqws(zapret_dir):
        return False, (
            "Linux-движок Zapret (nfqws) не найден — служба не сможет запускать обход. "
            "Установите Linux-сборку zapret (nfqws)."
        )
    runner = _runner_script()
    if not runner.exists():
        return False, "Не найден zapret_runner.py."
    python = _root_python()
    def sd_quote(value: str) -> str:
        return '"' + value.replace("\\", "\\\\").replace('"', '\\"') + '"'
    unit = f"""[Unit]
Description=Zapret V1 UI DPI bypass ({strategy_file})
After=network-online.target
Wants=network-online.target

[Service]
Type=oneshot
RemainAfterExit=yes
ExecStart={python} {runner} start {sd_quote(zapret_dir)} {sd_quote(strategy_file)}
ExecStop={python} {runner} stop
Restart=no

[Install]
WantedBy=multi-user.target
"""
    tmp = Path("/tmp") / f"{LINUX_SERVICE_NAME}.tmp"
    try:
        tmp.write_text(unit, encoding="utf-8")
    except Exception as e:
        return False, f"Не удалось подготовить unit-файл: {e}"

    if is_admin():
        shell = (
            f"install -m 644 {shlex.quote(str(tmp))} {shlex.quote(str(LINUX_SERVICE_PATH))} && "
            f"systemctl daemon-reload && systemctl enable --now {LINUX_SERVICE_NAME}"
        )
        code, output = run(["sh", "-c", shell], timeout=90)
    elif shutil.which("pkexec"):
        shell = (
            f"install -m 644 {shlex.quote(str(tmp))} {shlex.quote(str(LINUX_SERVICE_PATH))} && "
            f"systemctl daemon-reload && systemctl enable --now {LINUX_SERVICE_NAME}"
        )
        code, output = run(["pkexec", "sh", "-c", shell], timeout=90)
    else:
        try:
            tmp.unlink(missing_ok=True)
        except Exception:
            pass
        return False, "Для установки системной службы нужны права root (pkexec не найден)."
    try:
        if code != 0:
            return False, f"Ошибка установки службы: {output.strip() or code}"
        return True, f"Служба «{LINUX_SERVICE_NAME}» установлена и запущена."
    finally:
        try:
            tmp.unlink(missing_ok=True)
        except Exception:
            pass


def stop_service() -> Tuple[bool, str]:
    if not service_exists():
        return False, "Служба zapret-v1-ui не установлена."
    if is_admin():
        code, output = run(["systemctl", "stop", LINUX_SERVICE_NAME], timeout=60)
    elif shutil.which("pkexec"):
        code, output = run(["pkexec", "systemctl", "stop", LINUX_SERVICE_NAME], timeout=60)
    else:
        return False, "Для остановки службы нужны права root (pkexec не найден)."
    if code != 0:
        return False, f"Не удалось остановить службу: {output.strip() or code}"
    return True, "Служба остановлена."


def remove_service() -> Tuple[bool, str]:
    if not service_exists():
        return True, "Служба не установлена."
    shell = (
        f"systemctl disable --now {LINUX_SERVICE_NAME} >/dev/null 2>&1; "
        f"rm -f {shlex.quote(str(LINUX_SERVICE_PATH))}; systemctl daemon-reload"
    )
    if is_admin():
        run(["sh", "-c", shell], timeout=90)
    elif shutil.which("pkexec"):
        run(["pkexec", "sh", "-c", shell], timeout=90)
    else:
        return False, "Для удаления службы нужны права root (pkexec не найден)."
    return True, "Служба удалена."


def autostart_path() -> Path:
    base = os.environ.get("XDG_CONFIG_HOME") or str(Path.home() / ".config")
    return Path(base) / "autostart" / AUTOSTART_FILE_NAME


def is_autostart_enabled() -> bool:
    return autostart_path().exists()


def enable_autostart() -> Tuple[bool, str]:
    try:
        script = Path(__file__).resolve().parent / "zapret_manager.py"
        python = sys.executable or "python3"
        desktop = f"""[Desktop Entry]
Type=Application
Name=Zapret V1 UI
Comment=Zapret V1 UI (свёрнуто в трей)
Exec={python} {script} --minimized
Icon=network-wired
Terminal=false
X-GNOME-Autostart-enabled=true
Categories=Network;System;
"""
        path = autostart_path()
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(desktop, encoding="utf-8")
        return True, "Автозапуск включён: Zapret V1 UI будет запускаться в трее при входе в систему."
    except Exception as e:
        return False, f"Не удалось включить автозапуск: {e}"


def disable_autostart() -> Tuple[bool, str]:
    try:
        path = autostart_path()
        if path.exists():
            path.unlink()
        return True, "Автозапуск выключен."
    except Exception as e:
        return False, f"Не удалось выключить автозапуск: {e}"


# ============================================================
# STRATEGIES
# ============================================================

@dataclass
class StrategyInfo:
    display_name: str
    file_name: str
    category: str


def natural_sort_key(name: str):
    return [int(t) if t.isdigit() else t.lower() for t in re.split(r"(\d+)", name)]


def clean_strategy_name(stem: str) -> str:
    if stem.lower() == "general":
        return "General"
    s = stem
    if s.lower().startswith("general ("):
        s = s[len("general ("):]
    if s.endswith(")"):
        s = s[:-1]
    return s.strip()


def get_strategy_category(name: str) -> str:
    lower = name.lower()
    if "fake tls auto" in lower:
        return "FAKE TLS AUTO"
    if "simple fake" in lower:
        return "SIMPLE FAKE"
    if "fake" in lower:
        return "FAKE"
    if "exp" in lower:
        return "EXPERIMENTAL"
    if "alt" in lower:
        return "ALT"
    return "STANDARD"


def load_strategies(zapret_dir: str) -> List[StrategyInfo]:
    result: List[StrategyInfo] = []
    if not zapret_dir or not Path(zapret_dir).is_dir():
        return result
    files = [
        p for p in Path(zapret_dir).iterdir()
        if p.is_file() and p.suffix.lower() == ".bat" and p.name.lower().startswith("general")
    ]
    files.sort(key=lambda p: natural_sort_key(p.name))
    for p in files:
        result.append(StrategyInfo(clean_strategy_name(p.stem), p.name, get_strategy_category(p.stem)))
    return result


# ============================================================
# GAME FILTER
# ============================================================

def game_filter_path(zapret_dir: str) -> Path:
    return Path(zapret_dir) / "utils" / "game_filter.enabled"


def youtube_ws_path(zapret_dir: str) -> Path:
    return Path(zapret_dir) / "utils" / "youtube_ws.enabled"


def check_updates_path(zapret_dir: str) -> Path:
    return Path(zapret_dir) / "utils" / "check_updates.enabled"


def ipset_path(zapret_dir: str) -> Path:
    return Path(zapret_dir) / "lists" / "ipset-all.txt"


def _effective_range(mode: str, which: str, tcp: str, udp: str) -> str:
    if mode == "all" or mode == which:
        return tcp if which == "tcp" else udp
    return "12"


def read_game_filter(zapret_dir: str) -> dict:
    data = {"mode": "disabled", "tcp": "1024-65535", "udp": "1024-65535"}
    try:
        path = game_filter_path(zapret_dir)
        if not path.exists():
            pass
        else:
            tcp_cand = None
            udp_cand = None
            mode = "disabled"
            for raw in path.read_text(encoding="utf-8", errors="replace").splitlines():
                if "=" not in raw:
                    continue
                key, val = raw.split("=", 1)
                key = key.strip().lower()
                val = val.strip()
                if key == "mode":
                    mode = val.lower()
                elif key == "all":
                    mode = "all"
                elif key == "tcp":
                    tcp_cand = val
                elif key == "udp":
                    udp_cand = val
            if validate_range(tcp_cand or ""):
                data["tcp"] = normalize_range(tcp_cand or "")
            if validate_range(udp_cand or ""):
                data["udp"] = normalize_range(udp_cand or "")
            if mode not in ("all", "tcp", "udp", "disabled"):
                mode = "disabled"
            data["mode"] = mode
    except Exception:
        pass
    data["effective_tcp"] = _effective_range(data["mode"], "tcp", data["tcp"], data["udp"])
    data["effective_udp"] = _effective_range(data["mode"], "udp", data["tcp"], data["udp"])
    return data


def game_filter_status_text(data: dict) -> str:
    mode = data.get("mode", "disabled")
    if mode == "all":
        return f"включено (TCP и UDP: {data['tcp']} / {data['udp']})"
    if mode == "tcp":
        return f"включено (TCP: {data['tcp']})"
    if mode == "udp":
        return f"включено (UDP: {data['udp']})"
    return "выключено"


def save_game_filter(zapret_dir: str, mode: str, tcp: str, udp: str) -> None:
    path = game_filter_path(zapret_dir)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(f"mode={mode}\ntcp={tcp}\nudp={udp}\n", encoding="utf-8")


def normalize_range(value: str) -> str:
    return value.replace(" ", "").replace("\t", "")


def validate_range(value: Optional[str]) -> bool:
    if not value or not value.strip():
        return False
    clean = normalize_range(value)
    if not clean:
        return False
    for item in clean.split(","):
        if not re.match(r"^[1-9][0-9]*(-[1-9][0-9]*)?$", item):
            return False
        parts = item.split("-")
        if len(parts) > 2:
            return False
        try:
            start = int(parts[0])
        except ValueError:
            return False
        if start > 65535:
            return False
        end = start
        if len(parts) == 2:
            try:
                end = int(parts[1])
            except ValueError:
                return False
            if end > 65535:
                return False
        if start > end:
            return False
    return True


# ============================================================
# YOUTUBE WS
# ============================================================

YOUTUBE_WS_MODES = [
    ("disabled", "Выключен", "Профиль GooglevideoWS не добавляется в конфигурацию"),
    ("ws-disorder", "WS Disorder", "Рекомендуемый режим: multidisorder для WebSocket (по умолчанию)"),
    ("ws-disorder2", "WS Disorder 2", "Расширенный multidisorder: pos=1,sld+2,midsld+2,endhost-3"),
    ("ws-fake", "WS Fake", "Fake + multidisorder с подменой ClientHello (blob gz)"),
]


def read_youtube_ws(zapret_dir: str) -> str:
    try:
        path = youtube_ws_path(zapret_dir)
        if not path.exists():
            save_youtube_ws(zapret_dir, "ws-disorder")
            return "ws-disorder"
        for raw in path.read_text(encoding="utf-8", errors="replace").splitlines():
            if "=" not in raw:
                continue
            key, val = raw.split("=", 1)
            if key.strip().lower() == "mode":
                val = val.strip().lower()
                if any(m[0] == val for m in YOUTUBE_WS_MODES):
                    return val
    except Exception:
        pass
    return "ws-disorder"


def save_youtube_ws(zapret_dir: str, mode: str) -> None:
    path = youtube_ws_path(zapret_dir)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(f"mode={mode}\n", encoding="utf-8")


# ============================================================
# USER LISTS / IPSET / HOSTS / UPDATES / FAKES
# ============================================================

USER_LIST_FILES = ["list-general-user.txt", "list-exclude-user.txt", "ipset-exclude-user.txt"]


def ensure_user_lists(zapret_dir: str) -> None:
    try:
        lists = Path(zapret_dir) / "lists"
        lists.mkdir(parents=True, exist_ok=True)
        files = {
            "ipset-exclude-user.txt": "203.0.113.113/32\n",
            "list-general-user.txt": "# Never leave this file empty\ndomain.example.abc\n",
            "list-exclude-user.txt": "domain.example.abc\n",
        }
        for name, default in files.items():
            p = lists / name
            if not p.exists():
                p.write_text(default, encoding="utf-8")
    except Exception:
        pass


def get_ipset_status(zapret_dir: str) -> str:
    try:
        path = ipset_path(zapret_dir)
        if not path.exists():
            return "any"
        raw = path.read_text(encoding="utf-8", errors="replace")
        if not raw.strip():
            return "any"
        if "203.0.113.113/32" in raw:
            return "none"
        return "loaded"
    except Exception:
        return "any"


def get_ipset_status_text(zapret_dir: str) -> str:
    return {"loaded": "Загружен", "none": "Выключен"}.get(get_ipset_status(zapret_dir), "Любой IP")


def switch_ipset(zapret_dir: str, target_mode: str) -> Tuple[bool, str]:
    try:
        list_file = ipset_path(zapret_dir)
        backup = Path(str(list_file) + ".backup")
        list_file.parent.mkdir(parents=True, exist_ok=True)
        current = get_ipset_status(zapret_dir)
        if current == target_mode:
            return True, f"Режим IPSet уже установлен: {get_ipset_status_text(zapret_dir)}"
        if target_mode == "none":
            if list_file.exists():
                if backup.exists():
                    backup.unlink()
                shutil.move(str(list_file), str(backup))
            list_file.write_text("203.0.113.113/32\n", encoding="utf-8")
            return True, "IPSet переключён в режим «Выключен»"
        if target_mode == "any":
            list_file.write_text("", encoding="utf-8")
            return True, "IPSet переключён в режим «Любой IP»"
        if target_mode == "loaded":
            if backup.exists():
                if list_file.exists():
                    list_file.unlink()
                shutil.move(str(backup), str(list_file))
                return True, "IPSet переключён в режим «Загружен» (восстановлен из резервной копии)"
            return False, "Нет резервной копии списка — сначала нажмите «Обновить IPSet»"
        return False, "Неизвестный режим IPSet"
    except Exception as e:
        return False, "Ошибка переключения IPSet: " + str(e)


def http_get(url: str, timeout: int = HTTP_TIMEOUT) -> str:
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Cache-Control": "no-cache"})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return resp.read().decode("utf-8", errors="replace")


def update_ipset(zapret_dir: str) -> Tuple[bool, str]:
    try:
        content = http_get(IPSET_URL)
        if not content.strip():
            return False, "Получен пустой список IPSet"
        path = ipset_path(zapret_dir)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content, encoding="utf-8")
        return True, "Список IPSet обновлён"
    except Exception as e:
        return False, "Ошибка обновления IPSet: " + str(e)


def update_hosts() -> Tuple[bool, bool, str, str]:
    """Returns (ok, needs_update, message, temp_path)."""
    try:
        url = HOSTS_URL + "?t=" + str(int(time.time() * 1000))
        content = http_get(url)
        if not content.strip():
            return False, False, "Получен пустой файл hosts", ""
        temp = str(Path("/tmp") / "zapret_hosts.txt")
        Path(temp).write_text(content, encoding="utf-8")
        lines = [ln for ln in content.replace("\r\n", "\n").split("\n") if ln.strip()]
        first = lines[0].strip() if lines else ""
        last = lines[-1].strip() if lines else ""
        hosts_text = ""
        try:
            hosts_text = Path("/etc/hosts").read_text(encoding="utf-8", errors="replace")
        except Exception:
            pass
        needs_update = True
        if first and last and first in hosts_text and last in hosts_text:
            needs_update = False
        if not needs_update:
            return True, False, "Файл hosts не требует обновления", temp
        return True, True, f"Файл hosts скачан: {temp}", temp
    except Exception as e:
        return False, False, "Ошибка обновления hosts: " + str(e), ""


def apply_hosts_file(temp_path: str) -> Tuple[bool, str]:
    """Install downloaded hosts file into /etc/hosts using pkexec (with backup)."""
    try:
        if not Path(temp_path).exists():
            return False, "Временный файл hosts не найден."
        if not is_admin() and not shutil.which("pkexec"):
            return False, "Для записи /etc/hosts нужны права root (pkexec не найден)."
        prefix = [] if is_admin() else ["pkexec"]
        cmd = prefix + [
            "sh", "-c",
            f'cp /etc/hosts /etc/hosts.zapret.bak 2>/dev/null; cp "{temp_path}" /etc/hosts',
        ]
        code, output = run(cmd, timeout=60)
        if code == 0:
            return True, "Системный файл /etc/hosts обновлён (резервная копия: /etc/hosts.zapret.bak)."
        return False, "Не удалось обновить /etc/hosts: " + (output.strip() or str(code))
    except Exception as e:
        return False, "Ошибка обновления /etc/hosts: " + str(e)


def check_updates(zapret_dir: str) -> Tuple[bool, str, str, str]:
    local = service_version(zapret_dir)
    try:
        url = UPDATE_VERSION_URL + "?t=" + str(int(time.time() * 1000))
        remote = http_get(url).strip()
        if not remote:
            return False, local, "", "Не удалось получить версию с GitHub"
        if local.strip().lower() == remote.lower():
            return True, local, remote, f"Установлена последняя версия: {local}"
        return True, local, remote, f"Доступна новая версия: {remote} (установлена {local}). Открываю страницу загрузки…"
    except Exception as e:
        return False, local, "", "Ошибка проверки обновлений: " + str(e)


def list_fake_files(zapret_dir: str) -> List[str]:
    bin_dir = Path(zapret_dir) / "bin"
    if not bin_dir.is_dir():
        return []
    names = []
    for p in bin_dir.iterdir():
        if p.is_file() and p.suffix.lower() == ".bin" and not p.name.lower().startswith("active_"):
            names.append(p.name)
    names.sort(key=str.lower)
    return names


def hash_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def get_active_fake_name(zapret_dir: str, active_file: str) -> str:
    try:
        bin_dir = Path(zapret_dir) / "bin"
        active_path = bin_dir / active_file
        if not active_path.exists():
            return "(не найден)"
        active_hash = hash_file(active_path)
        for name in list_fake_files(zapret_dir):
            if hash_file(bin_dir / name) == active_hash:
                return name
        return "(не найден среди .bin)"
    except Exception:
        return "(ошибка)"


def apply_fake(zapret_dir: str, active_file: str, source_file: str) -> Tuple[bool, str]:
    try:
        bin_dir = Path(zapret_dir) / "bin"
        active_path = bin_dir / active_file
        source_path = bin_dir / source_file
        if not source_path.exists():
            return False, "Исходный файл не найден: " + source_file
        if active_path.exists():
            active_path.unlink()
        shutil.copy2(str(source_path), str(active_path))
        return True, f"Активный фейк {active_file} заменён на {source_file}"
    except Exception as e:
        return False, "Ошибка замены фейка: " + str(e)


# ============================================================
# SERVICE ARGS HELPERS / NETWORK PROBES
# ============================================================

def build_youtube_ws_options() -> str:
    return '--wf-tcp-empty=1 --ipcache-hostname=1 --lua-init=@"../lua/wssize-compensate.lua" --lua-init=@"../lua/wssize-retry.lua"'


def build_youtube_ws_profile(mode: str) -> str:
    if mode == "disabled":
        return ""
    actions = {
        "ws-fake": "--lua-desync=fake:blob=gz:tcp_seq=-10000:tcp_ack=-66000:ip_id=zero:repeats=5 --lua-desync=multidisorder:pos=1,midsld:ip_id=zero",
        "ws-disorder2": "--lua-desync=multidisorder:pos=1,sld+2,midsld+2,endhost-3:ip_id=zero",
    }.get(mode, "--lua-desync=multidisorder:pos=1,midsld-1:ip_id=zero")
    return (
        "--name=GooglevideoWS --filter-tcp=443 --hostlist-domains=googlevideo.com --payload=all "
        "--in-range=-s1 --lua-desync=wssize_first_retry --lua-desync=wssize_compensate "
        "--in-range=x --lua-desync=wssize:wsize=1:scale=1 --payload=tls_client_hello "
        + actions + " --new"
    )


def probe_url(url: str, timeout_ms: int = 5000) -> bool:
    try:
        req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
        with urllib.request.urlopen(req, timeout=max(0.2, timeout_ms / 1000.0)) as resp:
            return 200 <= getattr(resp, "status", 200) < 500
    except Exception:
        return False
