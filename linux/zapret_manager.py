#!/usr/bin/env python3
"""
ZapretManager — Linux Edition
Управление стратегиями обхода блокировок для Linux.

Работает через:
  • Управление hosts-файлом
  • Настройку DNS-over-HTTPS (systemd-resolved)
  • Системные прокси
  • Поддержку совместимых DPI-инструментов (goodbyedpi и др.)
"""

import os
import sys
import subprocess
import tkinter as tk
from tkinter import ttk, messagebox
from tkinter import font as tkfont
import urllib.request
import json
from pathlib import Path
import threading
import webbrowser


# ============================================================
# CONSTANTS
# ============================================================

SERVICES = [
    ("YouTube",       "www.youtube.com",          "▶"),
    ("Discord",       "discord.com",              "💬"),
    ("Telegram Web",  "web.telegram.org",         "✈"),
    ("Steam",         "store.steampowered.com",   "🎮"),
    ("Spotify",       "open.spotify.com",         "🎵"),
    ("Google",        "www.google.com",           "G"),
    ("Cloudflare",    "www.cloudflare.com",       "☁"),
    ("Reddit",        "www.reddit.com",           "🔥"),
    ("Twitter/X",     "x.com",                    "𝕏"),
    ("Instagram",     "www.instagram.com",        "📷"),
]

DOH_PROVIDERS = {
    "Google DNS":      "https://dns.google/dns-query",
    "Cloudflare DNS":  "https://cloudflare-dns.com/dns-query",
    "Quad9":           "https://dns.quad9.net/dns-query",
    "AdGuard DNS":     "https://dns.adguard-dns.com/dns-query",
    "Roskomsvoboda":   "https://freedns.resolve.name/",
}

STRATEGIES_INFO = [
    ("general.bat",             "STANDARD",     "Базовая стратегия TLS+QUIC фальсификация"),
    ("general (ALT)",           "ALT",          "Альтернативная конфигурация с изменённым таймингом"),
    ("general (ALT2)",          "ALT",          "ALT с оптимизацией под определённых ISP"),
    ("general (FAKE TLS AUTO)", "FAKE TLS",     "Автовыбор Fake TLS ClientHello"),
    ("general (FAKE TLS AUTO ALT2)", "FAKE TLS",  "Fake TLS альтернатива №2"),
    ("general (SIMPLE FAKE)",   "SIMPLE FAKE",  "Простая фальсификация TLS"),
    ("general (EXP)",           "EXPERIMENTAL", "Экспериментальная стратегия"),
]


COLORS = {
    "background": "#0A0F1C",
    "card": "#141C2E",
    "border": "#28334B",
    "input": "#0D1423",
    "text": "#F1F5F9",
    "muted": "#94A3B8",
    "accent": "#7C6CFF",
    "accent_hover": "#8D7EFF",
    "secondary": "#2A3650",
    "secondary_hover": "#364462",
    "success": "#34D399",
    "danger": "#F87171",
}


# ============================================================
# MAIN WINDOW CLASS
# ============================================================

