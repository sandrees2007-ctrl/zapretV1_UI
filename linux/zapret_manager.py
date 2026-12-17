#!/usr/bin/env python3
"""
Zapret V1 UI — Linux Edition.

Графический интерфейс управления Zapret для Linux, повторяющий
интерфейс и возможности Windows-версии (Zapret V1 UI):
  • тёмная чёрно-фиолетовая тема, боковая навигация, простой/экспертный вид;
  • выбор сервисов, проверка отклика, автоподбор стратегии, сторож соединения;
  • Game Filter, YouTube WS, IPSet, hosts, пользовательские списки, фейки;
  • диагностика, журнал, обновления, автозапуск и systemd-служба;
  • сворачивание в системный трей при закрытии окна (приложение продолжает
    работать), пункт «Открыть Zapret V1 UI» и клик по значку в трее.
"""

from __future__ import annotations

import argparse
import os
import signal
import socket
import subprocess
import sys
import threading
import time
import tkinter as tk
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from tkinter import font as tkfont
from tkinter import messagebox, ttk
from typing import Callable, List, Optional

sys.path.insert(0, str(Path(__file__).resolve().parent))
import zapret_core as core  # noqa: E402

APP_VERSION = core.APP_VERSION

# ============================================================
# THEME (совпадает с windows/ZapretUI/UiTheme.cs)
# ============================================================

C = {
    "bg": "#09080E",
    "sidebar": "#0C0A12",
    "topbar": "#0B0911",
    "card": "#12101B",
    "card2": "#181524",
    "card_hover": "#1C182A",
    "card_warm": "#1E1832",
    "input": "#0E0C16",
    "border": "#2E2942",
    "border_soft": "#201C2F",
    "border_active": "#8B5CF6",
    "text": "#F4F2FC",
    "text_soft": "#D0CBE0",
    "muted": "#9A96AF",
    "dim": "#6C6980",
    "accent": "#8B5CF6",
    "accent_hi": "#C4B5FD",
    "accent_deep": "#6D28D9",
    "accent_ink": "#140B2A",
    "accent_soft": "#7C3AED",
    "accent_bg": "#231B3E",
    "success": "#4ADE80",
    "success_bg": "#112A1F",
    "success_border": "#20563E",
    "warning": "#FBBF24",
    "warning_bg": "#30240E",
    "danger": "#FF8080",
    "danger_bg": "#32171B",
    "danger_border": "#703038",
}

SERVICES = [
    ("YouTube", "YT", "#FF5656", "https://www.youtube.com"),
    ("Discord", "DC", "#7C8AFF", "https://discord.com"),
    ("Telegram Web", "TG", "#38BDF8", "https://web.telegram.org"),
    ("Steam", "ST", "#66C0F4", "https://store.steampowered.com"),
    ("Spotify", "SP", "#1ED760", "https://open.spotify.com"),
    ("Google", "G", "#FBBF24", "https://www.google.com"),
    ("Cloudflare", "CF", "#F6821F", "https://www.cloudflare.com"),
    ("Reddit", "RD", "#FF6A3D", "https://www.reddit.com"),
    ("Twitter/X", "X", "#E2E5EB", "https://x.com"),
    ("Instagram", "IG", "#E879F9", "https://www.instagram.com"),
]

DIAG_TITLES = [
    "Права администратора (root)",
    "Файлы Zapret и движок nfqws",
    "systemd-resolved / DNS",
    "Системный прокси",
    "nftables / iptables",
    "DoH (resolved.conf)",
    "Конфликтующие службы и процессы",
    "VPN и сетевые фильтры",
    "Путь установки (кириллица / пробелы)",
    "Пользовательские списки",
]


def make_fonts(root: tk.Misc):
    families = set(tkfont.families(root))
    family = next(
        (n for n in ("Noto Sans", "Segoe UI", "Ubuntu", "Liberation Sans", "DejaVu Sans") if n in families),
        tkfont.nametofont("TkDefaultFont").actual("family"),
    )
    mono = next(
        (n for n in ("Noto Sans Mono", "JetBrains Mono", "Liberation Mono", "DejaVu Sans Mono") if n in families),
        tkfont.nametofont("TkFixedFont").actual("family"),
    )
    return family, mono


def round_rect(canvas: tk.Canvas, x1: float, y1: float, x2: float, y2: float, r: float = 10, **kwargs):
    r = max(1.0, min(r, (x2 - x1) / 2, (y2 - y1) / 2))
    points = [
        x1 + r, y1, x2 - r, y1, x2, y1, x2, y1 + r,
        x2, y2 - r, x2, y2, x2 - r, y2, x1 + r, y2,
        x1, y2, x1, y2 - r, x1, y1 + r, x1, y1,
    ]
    return canvas.create_polygon(points, smooth=True, splinesteps=24, **kwargs)


def bind_tree(widget: tk.Misc, sequence: str, callback):
    widget.bind(sequence, callback)
    for child in widget.winfo_children():
        bind_tree(child, sequence, callback)


def set_cursor_tree(widget: tk.Misc, cursor: str):
    try:
        widget.configure(cursor=cursor)
    except Exception:
        pass
    for child in widget.winfo_children():
        set_cursor_tree(child, cursor)


# ============================================================
# CUSTOM WIDGETS
# ============================================================

class ModernButton(tk.Canvas):
    STYLES = {
        "primary": (C["accent"], C["accent_hi"], C["accent_deep"], C["accent_hi"], C["accent"]),
        "secondary": (C["card2"], C["card_hover"], C["border"], C["text"], C["border_active"]),
        "ghost": (C["card"], C["card2"], C["border"], C["text_soft"], C["accent"]),
        "danger": (C["danger_bg"], "#3E1D24", C["danger_border"], C["danger"], C["danger"]),
    }

    def __init__(self, parent, text="", command: Optional[Callable] = None,
                 variant="primary", width=120, height=34, radius=9,
                 font=None, icon="", bg=None, **kwargs):
        self._bg = bg or parent.cget("bg")
        super().__init__(parent, width=width, height=height, bg=self._bg,
                         highlightthickness=0, bd=0, **kwargs)
        self._text = text
        self._command = command
        self._variant = variant
        self._radius = radius
        self._font = font or ("TkDefaultFont", 9, "bold")
        self._icon = icon
        self._enabled = True
        self._hover = False
        self._pressed = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._on_enter)
        self.bind("<Leave>", self._on_leave)
        self.bind("<ButtonPress-1>", self._on_press)
        self.bind("<ButtonRelease-1>", self._on_release)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(2, self.winfo_width())
        h = max(2, self.winfo_height())
        if not self._enabled:
            fill, border, fg = C["card"], C["border_soft"], C["dim"]
        else:
            fill, hover, border, fg, hover_border = self.STYLES.get(self._variant, self.STYLES["secondary"])
            if self._hover:
                fill = hover
                border = hover_border
            if self._pressed:
                fill = border
        round_rect(self, 1, 1, w - 1, h - 1, self._radius, fill=fill, outline=border, width=1)
        label = f"{self._icon}  {self._text}" if self._icon else self._text
        self.create_text(w / 2, h / 2, text=label, fill=fg, font=self._font, anchor="center")

    def _on_enter(self, _e):
        if not self._enabled:
            return
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _on_leave(self, _e):
        self._hover = False
        self._pressed = False
        self._draw()

    def _on_press(self, _e):
        if not self._enabled:
            return
        self._pressed = True
        self._draw()

    def _on_release(self, e):
        if not self._enabled:
            return
        was = self._pressed
        self._pressed = False
        self._draw()
        if was and 0 <= e.x <= self.winfo_width() and 0 <= e.y <= self.winfo_height():
            if self._command:
                self._command()

    def set_text(self, text: str):
        self._text = text
        self._draw()

    def set_variant(self, variant: str):
        self._variant = variant
        self._draw()

    def set_icon(self, icon: str):
        self._icon = icon
        self._draw()

    def set_enabled(self, enabled: bool):
        self._enabled = bool(enabled)
        self._draw()


