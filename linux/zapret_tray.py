#!/usr/bin/env python3
"""
Системный трей для Zapret V1 UI (Linux).

Использует GTK3 + AyatanaAppIndicator3 (StatusNotifierItem / DBus),
поэтому работает как в X11, так и в Wayland-окружениях с поддержкой
системного трея (KDE, Waybar, Quickshell/Omarchy, GNOME с расширением).

Связь с основным приложением — через Unix-сокет:
    open  — показать и поднять окно
    quit  — корректно завершить приложение
"""

from __future__ import annotations

import os
import signal
import socket
import sys
import time


def _send(sock_path: str, command: str) -> None:
    try:
        with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as s:
            s.settimeout(2.0)
            s.connect(sock_path)
            s.sendall((command + "\n").encode("utf-8"))
    except Exception:
        pass


def main() -> int:
    if len(sys.argv) < 3:
        print("Usage: zapret_tray.py <socket_path> <parent_pid>", file=sys.stderr)
        return 1
    sock_path = sys.argv[1]
    try:
        parent_pid = int(sys.argv[2])
    except ValueError:
        parent_pid = 0

    import gi

    gi.require_version("Gtk", "3.0")
    try:
        gi.require_version("AyatanaAppIndicator3", "0.1")
        from gi.repository import AyatanaAppIndicator3 as AppIndicator3
    except Exception:
        try:
            gi.require_version("AppIndicator3", "0.1")
            from gi.repository import AppIndicator3  # type: ignore
        except Exception as e:
            print(f"AppIndicator не найден: {e}", file=sys.stderr)
            return 2
    from gi.repository import GLib, Gtk

    icon_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "zapret_icon.png")

    indicator = AppIndicator3.Indicator.new(
        "zapret-v1-ui",
        "network-wired",
        AppIndicator3.IndicatorCategory.APPLICATION_STATUS,
    )
    if os.path.exists(icon_path):
        try:
            # libayatana-appindicator принимает абсолютный путь к иконке
            indicator.set_icon_full(icon_path, "Zapret V1 UI")
        except Exception:
            indicator.set_icon_full("network-wired", "Zapret V1 UI")
    indicator.set_title("Zapret V1 UI")
    indicator.set_status(AppIndicator3.IndicatorStatus.ACTIVE)

    menu = Gtk.Menu()

    item_open = Gtk.MenuItem(label="Открыть Zapret V1 UI")
    item_open.connect("activate", lambda *_: _send(sock_path, "open"))
    menu.append(item_open)

    menu.append(Gtk.SeparatorMenuItem())

    item_quit = Gtk.MenuItem(label="Выход")
    item_quit.connect("activate", lambda *_: (_send(sock_path, "quit"), Gtk.main_quit()))
    menu.append(item_quit)
    menu.show_all()
    indicator.set_menu(menu)

    # Клик по значку в трее также открывает окно
    for signal_name in ("activate", "secondary-activate"):
        try:
            indicator.connect(signal_name, lambda *_: _send(sock_path, "open"))
        except Exception:
            pass

    def on_term(*_args):
        Gtk.main_quit()
        return False

    signal.signal(signal.SIGTERM, on_term)
    signal.signal(signal.SIGINT, on_term)

    def watch_parent() -> bool:
        # Завершаемся, если основное приложение закрылось
        if parent_pid > 0:
            try:
                os.kill(parent_pid, 0)
            except OSError:
                Gtk.main_quit()
                return False
        if not os.path.exists(sock_path):
            # сокет мог быть пересоздан; проверяем только исчезновение процесса
            pass
        return True

    GLib.timeout_add_seconds(2, watch_parent)
    Gtk.main()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