class ZapretManagerApp:
    def __init__(self, root: tk.Tk):
        self.root = root
        self.root.title("ZapretManager для Linux")
        self.root.geometry("1200x820")
        self.root.minsize(1040, 720)
        self.root.configure(bg=COLORS["background"])

        # Paths
        self.zapret_dir = self._find_zapret_dir()
        self.hosts_path = "/etc/hosts"
        self.doh_file = "/etc/systemd/resolved.conf"

        self._build_ui()
        self._load_status()

    # --------------------------------------------------------
    # UI BUILDING
    # --------------------------------------------------------

    def _build_ui(self):
        style = ttk.Style()
        style.theme_use("clam")
        self.style = style

        available_fonts = set(tkfont.families())
        font_family = next(
            (name for name in ("Noto Sans", "Segoe UI", "Ubuntu", "Liberation Sans")
             if name in available_fonts),
            tkfont.nametofont("TkDefaultFont").actual("family"),
        )
        mono_family = next(
            (name for name in ("Noto Sans Mono", "Cascadia Mono", "JetBrains Mono", "Liberation Mono")
             if name in available_fonts),
            tkfont.nametofont("TkFixedFont").actual("family"),
        )
        base_font = (font_family, 10)
        style.configure("App.TFrame", background=COLORS["background"])
        style.configure("Card.TFrame", background=COLORS["card"], relief="flat", borderwidth=0)
        style.configure("App.TLabel", background=COLORS["background"], foreground=COLORS["text"], font=base_font)
        style.configure("Card.TLabel", background=COLORS["card"], foreground=COLORS["text"], font=base_font)
        style.configure("Title.TLabel", background=COLORS["background"], foreground=COLORS["text"],
                        font=(font_family, 20, "bold"))
        style.configure("Subtitle.TLabel", background=COLORS["background"], foreground=COLORS["muted"],
                        font=(font_family, 9))
        style.configure("HeroTitle.TLabel", background=COLORS["card"], foreground=COLORS["text"],
                        font=(font_family, 14, "bold"))
        style.configure("Section.TLabel", background=COLORS["card"], foreground=COLORS["text"],
                        font=(font_family, 12, "bold"))
        style.configure("Muted.TLabel", background=COLORS["card"], foreground=COLORS["muted"],
                        font=(font_family, 9))
        style.configure("Status.TLabel", background=COLORS["background"], foreground=COLORS["muted"],
                        font=(font_family, 10, "bold"))

        button_font = (font_family, 9, "bold")
        style.configure("Primary.TButton", background=COLORS["accent"], foreground="#FFFFFF",
                        borderwidth=0, focusthickness=2, focuscolor=COLORS["accent"],
                        padding=(14, 11), font=button_font)
        style.map("Primary.TButton",
                  background=[("pressed", COLORS["accent"]), ("active", COLORS["accent_hover"]),
                              ("disabled", COLORS["secondary"])],
                  foreground=[("disabled", COLORS["muted"])])
        style.configure("Secondary.TButton", background=COLORS["secondary"], foreground=COLORS["text"],
                        borderwidth=0, focusthickness=1, focuscolor=COLORS["accent"],
                        padding=(12, 10), font=button_font)
        style.map("Secondary.TButton",
                  background=[("pressed", COLORS["secondary"]), ("active", COLORS["secondary_hover"]),
                              ("disabled", COLORS["input"])],
                  foreground=[("disabled", COLORS["muted"])])
        style.configure("Ghost.TButton", background=COLORS["card"], foreground=COLORS["muted"],
                        bordercolor=COLORS["border"], borderwidth=1, focusthickness=1,
                        focuscolor=COLORS["accent"], padding=(10, 8), font=(font_family, 9))
        style.map("Ghost.TButton",
                  background=[("pressed", COLORS["secondary"]), ("active", COLORS["secondary"])],
                  foreground=[("active", COLORS["text"])])
        style.configure("Danger.TButton", background="#301F2C", foreground=COLORS["danger"],
                        bordercolor="#6E3944", borderwidth=1, focusthickness=1,
                        focuscolor=COLORS["danger"], padding=(12, 10), font=button_font)
        style.map("Danger.TButton", background=[("active", "#412633"), ("pressed", "#301F2C")])

        style.configure("Card.TCheckbutton", background=COLORS["card"], foreground=COLORS["text"],
                        font=base_font, padding=(0, 1), indicatorcolor=COLORS["input"],
                        indicatorrelief="flat")
        style.map("Card.TCheckbutton",
                  background=[("active", COLORS["card"])],
                  foreground=[("disabled", COLORS["muted"])],
                  indicatorcolor=[("selected", COLORS["accent"]), ("active", COLORS["secondary_hover"])])
        style.configure("Card.TCombobox", fieldbackground=COLORS["input"], background=COLORS["secondary"],
                        foreground=COLORS["text"], arrowcolor=COLORS["muted"], borderwidth=0,
                        padding=8, font=(font_family, 9))
        style.map("Card.TCombobox", fieldbackground=[("readonly", COLORS["input"])],
                  foreground=[("readonly", COLORS["text"])], selectbackground=[("readonly", COLORS["input"])],
                  selectforeground=[("readonly", COLORS["text"])])
        self.root.option_add("*TCombobox*Listbox.background", COLORS["input"])
        self.root.option_add("*TCombobox*Listbox.foreground", COLORS["text"])
        self.root.option_add("*TCombobox*Listbox.selectBackground", COLORS["accent"])
        self.root.option_add("*TCombobox*Listbox.selectForeground", "#FFFFFF")

        style.configure("Treeview", background=COLORS["input"], fieldbackground=COLORS["input"],
                        foreground=COLORS["text"], borderwidth=0, rowheight=32,
                        font=(font_family, 9))
        style.layout("Treeview", [("Treeview.field", {"sticky": "nswe", "border": 0, "children": [
            ("Treeview.padding", {"sticky": "nswe", "children": [
                ("Treeview.treearea", {"sticky": "nswe"})
            ]})
        ]})])
        style.map("Treeview", background=[("selected", COLORS["accent"])],
                  foreground=[("selected", "#FFFFFF")])
        style.configure("Treeview.Heading", background=COLORS["secondary"], foreground=COLORS["muted"],
                        borderwidth=0, relief="flat", padding=(8, 8), font=(font_family, 9, "bold"))
        style.map("Treeview.Heading", background=[("active", COLORS["secondary_hover"])])
        style.configure("Horizontal.TProgressbar", troughcolor=COLORS["input"], background=COLORS["accent"],
                        bordercolor=COLORS["input"], lightcolor=COLORS["accent"], darkcolor=COLORS["accent"])
        style.configure("Card.TSeparator", background=COLORS["border"])
        style.configure("Vertical.TScrollbar", background=COLORS["secondary"], troughcolor=COLORS["card"],
                        bordercolor=COLORS["card"], arrowcolor=COLORS["muted"], borderwidth=0,
                        relief="flat")
        style.map("Vertical.TScrollbar", background=[("active", COLORS["secondary_hover"])])

        self.root.grid_columnconfigure(0, weight=1)
        self.root.grid_rowconfigure(2, weight=3, minsize=370)
        self.root.grid_rowconfigure(3, weight=1, minsize=150)

        header = ttk.Frame(self.root, style="App.TFrame", padding=(24, 18, 24, 10))
        header.grid(row=0, column=0, sticky="ew")
        header.grid_columnconfigure(1, weight=1)
        logo = tk.Label(header, text="Z", bg=COLORS["accent"], fg="#FFFFFF",
                        font=(font_family, 18, "bold"), width=2, height=1)
        logo.grid(row=0, column=0, rowspan=2, padx=(0, 14))
        ttk.Label(header, text="ZapretManager", style="Title.TLabel").grid(row=0, column=1, sticky="w")
        ttk.Label(header, text="Свободная сеть с понятными настройками", style="Subtitle.TLabel").grid(
            row=1, column=1, sticky="w")
        self.lbl_status = ttk.Label(header, text="Проверка состояния…", style="Status.TLabel")
        self.lbl_status.grid(row=0, column=2, sticky="e", padx=(12, 18))
        ttk.Label(header, text="LINUX  ·  v1.0", style="Subtitle.TLabel").grid(row=0, column=3, sticky="e")

        hero = ttk.Frame(self.root, style="Card.TFrame", padding=18)
        hero.grid(row=1, column=0, sticky="ew", padx=24)
        hero.grid_columnconfigure(0, weight=1)
        ttk.Label(hero, text="Обновите сетевые настройки в один клик", style="HeroTitle.TLabel").grid(
            row=0, column=0, sticky="w")
        ttk.Label(hero, text="Hosts, IPSet и состояние защищённого DNS — в одном понятном сценарии.",
                  style="Muted.TLabel").grid(row=1, column=0, sticky="w", pady=(6, 0))
        update_button = ttk.Button(hero, text="Обновить всё", command=self._update_everything,
                                   style="Primary.TButton", width=20)
        update_button.grid(row=0, column=1, rowspan=2, padx=(16, 8))
        network_button = ttk.Button(hero, text="Проверить сеть", command=self._net_diagnostic,
                                    style="Secondary.TButton", width=18)
        network_button.grid(row=0, column=2, rowspan=2)
        self.progressbar = ttk.Progressbar(hero, mode="indeterminate", style="Horizontal.TProgressbar")
        self.progressbar.grid(row=2, column=0, columnspan=3, sticky="ew", pady=(14, 0))

        main = ttk.Frame(self.root, style="App.TFrame")
        main.grid(row=2, column=0, sticky="nsew", padx=24, pady=12)
        main.grid_columnconfigure(0, minsize=225)
        main.grid_columnconfigure(1, weight=1, minsize=390)
        main.grid_columnconfigure(2, minsize=275)
        main.grid_rowconfigure(0, weight=1)

        services_card = ttk.Frame(main, style="Card.TFrame", padding=16)
        services_card.grid(row=0, column=0, sticky="nsew", padx=(0, 10))
        services_card.grid_propagate(False)
        services_card.grid_columnconfigure(0, weight=1)
        services_card.grid_rowconfigure(1, weight=1)
        services_header = ttk.Frame(services_card, style="Card.TFrame")
        services_header.grid(row=0, column=0, columnspan=2, sticky="ew", pady=(0, 10))
        ttk.Label(services_header, text="Сервисы", style="Section.TLabel").pack(anchor="w")
        ttk.Label(services_header, text="Цели для сетевых проверок", style="Muted.TLabel").pack(
            anchor="w", pady=(4, 0))
        services_canvas = tk.Canvas(services_card, width=180, bg=COLORS["card"], highlightthickness=0, bd=0)
        services_canvas.grid(row=1, column=0, sticky="nsew")
        services_scroll = ttk.Scrollbar(services_card, orient="vertical", command=services_canvas.yview,
                                        style="Vertical.TScrollbar")
        services_scroll.grid(row=1, column=1, sticky="ns")
        services_list = ttk.Frame(services_canvas, style="Card.TFrame")
        services_window = services_canvas.create_window((0, 0), window=services_list, anchor="nw")
        services_list.bind(
            "<Configure>",
            lambda _event: services_canvas.configure(scrollregion=services_canvas.bbox("all")),
        )
        services_canvas.bind(
            "<Configure>", lambda event: services_canvas.itemconfigure(services_window, width=event.width))
        services_canvas.configure(yscrollcommand=services_scroll.set)
        self.service_vars = []
        for index, (name, domain, icon) in enumerate(SERVICES):
            var = tk.BooleanVar(value=True)
            self.service_vars.append(var)
            check = ttk.Checkbutton(services_list, text=name, variable=var, style="Card.TCheckbutton")
            check.grid(row=index, column=0, sticky="w")

        selection = ttk.Frame(services_card, style="Card.TFrame")
        selection.grid(row=2, column=0, columnspan=2, sticky="ew", pady=(8, 0))
        selection.grid_columnconfigure(0, weight=1)
        selection.grid_columnconfigure(1, weight=1)
        ttk.Button(selection, text="Все", command=self._select_all_services,
                   style="Ghost.TButton").grid(row=0, column=0, sticky="ew", padx=(0, 4))
        ttk.Button(selection, text="Сбросить", command=self._clear_services,
                   style="Ghost.TButton").grid(row=0, column=1, sticky="ew", padx=(4, 0))

        strategies_card = ttk.Frame(main, style="Card.TFrame", padding=16)
        strategies_card.grid(row=0, column=1, sticky="nsew", padx=(0, 10))
        strategies_card.grid_columnconfigure(0, weight=1)
        strategies_card.grid_rowconfigure(1, weight=1)
        strategies_header = ttk.Frame(strategies_card, style="Card.TFrame")
        strategies_header.grid(row=0, column=0, sticky="ew", pady=(0, 10))
        ttk.Label(strategies_header, text="Стратегии Zapret", style="Section.TLabel").pack(anchor="w")
        ttk.Label(strategies_header, text="Справочник доступных конфигураций", style="Muted.TLabel").pack(
            anchor="w", pady=(4, 0))

        tree_frame = ttk.Frame(strategies_card, style="Card.TFrame")
        tree_frame.grid(row=1, column=0, sticky="nsew")
        tree_frame.grid_columnconfigure(0, weight=1)
        tree_frame.grid_rowconfigure(0, weight=1)
        self.strategy_tree = ttk.Treeview(tree_frame, columns=("name", "category"), show="headings",
                                          selectmode="browse")
        self.strategy_tree.heading("name", text="Стратегия")
        self.strategy_tree.heading("category", text="Категория")
        self.strategy_tree.column("name", width=230, minwidth=150, anchor="w")
        self.strategy_tree.column("category", width=120, minwidth=90, anchor="w")
        self.strategy_tree.grid(row=0, column=0, sticky="nsew")
        tree_scroll = ttk.Scrollbar(tree_frame, orient="vertical", command=self.strategy_tree.yview)
        tree_scroll.grid(row=0, column=1, sticky="ns")
        self.strategy_tree.configure(yscrollcommand=tree_scroll.set)
        for index, (filename, category, description) in enumerate(STRATEGIES_INFO):
            self.strategy_tree.insert("", "end", iid=f"strategy-{index}", values=(filename, category))
        self.strategy_tree.bind("<<TreeviewSelect>>", self._on_strategy_select)
        self.strategy_description = ttk.Label(strategies_card,
                                              text="Выберите стратегию, чтобы увидеть описание.",
                                              style="Muted.TLabel", wraplength=390, justify="left")
        self.strategy_description.grid(row=2, column=0, sticky="ew", pady=(12, 10))
        self.strategy_description.bind(
            "<Configure>", lambda event: self.strategy_description.configure(wraplength=max(180, event.width)))
        ttk.Button(strategies_card, text="Открыть папку Zapret", command=self._show_all_scripts,
                   style="Ghost.TButton").grid(row=3, column=0, sticky="ew")

        actions_card = ttk.Frame(main, style="Card.TFrame", padding=16)
        actions_card.grid(row=0, column=2, sticky="nsew")
        actions_card.grid_columnconfigure(0, weight=1)
        ttk.Label(actions_card, text="Сеть и система", style="Section.TLabel").grid(row=0, column=0, sticky="w")
        ttk.Label(actions_card, text="DNS-OVER-HTTPS", style="Muted.TLabel").grid(
            row=1, column=0, sticky="w", pady=(12, 4))
        self.doh_var = tk.StringVar(value=next(iter(DOH_PROVIDERS)))
        doh_combo = ttk.Combobox(actions_card, textvariable=self.doh_var, state="readonly",
                                 values=list(DOH_PROVIDERS.keys()), style="Card.TCombobox")
        doh_combo.grid(row=2, column=0, sticky="ew")
        ttk.Button(actions_card, text="Настроить DoH", command=self._setup_doh,
                   style="Secondary.TButton").grid(row=3, column=0, sticky="ew", pady=(6, 2))
        ttk.Separator(actions_card, orient="horizontal", style="Card.TSeparator").grid(
            row=4, column=0, sticky="ew", pady=6)
        hosts_actions = ttk.Frame(actions_card, style="Card.TFrame")
        hosts_actions.grid(row=5, column=0, sticky="ew", pady=3)
        hosts_actions.grid_columnconfigure(0, weight=1)
        hosts_actions.grid_columnconfigure(1, weight=1)
        ttk.Button(hosts_actions, text="Обновить hosts", command=self._update_hosts,
                   style="Ghost.TButton").grid(row=0, column=0, sticky="ew", padx=(0, 3))
        ttk.Button(hosts_actions, text="Открыть hosts", command=self._open_hosts,
                   style="Ghost.TButton").grid(row=0, column=1, sticky="ew", padx=(3, 0))
        ttk.Button(actions_card, text="Полная диагностика", command=self._run_diagnostic,
                   style="Secondary.TButton").grid(row=6, column=0, sticky="ew", pady=(3, 4))
        self.auto_start_var = tk.BooleanVar()
        ttk.Checkbutton(actions_card, text="Автозапуск при старте", variable=self.auto_start_var,
                        command=self._toggle_autostart, style="Card.TCheckbutton").grid(
                            row=7, column=0, sticky="w")
        service_actions = ttk.Frame(actions_card, style="Card.TFrame")
        service_actions.grid(row=8, column=0, sticky="ew", pady=(3, 0))
        service_actions.grid_columnconfigure(0, weight=1)
        service_actions.grid_columnconfigure(1, weight=1)
        ttk.Button(service_actions, text="Установить", command=self._install_service,
                   style="Secondary.TButton").grid(row=0, column=0, sticky="ew", padx=(0, 3))
        ttk.Button(service_actions, text="Удалить", command=self._remove_service,
                   style="Danger.TButton").grid(row=0, column=1, sticky="ew", padx=(3, 0))

        log_card = ttk.Frame(self.root, style="Card.TFrame", padding=(16, 10, 16, 14))
        log_card.grid(row=3, column=0, sticky="nsew", padx=24, pady=(0, 24))
        log_card.grid_columnconfigure(0, weight=1)
        log_card.grid_rowconfigure(1, weight=1)
        ttk.Label(log_card, text="Журнал событий", style="Section.TLabel").grid(row=0, column=0, sticky="w")
        ttk.Button(log_card, text="Очистить", command=self._output_clear,
                   style="Ghost.TButton", width=12).grid(row=0, column=1, sticky="e")
        output_frame = ttk.Frame(log_card, style="Card.TFrame")
        output_frame.grid(row=1, column=0, columnspan=2, sticky="nsew", pady=(8, 0))
        output_frame.grid_columnconfigure(0, weight=1)
        output_frame.grid_rowconfigure(0, weight=1)
        self.output = tk.Text(
            output_frame, font=(mono_family, 9), bg=COLORS["input"], fg=COLORS["muted"],
            insertbackground=COLORS["text"], selectbackground=COLORS["accent"],
            selectforeground="#FFFFFF", wrap="word", state="disabled", relief="flat",
            highlightthickness=0, bd=0, padx=12, pady=10, height=6)
        self.output.grid(row=0, column=0, sticky="nsew")
        output_scroll = ttk.Scrollbar(output_frame, orient="vertical", command=self.output.yview,
                                      style="Vertical.TScrollbar")
        output_scroll.grid(row=0, column=1, sticky="ns")
        self.output.configure(yscrollcommand=output_scroll.set)
        self._append_log("ZapretManager готов к работе. Выберите сервисы и нужное действие.\n")

    def _on_strategy_select(self, _event=None):
        selection = self.strategy_tree.selection()
        if not selection:
            return
        index = self.strategy_tree.index(selection[0])
        self.strategy_description.config(text=STRATEGIES_INFO[index][2])

    # --------------------------------------------------------
    # EVENT HANDLERS
    # --------------------------------------------------------

    def _select_all_services(self):
        for var in self.service_vars:
            var.set(True)

    def _clear_services(self):
        for var in self.service_vars:
            var.set(False)

    def _update_everything(self):
        self._append_log("\nОбновление hosts, IPSet и настроек DNS…\n")
        self._start_progress()

        def worker():
            try:
                self._append_log("  → Обновление hosts...\n")
                self._update_hosts_threaded()
                self._append_log("  → Обновление IPSet...\n")
                self._update_ipset_threaded()
                self._append_log("  → Проверка DoH...\n")
                self._check_doh_status()
                self._append_log("  ✓ Обновление завершено!\n")
            except Exception as e:
                self._append_log(f"  ✗ Ошибка: {e}\n")
            finally:
                self._stop_progress()

        threading.Thread(target=worker, daemon=True).start()

    def _update_hosts(self):
        if not messagebox.askyesno("Обновление hosts",
                                    "Будет скачан актуальный файл hosts из репозитория.\n"
                                    "Вам нужно будет вручную скопировать содержимое в /etc/hosts.\n\nПродолжить?"):
            return
        self._update_hosts_threaded()

    def _update_hosts_threaded(self):
        try:
            url = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/hosts"
            with urllib.request.urlopen(url, timeout=10) as resp:
                content = resp.read().decode('utf-8')

            temp_path = f"/tmp/zapret_hosts_{os.getpid()}.txt"
            with open(temp_path, 'w') as f:
                f.write(content)

            self._append_log(f"\n✓ hosts скачан. Откройте:\n  {temp_path}\nИ замените содержимое /etc/hosts\n")

            # Try to open files
            try:
                subprocess.Popen(['xdg-open', temp_path])
                subprocess.Popen(['xdg-open', '/etc'])
            except Exception:
                pass
        except Exception as e:
            self._append_log(f"✗ Не удалось обновить hosts: {e}\n")

    def _update_ipset_threaded(self):
        try:
            url = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/ipset-service.txt"
            ipset_path = os.path.join(self.zapret_dir, "lists", "ipset-all.txt") if self.zapret_dir else None

            if ipset_path:
                os.makedirs(os.path.dirname(ipset_path), exist_ok=True)
                with urllib.request.urlopen(url, timeout=15) as resp:
                    content = resp.read().decode('utf-8')
                with open(ipset_path, 'w') as f:
                    f.write(content)
                self._append_log("  ✓ ipset-all.txt обновлён\n")
            else:
                self._append_log("  ⚠ Файлы zapret не найдены. ipset не обновлён.\n")
        except Exception as e:
            self._append_log(f"  ✗ Ошибка обновления ipset: {e}\n")

    def _setup_doh(self):
        provider_name = self.doh_var.get()
        doh_url = DOH_PROVIDERS.get(provider_name, "")

        if not doh_url:
            return

        self._append_log(f"\n⚙ Настройка DoH: {provider_name}\n")
        self._append_log(f"  DNS URL: {doh_url}\n")

        # Check if systemd-resolved is available
        try:
            result = subprocess.run(['systemctl', 'is-active', 'systemd-resolved'],
                                    capture_output=True, text=True, timeout=5)
            if result.stdout.strip() != 'active':
                self._append_log("  ⚠ systemd-resolved не запущен. Запустите:\n")
                self._output_append(f"    sudo systemctl enable --now systemd-resolved\n\n")
                return
        except Exception:
            pass

        # Show instructions
        conf_path = "/etc/systemd/resolved.conf"
        instructions = f"""\nДля настройки DoH введите:

  sudo nano {conf_path}

Измените строку:

  [Resolve]
  DNS=8.8.8.8 1.1.1.1
  FallbackDNS=
  Domains=~.
  DNS={doh_url}
  FallbackDNS=
  Domains=~.
  DNSSEC=no
  DNSOverTLS=yes

Затем перезапустите:

  sudo systemctl restart systemd-resolved

Или используйте скрипт автоматической настройки ниже:
"""
        self._append_log(instructions)

        # Offer automatic setup
        if messagebox.askyesno("Авто-настройка DoH",
                                f"Запустить автоматическую настройку DoH ({provider_name})?\n"
                                "Потребуется пароль администратора."):
            self._auto_setup_doh(doh_url)

    def _auto_setup_doh(self, doh_url: str):
        try:
            cmd = [
                'pkexec', 'bash', '-c', f'''
echo "[Resolve]" > /tmp/resolved.tmp
echo "DNS={doh_url}" >> /tmp/resolved.tmp
echo "FallbackDNS=" >> /tmp/resolved.tmp
echo "Domains=~." >> /tmp/resolved.tmp
echo "DNSSEC=no" >> /tmp/resolved.tmp
echo "DNSOverTLS=yes" >> /tmp/resolved.tmp
cp /tmp/resolved.tmp /etc/systemd/resolved.conf
systemctl restart systemd-resolved
'''
            ]
            subprocess.run(cmd, check=True, timeout=30)
            self._append_log("\n  ✓ DoH настроен и применён!\n")
        except subprocess.CalledProcessError as e:
            self._append_log(f"\n  ✗ Ошибка: {e}\n")
        except Exception as e:
            self._append_log(f"\n  ✗ Ошибка настройки: {e}\n")

    def _open_hosts(self):
        try:
            subprocess.Popen(['xed', '/etc/hosts'])
        except Exception:
            # Fallback: try common editors
            for editor in ['nano', 'gedit', 'kate', 'mousepad']:
                try:
                    subprocess.Popen(['pkexec', editor, '/etc/hosts'])
                    break
                except Exception:
                    continue
            else:
                messagebox.showerror("Ошибка", "Не удалось открыть редактор.\nВыполните: pkexec nano /etc/hosts")

    def _net_diagnostic(self):
        self._append_log("\n=== СЕТЕВАЯ ДИАГНОСТИКА ===\n")

        # Internet connection
        self._append_log("  Проверка подключения к интернету...\n")
        for host in ["google.com", "discord.com", "youtube.com"]:
            try:
                subprocess.run(['ping', '-c', '1', '-W', '3', host],
                               capture_output=True, timeout=5)
                status = "✓ OK" if subprocess.run(['ping', '-c', '1', '-W', '3', host],
                                                   capture_output=True, timeout=5).returncode == 0 else "✗ FAIL"
                self._append_log(f"    ping {host}: {status}\n")
            except Exception:
                self._append_log(f"    ping {host}: недоступно\n")

        # DNS resolution
        self._append_log("\n  Проверка DNS...\n")
        for host in ["cdn.discordapp.com", "googlevideo.com"]:
            try:
                result = subprocess.run(['resolvectl', 'query', host],
                                        capture_output=True, text=True, timeout=5)
                if result.returncode == 0:
                    ips = result.stdout.strip().split('\n')[-1] if result.stdout.strip() else ""
                    self._append_log(f"    {host}: {ips[:60]}\n")
                else:
                    self._append_log(f"    {host}: DNS не работает\n")
            except Exception:
                self._append_log(f"    {host}: resolvectl недоступен\n")

        # Proxy environment
        proxy_var = os.environ.get('http_proxy') or os.environ.get('HTTP_PROXY')
        if proxy_var:
            self._append_log(f"\n  ⚠ Прокси активен: {proxy_var}\n")
        else:
            self._append_log("\n  ✔ Системный прокси отключён\n")

        # Resolved status
        try:
            result = subprocess.run(['systemctl', 'is-active', 'systemd-resolved'],
                                    capture_output=True, text=True, timeout=5)
            resolved = result.stdout.strip() == 'active'
            self._append_log(f"  systemd-resolved: {'● aktivna' if resolved else '○ nekativna'}\n")
        except Exception:
            self._append_log("  systemd-resolved: неизвестно\n")

        # Systemd-resolved config
        self._check_doh_status()

        self._append_log("\n=== ДИАГНОСТИКА ЗАВЕРШЕНА ===\n")

    def _check_doh_status(self):
        try:
            with open('/etc/systemd/resolved.conf', 'r') as f:
                content = f.read()

            has_dotls = 'DNSOverTLS=yes' in content
            dns_line = next((l.split('=')[1].strip() for l in content.splitlines() if l.startswith('DNS=')), '')

            if has_dotls:
                self._append_log(f"  ℹ DoH активен: {dns_line}\n")
            else:
                self._append_log("  ℹ DoH НЕ настроен. Рекомендуется включить для обхода DPI.\n")
        except FileNotFoundError:
            self._append_log("  ℹ Конфиг resolved.conf не найден. Убедитесь что используется systemd-resolved.\n")
        except Exception as e:
            self._append_log(f"  ℹ Не проверить DoH: {e}\n")

    def _run_diagnostic(self):
        self._append_log("\n=== ПОЛНАЯ ДИАГНОСТИКА ===\n")

        # OS info
        try:
            with open('/etc/os-release') as f:
                distro = dict(line.strip().split('=', 1) for line in f if '=' in line)
                self._append_log(f"  ОС: {distro.get('PRETTY_NAME', 'Unknown')}\n")
        except Exception:
            self._append_log("  ОС: Unknown\n")

        # Kernel
        try:
            kernel = subprocess.run(['uname', '-r'], capture_output=True, text=True, timeout=5)
            self._append_log(f"  Ядро: {kernel.stdout.strip()}\n")
        except Exception:
            pass

        # Network interfaces
        self._append_log("\n  Сетевые интерфейсы:\n")
        try:
            result = subprocess.run(['ip', 'addr'], capture_output=True, text=True, timeout=5)
            for line in result.stdout.splitlines():
                if 'inet ' in line:
                    self._append_log(f"    {line.strip()}\n")
        except Exception:
            pass

        # Firewall
        self._append_log("\n  Брандмауэр:\n")
        for fw in ['ufw', 'firewalld', 'iptables']:
            try:
                r = subprocess.run(['systemctl', 'is-active', fw],
                                   capture_output=True, text=True, timeout=5)
                status = "● aktivna" if r.stdout.strip() == 'active' else "○ nekativna"
                self._append_log(f"    {fw}: {status}\n")
            except Exception:
                pass

        # DNS
        self._append_log("\n  DNS:\n")
        self._check_doh_status()

        # Proxy env vars
        for pvar in ['http_proxy', 'https_proxy', 'FTP_PROXY', 'NO_PROXY',
                      'HTTP_PROXY', 'HTTPS_PROXY', 'ftp_proxy', 'no_proxy']:
            val = os.environ.get(pvar)
            if val:
                self._append_log(f"    {pvar}={val}\n")

        # Local services that might conflict
        self._append_log("\n  Локальные службы:\n")
        for svc in ['dnscrypt-proxy', 'shadowsocks', 'v2ray', 'trojan', 'clash']:
            try:
                r = subprocess.run(['systemctl', 'is-active', svc],
                                   capture_output=True, text=True, timeout=5)
                if r.stdout.strip() == 'active':
                    self._append_log(f"    ⚠ {svc} активна — может конфликтовать\n")
            except Exception:
                pass

        self._append_log("\n=== ДИАГНОСТИКА ЗАВЕРШЕНА ===\n")

    def _toggle_autostart(self):
        enabled = self.auto_start_var.get()
        if enabled:
            self._install_service()
        else:
            self._remove_service()

    def _install_service(self):
        # Create systemd service for proxy/script
        self._append_log("\nУстановка службы автозапуска...\n")

        # Find script path
        script_dir = Path(__file__).parent
        wrapper_script = script_dir / "zapret_wrapper.sh"

        # Generate wrapper script
        wrapper_content = f"""#!/bin/bash
# Zapret Manager Wrapper — Autostart
cd "{script_dir}"
python3 zapret_manager.py &

# Also update hosts after boot
sleep 30
curl -s "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/hosts" \\
     -o /tmp/zapret_hosts_update.txt 2>/dev/null
"""

        wrapper_script.parent.mkdir(parents=True, exist_ok=True)
        with open(wrapper_script, 'w') as f:
            f.write(wrapper_content)
        os.chmod(wrapper_script, 0o755)

        # Create systemd user service
        systemd_dir = Path.home() / ".config/systemd/user"
        systemd_dir.mkdir(parents=True, exist_ok=True)

        service_file = systemd_dir / "zapret-manager.service"
        service_content = f"""[Unit]
Description=ZapretManager AutoStart
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
ExecStart={sys.executable} {wrapper_script}
Restart=always
RestartSec=30

[Install]
WantedBy=default.target
"""
        with open(service_file, 'w') as f:
            f.write(service_content)

        try:
            subprocess.run(['systemctl', '--user', 'daemon-reload'], check=True, timeout=10)
            subprocess.run(['systemctl', '--user', 'enable', 'zapret-manager.service'], check=True, timeout=10)
            subprocess.run(['systemctl', '--user', 'start', 'zapret-manager.service'], check=True, timeout=10)
            self._append_log("  ✓ Служба установлена и запущена!\n")
        except subprocess.CalledProcessError as e:
            self._append_log(f"  ✗ Ошибка: {e}\n")
            self._append_log("  Попробуйте: systemctl --user enable zapret-manager.service\n")

    def _remove_service(self):
        try:
            subprocess.run(['systemctl', '--user', 'stop', 'zapret-manager.service'],
                           capture_output=True, timeout=10)
            subprocess.run(['systemctl', '--user', 'disable', 'zapret-manager.service'],
                           capture_output=True, timeout=10)
            service_file = Path.home() / ".config/systemd/user/zapret-manager.service"
            if service_file.exists():
                service_file.unlink()
            self._append_log("  ✓ Служба удалена\n")
        except Exception as e:
            self._append_log(f"  Служба не найдена или ошибка: {e}\n")

    def _show_all_scripts(self):
        """Открывает папку со всеми скриптами zapret."""
        if self.zapret_dir and os.path.isdir(self.zapret_dir):
            subprocess.Popen(['xdg-open', self.zapret_dir])
        else:
            messagebox.showinfo("Информация",
                                "Файлы Zapret не найдены.\n"
                                "Расположите файлы zapret в той же директории.\n\n"
                                "Репозиторий: https://github.com/flowseal/zapret-discord-youtube")

    # --------------------------------------------------------
    # OUTPUT HELPERS
    # --------------------------------------------------------

    def _append_log(self, text: str):
        self.output.config(state='normal')
        self.output.insert('end', text)
        self.output.see('end')
        self.output.config(state='disabled')

    def _output_append(self, text: str):
        self._append_log(text)

    def _output_clear(self):
        self.output.config(state='normal')
        self.output.delete('1.0', 'end')
        self.output.config(state='disabled')

    def _start_progress(self):
        self.progressbar.start()

    def _stop_progress(self):
        self.progressbar.stop()

    # --------------------------------------------------------
    # PATH FINDING
    # --------------------------------------------------------

    def _find_zapret_dir(self) -> str:
        """Находит директорию с файлами zapret."""
        possible_paths = [
            os.path.join(os.path.dirname(os.path.abspath(__file__)), 'zapret_files'),
            os.path.join(os.getcwd(), 'zapret_files'),
            os.path.expanduser('~/zapret'),
            os.path.expanduser('~/Documents/zapret'),
        ]
        for p in possible_paths:
            if os.path.isdir(p) and any(f.endswith('.bat') for f in os.listdir(p) if os.path.isfile(os.path.join(p, f))):
                return p
        # If we're in the project root
        parent = Path(__file__).resolve().parent
        zapret_check = parent.parent / 'windows' / 'zapret_files'
        if zapret_check.exists():
            return str(zapret_check)
        return ''

    def _load_status(self):
        """Загружает статус служб."""
        try:
            r = subprocess.run(['systemctl', '--user', 'is-active', 'zapret-manager.service'],
                               capture_output=True, text=True, timeout=5)
            active = r.stdout.strip() == 'active'
            if active:
                self.lbl_status.config(text="● Служба активна", foreground='#28a745')
            else:
                self.lbl_status.config(text="○ Служба не активна", foreground='#888')
        except Exception:
            self.lbl_status.config(text="○ Неизвестно", foreground='#888')


# ============================================================
# ENTRY POINT
# ============================================================

def main():
    root = tk.Tk()
    app = ZapretManagerApp(root)
    root.mainloop()


if __name__ == '__main__':
    main()