class NavButton(tk.Canvas):
    def __init__(self, parent, glyph, title, subtitle, command: Optional[Callable] = None, bg=None):
        super().__init__(parent, height=62, bg=bg or C["sidebar"], highlightthickness=0, bd=0)
        self.glyph = glyph
        self.title = title
        self.subtitle = subtitle
        self.command = command
        self.active = False
        self.badge_text = ""
        self._hover = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._on_enter)
        self.bind("<Leave>", self._on_leave)
        self.bind("<Button-1>", self._on_click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        if self.active:
            fill, border = C["card2"], C["border"]
        elif self._hover:
            fill, border = C["card"], C["border_soft"]
        else:
            fill, border = C["sidebar"], C["sidebar"]
        round_rect(self, 1, 1, w - 1, h - 1, 10, fill=fill, outline=border)
        if self.active:
            round_rect(self, 1, 12, 4, h - 12, 2, fill=C["accent"], outline=C["accent"])
        icon_color = C["accent_hi"] if self.active else C["muted"]
        self.create_text(26, h / 2, text=self.glyph, fill=icon_color,
                         font=("TkDefaultFont", 12, "bold"), anchor="center")
        self.create_text(46, h / 2 - 10, text=self.title,
                         fill=C["text"] if self.active else C["text_soft"],
                         font=("TkDefaultFont", 10, "bold"), anchor="w")
        self.create_text(46, h / 2 + 11, text=self.subtitle, fill=C["dim"] if not self.active else C["muted"],
                         font=("TkDefaultFont", 8), anchor="w")
        if self.badge_text:
            bw = 34
            x2 = w - 12
            round_rect(self, x2 - bw, h / 2 - 10, x2, h / 2 + 10, 8,
                       fill=C["success_bg"], outline=C["success_border"])
            self.create_text(x2 - bw / 2, h / 2, text=self.badge_text, fill=C["success"],
                             font=("TkDefaultFont", 8, "bold"))

    def set_active(self, active: bool):
        self.active = bool(active)
        self._draw()

    def set_badge(self, text: str):
        self.badge_text = text or ""
        self._draw()

    def _on_enter(self, _e):
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _on_leave(self, _e):
        self._hover = False
        self._draw()

    def _on_click(self, _e):
        if self.command:
            self.command()


class SegmentedToggle(tk.Canvas):
    def __init__(self, parent, items, command: Optional[Callable] = None, bg=None):
        super().__init__(parent, height=34, bg=bg or C["sidebar"], highlightthickness=0, bd=0)
        self.items = items
        self.command = command
        self.selected = 1
        self._hover_idx = -1
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Motion>", self._on_motion)
        self.bind("<Leave>", self._on_leave)
        self.bind("<Button-1>", self._on_click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        round_rect(self, 1, 1, w - 1, h - 1, 10, fill=C["input"], outline=C["border"])
        n = max(1, len(self.items))
        seg_w = (w - 6) / n
        for i, item in enumerate(self.items):
            x1 = 3 + i * seg_w
            x2 = x1 + seg_w - 2
            if i == self.selected:
                round_rect(self, x1, 3, x2, h - 3, 8, fill=C["accent_bg"], outline=C["border_active"])
                fg = C["accent_hi"]
            elif i == self._hover_idx:
                round_rect(self, x1, 3, x2, h - 3, 8, fill=C["card2"], outline=C["border_soft"])
                fg = C["text_soft"]
            else:
                fg = C["muted"]
            self.create_text((x1 + x2) / 2, h / 2, text=item, fill=fg,
                             font=("TkDefaultFont", 8, "bold" if i == self.selected else "normal"))

    def _idx(self, x):
        w = max(4, self.winfo_width())
        seg_w = (w - 6) / max(1, len(self.items))
        return max(0, min(len(self.items) - 1, int((x - 3) // max(1, seg_w))))

    def _on_motion(self, e):
        idx = self._idx(e.x)
        if idx != self._hover_idx:
            self._hover_idx = idx
            self.configure(cursor="hand2")
            self._draw()

    def _on_leave(self, _e):
        self._hover_idx = -1
        self._draw()

    def _on_click(self, e):
        idx = self._idx(e.x)
        if idx != self.selected:
            self.selected = idx
            self._draw()
            if self.command:
                self.command(idx)

    def set_selected_silent(self, idx: int):
        self.selected = max(0, min(len(self.items) - 1, idx))
        self._draw()


class ToggleSwitch(tk.Canvas):
    def __init__(self, parent, checked=False, command: Optional[Callable] = None, bg=None):
        super().__init__(parent, width=46, height=24, bg=bg or C["card"], highlightthickness=0, bd=0)
        self.checked = bool(checked)
        self.command = command
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Button-1>", self._toggle)
        self.bind("<Enter>", lambda _e: self.configure(cursor="hand2"))
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        if self.checked:
            fill, border = C["accent"], C["accent_hi"]
        else:
            fill, border = C["input"], C["border"]
        round_rect(self, 1, 1, w - 1, h - 1, h / 2, fill=fill, outline=border)
        knob_r = h / 2 - 4
        cx = w - h / 2 if self.checked else h / 2
        self.create_oval(cx - knob_r, h / 2 - knob_r, cx + knob_r, h / 2 + knob_r,
                         fill="#FFFFFF" if self.checked else C["muted"], outline="")

    def _toggle(self, _e=None):
        self.checked = not self.checked
        self._draw()
        if self.command:
            self.command(self.checked)

    def set_checked_silent(self, value: bool):
        self.checked = bool(value)
        self._draw()


class PillBadge(tk.Canvas):
    def __init__(self, parent, text="", width=86, height=28, fill=None, border=None,
                 fg=None, dot_color=None, icon="", command: Optional[Callable] = None, bg=None):
        super().__init__(parent, width=width, height=height, bg=bg or C["topbar"],
                         highlightthickness=0, bd=0)
        self.text = text
        self.fill = fill or C["card2"]
        self.border = border or C["border"]
        self.fg = fg or C["text_soft"]
        self.dot_color = dot_color
        self.icon = icon
        self.command = command
        self._hover = False
        self.bind("<Configure>", lambda _e: self._draw())
        if command:
            self.bind("<Button-1>", lambda _e: command())
            self.bind("<Enter>", self._enter)
            self.bind("<Leave>", self._leave)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        round_rect(self, 1, 1, w - 1, h - 1, h / 2, fill=self.fill, outline=self.border)
        left = 10
        if self.dot_color:
            self.create_oval(left, h / 2 - 4, left + 8, h / 2 + 4, fill=self.dot_color, outline="")
            left += 16
        elif self.icon:
            self.create_text(left + 4, h / 2, text=self.icon, fill=self.fg,
                             font=("TkDefaultFont", 9, "bold"))
            left += 18
        if self.command:
            self.create_text((left + w - 10) / 2, h / 2, text=self.text, fill=self.fg,
                             font=("TkDefaultFont", 8, "bold"))
        else:
            self.create_text((left + w - 10) / 2, h / 2, text=self.text, fill=self.fg,
                             font=("TkDefaultFont", 8, "bold"))

    def _enter(self, _e):
        self.configure(cursor="hand2")
        self._hover = True

    def _leave(self, _e):
        self._hover = False

    def update_style(self, text=None, fill=None, border=None, fg=None, dot_color=None):
        if text is not None:
            self.text = text
        if fill is not None:
            self.fill = fill
        if border is not None:
            self.border = border
        if fg is not None:
            self.fg = fg
        if dot_color is not None:
            self.dot_color = dot_color
        self._draw()


class OptionCard(tk.Canvas):
    def __init__(self, parent, text, subtitle="", selected=False,
                 command: Optional[Callable] = None, height=64, bg=None, font=None):
        super().__init__(parent, height=height, bg=bg or C["card"], highlightthickness=0, bd=0)
        self.text = text
        self.subtitle = subtitle
        self.selected = bool(selected)
        self.command = command
        self._hover = False
        self._font = font or ("TkDefaultFont", 9, "bold")
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._enter)
        self.bind("<Leave>", self._leave)
        self.bind("<Button-1>", self._click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        if self.selected:
            fill, border = C["card_warm"], C["border_active"]
        elif self._hover:
            fill, border = C["card_hover"], C["border_active"]
        else:
            fill, border = C["card2"], C["border"]
        round_rect(self, 1, 1, w - 1, h - 1, 10, fill=fill, outline=border)
        # radio
        cx, cy = 22, h / 2
        self.create_oval(cx - 7, cy - 7, cx + 7, cy + 7,
                         outline=C["accent"] if self.selected else C["dim"], width=2)
        if self.selected:
            self.create_oval(cx - 3.5, cy - 3.5, cx + 3.5, cy + 3.5,
                             fill=C["accent"], outline="")
        tx = 42
        if self.subtitle:
            self.create_text(tx, h / 2 - 10, text=self.text, fill=C["text"],
                             font=self._font, anchor="w")
            self.create_text(tx, h / 2 + 10, text=self.subtitle, fill=C["muted"],
                             font=("TkDefaultFont", 8), anchor="w",
                             width=max(20, w - tx - 12))
        else:
            self.create_text(tx, h / 2, text=self.text, fill=C["text"],
                             font=self._font, anchor="w")

    def set_selected(self, value: bool):
        self.selected = bool(value)
        self._draw()

    def set_subtitle(self, subtitle: str):
        self.subtitle = subtitle
        self._draw()

    def _enter(self, _e):
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _leave(self, _e):
        self._hover = False
        self._draw()

    def _click(self, _e):
        if self.command:
            self.command()


class QuickCard(tk.Canvas):
    def __init__(self, parent, text, glyph, accent, command=None, selected=False, bg=None):
        super().__init__(parent, height=78, bg=bg or C["card"], highlightthickness=0, bd=0)
        self.text = text
        self.glyph = glyph
        self.accent = accent
        self.command = command
        self.selected = selected
        self._hover = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._enter)
        self.bind("<Leave>", self._leave)
        self.bind("<Button-1>", self._click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        fill = C["card_warm"] if self.selected else (C["card_hover"] if self._hover else C["card2"])
        border = C["border_active"] if (self.selected or self._hover) else C["border"]
        round_rect(self, 1, 1, w - 1, h - 1, 10, fill=fill, outline=border)
        # glyph in colored rounded square
        gx, gy, s = 14, h / 2 - 15, 30
        round_rect(self, gx, gy, gx + s, gy + s, 8, fill=self._mix_color(self.accent, 0.18), outline="")
        self.create_text(gx + s / 2, gy + s / 2, text=self.glyph, fill=self.accent,
                         font=("TkDefaultFont", 10, "bold"))
        self.create_text(gx + s + 10, h / 2, text=self.text, fill=C["text"],
                         font=("TkDefaultFont", 9, "bold"), anchor="w")

    @staticmethod
    def _mix_color(hex_color: str, factor: float) -> str:
        try:
            r = int(hex_color[1:3], 16)
            g = int(hex_color[3:5], 16)
            b = int(hex_color[5:7], 16)
            r = int(r * factor)
            g = int(g * factor)
            b = int(b * factor)
            return f"#{r:02x}{g:02x}{b:02x}"
        except Exception:
            return C["card2"]

    def set_selected(self, value: bool):
        self.selected = bool(value)
        self._draw()

    def _enter(self, _e):
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _leave(self, _e):
        self._hover = False
        self._draw()

    def _click(self, _e):
        if self.command:
            self.command()


class ServiceCard(tk.Canvas):
    STATUS_COLORS = {
        "unknown": C["dim"],
        "checking": C["warning"],
        "available": C["success"],
        "unavailable": C["danger"],
    }
    STATUS_TEXT = {
        "unknown": "не проверен",
        "checking": "проверка…",
        "available": "доступен",
        "unavailable": "недоступен",
    }

    def __init__(self, parent, name, monogram, accent, selected=True, command=None, bg=None):
        super().__init__(parent, height=76, bg=bg or C["bg"], highlightthickness=0, bd=0)
        self.name = name
        self.monogram = monogram
        self.accent = accent
        self.selected = selected
        self.status = "unknown"
        self.command = command
        self._hover = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._enter)
        self.bind("<Leave>", self._leave)
        self.bind("<Button-1>", self._click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        fill = C["card_warm"] if self.selected else (C["card_hover"] if self._hover else C["card"])
        border = C["border_active"] if (self.selected or self._hover) else C["border"]
        round_rect(self, 1, 1, w - 1, h - 1, 10, fill=fill, outline=border)
        mx, my, ms = 12, 12, 34
        round_rect(self, mx, my, mx + ms, my + ms, 9,
                   fill=QuickCard._mix_color(self.accent, 0.2), outline="")
        self.create_text(mx + ms / 2, my + ms / 2, text=self.monogram, fill=self.accent,
                         font=("TkDefaultFont", 9, "bold"))
        self.create_text(mx + ms + 10, 26, text=self.name, fill=C["text"],
                         font=("TkDefaultFont", 9, "bold"), anchor="w")
        dot = self.STATUS_COLORS.get(self.status, C["dim"])
        self.create_oval(mx + ms + 10, 44, mx + ms + 16, 50, fill=dot, outline="")
        self.create_text(mx + ms + 22, 47, text=self.STATUS_TEXT.get(self.status, ""),
                         fill=dot if self.status != "unknown" else C["muted"],
                         font=("TkDefaultFont", 8), anchor="w")
        if self.selected:
            self.create_oval(w - 20, 12, w - 10, 22, fill=C["accent"], outline=C["accent_hi"])

    def set_selected(self, value: bool):
        self.selected = bool(value)
        self._draw()

    def set_status(self, status: str):
        self.status = status
        self._draw()

    def _enter(self, _e):
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _leave(self, _e):
        self._hover = False
        self._draw()

    def _click(self, _e):
        if self.command:
            self.command()


class StrategyCard(tk.Canvas):
    def __init__(self, parent, display_name, category, selected=False,
                 on_select=None, on_run=None, bg=None):
        super().__init__(parent, height=44, bg=bg or C["card"], highlightthickness=0, bd=0)
        self.display_name = display_name
        self.category = category
        self.selected = selected
        self.result_text = ""
        self.result_ok = None
        self.on_select = on_select
        self.on_run = on_run
        self._hover = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Enter>", self._enter)
        self.bind("<Leave>", self._leave)
        self.bind("<Button-1>", self._click)
        self.bind("<Double-Button-1>", self._double)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        fill = C["card_warm"] if self.selected else (C["card_hover"] if self._hover else C["card2"])
        border = C["border_active"] if (self.selected or self._hover) else C["border"]
        round_rect(self, 1, 1, w - 1, h - 1, 9, fill=fill, outline=border)
        if self.selected:
            round_rect(self, 1, 10, 4, h - 10, 2, fill=C["accent"], outline="")
        self.create_text(16, h / 2, text=self.display_name, fill=C["text"],
                         font=("TkDefaultFont", 9, "bold"), anchor="w")
        cat_w = 92
        if self.result_text:
            color = C["success"] if self.result_ok else (C["danger"] if self.result_ok is False else C["warning"])
            self.create_text(w - 14, h / 2, text=self.result_text, fill=color,
                             font=("TkDefaultFont", 8, "bold"), anchor="e")
            right_pad = 100
        else:
            right_pad = 14
        self.create_text(w - right_pad - 8, h / 2, text=self.category, fill=C["muted"],
                         font=("TkDefaultFont", 8), anchor="e")

    def set_selected(self, value: bool):
        self.selected = bool(value)
        self._draw()

    def set_result(self, text: str, ok):
        self.result_text = text or ""
        self.result_ok = ok
        self._draw()

    def _enter(self, _e):
        self._hover = True
        self.configure(cursor="hand2")
        self._draw()

    def _leave(self, _e):
        self._hover = False
        self._draw()

    def _click(self, _e):
        if self.on_select:
            self.on_select()

    def _double(self, _e):
        if self.on_run:
            self.on_run()


class DiagRow(tk.Canvas):
    def __init__(self, parent, text, bg=None):
        super().__init__(parent, height=26, bg=bg or C["card"], highlightthickness=0, bd=0)
        self.text = text
        self.state = "info"
        self.detail = "—"
        self.bind("<Configure>", lambda _e: self._draw())
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(4, self.winfo_width())
        h = max(4, self.winfo_height())
        color = {
            "ok": C["success"],
            "warn": C["warning"],
            "error": C["danger"],
        }.get(self.state, C["muted"])
        glyph = {"ok": "✓", "warn": "!", "error": "✕"}.get(self.state, "•")
        cx = 10
        self.create_oval(cx - 8, h / 2 - 8, cx + 8, h / 2 + 8, fill=C["card2"], outline=color)
        self.create_text(cx, h / 2, text=glyph, fill=color, font=("TkDefaultFont", 8, "bold"))
        self.create_text(28, h / 2, text=self.text, fill=C["text_soft"],
                         font=("TkDefaultFont", 9), anchor="w")
        self.create_text(w - 8, h / 2, text=self.detail, fill=color,
                         font=("TkDefaultFont", 8), anchor="e")

    def set_data(self, state: str, detail: str):
        self.state = state
        self.detail = detail
        self._draw()


class HeroPanel(tk.Canvas):
    def __init__(self, parent, on_power: Callable):
        super().__init__(parent, height=170, bg=C["bg"], highlightthickness=0, bd=0)
        self.on_power = on_power
        self.active = False
        self.uptime = "—"
        self.strategy_name = "—"
        self._power_bbox = (0, 0, 0, 0)
        self._hover_power = False
        self.bind("<Configure>", lambda _e: self._draw())
        self.bind("<Motion>", self._on_motion)
        self.bind("<Leave>", self._on_leave)
        self.bind("<Button-1>", self._on_click)
        self._draw()

    def _draw(self):
        self.delete("all")
        w = max(10, self.winfo_width())
        h = max(10, self.winfo_height())
        # background gradient simulation
        round_rect(self, 1, 1, w - 1, h - 1, 14, fill=C["card"], outline=C["border"])
        # decorative accent circles
        self.create_oval(w - 230, -110, w + 20, 130, fill=C["card_warm"], outline="")
        self.create_oval(w - 120, -60, w + 80, 160, fill="#231B3E", outline="")
        status_title = "Обход активен" if self.active else "Обход выключен"
        status_color = C["success"] if self.active else C["text"]
        self.create_text(26, 40, text=status_title, fill=status_color,
                         font=("TkDefaultFont", 17, "bold"), anchor="w")
        if self.active:
            subtitle = f"Стратегия: {self.strategy_name}  ·  работает в фоне"
        else:
            subtitle = "Нажмите кнопку питания, чтобы запустить выбранную стратегию"
        self.create_text(26, 72, text=subtitle, fill=C["muted"],
                         font=("TkDefaultFont", 9), anchor="w")
        # small status pills
        pill_text = "● Активен" if self.active else "○ Остановлен"
        round_rect(self, 26, 96, 140, 124, 14,
                   fill=C["success_bg"] if self.active else C["card2"],
                   outline=C["success_border"] if self.active else C["border"])
        self.create_text(83, 110, text=pill_text, fill=C["success"] if self.active else C["muted"],
                         font=("TkDefaultFont", 8, "bold"))
        self.create_text(154, 110, text=f"Время работы: {self.uptime}", fill=C["muted"],
                         font=("TkDefaultFont", 8), anchor="w")

        # power button
        r = 44
        cx, cy = w - 86, h / 2
        self._power_bbox = (cx - r, cy - r, cx + r, cy + r)
        outer = C["accent_soft"] if not self._hover_power else C["accent"]
        if self.active:
            outer = "#2E7D57" if not self._hover_power else "#36996A"
        self.create_oval(cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6,
                         fill=C["card2"], outline=C["border"])
        self.create_oval(cx - r, cy - r, cx + r, cy + r, fill=outer, outline=C["accent_hi"] if not self.active else C["success"], width=2)
        # power symbol (universal)
        sym_color = "#FFFFFF" if not self.active else C["success_bg"]
        self.create_arc(cx - 17, cy - 17, cx + 17, cy + 17, start=125, extent=290,
                        style="arc", outline=sym_color, width=4)
        self.create_line(cx, cy - 22, cx, cy - 2, fill=sym_color, width=4)
        self.create_text(cx, cy + r + 22,
                         text="Остановить" if self.active else "Запустить обход",
                         fill=C["muted"], font=("TkDefaultFont", 8, "bold"))

    def set_state(self, active: bool, uptime: str, strategy_name: str):
        self.active = bool(active)
        self.uptime = uptime or "—"
        self.strategy_name = strategy_name or "—"
        self._draw()

    def _over_power(self, x, y) -> bool:
        x1, y1, x2, y2 = self._power_bbox
        cx, cy = (x1 + x2) / 2, (y1 + y2) / 2
        return (x - cx) ** 2 + (y - cy) ** 2 <= ((x2 - x1) / 2 + 6) ** 2

    def _on_motion(self, e):
        over = self._over_power(e.x, e.y)
        if over != self._hover_power:
            self._hover_power = over
            self.configure(cursor="hand2" if over else "")
            self._draw()

    def _on_leave(self, _e):
        if self._hover_power:
            self._hover_power = False
            self._draw()

    def _on_click(self, e):
        if self._over_power(e.x, e.y):
            self.on_power()


# ============================================================
# SYSTEM TRAY (Unix socket + GTK AppIndicator helper)
# ============================================================

class TrayManager:
    def __init__(self, root: tk.Tk, on_open: Callable, on_quit: Callable):
        self.root = root
        self.on_open = on_open
        self.on_quit = on_quit
        runtime = os.environ.get("XDG_RUNTIME_DIR") or "/tmp"
        self.sock_path = str(Path(runtime) / f"zapret-v1-ui-{os.getuid()}-{os.getpid()}.sock")
        self._server: Optional[socket.socket] = None
        self._helper: Optional[subprocess.Popen] = None
        self._stop_event = threading.Event()
        self._thread: Optional[threading.Thread] = None
        self.last_error = ""

    @staticmethod
    def _check_code() -> str:
        return (
            "import gi\n"
            "gi.require_version('Gtk', '3.0')\n"
            "from gi.repository import Gtk\n"
            "try:\n"
            "    gi.require_version('AyatanaAppIndicator3', '0.1')\n"
            "    from gi.repository import AyatanaAppIndicator3\n"
            "except Exception:\n"
            "    gi.require_version('AppIndicator3', '0.1')\n"
            "    from gi.repository import AppIndicator3\n"
        )

    def _find_interpreter(self) -> str:
        import shutil
        script = str(Path(__file__).resolve().parent / "zapret_tray.py")
        candidates = [sys.executable, "/usr/bin/python3", shutil.which("python3") or ""]
        seen = set()
        for exe in candidates:
            if not exe or exe in seen or not Path(exe).exists():
                continue
            seen.add(exe)
            try:
                if not Path(script).exists():
                    continue
                r = subprocess.run([exe, "-c", self._check_code()], capture_output=True, timeout=8)
                if r.returncode == 0:
                    return exe
            except Exception:
                continue
        return ""

    def start(self) -> bool:
        self.last_error = ""
        if self._helper is not None and self._helper.poll() is None:
            return True
        script = Path(__file__).resolve().parent / "zapret_tray.py"
        if not script.exists():
            self.last_error = "Не найден zapret_tray.py"
            return False
        interp = self._find_interpreter()
        if not interp:
            self.last_error = (
                "Системный трей недоступен: нужны GTK3 и libayatana-appindicator "
                "(пакеты python3-gi, gir1.2-ayatanaappindicator3-0.1 или gir1.2-appindicator3-0.1)."
            )
            return False
        # start socket server once
        if self._server is None:
            try:
                try:
                    os.unlink(self.sock_path)
                except FileNotFoundError:
                    pass
                srv = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
                srv.bind(self.sock_path)
                try:
                    os.chmod(self.sock_path, 0o600)
                except Exception:
                    pass
                srv.listen(8)
                srv.settimeout(0.5)
                self._server = srv
                self._stop_event.clear()
                self._thread = threading.Thread(target=self._accept_loop, daemon=True)
                self._thread.start()
            except Exception as e:
                self.last_error = f"Не удалось создать сокет трея: {e}"
                self._server = None
                return False
        # spawn helper
        try:
            log = open("/tmp/zapret-v1-ui-tray.log", "ab")
            self._helper = subprocess.Popen(
                [interp, str(script), self.sock_path, str(os.getpid())],
                stdin=subprocess.DEVNULL,
                stdout=log,
                stderr=log,
                start_new_session=True,
            )
            return True
        except Exception as e:
            self.last_error = f"Не удалось запустить трей: {e}"
            return False

    def _accept_loop(self):
        while not self._stop_event.is_set() and self._server is not None:
            try:
                conn, _ = self._server.accept()
            except socket.timeout:
                continue
            except OSError:
                break
            try:
                conn.settimeout(1.0)
                data = conn.recv(1024).decode("utf-8", errors="replace")
                for line in data.splitlines():
                    cmd = line.strip().lower()
                    if cmd == "open":
                        try:
                            self.root.after(0, self.on_open)
                        except Exception:
                            pass
                    elif cmd == "quit":
                        try:
                            self.root.after(0, self.on_quit)
                        except Exception:
                            pass
            except Exception:
                pass
            finally:
                try:
                    conn.close()
                except Exception:
                    pass

    def is_running(self) -> bool:
        return self._helper is not None and self._helper.poll() is None

    def stop(self):
        self._stop_event.set()
        if self._helper is not None:
            try:
                self._helper.terminate()
                self._helper.wait(timeout=2)
            except Exception:
                try:
                    self._helper.kill()
                except Exception:
                    pass
            self._helper = None
        if self._server is not None:
            try:
                self._server.close()
            except Exception:
                pass
            self._server = None
        try:
            os.unlink(self.sock_path)
        except Exception:
            pass


# ============================================================
# FAKES DIALOG
# ============================================================

class FakesDialog(tk.Toplevel):
    def __init__(self, parent, zapret_dir: str, log_callback: Callable):
        super().__init__(parent)
        self._zapret_dir = zapret_dir
        self._log = log_callback
        self._active_file = core.DISCORD_ACTIVE_FILE
        self.title("Замена активных фейков")
        self.configure(bg=C["bg"])
        self.geometry("640x540")
        self.minsize(560, 480)
        self.transient(parent)
        self.grab_set()

        outer = tk.Frame(self, bg=C["bg"], padx=20, pady=16)
        outer.pack(fill="both", expand=True)
        tk.Label(outer, text="Замена активных фейков", bg=C["bg"], fg=C["text"],
                 font=("TkDefaultFont", 13, "bold"), anchor="w").pack(fill="x")
        tk.Label(
            outer,
            text=("Выберите тип активного фейка (Discord UDP или GameFilter UDP) и файл .bin из папки bin, "
                  "который нужно подставить вместо него. Изменения применятся после перезапуска обхода или службы."),
            bg=C["bg"], fg=C["muted"], font=("TkDefaultFont", 8), justify="left", anchor="w",
            wraplength=590,
        ).pack(fill="x", pady=(6, 10))

        self.opt_discord = OptionCard(
            outer, "Discord UDP  ·  ACTIVE_DISCORD_UDP.bin",
            command=lambda: self._select_type(core.DISCORD_ACTIVE_FILE), height=58)
        self.opt_discord.pack(fill="x", pady=(0, 8))
        self.opt_game = OptionCard(
            outer, "GameFilter UDP  ·  ACTIVE_GAME_UDP.bin",
            command=lambda: self._select_type(core.GAME_ACTIVE_FILE), height=58)
        self.opt_game.pack(fill="x", pady=(0, 10))

        tk.Label(outer, text="Доступные фейки (.bin в папке bin)", bg=C["bg"], fg=C["text_soft"],
                 font=("TkDefaultFont", 9, "bold"), anchor="w").pack(fill="x", pady=(0, 4))
        list_frame = tk.Frame(outer, bg=C["input"], highlightbackground=C["border"], highlightthickness=1)
        list_frame.pack(fill="both", expand=True)
        self.listbox = tk.Listbox(
            list_frame, bg=C["input"], fg=C["text_soft"], selectbackground=C["accent_bg"],
            selectforeground=C["accent_hi"], highlightthickness=0, bd=0, relief="flat",
            font=("TkFixedFont", 9), activestyle="none", exportselection=False,
        )
        self.listbox.pack(side="left", fill="both", expand=True, padx=8, pady=8)
        scroll = ttk.Scrollbar(list_frame, orient="vertical", command=self.listbox.yview)
        scroll.pack(side="right", fill="y")
        self.listbox.configure(yscrollcommand=scroll.set)

        self.status_label = tk.Label(outer, text="", bg=C["bg"], fg=C["muted"],
                                     font=("TkDefaultFont", 8), anchor="w")
        self.status_label.pack(fill="x", pady=(8, 6))

        buttons = tk.Frame(outer, bg=C["bg"])
        buttons.pack(fill="x")
        ModernButton(buttons, "Закрыть", self.destroy, variant="secondary",
                     width=110, height=36, bg=C["bg"]).pack(side="right")
        ModernButton(buttons, "Заменить", self._apply_selected, variant="primary",
                     width=150, height=36, bg=C["bg"]).pack(side="right", padx=(0, 8))

        self.bind("<Escape>", lambda _e: self.destroy())
        self._load_fakes()
        self._select_type(core.DISCORD_ACTIVE_FILE)

    def _load_fakes(self):
        self.listbox.delete(0, "end")
        for name in core.list_fake_files(self._zapret_dir):
            self.listbox.insert("end", name)
        if self.listbox.size() > 0:
            self.listbox.selection_set(0)

    def _select_type(self, active_file: str):
        self._active_file = active_file
        is_discord = active_file == core.DISCORD_ACTIVE_FILE
        self.opt_discord.set_selected(is_discord)
        self.opt_game.set_selected(not is_discord)
        discord = core.get_active_fake_name(self._zapret_dir, core.DISCORD_ACTIVE_FILE)
        game = core.get_active_fake_name(self._zapret_dir, core.GAME_ACTIVE_FILE)
        self.opt_discord.set_subtitle("Активный сейчас: " + discord)
        self.opt_game.set_subtitle("Активный сейчас: " + game)

    def _apply_selected(self):
        sel = self.listbox.curselection()
        if not sel:
            self.status_label.configure(text="Выберите файл .bin из списка.", fg=C["warning"])
            return
        source = self.listbox.get(sel[0])
        ok, message = core.apply_fake(self._zapret_dir, self._active_file, source)
        self.status_label.configure(text=message, fg=C["success"] if ok else C["danger"])
        self._log(message, "success" if ok else "error")
        self._select_type(self._active_file)


# ============================================================
# MAIN APPLICATION
# ============================================================

class ZapretManagerApp:
    def __init__(self, root: tk.Tk, start_minimized: bool = False):
        self.root = root
        self.root.title("Zapret V1 UI — Центр управления")
        self.root.geometry("1320x860")
        self.root.minsize(1180, 760)
        self.root.configure(bg=C["bg"])
        self.family, self.mono = make_fonts(root)
        for name in ("TkDefaultFont", "TkTextFont", "TkMenuFont", "TkHeadingFont",
                     "TkCaptionFont", "TkSmallCaptionFont", "TkIconFont", "TkTooltipFont"):
            try:
                tkfont.nametofont(name).configure(family=self.family)
            except Exception:
                pass
        try:
            tkfont.nametofont("TkDefaultFont").configure(size=9)
            tkfont.nametofont("TkFixedFont").configure(family=self.mono, size=9)
        except Exception:
            pass

        self.zapret_dir = core.find_zapret_dir()
        self.settings = core.load_settings()
        self.is_admin = core.is_admin()
        self.simple_mode = False
        self.current_page = "home"
        self.strategies: List[core.StrategyInfo] = []
        self.strategy_cards = {}
        self.service_cards = {}
        self.bypass_active = False
        self.bypass_since: Optional[float] = None
        self.auto_picking = False
        self.cancel_event = threading.Event()
        self.refreshing = False
        self.suppress_events = True
        self.gf_selected_mode = "disabled"
        self.ws_mode = "ws-disorder"
        self.last_watchdog_check = time.time()
        self.watchdog_busy = False
        self.tick_counter = 0
        self._quitting = False
        self._tray_hint_shown = False
        self._start_minimized = start_minimized
        self._log_lines = 0
        self.tray = TrayManager(root, self.show_window, self.quit_app)

        if self.zapret_dir:
            core.ensure_user_lists(self.zapret_dir)

        self._setup_ttk_styles()
        self._build_shell()
        self._build_pages()
        self._load_initial_state()
        self.root.protocol("WM_DELETE_WINDOW", self.on_close)
        self.suppress_events = False
        self.root.after(350, self._on_start)
        self.root.after(1000, self._timer_tick)

    # --------------------------------------------------------
    # TTK STYLES
    # --------------------------------------------------------

    def _setup_ttk_styles(self):
        style = ttk.Style(self.root)
        try:
            style.theme_use("clam")
        except Exception:
            pass
        style.configure("Dark.TEntry", fieldbackground=C["input"], foreground=C["text"],
                        insertcolor=C["text"], bordercolor=C["border"], lightcolor=C["border"],
                        darkcolor=C["border"], padding=6, font=("TkFixedFont", 9))
        style.map("Dark.TEntry",
                  fieldbackground=[("disabled", C["card"])],
                  foreground=[("disabled", C["dim"])])
        style.configure("Dark.Vertical.TScrollbar", background=C["card2"], troughcolor=C["card"],
                        bordercolor=C["card"], arrowcolor=C["muted"], darkcolor=C["card2"],
                        lightcolor=C["card2"], relief="flat", borderwidth=0)
        style.map("Dark.Vertical.TScrollbar",
                  background=[("active", C["card_hover"]), ("pressed", C["accent"])])
        style.configure("Accent.Horizontal.TProgressbar", troughcolor=C["input"],
                        background=C["accent"], bordercolor=C["input"],
                        lightcolor=C["accent"], darkcolor=C["accent"])
        style.configure("Dark.TCombobox", fieldbackground=C["input"], background=C["card2"],
                        foreground=C["text"], arrowcolor=C["muted"], bordercolor=C["border"],
                        lightcolor=C["border"], darkcolor=C["border"], padding=6,
                        font=("TkDefaultFont", 9))
        style.map("Dark.TCombobox",
                  fieldbackground=[("readonly", C["input"])],
                  foreground=[("readonly", C["text"])],
                  selectbackground=[("readonly", C["input"])],
                  selectforeground=[("readonly", C["text"])])
        self.root.option_add("*TCombobox*Listbox.background", C["input"])
        self.root.option_add("*TCombobox*Listbox.foreground", C["text"])
        self.root.option_add("*TCombobox*Listbox.selectBackground", C["accent"])
        self.root.option_add("*TCombobox*Listbox.selectForeground", "#FFFFFF")

    # --------------------------------------------------------
    # SHELL: SIDEBAR / TOP BAR / PAGES
    # --------------------------------------------------------

    def _build_shell(self):
        self.root.grid_rowconfigure(0, weight=1)
        self.root.grid_columnconfigure(1, weight=1)

        self.sidebar = tk.Frame(self.root, bg=C["sidebar"], width=248)
        self.sidebar.grid(row=0, column=0, sticky="ns")
        self.sidebar.grid_propagate(False)

        self.main = tk.Frame(self.root, bg=C["bg"])
        self.main.grid(row=0, column=1, sticky="nsew")
        self.main.grid_rowconfigure(1, weight=1)
        self.main.grid_columnconfigure(0, weight=1)

        self._build_sidebar()
        self._build_topbar()

        self.content = tk.Frame(self.main, bg=C["bg"], padx=20, pady=10)
        self.content.grid(row=1, column=0, sticky="nsew")
        self.content.grid_rowconfigure(0, weight=1)
        self.content.grid_columnconfigure(0, weight=1)

    def _build_sidebar(self):
        brand = tk.Frame(self.sidebar, bg=C["sidebar"])
        brand.pack(fill="x", padx=16, pady=(20, 8))
        logo = tk.Canvas(brand, width=38, height=38, bg=C["sidebar"], highlightthickness=0, bd=0)
        logo.pack(side="left")
        round_rect(logo, 1, 1, 37, 37, 9, fill=C["accent"], outline=C["accent_hi"])
        logo.create_text(19, 19, text="Z", fill="#FFFFFF", font=("TkDefaultFont", 16, "bold"))
        title_box = tk.Frame(brand, bg=C["sidebar"])
        title_box.pack(side="left", padx=(10, 4), fill="x", expand=True)
        tk.Label(title_box, text="Zapret V1 UI", bg=C["sidebar"], fg=C["text"],
                 font=("TkDefaultFont", 13, "bold"), anchor="w").pack(anchor="w")
        tk.Label(title_box, text=f"v{APP_VERSION}  ·  Linux", bg=C["sidebar"], fg=C["accent_hi"],
                 font=("TkDefaultFont", 8), anchor="w").pack(anchor="w")

        self.view_toggle = SegmentedToggle(
            self.sidebar, ["Простой вид", "Эксперт"],
            command=lambda idx: self._set_simple_mode(idx == 0),
        )
        self.view_toggle.pack(fill="x", padx=14, pady=(8, 10))
        self.view_toggle.set_selected_silent(1)

        self.nav_frame = tk.Frame(self.sidebar, bg=C["sidebar"])
        self.nav_frame.pack(fill="x", padx=12)
        self.nav_home = NavButton(self.nav_frame, "⌂", "Главная", "Центр управления",
                                  lambda: self.navigate("home"))
        self.nav_presets = NavButton(self.nav_frame, "▤", "Пресеты и хосты", "Стратегии и списки",
                                     lambda: self.navigate("presets"))
        self.nav_games = NavButton(self.nav_frame, "▶", "Игры и YouTube", "Game Filter и WS",
                                   lambda: self.navigate("games"))
        self.nav_diagnostics = NavButton(self.nav_frame, "◉", "Диагностика и логи", "Проверки и журнал",
                                         lambda: self.navigate("diagnostics"))
        self.nav_settings = NavButton(self.nav_frame, "⚙", "Настройки", "Служба и обновления",
                                      lambda: self.navigate("settings"))
        self.nav_buttons = [self.nav_home, self.nav_presets, self.nav_games,
                            self.nav_diagnostics, self.nav_settings]
        self._layout_nav_buttons()

        bottom = tk.Frame(self.sidebar, bg=C["sidebar"])
        bottom.pack(side="bottom", fill="x", padx=20, pady=14)
        tk.Frame(bottom, bg=C["border_soft"], height=1).pack(fill="x", pady=(0, 10))
        row1 = tk.Frame(bottom, bg=C["sidebar"])
        row1.pack(fill="x")
        tk.Label(row1, text="Режим:", bg=C["sidebar"], fg=C["dim"], font=("TkDefaultFont", 8)).pack(side="left")
        self.mode_value_label = tk.Label(row1, text="Полный", bg=C["sidebar"], fg=C["text_soft"],
                                         font=("TkDefaultFont", 8, "bold"))
        self.mode_value_label.pack(side="right")
        row2 = tk.Frame(bottom, bg=C["sidebar"])
        row2.pack(fill="x", pady=(6, 0))
        tk.Label(row2, text="Служба:", bg=C["sidebar"], fg=C["dim"], font=("TkDefaultFont", 8)).pack(side="left")
        self.svc_value_label = tk.Label(row2, text="●  Не активна", bg=C["sidebar"], fg=C["muted"],
                                        font=("TkDefaultFont", 8, "bold"))
        self.svc_value_label.pack(side="right")
        tk.Label(bottom, text="Закрытие окна — работа в трее", bg=C["sidebar"], fg=C["dim"],
                 font=("TkDefaultFont", 7), anchor="w").pack(fill="x", pady=(8, 0))

    def _layout_nav_buttons(self):
        for btn in self.nav_buttons:
            btn.pack_forget()
        visible = [self.nav_home]
        if not self.simple_mode:
            visible += [self.nav_presets, self.nav_games]
        visible += [self.nav_diagnostics, self.nav_settings]
        for btn in visible:
            btn.pack(fill="x", pady=3)

    def _build_topbar(self):
        self.topbar = tk.Frame(self.main, bg=C["topbar"], height=58)
        self.topbar.grid(row=0, column=0, sticky="ew")
        self.topbar.grid_propagate(False)
        tk.Frame(self.main, bg=C["border_soft"], height=1).grid(row=0, column=0, sticky="sew")

        self.page_title_label = tk.Label(self.topbar, text="Центр управления", bg=C["topbar"],
                                         fg=C["text"], font=("TkDefaultFont", 12, "bold"))
        self.page_title_label.place(x=22, rely=0.5, anchor="w")

        right = tk.Frame(self.topbar, bg=C["topbar"])
        right.place(relx=1.0, x=-14, rely=0.5, anchor="e")
        self.top_right = right

        self.admin_pill = PillBadge(right, text="Админ" if self.is_admin else "Не админ",
                                    width=88, height=28, icon="●",
                                    fill=C["success_bg"] if self.is_admin else C["danger_bg"],
                                    border=C["success_border"] if self.is_admin else C["danger_border"],
                                    fg=C["success"] if self.is_admin else C["danger"])
        self.admin_pill.pack(side="left", padx=(0, 8))

        self.autostart_pill = PillBadge(right, text="Автозапуск", width=132, height=28,
                                        dot_color=C["dim"], command=self._toggle_autostart)
        self.autostart_pill.pack(side="left", padx=(0, 8))

        self.btn_clear_stuck = ModernButton(
            right, "Очистить зависшие", command=self._clear_stuck_async,
            variant="secondary", width=164, height=28, radius=14,
            font=("TkDefaultFont", 8, "bold"), bg=C["topbar"])
        self.btn_clear_stuck.pack(side="left", padx=(0, 8))

        self.lang_pill = PillBadge(right, "RU", width=58, height=28, icon="RU",
                                   fill=C["card2"], border=C["border"], fg=C["text_soft"])
        self.lang_pill.pack(side="left")

    def _build_pages(self):
        self.pages = {}
        for key in ("home", "presets", "games", "diagnostics", "settings"):
            page = tk.Frame(self.content, bg=C["bg"])
            page.grid(row=0, column=0, sticky="nsew")
            page.grid_rowconfigure(0, weight=1)
            page.grid_columnconfigure(0, weight=1)
            self.pages[key] = page
        self._build_home_page(self.pages["home"])
        self._build_presets_page(self.pages["presets"])
        self._build_games_page(self.pages["games"])
        self._build_diagnostics_page(self.pages["diagnostics"])
        self._build_settings_page(self.pages["settings"])
        self._show_page("home")

    def _show_page(self, key: str):
        for k, page in self.pages.items():
            if k == key:
                page.tkraise()
        self.current_page = key

    # --------------------------------------------------------
    # NAVIGATION / VIEW MODE
    # --------------------------------------------------------

    def navigate(self, page: str):
        if self.simple_mode and page in ("presets", "games"):
            self.simple_mode = False
            self.view_toggle.set_selected_silent(1)
            self.mode_value_label.configure(text="Полный")
            self._layout_nav_buttons()
        self._apply_view_mode()
        self._show_page(page)
        self.nav_home.set_active(page == "home")
        self.nav_presets.set_active(page == "presets")
        self.nav_games.set_active(page == "games")
        self.nav_diagnostics.set_active(page == "diagnostics")
        self.nav_settings.set_active(page == "settings")
        titles = {
            "presets": "Пресеты и хосты",
            "games": "Игры и YouTube",
            "diagnostics": "Диагностика и логи",
            "settings": "Настройки",
        }
        self.page_title_label.configure(text=titles.get(page, "Центр управления"))

    def _set_simple_mode(self, simple: bool):
        self.simple_mode = simple
        self.mode_value_label.configure(text="Простой" if simple else "Полный")
        if simple and self.current_page in ("presets", "games"):
            self.navigate("home")
        else:
            self._apply_view_mode()

    def _apply_view_mode(self):
        self._layout_nav_buttons()
        self.mode_value_label.configure(text="Простой" if self.simple_mode else "Полный")

    # --------------------------------------------------------
    # LOGGING / THREAD HELPERS
    # --------------------------------------------------------

    def append_log(self, text: str, kind: str = "info"):
        if threading.current_thread() is not threading.main_thread():
            try:
                self.root.after(0, lambda: self.append_log(text, kind))
            except Exception:
                pass
            return
        box = getattr(self, "log_box", None)
        if box is None:
            return
        try:
            box.configure(state="normal")
            line = f"[{time.strftime('%H:%M:%S')}] {text}\n"
            box.insert("end", line, kind)
            self._log_lines += 1
            if self._log_lines > 2000:
                box.delete("1.0", "101.0")
                self._log_lines -= 100
            box.see("end")
            box.configure(state="disabled")
        except Exception:
            pass

    def _ui(self, callback: Callable, *args):
        try:
            self.root.after(0, lambda: callback(*args))
        except Exception:
            pass

    def _on_start(self):
        self.append_log(f"Zapret V1 UI v{APP_VERSION} запущен.", "accent")
        if self.zapret_dir:
            self.append_log(f"Папка Zapret: {self.zapret_dir}", "info")
        else:
            self.append_log("Папка zapret_files не найдена рядом с приложением. Проверьте расположение файлов.", "error")
        self.append_log(f"Найдено стратегий: {len(self.strategies)}. Выбрана: {self.settings.get('selected_strategy')}", "info")
        if not core.find_nfqws(self.zapret_dir):
            self.append_log(
                "Linux-движок nfqws не найден: запуск/остановка обхода и автоподбор будут недоступны, "
                "остальные функции работают. Windows winws2.exe/WinDivert на Linux не используются.",
                "warn",
            )
        self._refresh_state_async()
        self._run_diagnostics_async(False)
        if self._start_minimized:
            self.root.after(200, self.hide_to_tray)

    def _update_uptime(self):
        if self.bypass_active and self.bypass_since:
            d = max(0.0, time.time() - self.bypass_since)
            if d >= 3600:
                text = f"{int(d // 3600)}ч {int(d % 3600 // 60):02d}м {int(d % 60):02d}с"
            elif d >= 60:
                text = f"{int(d // 60)}м {int(d % 60):02d}с"
            else:
                text = f"{int(d)}с"
        else:
            text = "—"
        self.hero.set_state(self.bypass_active, text, self._current_strategy_display())

    def _current_strategy_display(self) -> str:
        selected = self.settings.get("selected_strategy", "")
        for s in self.strategies:
            if s.file_name.lower() == str(selected).lower():
                return s.display_name
        return selected or "—"

    def _timer_tick(self):
        if self._quitting:
            return
        try:
            self._update_uptime()
            self.tick_counter += 1
            if self.tick_counter % 3 == 0:
                self._refresh_state_async()
            if (self.settings.get("watchdog") and self.bypass_active and not self.auto_picking
                    and not self.watchdog_busy and time.time() - self.last_watchdog_check >= 15 * 60):
                self.last_watchdog_check = time.time()
                self.watchdog_busy = True
                cards = self._selected_service_cards() or list(self.service_cards.values())[:1]
                snapshot = [(c.name, c.url) for c in cards]
                threading.Thread(target=self._watchdog_worker, args=(snapshot,), daemon=True).start()
        finally:
            if not self._quitting:
                self.root.after(1000, self._timer_tick)

    def _watchdog_worker(self, services):
        try:
            if services:
                name, url = services[0]
                ok = core.probe_url(url, 6000)
                if ok:
                    self.append_log("Сторож: связь в норме.", "info")
                else:
                    self.append_log(f"Сторож: сервис {name} не отвечает — запускаю автоподбор стратегии…", "warn")
                    self._ui(self._run_auto_pick_async)
        finally:
            self.watchdog_busy = False

    # --------------------------------------------------------
    # HOME PAGE
    # --------------------------------------------------------

    def _card(self, parent, **kwargs) -> tk.Frame:
        return tk.Frame(parent, bg=C["card"], highlightbackground=C["border"],
                        highlightthickness=1, bd=0, **kwargs)

    def _build_home_page(self, page: tk.Frame):
        wrap = tk.Frame(page, bg=C["bg"])
        wrap.grid(row=0, column=0, sticky="nsew")
        wrap.grid_columnconfigure(0, weight=1)
        wrap.grid_rowconfigure(3, weight=1, minsize=170)

        # --- Hero ---
        self.hero = HeroPanel(wrap, self._toggle_bypass_async)
        self.hero.grid(row=0, column=0, sticky="ew")

        # --- Quick presets ---
        quick_card = self._card(wrap)
        quick_card.grid(row=1, column=0, sticky="ew", pady=(12, 0))
        tk.Label(quick_card, text="Что хотите разблокировать?", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x", padx=18, pady=(12, 8))
        quick_grid = tk.Frame(quick_card, bg=C["card"])
        quick_grid.pack(fill="x", padx=14, pady=(0, 12))
        for i in range(4):
            quick_grid.grid_columnconfigure(i, weight=1, uniform="quick")
        self.quick_youtube = QuickCard(quick_grid, "YouTube", "YT", "#FF5C5C",
                                       lambda: self._apply_quick_preset("youtube"), selected=True)
        self.quick_games = QuickCard(quick_grid, "Discord и игры", "DC", "#8B8CFF",
                                     lambda: self._apply_quick_preset("games"))
        self.quick_all = QuickCard(quick_grid, "Всё сразу", "ALL", "#34D399",
                                   lambda: self._apply_quick_preset("all"))
        self.quick_custom = QuickCard(quick_grid, "Свой конфиг", "CFG", "#A78BFA",
                                      lambda: self._apply_quick_preset("custom"))
        self.quick_cards = [self.quick_youtube, self.quick_games, self.quick_all, self.quick_custom]
        for i, q in enumerate(self.quick_cards):
            q.grid(row=0, column=i, sticky="ew", padx=(0 if i == 0 else 5, 0 if i == 3 else 5))

        # --- Availability header ---
        header = tk.Frame(wrap, bg=C["bg"])
        header.grid(row=2, column=0, sticky="ew", pady=(12, 6))
        header.grid_columnconfigure(1, weight=1)
        tk.Label(header, text="◉", bg=C["bg"], fg=C["accent"],
                 font=("TkDefaultFont", 11, "bold")).grid(row=0, column=0, padx=(0, 8))
        tk.Label(header, text="Доступность сервисов", bg=C["bg"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold")).grid(row=0, column=1, sticky="w")
        tk.Label(header, text="Клик по карточке — выбрать сервисы для автоподбора",
                 bg=C["bg"], fg=C["dim"], font=("TkDefaultFont", 8)).grid(row=0, column=2, sticky="w", padx=(8, 12))
        self.btn_check_services = ModernButton(
            header, "Проверить отклик", command=self._check_services_async,
            variant="ghost", width=176, height=30, radius=9,
            font=("TkDefaultFont", 8, "bold"), bg=C["bg"])
        self.btn_check_services.grid(row=0, column=3, sticky="e")

        # --- Service cards ---
        self.services_frame = tk.Frame(wrap, bg=C["bg"])
        self.services_frame.grid(row=3, column=0, sticky="nsew")
        for c in range(5):
            self.services_frame.grid_columnconfigure(c, weight=1, uniform="svc")
        for r in range(2):
            self.services_frame.grid_rowconfigure(r, weight=1, uniform="svcrow")
        for idx, (name, monogram, accent, url) in enumerate(SERVICES):
            card = ServiceCard(
                self.services_frame, name, monogram, accent, selected=True,
                command=lambda n=name: self._toggle_service_card(n),
            )
            card.url = url
            card.grid(row=idx // 5, column=idx % 5, sticky="nsew", padx=5, pady=5)
            self.service_cards[name] = card

        # --- Strategy card ---
        strategy_card = self._card(wrap)
        strategy_card.grid(row=4, column=0, sticky="ew", pady=(12, 0))
        strat_row = tk.Frame(strategy_card, bg=C["card"])
        strat_row.pack(fill="x", padx=16, pady=10)
        icon = tk.Canvas(strat_row, width=38, height=38, bg=C["card"], highlightthickness=0, bd=0)
        icon.pack(side="left", padx=(0, 12))
        round_rect(icon, 1, 1, 37, 37, 9, fill=C["accent_bg"], outline=C["border_active"])
        icon.create_text(19, 19, text="⚡", fill=C["accent_hi"], font=("TkDefaultFont", 13, "bold"))
        text_box = tk.Frame(strat_row, bg=C["card"])
        text_box.pack(side="left", fill="x", expand=True)
        tk.Label(text_box, text="Стратегия", bg=C["card"], fg=C["muted"],
                 font=("TkDefaultFont", 8), anchor="w").pack(anchor="w")
        self.strategy_name_label = tk.Label(text_box, text="—", bg=C["card"], fg=C["text"],
                                            font=("TkDefaultFont", 12, "bold"), anchor="w")
        self.strategy_name_label.pack(anchor="w")
        buttons = tk.Frame(strat_row, bg=C["card"])
        buttons.pack(side="right")
        self.btn_auto_pick = ModernButton(
            buttons, "Подобрать автоматически", command=self._on_auto_pick_click,
            variant="primary", width=232, height=36, font=("TkDefaultFont", 9, "bold"), bg=C["card"])
        self.btn_auto_pick.pack(side="left", padx=(0, 8))
        self.btn_change_strategy = ModernButton(
            buttons, "Сменить", command=lambda: self.navigate("presets"),
            variant="secondary", width=100, height=36, bg=C["card"])
        self.btn_change_strategy.pack(side="left")
        self.auto_progress = ttk.Progressbar(strategy_card, mode="determinate", maximum=100,
                                             style="Accent.Horizontal.TProgressbar")

        # --- Bottom row ---
        bottom = tk.Frame(wrap, bg=C["bg"], height=82)
        bottom.grid(row=5, column=0, sticky="ew", pady=(12, 0))
        bottom.grid_propagate(False)
        bottom.grid_columnconfigure(0, weight=1, uniform="bottom")
        bottom.grid_columnconfigure(1, weight=1, uniform="bottom")
        bottom.grid_rowconfigure(0, weight=1)

        watch_card = self._card(bottom)
        watch_card.grid(row=0, column=0, sticky="nsew", padx=(0, 6))
        watch_row = tk.Frame(watch_card, bg=C["card"])
        watch_row.pack(fill="both", expand=True, padx=14, pady=10)
        w_icon = tk.Canvas(watch_row, width=34, height=34, bg=C["card"], highlightthickness=0, bd=0)
        w_icon.pack(side="left", padx=(0, 10))
        round_rect(w_icon, 1, 1, 33, 33, 9, fill="#23204A", outline=C["border"])
        w_icon.create_text(17, 17, text="♥", fill="#8B8CFF", font=("TkDefaultFont", 12, "bold"))
        w_text = tk.Frame(watch_row, bg=C["card"])
        w_text.pack(side="left", fill="both", expand=True)
        tk.Label(w_text, text="Сторож соединения", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 9, "bold"), anchor="w").pack(anchor="w")
        self.watch_subtitle = tk.Label(w_text, text="Сторож выключен: автопроверка связи отключена",
                                       bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8), anchor="w")
        self.watch_subtitle.pack(anchor="w", pady=(3, 0))
        self.watch_toggle = ToggleSwitch(watch_row, checked=False,
                                         command=self._set_watchdog_from_ui, bg=C["card"])
        self.watch_toggle.pack(side="right")

        split_card = self._card(bottom)
        split_card.grid(row=0, column=1, sticky="nsew", padx=(6, 0))
        split_row = tk.Frame(split_card, bg=C["card"])
        split_row.pack(fill="both", expand=True, padx=14, pady=10)
        s_icon = tk.Canvas(split_row, width=34, height=34, bg=C["card"], highlightthickness=0, bd=0)
        s_icon.pack(side="left", padx=(0, 10))
        round_rect(s_icon, 1, 1, 33, 33, 9, fill=C["accent_bg"], outline=C["border"])
        s_icon.create_text(17, 17, text="◎", fill=C["accent_hi"], font=("TkDefaultFont", 12, "bold"))
        s_text = tk.Frame(split_row, bg=C["card"])
        s_text.pack(side="left", fill="both", expand=True)
        tk.Label(s_text, text="Разделение по приложениям", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 9, "bold"), anchor="w").pack(anchor="w")
        self.split_subtitle = tk.Label(s_text, text="Game Filter: выключено", bg=C["card"], fg=C["muted"],
                                       font=("TkDefaultFont", 8), anchor="w")
        self.split_subtitle.pack(anchor="w", pady=(3, 0))
        ModernButton(split_row, "Настроить", lambda: self.navigate("games"), variant="ghost",
                     width=98, height=32, font=("TkDefaultFont", 8, "bold"), bg=C["card"]).pack(side="right")

    # --------------------------------------------------------
    # HOME ACTIONS: SERVICES / PRESETS / WATCHDOG
    # --------------------------------------------------------

    def _selected_service_cards(self):
        return [c for c in self.service_cards.values() if c.selected]

    def _toggle_service_card(self, name: str):
        card = self.service_cards.get(name)
        if not card:
            return
        card.set_selected(not card.selected)
        self._update_quick_selection_from_cards()

    def _update_quick_selection(self, key: str):
        self.quick_youtube.set_selected(key == "youtube")
        self.quick_games.set_selected(key == "games")
        self.quick_all.set_selected(key == "all")
        self.quick_custom.set_selected(key == "custom")

    def _update_quick_selection_from_cards(self):
        selected = {n for n, c in self.service_cards.items() if c.selected}
        youtube = {"YouTube", "Google", "Cloudflare"}
        games = {"Discord", "Steam"}
        all_names = set(self.service_cards.keys())
        if selected == youtube:
            key = "youtube"
        elif selected == games:
            key = "games"
        elif selected == all_names:
            key = "all"
        else:
            key = "custom"
        self._update_quick_selection(key)

    def _apply_quick_preset(self, key: str):
        if key == "custom":
            self._update_quick_selection("custom")
            self.navigate("presets")
            return
        sets = {
            "youtube": {"YouTube", "Google", "Cloudflare"},
            "games": {"Discord", "Steam"},
            "all": set(self.service_cards.keys()),
        }
        target = sets.get(key, set())
        for name, card in self.service_cards.items():
            card.set_selected(name in target)
        self._update_quick_selection(key)
        title = {"youtube": "YouTube", "games": "Discord и игры"}.get(key, "Всё сразу")
        self.append_log(f"Выбран набор сервисов: {title}.", "info")

    def _check_services_async(self):
        if self.auto_picking:
            return
        selected = self._selected_service_cards()
        if not selected:
            self.append_log("Выберите хотя бы один сервис (клик по карточке).", "warn")
            return
        self.btn_check_services.set_enabled(False)
        for c in selected:
            c.set_status("checking")
        self.append_log(f"Проверка отклика: {', '.join(c.name for c in selected)}…", "info")

        def worker():
            def probe(card):
                ok = core.probe_url(card.url, 4500)
                self._ui(card.set_status, "available" if ok else "unavailable")
                return ok
            with ThreadPoolExecutor(max_workers=min(6, len(selected))) as pool:
                results = list(pool.map(probe, selected))
            ok_count = sum(1 for r in results if r)
            self._ui(self.append_log,
                     f"Проверка отклика завершена: доступно {ok_count} из {len(selected)}.",
                     "success" if ok_count > 0 else "warn")
            self._ui(self.btn_check_services.set_enabled, True)

        threading.Thread(target=worker, daemon=True).start()

    def _set_watchdog_from_ui(self, enabled: bool):
        if self.suppress_events:
            return
        self._set_watchdog(enabled)

    def _set_watchdog(self, enabled: bool):
        enabled = bool(enabled)
        if bool(self.settings.get("watchdog")) == enabled:
            self._sync_watchdog_toggles(enabled)
            return
        self.settings["watchdog"] = enabled
        core.save_settings(self.settings)
        self._sync_watchdog_toggles(enabled)
        self._update_watchdog_ui()
        self.last_watchdog_check = time.time()
        self.append_log(
            "Сторож соединения включён (проверка каждые 15 мин)." if enabled
            else "Сторож соединения выключен.", "info")

    def _sync_watchdog_toggles(self, enabled: bool):
        prev = self.suppress_events
        self.suppress_events = True
        try:
            self.watch_toggle.set_checked_silent(enabled)
            if hasattr(self, "watchdog_settings_toggle"):
                self.watchdog_settings_toggle.set_checked_silent(enabled)
        finally:
            self.suppress_events = prev

    def _update_watchdog_ui(self):
        enabled = bool(self.settings.get("watchdog"))
        self.watch_subtitle.configure(
            text="Сторож включён: проверка связи каждые 15 мин" if enabled
            else "Сторож выключен: автопроверка связи отключена",
            fg=C["accent_hi"] if enabled else C["muted"])

    # --------------------------------------------------------
    # PRESETS & HOSTS PAGE
    # --------------------------------------------------------

    def _build_presets_page(self, page: tk.Frame):
        layout = tk.Frame(page, bg=C["bg"])
        layout.grid(row=0, column=0, sticky="nsew")
        layout.grid_columnconfigure(0, weight=63, minsize=560)
        layout.grid_columnconfigure(1, weight=37, minsize=360)
        layout.grid_rowconfigure(0, weight=1)

        left = tk.Frame(layout, bg=C["bg"])
        left.grid(row=0, column=0, sticky="nsew", padx=(0, 12))
        left.grid_columnconfigure(0, weight=1)
        left.grid_rowconfigure(2, weight=1)

        toolbar = self._card(left)
        toolbar.grid(row=0, column=0, sticky="ew")
        tb_row = tk.Frame(toolbar, bg=C["card"])
        tb_row.pack(fill="x", padx=16, pady=10)
        tb_text = tk.Frame(tb_row, bg=C["card"])
        tb_text.pack(side="left", fill="x", expand=True)
        tk.Label(tb_text, text="Стратегии подключения", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(anchor="w")
        tk.Label(tb_text, text="Клик — выбрать, двойной клик — запустить", bg=C["card"],
                 fg=C["muted"], font=("TkDefaultFont", 8), anchor="w").pack(anchor="w", pady=(2, 0))
        ModernButton(tb_row, "Установить службу", self._install_service_async, variant="secondary",
                     width=162, height=34, bg=C["card"]).pack(side="right")
        self.btn_preset_run = ModernButton(tb_row, "Запустить", self._start_selected_strategy_async,
                                           variant="primary", width=120, height=34, bg=C["card"])
        self.btn_preset_run.pack(side="right", padx=(0, 8))

        spacer = tk.Frame(left, bg=C["bg"], height=10)
        spacer.grid(row=1, column=0)

        list_card = self._card(left)
        list_card.grid(row=2, column=0, sticky="nsew")
        list_card.grid_rowconfigure(0, weight=1)
        list_card.grid_columnconfigure(0, weight=1)
        self.strategy_canvas = tk.Canvas(list_card, bg=C["card"], highlightthickness=0, bd=0)
        self.strategy_canvas.grid(row=0, column=0, sticky="nsew", padx=(10, 2), pady=10)
        scroll = ttk.Scrollbar(list_card, orient="vertical", command=self.strategy_canvas.yview,
                               style="Dark.Vertical.TScrollbar")
        scroll.grid(row=0, column=1, sticky="ns", pady=10, padx=(0, 4))
        self.strategy_canvas.configure(yscrollcommand=scroll.set)
        self.strategy_host = tk.Frame(self.strategy_canvas, bg=C["card"])
        self.strategy_window = self.strategy_canvas.create_window((0, 0), window=self.strategy_host, anchor="nw")
        self.strategy_host.bind(
            "<Configure>",
            lambda _e: self.strategy_canvas.configure(scrollregion=self.strategy_canvas.bbox("all")),
        )
        self.strategy_canvas.bind(
            "<Configure>",
            lambda e: self.strategy_canvas.itemconfigure(self.strategy_window, width=max(100, e.width - 4)),
        )
        self.strategy_canvas.bind("<Button-4>", lambda _e: self.strategy_canvas.yview_scroll(-3, "units"))
        self.strategy_canvas.bind("<Button-5>", lambda _e: self.strategy_canvas.yview_scroll(3, "units"))
        self.strategy_canvas.bind("<MouseWheel>", lambda e: self.strategy_canvas.yview_scroll(-1 if e.delta > 0 else 1, "units"))

        # right column
        right = tk.Frame(layout, bg=C["bg"])
        right.grid(row=0, column=1, sticky="nsew")
        right.grid_columnconfigure(0, weight=1)
        right.grid_rowconfigure(0, weight=1)

        lists_card = self._card(right)
        lists_card.grid(row=0, column=0, sticky="nsew")
        lc = tk.Frame(lists_card, bg=C["card"])
        lc.pack(fill="both", expand=True, padx=16, pady=14)
        tk.Label(lc, text="Списки и IPSet", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        tk.Label(lc, text="Фильтрация по IP-списку, hosts и пользовательские списки",
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8),
                 anchor="w", justify="left", wraplength=360).pack(fill="x", pady=(2, 10))
        tk.Label(lc, text="Режим IPSet", bg=C["card"], fg=C["text_soft"],
                 font=("TkDefaultFont", 8, "bold"), anchor="w").pack(fill="x", pady=(0, 4))

        ipset_row = tk.Frame(lc, bg=C["card"])
        ipset_row.pack(fill="x", pady=(0, 12))
        for i in range(3):
            ipset_row.grid_columnconfigure(i, weight=1, uniform="ipset")
        self.ipset_loaded = OptionCard(ipset_row, "Загружен", selected=False,
                                       command=lambda: self._switch_ipset("loaded"), height=42,
                                       font=("TkDefaultFont", 8, "bold"))
        self.ipset_none = OptionCard(ipset_row, "Выкл", selected=False,
                                     command=lambda: self._switch_ipset("none"), height=42,
                                     font=("TkDefaultFont", 8, "bold"))
        self.ipset_any = OptionCard(ipset_row, "Любой IP", selected=False,
                                    command=lambda: self._switch_ipset("any"), height=42,
                                    font=("TkDefaultFont", 8, "bold"))
        self.ipset_loaded.grid(row=0, column=0, sticky="ew", padx=(0, 4))
        self.ipset_none.grid(row=0, column=1, sticky="ew", padx=4)
        self.ipset_any.grid(row=0, column=2, sticky="ew", padx=(4, 0))

        self.btn_update_ipset = ModernButton(lc, "Обновить IPSet", self._update_ipset_async,
                                             variant="secondary", height=34, width=200, bg=C["card"])
        self.btn_update_ipset.pack(fill="x", pady=(0, 6))
        self.btn_update_hosts = ModernButton(lc, "Обновить hosts", self._update_hosts_async,
                                             variant="secondary", height=34, width=200, bg=C["card"])
        self.btn_update_hosts.pack(fill="x", pady=(0, 6))
        ModernButton(lc, "Редактировать user-списки", self._edit_user_lists,
                     variant="ghost", height=34, width=200, bg=C["card"]).pack(fill="x", pady=(0, 6))
        ModernButton(lc, "Заменить активные фейки…", self._open_fakes_dialog,
                     variant="ghost", height=34, width=200, bg=C["card"]).pack(fill="x")
        self.ipset_status_label = tk.Label(lc, text="", bg=C["card"], fg=C["muted"],
                                           font=("TkDefaultFont", 8), anchor="nw", justify="left")
        self.ipset_status_label.pack(fill="x", pady=(10, 0))

        folder_card = self._card(right, height=136)
        folder_card.grid(row=2, column=0, sticky="ew", pady=(12, 0))
        folder_card.grid_propagate(False)
        fc = tk.Frame(folder_card, bg=C["card"])
        fc.pack(fill="both", expand=True, padx=16, pady=12)
        tk.Label(fc, text="Папка Zapret", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 9, "bold"), anchor="w").pack(fill="x")
        path_text = self.zapret_dir if self.zapret_dir else "Папка zapret_files не найдена."
        tk.Label(fc, text=path_text, bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8),
                 anchor="nw", justify="left", wraplength=360).pack(fill="x", pady=(4, 6))
        ModernButton(fc, "Открыть папку", self._open_zapret_folder, variant="ghost",
                     width=150, height=30, font=("TkDefaultFont", 8, "bold"), bg=C["card"]).pack(anchor="w")

    def _load_strategies(self):
        self.strategies = core.load_strategies(self.zapret_dir) if self.zapret_dir else []
        for child in self.strategy_host.winfo_children():
            child.destroy()
        self.strategy_cards = {}
        for s in self.strategies:
            card = StrategyCard(
                self.strategy_host, s.display_name, s.category,
                selected=s.file_name.lower() == str(self.settings.get("selected_strategy", "")).lower(),
                on_select=lambda fn=s.file_name: self._select_strategy(fn, True),
                on_run=lambda fn=s.file_name: self._start_strategy_async(fn),
            )
            card.pack(fill="x", pady=3)
            card.bind("<Button-4>", lambda _e: self.strategy_canvas.yview_scroll(-3, "units"))
            card.bind("<Button-5>", lambda _e: self.strategy_canvas.yview_scroll(3, "units"))
            card.bind("<MouseWheel>", lambda e: self.strategy_canvas.yview_scroll(-1 if e.delta > 0 else 1, "units"))
            self.strategy_cards[s.file_name] = card
        if self.strategies and not any(
            s.file_name.lower() == str(self.settings.get("selected_strategy", "")).lower()
            for s in self.strategies
        ):
            self.settings["selected_strategy"] = self.strategies[0].file_name
            core.save_settings(self.settings)
        self._select_strategy(str(self.settings.get("selected_strategy", "")), False)

    def _select_strategy(self, filename: str, log: bool = False):
        if not self.strategies:
            return
        info = next((s for s in self.strategies if s.file_name.lower() == filename.lower()), None)
        if not info:
            return
        if str(self.settings.get("selected_strategy", "")).lower() != info.file_name.lower():
            self.settings["selected_strategy"] = info.file_name
            core.save_settings(self.settings)
        for fn, card in self.strategy_cards.items():
            card.set_selected(fn.lower() == info.file_name.lower())
        self.strategy_name_label.configure(text=f"Zapret V1 UI {info.display_name}")
        self.hero.set_state(self.bypass_active, self.hero.uptime, info.display_name)
        if log:
            self.append_log(f"Выбрана стратегия: {info.file_name}", "info")

    # --------------------------------------------------------
    # IPSET / HOSTS / LISTS / FAKES
    # --------------------------------------------------------

    def _refresh_ipset_ui(self):
        status = core.get_ipset_status(self.zapret_dir) if self.zapret_dir else "any"
        self.ipset_loaded.set_selected(status == "loaded")
        self.ipset_none.set_selected(status == "none")
        self.ipset_any.set_selected(status == "any")
        if not self.zapret_dir:
            self.ipset_status_label.configure(text="Папка zapret_files не найдена.")
            return
        lines = 0
        try:
            p = core.ipset_path(self.zapret_dir)
            if p.exists():
                lines = len(p.read_text(encoding="utf-8", errors="replace").splitlines())
        except Exception:
            pass
        text = {"loaded": "Загружен", "none": "Выключен"}.get(status, "Любой IP")
        self.ipset_status_label.configure(
            text=(f"Текущий режим: {text}. Файл lists/ipset-all.txt: {lines} строк. "
                  "Переключение режима применяется после перезапуска обхода или службы."))

    def _switch_ipset(self, mode: str):
        if not self.zapret_dir:
            return
        ok, message = core.switch_ipset(self.zapret_dir, mode)
        self.append_log(message, "success" if ok else "error")
        self._refresh_ipset_ui()

    def _update_ipset_async(self):
        if not self.zapret_dir:
            return
        self.btn_update_ipset.set_enabled(False)
        self.append_log("Обновление списка IPSet…", "info")

        def worker():
            ok, message = core.update_ipset(self.zapret_dir)
            self._ui(self.append_log, message + (". Режим IPSet: Загружен." if ok else ""),
                     "success" if ok else "error")
            self._ui(self._refresh_ipset_ui)
            self._ui(self.btn_update_ipset.set_enabled, True)

        threading.Thread(target=worker, daemon=True).start()

    def _update_hosts_async(self):
        self.btn_update_hosts.set_enabled(False)
        self.append_log("Обновление файла hosts…", "info")

        def worker():
            ok, needs_update, message, temp = core.update_hosts()
            self._ui(self.append_log, message,
                     "success" if (ok and not needs_update) else ("warn" if ok else "error"))
            if ok and needs_update:
                def ask():
                    if messagebox.askyesno(
                        "Обновление hosts",
                        f"{message}\n\nСкопировать новый hosts в /etc/hosts?\n"
                        "Потребуется пароль администратора. Будет создана резервная копия /etc/hosts.zapret.bak.",
                        parent=self.root,
                    ):
                        def apply_worker():
                            ok2, msg2 = core.apply_hosts_file(temp)
                            self._ui(self.append_log, msg2, "success" if ok2 else "error")
                        threading.Thread(target=apply_worker, daemon=True).start()
                    else:
                        try:
                            subprocess.Popen(["xdg-open", temp])
                        except Exception:
                            pass
                self._ui(ask)
            self._ui(self.btn_update_hosts.set_enabled, True)

        threading.Thread(target=worker, daemon=True).start()

    def _edit_user_lists(self):
        if not self.zapret_dir:
            return
        core.ensure_user_lists(self.zapret_dir)
        lists = Path(self.zapret_dir) / "lists"
        for name in core.USER_LIST_FILES:
            path = lists / name
            if path.exists():
                try:
                    subprocess.Popen(["xdg-open", str(path)])
                except Exception:
                    pass
        self.append_log("Открыты пользовательские списки: list-general-user.txt, list-exclude-user.txt, ipset-exclude-user.txt.", "info")

    def _refresh_fakes_ui(self):
        if not self.zapret_dir:
            self.fakes_status_label.configure(text="Папка zapret_files не найдена.")
            return
        discord = core.get_active_fake_name(self.zapret_dir, core.DISCORD_ACTIVE_FILE)
        game = core.get_active_fake_name(self.zapret_dir, core.GAME_ACTIVE_FILE)
        self.fakes_status_label.configure(text=f"Discord UDP: {discord}   ·   GameFilter UDP: {game}")

    def _open_fakes_dialog(self):
        if not self.zapret_dir:
            return
        dlg = FakesDialog(self.root, self.zapret_dir, lambda msg, kind="info": self.append_log(msg, kind))
        self.root.wait_window(dlg)
        self._refresh_fakes_ui()

    def _open_zapret_folder(self):
        if not self.zapret_dir or not Path(self.zapret_dir).is_dir():
            self.append_log("Папка Zapret не найдена.", "error")
            return
        try:
            subprocess.Popen(["xdg-open", self.zapret_dir])
        except Exception as e:
            self.append_log("Не удалось открыть папку: " + str(e), "error")

    # --------------------------------------------------------
    # GAMES & YOUTUBE PAGE
    # --------------------------------------------------------

    def _build_games_page(self, page: tk.Frame):
        layout = tk.Frame(page, bg=C["bg"])
        layout.grid(row=0, column=0, sticky="nsew")
        layout.grid_columnconfigure(0, weight=1)
        layout.grid_rowconfigure(0, weight=1)

        top = tk.Frame(layout, bg=C["bg"])
        top.grid(row=0, column=0, sticky="nsew")
        for i in range(2):
            top.grid_columnconfigure(i, weight=1, uniform="gamestop")
        top.grid_rowconfigure(0, weight=1)

        # Game Filter card
        gf_card = self._card(top)
        gf_card.grid(row=0, column=0, sticky="nsew", padx=(0, 6))
        gf = tk.Frame(gf_card, bg=C["card"])
        gf.pack(fill="both", expand=True, padx=16, pady=12)
        tk.Label(gf, text="Game Filter — разделение по приложениям", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        tk.Label(gf, text="Обход игрового трафика по диапазонам портов TCP/UDP независимо от остальных приложений.",
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8), anchor="w",
                 justify="left", wraplength=520).pack(fill="x", pady=(3, 8))
        self.gf_options = {}
        gf_defs = [
            ("disabled", "Выключен", "Фильтр игр не используется"),
            ("all", "TCP и UDP", "Обрабатывать оба диапазона портов"),
            ("tcp", "Только TCP", "Обрабатывать только TCP-диапазон"),
            ("udp", "Только UDP", "Обрабатывать только UDP-диапазон"),
        ]
        for mode, title, subtitle in gf_defs:
            opt = OptionCard(gf, title, subtitle, height=62,
                             command=lambda m=mode: self._select_game_filter_mode(m))
            opt.pack(fill="x", pady=(0, 8))
            self.gf_options[mode] = opt

        ranges = tk.Frame(gf, bg=C["card"])
        ranges.pack(fill="x", pady=(2, 8))
        for i in range(2):
            ranges.grid_columnconfigure(i, weight=1, uniform="range")
        tk.Label(ranges, text="TCP порты (например 1024-65535)", bg=C["card"], fg=C["muted"],
                 font=("TkDefaultFont", 8), anchor="w").grid(row=0, column=0, sticky="w")
        tk.Label(ranges, text="UDP порты (например 1024-65535)", bg=C["card"], fg=C["muted"],
                 font=("TkDefaultFont", 8), anchor="w").grid(row=0, column=1, sticky="w", padx=(8, 0))
        self.gf_tcp_var = tk.StringVar(value="1024-65535")
        self.gf_udp_var = tk.StringVar(value="1024-65535")
        ttk.Entry(ranges, textvariable=self.gf_tcp_var, style="Dark.TEntry").grid(
            row=1, column=0, sticky="ew", pady=(4, 0), padx=(0, 4))
        ttk.Entry(ranges, textvariable=self.gf_udp_var, style="Dark.TEntry").grid(
            row=1, column=1, sticky="ew", pady=(4, 0), padx=(4, 0))

        gf_buttons = tk.Frame(gf, bg=C["card"])
        gf_buttons.pack(fill="x", pady=(2, 0))
        ModernButton(gf_buttons, "Сохранить", self._save_game_filter_from_ui, variant="primary",
                     width=148, height=36, bg=C["card"]).pack(side="left", padx=(0, 8))
        ModernButton(gf_buttons, "Сбросить", self._reset_game_filter_ui, variant="ghost",
                     width=120, height=36, bg=C["card"]).pack(side="left")
        self.gf_status_label = tk.Label(gf, text="", bg=C["card"], fg=C["muted"],
                                        font=("TkDefaultFont", 8), anchor="nw", justify="left",
                                        wraplength=520)
        self.gf_status_label.pack(fill="x", pady=(8, 0))

        # YouTube WS card
        ws_card = self._card(top)
        ws_card.grid(row=0, column=1, sticky="nsew", padx=(6, 0))
        ws = tk.Frame(ws_card, bg=C["card"])
        ws.pack(fill="both", expand=True, padx=16, pady=12)
        tk.Label(ws, text="YouTube WS — WebSocket для googlevideo.com", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        tk.Label(ws, text="Режим обхода WebSocket-трафика YouTube. Изменения применяются после перезапуска обхода или службы.",
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8), anchor="w",
                 justify="left", wraplength=520).pack(fill="x", pady=(3, 8))
        self.ws_options = {}
        ws_titles = {
            "disabled": "Выключен",
            "ws-disorder": "WS Disorder (по умолчанию)",
            "ws-disorder2": "WS Disorder 2",
            "ws-fake": "WS Fake",
        }
        for mode, _title, subtitle in core.YOUTUBE_WS_MODES:
            opt = OptionCard(ws, ws_titles.get(mode, mode), subtitle, height=64,
                             command=lambda m=mode: self._select_youtube_ws_mode(m))
            opt.pack(fill="x", pady=(0, 8))
            self.ws_options[mode] = opt
        self.ws_status_label = tk.Label(ws, text="", bg=C["card"], fg=C["muted"],
                                        font=("TkDefaultFont", 8), anchor="nw", justify="left",
                                        wraplength=520)
        self.ws_status_label.pack(fill="x", pady=(4, 0))

        # Fakes summary card
        fakes_card = self._card(layout, height=104)
        fakes_card.grid(row=2, column=0, sticky="ew", pady=(12, 0))
        fakes_card.grid_propagate(False)
        fr = tk.Frame(fakes_card, bg=C["card"])
        fr.pack(fill="both", expand=True, padx=18, pady=12)
        ftext = tk.Frame(fr, bg=C["card"])
        ftext.pack(side="left", fill="both", expand=True)
        tk.Label(ftext, text="Активные фейки (Discord UDP и GameFilter UDP)", bg=C["card"],
                 fg=C["text"], font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        self.fakes_status_label = tk.Label(ftext, text="", bg=C["card"], fg=C["muted"],
                                           font=("TkDefaultFont", 8), anchor="w", justify="left")
        self.fakes_status_label.pack(fill="x", pady=(6, 0))
        ModernButton(fr, "Заменить…", self._open_fakes_dialog, variant="secondary",
                     width=130, height=34, bg=C["card"]).pack(side="right")

    def _load_game_filter_to_ui(self):
        if self.zapret_dir:
            data = core.read_game_filter(self.zapret_dir)
        else:
            data = {"mode": "disabled", "tcp": "1024-65535", "udp": "1024-65535"}
        self.gf_selected_mode = data["mode"]
        self._select_game_filter_mode(data["mode"], False)
        self.gf_tcp_var.set(data["tcp"])
        self.gf_udp_var.set(data["udp"])
        status = core.game_filter_status_text(data)
        self.gf_status_label.configure(
            text=f"Сохранённый режим: {status}. Изменения применятся после перезапуска обхода или службы.")
        self.split_subtitle.configure(text="Game Filter: " + status)

    def _select_game_filter_mode(self, mode: str, update_status: bool = True):
        self.gf_selected_mode = mode
        for m, opt in self.gf_options.items():
            opt.set_selected(m == mode)
        if update_status:
            text = {"all": "включено (TCP и UDP)", "tcp": "включено (TCP)",
                    "udp": "включено (UDP)"}.get(mode, "выключено")
            self.gf_status_label.configure(
                text=f"Выбран режим: {text}. Нажмите «Сохранить», чтобы записать настройки.")

    def _reset_game_filter_ui(self):
        self._load_game_filter_to_ui()
        self.append_log("Настройки Game Filter сброшены к сохранённым.", "info")

    def _save_game_filter_from_ui(self):
        if not self.zapret_dir:
            self.append_log("Папка zapret_files не найдена.", "error")
            return
        if not core.validate_range(self.gf_tcp_var.get()):
            self.append_log("Некорректный диапазон TCP портов. Пример: 1024-65535 или 1024-1934,1936-65535", "error")
            return
        if not core.validate_range(self.gf_udp_var.get()):
            self.append_log("Некорректный диапазон UDP портов. Пример: 1024-65535 или 1024-1934,1936-65535", "error")
            return
        tcp = core.normalize_range(self.gf_tcp_var.get())
        udp = core.normalize_range(self.gf_udp_var.get())
        core.save_game_filter(self.zapret_dir, self.gf_selected_mode, tcp, udp)
        self.gf_tcp_var.set(tcp)
        self.gf_udp_var.set(udp)
        data = core.read_game_filter(self.zapret_dir)
        status = core.game_filter_status_text(data)
        self.gf_status_label.configure(
            text=f"Сохранённый режим: {status}. Изменения применятся после перезапуска обхода или службы.")
        self.split_subtitle.configure(text="Game Filter: " + status)
        self.append_log(f"Game Filter сохранён: {status}. Изменения применятся после перезапуска обхода или службы.", "success")

    def _update_youtube_ws_ui(self):
        mode = core.read_youtube_ws(self.zapret_dir) if self.zapret_dir else "ws-disorder"
        self.ws_mode = mode
        for m, opt in self.ws_options.items():
            opt.set_selected(m == mode)
        title = next((t for m, t, _d in core.YOUTUBE_WS_MODES if m == mode), mode)
        self.ws_status_label.configure(
            text=(f"Текущий режим: {title} ({mode}). Изменения применяются после перезапуска обхода или службы.\n"
                  "Подсказка: начните с WS Disorder; если YouTube медленно открывается — попробуйте WS Disorder 2 или WS Fake."))

    def _select_youtube_ws_mode(self, mode: str):
        if not self.zapret_dir:
            return
        core.save_youtube_ws(self.zapret_dir, mode)
        self._update_youtube_ws_ui()
        title = next((t for m, t, _d in core.YOUTUBE_WS_MODES if m == mode), mode)
        self.append_log(f"YouTube WS: {title} ({mode}). Изменения применятся после перезапуска обхода или службы.", "success")

    # --------------------------------------------------------
    # DIAGNOSTICS PAGE
    # --------------------------------------------------------

    def _build_diagnostics_page(self, page: tk.Frame):
        layout = tk.Frame(page, bg=C["bg"])
        layout.grid(row=0, column=0, sticky="nsew")
        layout.grid_columnconfigure(0, weight=1)
        layout.grid_rowconfigure(2, weight=1, minsize=180)

        top = tk.Frame(layout, bg=C["bg"], height=350)
        top.grid(row=0, column=0, sticky="ew")
        top.grid_propagate(False)
        top.grid_columnconfigure(0, weight=60, uniform="diag")
        top.grid_columnconfigure(1, weight=40, uniform="diag")
        top.grid_rowconfigure(0, weight=1)

        diag_card = self._card(top)
        diag_card.grid(row=0, column=0, sticky="nsew", padx=(0, 6))
        diag = tk.Frame(diag_card, bg=C["card"])
        diag.pack(fill="both", expand=True, padx=16, pady=10)
        tk.Label(diag, text="Проверка системы", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        tk.Label(diag, text="Службы, драйверы, прокси, конфликты и пути", bg=C["card"],
                 fg=C["muted"], font=("TkDefaultFont", 8), anchor="w").pack(fill="x", pady=(1, 6))
        self.diag_rows = []
        for title in DIAG_TITLES:
            row = DiagRow(diag, title)
            row.pack(fill="x", pady=1)
            self.diag_rows.append(row)

        actions_card = self._card(top)
        actions_card.grid(row=0, column=1, sticky="nsew", padx=(6, 0))
        act = tk.Frame(actions_card, bg=C["card"])
        act.pack(fill="both", expand=True, padx=16, pady=10)
        tk.Label(act, text="Быстрые действия", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        ModernButton(act, "Запустить диагностику", lambda: self._run_diagnostics_async(True),
                     variant="primary", height=40, bg=C["card"]).pack(fill="x", pady=(8, 5))
        ModernButton(act, "Устранить конфликты", self._fix_conflicts_async,
                     variant="secondary", height=34, bg=C["card"]).pack(fill="x", pady=(0, 5))
        ModernButton(act, "Проверить сеть", self._network_test_async,
                     variant="secondary", height=34, bg=C["card"]).pack(fill="x", pady=(0, 5))
        ModernButton(act, "Проверить обновления", self._check_updates_async,
                     variant="secondary", height=34, bg=C["card"]).pack(fill="x", pady=(0, 5))
        ModernButton(act, "Настроить DoH (DNS-over-HTTPS)", self._open_doh_dialog,
                     variant="ghost", height=34, bg=C["card"]).pack(fill="x")
        tk.Label(act, text=("Диагностика проверяет права root, файлы Zapret и движок nfqws, "
                            "systemd-resolved, прокси, nftables, DoH, конфликтующие службы и пути."),
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8),
                 anchor="nw", justify="left", wraplength=340).pack(fill="x", pady=(8, 0))

        tk.Frame(layout, bg=C["bg"], height=12).grid(row=1, column=0)

        log_card = self._card(layout)
        log_card.grid(row=2, column=0, sticky="nsew")
        log_card.grid_rowconfigure(1, weight=1)
        log_card.grid_columnconfigure(0, weight=1)
        log_header = tk.Frame(log_card, bg=C["card"])
        log_header.grid(row=0, column=0, columnspan=2, sticky="ew", padx=16, pady=(10, 0))
        log_header.grid_columnconfigure(0, weight=1)
        tk.Label(log_header, text="Журнал событий", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").grid(row=0, column=0, sticky="w")
        ModernButton(log_header, "Очистить", self._clear_log, variant="ghost",
                     width=88, height=26, radius=8, font=("TkDefaultFont", 8, "bold"),
                     bg=C["card"]).grid(row=0, column=1, sticky="e")
        text_frame = tk.Frame(log_card, bg=C["input"], highlightbackground=C["border"], highlightthickness=1)
        text_frame.grid(row=1, column=0, columnspan=2, sticky="nsew", padx=16, pady=(8, 12))
        text_frame.grid_rowconfigure(0, weight=1)
        text_frame.grid_columnconfigure(0, weight=1)
        self.log_box = tk.Text(
            text_frame, bg=C["input"], fg=C["text_soft"], insertbackground=C["text"],
            selectbackground=C["accent_bg"], selectforeground=C["accent_hi"],
            wrap="word", state="disabled", relief="flat", highlightthickness=0, bd=0,
            padx=10, pady=8, height=8, font=("TkFixedFont", 9))
        self.log_box.grid(row=0, column=0, sticky="nsew")
        scroll = ttk.Scrollbar(text_frame, orient="vertical", command=self.log_box.yview,
                               style="Dark.Vertical.TScrollbar")
        scroll.grid(row=0, column=1, sticky="ns")
        self.log_box.configure(yscrollcommand=scroll.set)
        self.log_box.tag_configure("success", foreground=C["success"])
        self.log_box.tag_configure("error", foreground=C["danger"])
        self.log_box.tag_configure("warn", foreground=C["warning"])
        self.log_box.tag_configure("accent", foreground=C["accent_hi"])
        self.log_box.tag_configure("info", foreground=C["text_soft"])

    def _clear_log(self):
        self.log_box.configure(state="normal")
        self.log_box.delete("1.0", "end")
        self.log_box.configure(state="disabled")
        self._log_lines = 0

    def _compute_diagnostics(self):
        results = []
        # 0 admin
        results.append(("ok" if core.is_admin() else "warn",
                        "да (root)" if core.is_admin() else "нет прав root"))
        # 1 files + nfqws
        nfqws = core.find_nfqws(self.zapret_dir) if self.zapret_dir else ""
        if self.zapret_dir and nfqws:
            results.append(("ok", "файлы на месте, nfqws найден"))
        elif self.zapret_dir:
            results.append(("warn", "файлы есть, nfqws не найден"))
        else:
            results.append(("error", "папка zapret_files не найдена"))
        # 2 resolved
        code, out = core.run(["systemctl", "is-active", "systemd-resolved"], timeout=4)
        active = out.strip().splitlines()[0] if out.strip() else ""
        results.append(("ok", "работает") if active == "active" else ("warn", "не запущен"))
        # 3 proxy
        proxy_vals = [os.environ.get(k) for k in ("http_proxy", "https_proxy", "HTTP_PROXY", "HTTPS_PROXY", "all_proxy")]
        proxy_vals = [v for v in proxy_vals if v]
        if proxy_vals:
            results.append(("warn", "включён " + proxy_vals[0]))
        else:
            results.append(("ok", "выключен"))
        # 4 nftables/iptables
        import shutil as _shutil
        if _shutil.which("nft"):
            results.append(("ok", "nft доступен" if core.is_admin() else "nft доступен (нужен root)"))
        elif _shutil.which("iptables"):
            results.append(("warn", "только iptables"))
        else:
            results.append(("error", "не найдены"))
        # 5 DoH
        try:
            conf = Path("/etc/systemd/resolved.conf").read_text(encoding="utf-8", errors="replace")
            has_tls = "DNSOverTLS=yes" in conf
            dns_line = ""
            for ln in conf.splitlines():
                if ln.strip().startswith("DNS="):
                    dns_line = ln.split("=", 1)[1].strip()
            if has_tls:
                results.append(("ok", f"активен: {dns_line}" if dns_line else "активен"))
            else:
                results.append(("warn", "не настроен"))
        except FileNotFoundError:
            results.append(("warn", "resolved.conf не найден"))
        except Exception:
            results.append(("warn", "не удалось проверить"))
        # 6 conflicting processes/services
        conflicts = []
        for name in ("dnscrypt-proxy", "shadowsocks", "v2ray", "trojan", "clash", "sing-box"):
            if core.count_process(name) > 0:
                conflicts.append(name)
        results.append(("warn", "найдено: " + ", ".join(conflicts[:2])) if conflicts else ("ok", "не обнаружены"))
        # 7 VPN / netfilters
        vpn = []
        for svc in ("wg-quick@wg0", "openvpn", "tailscaled", "mullvad-daemon", "protonvpn"):
            c, o = core.run(["systemctl", "is-active", svc], timeout=3)
            if o.strip().splitlines() and o.strip().splitlines()[0] == "active":
                vpn.append(svc.split("@")[0])
        results.append(("warn", "найдено: " + ", ".join(vpn)) if vpn else ("ok", "не обнаружены"))
        # 8 path
        if self.zapret_dir:
            import re as _re
            non_ascii = bool(_re.search(r"[^\x00-\x7F]", self.zapret_dir))
            spaces = " " in self.zapret_dir
            if non_ascii or spaces:
                results.append(("warn", "кириллица и пробелы" if (non_ascii and spaces)
                                else ("есть кириллица" if non_ascii else "есть пробелы")))
            else:
                results.append(("ok", "корректный"))
        else:
            results.append(("error", "путь не найден"))
        # 9 user lists
        if self.zapret_dir:
            lists_dir = Path(self.zapret_dir) / "lists"
            missing = [f for f in core.USER_LIST_FILES if not (lists_dir / f).exists()]
            if missing:
                core.ensure_user_lists(self.zapret_dir)
                results.append(("warn", "созданы отсутствующие"))
            else:
                results.append(("ok", "на месте"))
        else:
            results.append(("warn", "нет папки Zapret"))
        return results

    def _run_diagnostics_async(self, log_to_panel: bool):
        if not self.zapret_dir:
            if log_to_panel:
                self.append_log("Папка zapret_files не найдена — диагностика невозможна.", "error")
            return
        if log_to_panel:
            self.append_log("── Диагностика системы ──", "accent")

        def worker():
            results = self._compute_diagnostics()

            def apply():
                for i, row in enumerate(self.diag_rows):
                    if i < len(results):
                        state, detail = results[i]
                        row.set_data(state, detail)
                        if log_to_panel:
                            prefix = {"ok": "[OK]", "warn": "[!]", "error": "[X]"}.get(state, "[i]")
                            kind = {"ok": "success", "warn": "warn", "error": "error"}.get(state, "info")
                            self.append_log(f"{prefix} {row.text}: {detail}", kind)
                if log_to_panel:
                    self.append_log("Диагностика завершена.", "info")

            self._ui(apply)

        threading.Thread(target=worker, daemon=True).start()

    def _fix_conflicts_async(self):
        names = ("dnscrypt-proxy", "shadowsocks", "v2ray", "trojan", "clash", "sing-box")
        found = [n for n in names if core.count_process(n) > 0]
        if not found:
            self.append_log("Конфликтующие службы и процессы не найдены.", "success")
            return
        if not messagebox.askyesno(
            "Конфликты",
            "Обнаружены конфликтующие процессы: " + ", ".join(found) + ".\n\n"
            "Попытаться остановить их? Потребуются права root (pkexec).",
            parent=self.root,
        ):
            return

        def worker():
            import shutil as _shutil
            if core.is_admin():
                for name in found:
                    core.run(["pkill", "-x", name], timeout=10)
            elif _shutil.which("pkexec"):
                script = "; ".join(f"pkill -x {name}" for name in found)
                core.run(["pkexec", "sh", "-c", script], timeout=60)
            remaining = [n for n in found if core.count_process(n) > 0]
            stopped = [n for n in found if n not in remaining]
            if stopped:
                self.append_log("Остановлены конфликтующие процессы: " + ", ".join(stopped),
                                "success")
            if remaining:
                self.append_log("Не удалось остановить: " + ", ".join(remaining) +
                                " (нужны права root).", "error")
            self._ui(self._run_diagnostics_async, False)

        threading.Thread(target=worker, daemon=True).start()

    def _network_test_async(self):
        self.append_log("── Проверка сети ──", "accent")

        def worker():
            for host in ("google.com", "discord.com", "youtube.com"):
                code, out = core.run(["ping", "-c", "1", "-W", "3", host], timeout=6)
                self._ui(self.append_log, f"  ping {host}: {'✓ OK' if code == 0 else '✗ FAIL'}",
                         "success" if code == 0 else "warn")
            import socket as _socket
            for host in ("cdn.discordapp.com", "googlevideo.com", "www.youtube.com"):
                try:
                    ips = sorted({ai[4][0] for ai in _socket.getaddrinfo(host, 443, proto=_socket.IPPROTO_TCP)})
                    self._ui(self.append_log, f"  DNS {host}: {', '.join(ips[:3])}", "info")
                except Exception as e:
                    self._ui(self.append_log, f"  DNS {host}: ошибка ({e})", "error")
            self._ui(self.append_log, "Проверка сети завершена.", "info")

        threading.Thread(target=worker, daemon=True).start()

    def _check_updates_async(self):
        if not self.zapret_dir:
            return
        self.append_log("Проверка обновлений Zapret…", "info")

        def worker():
            ok, local, remote, message = core.check_updates(self.zapret_dir)
            if ok:
                same = local.strip().lower() == remote.strip().lower()
                self._ui(self.append_log, message, "success" if same else "accent")
                if not same:
                    try:
                        import webbrowser
                        webbrowser.open(core.RELEASE_LATEST_URL)
                    except Exception:
                        pass
            else:
                self._ui(self.append_log, message, "error")

        threading.Thread(target=worker, daemon=True).start()

    # --------------------------------------------------------
    # DoH DIALOG
    # --------------------------------------------------------

    DOH_PROVIDERS = {
        "Google DNS": "https://dns.google/dns-query",
        "Cloudflare DNS": "https://cloudflare-dns.com/dns-query",
        "Quad9": "https://dns.quad9.net/dns-query",
        "AdGuard DNS": "https://dns.adguard-dns.com/dns-query",
        "Roskomsvoboda": "https://freedns.resolve.name/",
    }

    def _open_doh_dialog(self):
        dlg = tk.Toplevel(self.root)
        dlg.title("Настройка DoH (DNS-over-HTTPS)")
        dlg.configure(bg=C["bg"])
        dlg.geometry("540x420")
        dlg.transient(self.root)
        dlg.grab_set()
        outer = tk.Frame(dlg, bg=C["bg"], padx=20, pady=16)
        outer.pack(fill="both", expand=True)
        tk.Label(outer, text="DNS-over-HTTPS (systemd-resolved)", bg=C["bg"], fg=C["text"],
                 font=("TkDefaultFont", 12, "bold"), anchor="w").pack(fill="x")
        tk.Label(outer, text="Выберите провайдера DoH. При применении потребуется пароль администратора.",
                 bg=C["bg"], fg=C["muted"], font=("TkDefaultFont", 8), anchor="w",
                 justify="left", wraplength=490).pack(fill="x", pady=(4, 10))
        provider_var = tk.StringVar(value=next(iter(self.DOH_PROVIDERS)))
        combo = ttk.Combobox(outer, textvariable=provider_var, state="readonly",
                             values=list(self.DOH_PROVIDERS.keys()), style="Dark.TCombobox")
        combo.pack(fill="x")
        info = tk.Label(
            outer,
            text=("Будет записан /etc/systemd/resolved.conf:\n"
                  "  [Resolve]\n  DNS=<URL провайдера>\n  FallbackDNS=\n  Domains=~.\n"
                  "  DNSSEC=no\n  DNSOverTLS=yes\n\nЗатем служба systemd-resolved будет перезапущена.\n"
                  "Для отката: sudo nano /etc/systemd/resolved.conf && sudo systemctl restart systemd-resolved"),
            bg=C["input"], fg=C["text_soft"], font=("TkFixedFont", 8), justify="left",
            anchor="nw", padx=10, pady=8)
        info.pack(fill="both", expand=True, pady=(12, 10))
        status = tk.Label(outer, text="", bg=C["bg"], fg=C["muted"], font=("TkDefaultFont", 8), anchor="w")
        status.pack(fill="x", pady=(0, 8))

        def apply_doh():
            name = provider_var.get()
            url = self.DOH_PROVIDERS.get(name, "")
            if not url:
                return
            status.configure(text=f"Применение DoH: {name}…", fg=C["muted"])
            script = (
                "cat > /etc/systemd/resolved.conf <<'EOF'\n"
                "[Resolve]\n"
                f"DNS={url}\n"
                "FallbackDNS=\n"
                "Domains=~.\n"
                "DNSSEC=no\n"
                "DNSOverTLS=yes\n"
                "EOF\n"
                "systemctl restart systemd-resolved\n"
            )

            def worker():
                prefix = [] if core.is_admin() else (["pkexec"] if __import__("shutil").which("pkexec") else [])
                if not prefix and not core.is_admin():
                    self._ui(lambda: status.configure(text="pkexec не найден", fg=C["danger"]))
                    return
                code, out = core.run(prefix + ["sh", "-c", script], timeout=60)
                if code == 0:
                    self._ui(lambda: status.configure(
                        text=f"DoH настроен и применён: {name}", fg=C["success"]))
                    self._ui(self.append_log, f"DoH настроен: {name} ({url})", "success")
                    self._ui(self._run_diagnostics_async, False)
                else:
                    msg = out.strip() or str(code)
                    self._ui(lambda: status.configure(text="Ошибка: " + msg, fg=C["danger"]))
                    self._ui(self.append_log, "Ошибка настройки DoH: " + msg, "error")

            threading.Thread(target=worker, daemon=True).start()

        btns = tk.Frame(outer, bg=C["bg"])
        btns.pack(fill="x")
        ModernButton(btns, "Закрыть", dlg.destroy, variant="secondary",
                     width=110, height=36, bg=C["bg"]).pack(side="right")
        ModernButton(btns, "Применить DoH", apply_doh, variant="primary",
                     width=170, height=36, bg=C["bg"]).pack(side="right", padx=(0, 8))
        dlg.bind("<Escape>", lambda _e: dlg.destroy())

    # --------------------------------------------------------
    # SETTINGS PAGE
    # --------------------------------------------------------

    def _build_settings_page(self, page: tk.Frame):
        layout = tk.Frame(page, bg=C["bg"])
        layout.grid(row=0, column=0, sticky="nsew")
        layout.grid_columnconfigure(0, weight=1)
        layout.grid_rowconfigure(0, weight=1)

        top = tk.Frame(layout, bg=C["bg"])
        top.grid(row=0, column=0, sticky="nsew")
        top.grid_columnconfigure(0, weight=1, uniform="set")
        top.grid_columnconfigure(1, weight=1, uniform="set")
        top.grid_rowconfigure(0, weight=1)

        # service card
        svc_card = self._card(top)
        svc_card.grid(row=0, column=0, sticky="nsew", padx=(0, 6))
        svc = tk.Frame(svc_card, bg=C["card"])
        svc.pack(fill="both", expand=True, padx=18, pady=14)
        tk.Label(svc, text="Служба Linux (systemd)", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        tk.Label(svc, text="Служба zapret-v1-ui запускает выбранную стратегию автоматически при старте системы "
                           "и работает в фоне (нужен Linux-движок nfqws и права root через pkexec).",
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8),
                 anchor="w", justify="left", wraplength=480).pack(fill="x", pady=(4, 12))
        self.svc_status_line1 = tk.Label(svc, text="Служба zapret-v1-ui: проверка…", bg=C["card"],
                                         fg=C["text"], font=("TkDefaultFont", 9, "bold"), anchor="w")
        self.svc_status_line1.pack(fill="x")
        self.svc_status_line2 = tk.Label(svc, text="Стратегия службы: —", bg=C["card"],
                                         fg=C["muted"], font=("TkDefaultFont", 8), anchor="w")
        self.svc_status_line2.pack(fill="x", pady=(3, 14))
        ModernButton(svc, "Установить / переустановить службу", self._install_service_async,
                     variant="primary", height=38, bg=C["card"]).pack(fill="x", pady=(0, 6))
        ModernButton(svc, "Остановить службу", self._stop_service_async,
                     variant="secondary", height=34, bg=C["card"]).pack(fill="x", pady=(0, 6))
        ModernButton(svc, "Удалить службу zapret-v1-ui", self._remove_service_async,
                     variant="danger", height=34, bg=C["card"]).pack(fill="x", pady=(0, 6))
        ModernButton(svc, "Проверить статус", self._refresh_status_click,
                     variant="ghost", height=32, bg=C["card"]).pack(fill="x")

        # toggles card
        set_card = self._card(top)
        set_card.grid(row=0, column=1, sticky="nsew", padx=(6, 0))
        st = tk.Frame(set_card, bg=C["card"])
        st.pack(fill="both", expand=True, padx=18, pady=14)
        tk.Label(st, text="Автозапуск и обновления", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x", pady=(0, 10))

        def add_toggle(parent, title, subtitle, command):
            row = tk.Frame(parent, bg=C["card"])
            row.pack(fill="x", pady=(0, 2))
            tk.Label(row, text=title, bg=C["card"], fg=C["text_soft"],
                     font=("TkDefaultFont", 9, "bold"), anchor="w").pack(side="left")
            toggle = ToggleSwitch(row, checked=False, command=command, bg=C["card"])
            toggle.pack(side="right")
            tk.Label(parent, text=subtitle, bg=C["card"], fg=C["muted"],
                     font=("TkDefaultFont", 8), anchor="w", justify="left",
                     wraplength=440).pack(fill="x", pady=(0, 10))
            return toggle

        self.autostart_toggle = add_toggle(
            st, "Автозапуск при входе в Linux",
            "Запуск Zapret V1 UI свёрнутым в трей при входе в систему (файл ~/.config/autostart)",
            self._set_autostart_from_ui)
        self.watchdog_settings_toggle = add_toggle(
            st, "Сторож соединения",
            "Проверка связи каждые 15 минут и автоподбор стратегии при обрыве",
            self._set_watchdog_from_ui)
        self.auto_update_toggle = add_toggle(
            st, "Проверять обновления при запуске",
            "Файл utils/check_updates.enabled — проверка новых версий Zapret",
            self._set_auto_update_from_ui)

        btns = tk.Frame(st, bg=C["card"])
        btns.pack(fill="x", pady=(4, 0))
        ModernButton(btns, "Проверить обновления", self._check_updates_async, variant="secondary",
                     width=188, height=34, bg=C["card"]).pack(side="left", padx=(0, 8))
        ModernButton(btns, "Открыть папку Zapret", self._open_zapret_folder, variant="ghost",
                     width=182, height=34, bg=C["card"]).pack(side="left")
        tk.Label(st, text="Закрытие окна сворачивает приложение в системный трей — оно продолжает работать. "
                          "Открыть окно можно из меню значка в трее.",
                 bg=C["card"], fg=C["muted"], font=("TkDefaultFont", 8),
                 anchor="w", justify="left", wraplength=440).pack(fill="x", pady=(14, 0))

        # about card
        about_card = self._card(layout, height=92)
        about_card.grid(row=2, column=0, sticky="ew", pady=(12, 0))
        about_card.grid_propagate(False)
        ab = tk.Frame(about_card, bg=C["card"])
        ab.pack(fill="both", expand=True, padx=18, pady=10)
        tk.Label(ab, text=f"Zapret V1 UI  ·  v{APP_VERSION}", bg=C["card"], fg=C["text"],
                 font=("TkDefaultFont", 10, "bold"), anchor="w").pack(fill="x")
        if self.zapret_dir:
            about_text = (f"Zapret: v{core.service_version(self.zapret_dir)}  ·  "
                          f"Стратегий: {len(self.strategies)}  ·  Путь: {self.zapret_dir}")
        else:
            about_text = "Zapret не найден. Положите папку zapret_files рядом с приложением."
        self.about_line = tk.Label(ab, text=about_text, bg=C["card"], fg=C["muted"],
                                   font=("TkDefaultFont", 8), anchor="nw", justify="left")
        self.about_line.pack(fill="x", pady=(4, 0))

    # --------------------------------------------------------
    # SETTINGS HANDLERS
    # --------------------------------------------------------

    def _update_about_line(self):
        if not self.zapret_dir:
            text = "Zapret не найден. Положите папку zapret_files рядом с приложением."
        else:
            text = (f"Zapret: v{core.service_version(self.zapret_dir)}  ·  "
                    f"Стратегий: {len(self.strategies)}  ·  Путь: {self.zapret_dir}")
        self.about_line.configure(text=text)

    def _load_initial_state(self):
        self._load_strategies()
        self._update_about_line()
        self._load_game_filter_to_ui()
        self._update_youtube_ws_ui()
        self._refresh_ipset_ui()
        self._refresh_fakes_ui()
        self._load_auto_update_ui()
        self._sync_watchdog_toggles(bool(self.settings.get("watchdog")))
        self._update_watchdog_ui()
        self._update_autostart_ui(core.is_autostart_enabled())
        self._update_quick_selection_from_cards()
        self.navigate("home")
        self.page_title_label.configure(text="Центр управления")
        self._update_uptime()

    def _update_autostart_ui(self, enabled: bool):
        prev = self.suppress_events
        self.suppress_events = True
        try:
            self.autostart_toggle.set_checked_silent(enabled)
        finally:
            self.suppress_events = prev
        self.autostart_pill.update_style(
            fill="#271D44" if enabled else "#161420",
            border="#6E54BE" if enabled else C["border"],
            fg=C["accent_hi"] if enabled else C["muted"],
            dot_color=C["accent"] if enabled else C["dim"],
        )

    def _toggle_autostart(self, desired: Optional[bool] = None):
        def worker():
            current = core.is_autostart_enabled()
            target = current if desired is None else desired
            if desired is None:
                target = not current
            if target == current and desired is not None:
                self._ui(self._update_autostart_ui, current)
                return
            if target:
                ok, msg = core.enable_autostart()
            else:
                ok, msg = core.disable_autostart()
            self._ui(self.append_log, msg, "success" if ok else "error")
            self._ui(self._update_autostart_ui, core.is_autostart_enabled())
        threading.Thread(target=worker, daemon=True).start()

    def _set_autostart_from_ui(self, enabled: bool):
        if self.suppress_events:
            return
        self._toggle_autostart(bool(enabled))

    def _load_auto_update_ui(self):
        enabled = bool(self.zapret_dir) and core.check_updates_path(self.zapret_dir).exists()
        prev = self.suppress_events
        self.suppress_events = True
        try:
            self.auto_update_toggle.set_checked_silent(enabled)
        finally:
            self.suppress_events = prev

    def _set_auto_update_from_ui(self, enabled: bool):
        if self.suppress_events or not self.zapret_dir:
            return
        try:
            path = core.check_updates_path(self.zapret_dir)
            if enabled:
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("ENABLED", encoding="utf-8")
                self.append_log("Проверка обновлений при запуске включена.", "success")
            else:
                if path.exists():
                    path.unlink()
                self.append_log("Проверка обновлений при запуске выключена.", "info")
        except Exception as e:
            self.append_log("Ошибка изменения настройки обновлений: " + str(e), "error")

    def _refresh_status_click(self):
        self._refresh_state_async()
        self.append_log("Статус обновлён.", "info")

    # --------------------------------------------------------
    # BYPASS / STRATEGY CONTROL
    # --------------------------------------------------------

    def _refresh_state_async(self):
        if self.refreshing:
            return
        self.refreshing = True

        def worker():
            try:
                svc_state = core.get_service_state()
                proc_count = sum(core.count_process(n) for n in core.BYPASS_PROCESS_NAMES)
                start_ts = None
                if proc_count > 0:
                    st = core.get_process_start_time(list(core.BYPASS_PROCESS_NAMES))
                    start_ts = st.timestamp() if st else None
                auto_start = core.is_autostart_enabled()
                installed = str(self.settings.get("service_strategy") or "")
                if not installed and core.service_exists():
                    try:
                        unit_text = core.LINUX_SERVICE_PATH.read_text(encoding="utf-8", errors="replace")
                        for ln in unit_text.splitlines():
                            if ln.startswith("ExecStart="):
                                parts = ln.split()
                                if len(parts) >= 4:
                                    installed = Path(parts[-1]).name
                    except Exception:
                        pass
                self._ui(self._apply_state, svc_state, proc_count, start_ts, auto_start, installed)
            finally:
                self.refreshing = False

        threading.Thread(target=worker, daemon=True).start()

    def _apply_state(self, svc_state: str, proc_count: int, start_ts, auto_start: bool, installed: str):
        active = proc_count > 0 or svc_state == "RUNNING"
        if active:
            if not self.bypass_active:
                self.bypass_since = start_ts if start_ts else time.time()
                if self.bypass_since < time.time() - 30 * 86400:
                    self.bypass_since = time.time()
        else:
            self.bypass_since = None
        self.bypass_active = active
        self._update_uptime()

        self.svc_value_label.configure(
            text="●  Активна" if active else "●  Не активна",
            fg=C["success"] if active else C["muted"])
        self.nav_home.set_badge("ON" if active else "")
        self._update_autostart_ui(auto_start)

        state_ru = {
            "RUNNING": "работает",
            "STOPPED": "остановлена",
            "STOP_PENDING": "останавливается",
            "START_PENDING": "запускается",
            "PAUSED": "приостановлена",
        }.get(svc_state or "", "не установлена")
        self.svc_status_line1.configure(
            text=f"Служба zapret-v1-ui: {state_ru}",
            fg=C["success"] if svc_state == "RUNNING" else C["text"])
        self.svc_status_line2.configure(
            text="Стратегия службы: —" if not installed else f"Стратегия службы: {installed}")

    def _toggle_bypass_async(self):
        if self.auto_picking:
            self.append_log("Идёт автоподбор — дождитесь завершения или остановите его.", "warn")
            return
        if self.bypass_active:
            self._stop_bypass_async()
        else:
            self._start_selected_strategy_async()

    def _start_selected_strategy_async(self):
        self._start_strategy_async(str(self.settings.get("selected_strategy", "")))

    def _start_strategy_async(self, filename: str):
        if self.auto_picking:
            self.append_log("Идёт автоподбор — дождитесь завершения или остановите его.", "warn")
            return
        if not filename:
            self.append_log("Стратегия не выбрана.", "warn")
            return
        if not self.zapret_dir:
            self.append_log("Папка zapret_files не найдена.", "error")
            return
        self._select_strategy(filename, False)
        self.append_log(f"Запуск стратегии: {filename}…", "info")

        def worker():
            ok, message = core.start_strategy(self.zapret_dir, filename)
            self.append_log(message, "success" if ok else "error")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    def _stop_bypass_async(self):
        self.append_log("Остановка обхода…", "info")

        def worker():
            ok, message = core.stop_strategy()
            self.append_log(message, "success" if ok else "error")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    def _clear_stuck_async(self):
        if self.auto_picking:
            self._cancel_auto_pick()
        self.append_log("Очистка зависших процессов обхода…", "info")

        def worker():
            core.stop_strategy()
            core.kill_bypass_processes()
            self.append_log("Зависшие процессы nfqws/tpws остановлены, правила очереди очищены.", "success")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    # --------------------------------------------------------
    # SERVICE MANAGEMENT
    # --------------------------------------------------------

    def _install_service_async(self):
        if self.auto_picking:
            self.append_log("Идёт автоподбор — дождитесь завершения.", "warn")
            return
        if not self.zapret_dir:
            return
        file = str(self.settings.get("selected_strategy") or "")
        if not messagebox.askyesno(
            "Установка службы",
            f"Установить стратегию «{file}» как системную службу Linux «{core.LINUX_SERVICE_NAME}»?\n\n"
            "Служба будет запускаться автоматически при старте системы. Потребуется пароль администратора (pkexec).",
            parent=self.root,
        ):
            return
        self.append_log(f"Установка службы: {file}…", "info")

        def worker():
            ok, message = core.install_service(self.zapret_dir, file)
            if ok:
                self.settings["service_strategy"] = file
                core.save_settings(self.settings)
            self.append_log(message, "success" if ok else "error")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    def _stop_service_async(self):
        self.append_log("Остановка службы zapret-v1-ui…", "info")

        def worker():
            ok, message = core.stop_service()
            self.append_log(message, "success" if ok else "error")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    def _remove_service_async(self):
        if not messagebox.askyesno(
            "Удаление службы",
            "Остановить Zapret и удалить службу zapret-v1-ui вместе с процессами обхода?",
            parent=self.root,
        ):
            return
        self.append_log("Удаление службы…", "info")

        def worker():
            ok, message = core.remove_service()
            core.kill_bypass_processes()
            self.append_log(message, "success" if ok else "error")
            self._ui(self._refresh_state_async)

        threading.Thread(target=worker, daemon=True).start()

    # --------------------------------------------------------
    # AUTO PICK
    # --------------------------------------------------------

    def _on_auto_pick_click(self):
        if self.auto_picking:
            self._cancel_auto_pick()
        else:
            self._run_auto_pick_async()

    def _cancel_auto_pick(self):
        if self.auto_picking:
            self.append_log("Остановка автоподбора…", "warn")
            self.cancel_event.set()
            self.btn_auto_pick.set_enabled(False)

    def _run_auto_pick_async(self):
        if self.auto_picking:
            return
        if not self.zapret_dir:
            self.append_log("Папка zapret_files не найдена.", "error")
            return
        selected = [(c.name, c.url) for c in self._selected_service_cards()]
        if not selected:
            self.append_log("Выберите хотя бы один сервис для автоподбора (клик по карточкам).", "warn")
            return
        if not self.strategies:
            self.append_log("Стратегии general*.bat не найдены.", "error")
            return
        if not core.find_nfqws(self.zapret_dir):
            self.append_log(
                "Автоподбор невозможен: не найден Linux-движок Zapret (nfqws). "
                "Установите Linux-сборку zapret.", "error")
            return

        self.auto_picking = True
        self.cancel_event.clear()
        self.btn_auto_pick.set_text("Остановить подбор")
        self.btn_auto_pick.set_icon("")
        self.btn_auto_pick.set_variant("danger")
        self.btn_change_strategy.set_enabled(False)
        self.auto_progress.configure(value=0)
        self.auto_progress.pack(fill="x", padx=16, pady=(0, 6))
        for card in self.strategy_cards.values():
            card.set_result("", None)
        for card in self.service_cards.values():
            card.set_status("unknown")
        self.append_log("── Автоподбор лучшей стратегии ──", "accent")
        self.append_log("Проверяемые сервисы: " + ", ".join(n for n, _ in selected), "info")

        strategies = list(self.strategies)
        cancel = self.cancel_event

        def progress(completed, total, filename):
            self.btn_auto_pick.set_text(f"Остановить ({completed}/{total})")
            self.auto_progress.configure(value=completed * 100.0 / max(1, total))
            self.append_log(f"[{completed}/{total}] Проверяю: {filename}…", "info")

        def set_result(filename, text, ok):
            card = self.strategy_cards.get(filename)
            if card:
                card.set_result(text, ok)

        def worker():
            keep_running = False
            try:
                core.stop_strategy()
                need = max(1, (len(selected) + 1) // 2)
                results = []
                total = len(strategies)
                for idx, strat in enumerate(strategies, 1):
                    if cancel.is_set():
                        break
                    self._ui(progress, idx, total, strat.file_name)
                    self._ui(set_result, strat.file_name, "Проверка", None)
                    ok, message = core.start_strategy(self.zapret_dir, strat.file_name)
                    if not ok or cancel.is_set():
                        self._ui(set_result, strat.file_name, "Ошибка", False)
                        if not ok:
                            self.append_log("  " + message, "error")
                        core.stop_strategy()
                        continue
                    time.sleep(0.75)
                    ok_count = 0
                    with ThreadPoolExecutor(max_workers=min(6, len(selected))) as pool:
                        futures = [pool.submit(core.probe_url, url, 4500) for _n, url in selected]
                        for fut in futures:
                            try:
                                if fut.result():
                                    ok_count += 1
                            except Exception:
                                pass
                    if cancel.is_set():
                        core.stop_strategy()
                        break
                    works = ok_count >= need
                    results.append((strat, ok_count, works))
                    self._ui(set_result, strat.file_name, "Работает" if works else "Ошибка", works)
                    self.append_log(
                        f"  → {'✓ РАБОТАЕТ' if works else '✗ не работает'} ({ok_count}/{len(selected)})",
                        "success" if works else "error")
                    core.stop_strategy()
                    time.sleep(0.25)

                if cancel.is_set():
                    self.append_log("Автоподбор отменён.", "warn")
                else:
                    candidates = [r for r in results if r[2]]
                    candidates.sort(key=lambda r: r[1], reverse=True)
                    if candidates:
                        best = candidates[0][0]
                        self._ui(self._select_strategy, best.file_name, False)
                        self.append_log(
                            f"Лучшая стратегия: {best.file_name} ({candidates[0][1]}/{len(selected)} сервисов). Запускаю…",
                            "success")
                        ok, message = core.start_strategy(self.zapret_dir, best.file_name)
                        if ok:
                            keep_running = True
                            self.append_log("Обход запущен на выбранной стратегии.", "success")
                        else:
                            self.append_log(message, "error")
                    else:
                        self.append_log(
                            "Ни одна стратегия не прошла проверку. Проверьте подключение и диагностику.", "error")
            except Exception as e:
                self.append_log("Ошибка автоподбора: " + str(e), "error")
            finally:
                if not keep_running:
                    core.stop_strategy()
                self._ui(self._autopick_cleanup)

        threading.Thread(target=worker, daemon=True).start()

    def _autopick_cleanup(self):
        self.auto_picking = False
        self.btn_auto_pick.set_text("Подобрать автоматически")
        self.btn_auto_pick.set_icon("⚡")
        self.btn_auto_pick.set_variant("primary")
        self.btn_auto_pick.set_enabled(True)
        self.btn_change_strategy.set_enabled(True)
        self.auto_progress.pack_forget()
        self.auto_progress.configure(value=0)
        self._refresh_state_async()

    # --------------------------------------------------------
    # TRAY / WINDOW LIFECYCLE
    # --------------------------------------------------------

    def on_close(self):
        if self._quitting:
            self.quit_app()
            return
        self.hide_to_tray()

    def hide_to_tray(self):
        if self._quitting:
            return
        if not self.tray.is_running():
            ok = self.tray.start()
            if not ok:
                self.append_log(self.tray.last_error or "Не удалось запустить системный трей.", "error")
                try:
                    self.root.iconify()
                except Exception:
                    pass
                return
        try:
            self.root.withdraw()
        except Exception:
            pass
        if not self._tray_hint_shown:
            self._tray_hint_shown = True
            self.append_log("Приложение свёрнуто в трей и продолжает работать. Открыть окно можно из меню значка в трее.", "info")
            try:
                icon = str(Path(__file__).resolve().parent / "zapret_icon.png")
                subprocess.Popen(
                    ["notify-send", "-a", "Zapret V1 UI", "-i", icon,
                     "Zapret V1 UI", "Приложение свёрнуто в трей и продолжает работать. Нажмите на значок, чтобы открыть."],
                    stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                )
            except Exception:
                pass

    def show_window(self):
        if self._quitting:
            return
        try:
            self.root.deiconify()
            self.root.state("normal")
            self.root.lift()
            self.root.focus_force()
            try:
                self.root.attributes("-topmost", True)
                self.root.after(250, lambda: self.root.attributes("-topmost", False))
            except Exception:
                pass
        except Exception:
            pass
        if not self.tray.is_running():
            self.tray.start()

    def quit_app(self):
        if self._quitting:
            return
        self._quitting = True
        try:
            self.cancel_event.set()
            self.tray.stop()
        except Exception:
            pass
        try:
            self.root.quit()
            self.root.destroy()
        except Exception:
            pass


# ============================================================
# ENTRY POINT
# ============================================================

def _tk_supports_cyrillic(root: tk.Tk) -> bool:
    try:
        families = set(tkfont.families(root))
        if len(families) < 8:
            return False
        family = next(
            (n for n in ("Noto Sans", "Liberation Sans", "DejaVu Sans", "Adwaita Sans", "FreeSans")
             if n in families),
            tkfont.nametofont("TkFixedFont").actual("family"),
        )
        probe = tkfont.Font(root=root, family=family, size=10)
        return probe.measure("Привет") > 0
    except Exception:
        return False


def _ensure_font_capable_python():
    """Перезапускает приложение через системный Python, если текущий Tk не видит шрифты.

    Например, некоторые сборки Python из mise используют Tk без Xft/fontconfig:
    они видят только шрифт «fixed» без кириллицы, из-за чего русский текст пропадает.
    """
    ok = False
    try:
        probe_root = tk.Tk()
        probe_root.withdraw()
        ok = _tk_supports_cyrillic(probe_root)
        probe_root.destroy()
    except Exception:
        ok = False
    if ok:
        return
    current = os.path.realpath(sys.executable)
    check_code = (
        "import tkinter as tk, tkinter.font as tkfont, sys\n"
        "r = tk.Tk(); r.withdraw()\n"
        "fams = set(tkfont.families(r))\n"
        "ok = len(fams) >= 8\n"
        "if ok:\n"
        "    fam = next((n for n in ('Noto Sans','Liberation Sans','DejaVu Sans','Adwaita Sans','FreeSans') if n in fams), tkfont.nametofont('TkFixedFont').actual('family'))\n"
        "    ok = tkfont.Font(root=r, family=fam, size=10).measure('Привет') > 0\n"
        "r.destroy()\n"
        "raise SystemExit(0 if ok else 1)\n"
    )
    import shutil
    candidates = ["/usr/bin/python3", "/usr/local/bin/python3", shutil.which("python3") or ""]
    seen = set()
    for exe in candidates:
        if not exe or exe in seen or not Path(exe).exists():
            continue
        seen.add(exe)
        if os.path.realpath(exe) == current:
            continue
        try:
            result = subprocess.run(
                [exe, "-c", check_code],
                stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=10,
            )
            if result.returncode == 0:
                os.execv(exe, [exe, str(Path(__file__).resolve())] + sys.argv[1:])
        except Exception:
            continue


def main():
    _ensure_font_capable_python()
    parser = argparse.ArgumentParser(description="Zapret V1 UI — Linux Edition")
    parser.add_argument("--minimized", action="store_true",
                        help="Запустить приложение свёрнутым в системный трей")
    args, _unknown = parser.parse_known_args()

    root = tk.Tk()
    app = ZapretManagerApp(root, start_minimized=args.minimized)
    if args.minimized:
        root.after(100, app.hide_to_tray)

    def handle_signal(*_args):
        try:
            root.after(0, app.quit_app)
        except Exception:
            pass

    try:
        signal.signal(signal.SIGINT, handle_signal)
        signal.signal(signal.SIGTERM, handle_signal)
    except Exception:
        pass
    root.mainloop()


if __name__ == "__main__":
    main()
