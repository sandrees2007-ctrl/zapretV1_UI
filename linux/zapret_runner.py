#!/usr/bin/env python3
"""
Вспомогательный запуск Linux-обхода Zapret V1 UI.

Запускается от root (напрямую или через pkexec):
    zapret_runner.py start <zapret_dir> <strategy_file>
    zapret_runner.py stop

Настраивает правила nftables (queue 200) и запускает Linux-движок nfqws
с аргументами, извлечёнными из выбранного .bat-пресета (адаптированными
под Linux). Windows winws2.exe и WinDivert здесь не используются.
"""

from __future__ import annotations

import os
import shlex
import shutil
import signal
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import zapret_core  # noqa: E402

PID_FILE = Path("/run/zapret-v1-ui-nfqws.pid")
LOG_FILE = Path("/tmp/zapret-v1-ui-nfqws.log")


def _read_pid() -> int:
    try:
        return int(PID_FILE.read_text().strip())
    except Exception:
        return 0


def _kill_existing() -> None:
    pid = _read_pid()
    if pid:
        try:
            os.kill(pid, signal.SIGTERM)
        except Exception:
            pass
    zapret_core.kill_bypass_processes()
    try:
        PID_FILE.unlink(missing_ok=True)
    except Exception:
        pass


def _delete_nft_table() -> None:
    if shutil.which("nft"):
        subprocess.run(["nft", "delete", "table", "inet", "zapret"], capture_output=True, text=True)


def _setup_nft(tcp_ports: str, udp_ports: str) -> tuple[bool, str]:
    nft = shutil.which("nft")
    if not nft:
        return False, "Утилита nft не найдена (установите nftables)."
    rules = ["table inet zapret {", "  chain output {", "    type filter hook output priority 0; policy accept;"]
    if tcp_ports:
        rules.append(f"    meta l4proto tcp tcp dport {{ {tcp_ports.replace(',', ', ')} }} queue num {zapret_core.QUEUE_NUM} bypass")
    if udp_ports:
        rules.append(f"    meta l4proto udp udp dport {{ {udp_ports.replace(',', ', ')} }} queue num {zapret_core.QUEUE_NUM} bypass")
    rules += ["  }", "}"]
    _delete_nft_table()
    proc = subprocess.run([nft, "-f", "-"], input="\n".join(rules) + "\n", text=True, capture_output=True)
    if proc.returncode != 0:
        return False, "Не удалось настроить nftables: " + (proc.stderr or proc.stdout).strip()
    return True, ""


def cmd_start(zapret_dir: str, strategy_file: str) -> int:
    if os.geteuid() != 0:
        print("Требуются права root.")
        return 2
    nfqws = zapret_core.find_nfqws(zapret_dir)
    if not nfqws:
        print("Не найден Linux-движок Zapret (nfqws).")
        return 2
    args, tcp_ports, udp_ports, error = zapret_core.parse_service_args_linux(zapret_dir, strategy_file)
    if error:
        print(error)
        return 2
    _kill_existing()
    ok, message = _setup_nft(tcp_ports, udp_ports)
    if not ok:
        print(message)
        return 3
    bin_dir = Path(zapret_dir) / "bin"
    work_dir = str(bin_dir if bin_dir.is_dir() else Path(zapret_dir))
    try:
        log = open(LOG_FILE, "ab")
    except Exception:
        log = subprocess.DEVNULL
    try:
        proc = subprocess.Popen(
            [nfqws] + args,
            cwd=work_dir,
            stdin=subprocess.DEVNULL,
            stdout=log,
            stderr=log,
            start_new_session=True,
        )
        PID_FILE.write_text(str(proc.pid))
        print(f"nfqws запущен (pid {proc.pid}), стратегия: {strategy_file}. Лог: {LOG_FILE}")
        return 0
    except Exception as e:
        _delete_nft_table()
        print("Не удалось запустить nfqws: " + str(e))
        return 4


def cmd_stop() -> int:
    _kill_existing()
    _delete_nft_table()
    print("Обход остановлен.")
    return 0


def main() -> int:
    if len(sys.argv) < 2:
        print("Использование: zapret_runner.py start <zapret_dir> <strategy_file> | stop")
        return 1
    cmd = sys.argv[1]
    if cmd == "start":
        if len(sys.argv) < 4:
            print("Не указана папка Zapret или стратегия.")
            return 1
        return cmd_start(sys.argv[2], sys.argv[3])
    if cmd == "stop":
        return cmd_stop()
    print("Неизвестная команда: " + cmd)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
