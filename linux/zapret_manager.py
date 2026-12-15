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
from tkinter import ttk, messagebox, scrolledtext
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

LOGO = """
╔═══════════════════════════════════════╗
║       ZAPRET MANAGER — LINUX        ║
║     Обход блокировок & настройка    ║
╚═══════════════════════════════════════╝
"""


# ============================================================
# MAIN WINDOW CLASS
# ============================================================

class ZapretManagerApp:
    def __init__(self, root: tk.Tk):
        self.root = root
        self.root.title("ZapretManager — Linux")
        self.root.geometry("1000x680")
        self.root.minsize(850, 580)
        self.root.configure(bg="#f0f2f5")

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
        """Создаёт весь интерфейс приложения."""
        style = ttk.Style()
        style.theme_use('clam')
        style.configure('Title.TLabel', font=('Segoe UI', 18, 'bold'), foreground='#0078d7')
        style.configure('Header.TLabel', font=('Segoe UI', 11, 'bold'), foreground='#333')
        style.configure('Status.TLabel', font=('Segoe UI', 9), foreground='#888')
        style.configure('Green.TButton', background='#28a745', foreground='white')
        style.configure('Blue.TButton', background='#0078d7', foreground='white')
        style.configure('Orange.TButton', background='#fd7e14', foreground='white')
        style.configure('Red.TButton', background='#dc3545', foreground='white')
        style.configure('Card.TFrame', background='white', relief='solid', borderwidth=1)

        # --- Title bar ---
        title_bar = ttk.Frame(self.root, padding=(15, 10))
        title_bar.pack(fill='x')

        ttk.Label(title_bar, text="ZAPRET MANAGER — LINUX", style='Title.TLabel').pack(side='left')
        self.lbl_status = ttk.Label(title_bar, text="Проверка...", style='Status.TLabel')
        self.lbl_status.pack(side='right')

        # --- Main content (grid) ---
        main_pane = ttk.PanedWindow(self.root, orient='vertical')
        main_pane.pack(fill='both', expand=True, padx=10, pady=5)

        # Top section (services + strategies + tools)
        top_frame = ttk.Frame(main_pane)
        main_pane.add(top_frame, weight=2)

        # Grid layout for top
        top_frame.columnconfigure(0, minsize=220)
        top_frame.columnconfigure(1, minsize=380, weight=1)
        top_frame.columnconfigure(2, minsize=280)
        top_frame.rowconfigure(0, weight=1)

        # --- Left: Services + Settings ---
        left_card = ttk.LabelFrame(top_frame, text="  🔓 Разблокировать сервисы  ", padding=10)
        left_card.grid(row=0, column=0, sticky='nsew', padx=(0, 5), pady=5)

        self.service_vars = []
        for i, (_, domain, icon) in enumerate(SERVICES):
            var = tk.BooleanVar(value=True)
            self.service_vars.append(var)
            chk = ttk.Checkbutton(left_card, text=f"{icon}  {domain}", variable=var)
            chk.pack(anchor='w', pady=1)
            chk.config(style='Flat.TCheckbutton')

        self.style = style

        btn_frame = ttk.Frame(left_card)
        btn_frame.pack(fill='x', pady=(10, 0))
        ttk.Button(btn_frame, text="Выбрать все", command=self._select_all_services).pack(side='left', fill='x', expand=True, padx=(0, 3))
        ttk.Button(btn_frame, text="Очистить", command=self._clear_services).pack(side='left', fill='x', expand=True)

        # DOH Provider selector
        ttk.Separator(left_card, orient='horizontal').pack(fill='x', pady=8)
        ttk.Label(left_card, text="DNS-over-HTTPS:", font=('Segoe UI', 10, 'bold')).pack(anchor='w')
        self.doh_var = tk.StringVar(value=list(DOH_PROVIDERS.values())[0])
        doh_combo = ttk.Combobox(left_card, textvariable=self.doh_var, state='readonly', width=28, font=('Segoe UI', 8))
        doh_combo['values'] = list(DOH_PROVIDERS.keys())
        doh_combo.pack(fill='x', pady=5)
        ttk.Button(left_card, text="Настроить DoH", command=self._setup_doh).pack(fill='x', pady=2)

        # --- Center: Strategy Info ---
        center_card = ttk.LabelFrame(top_frame, text="  📋 Стратегии Zapret  ", padding=10)
        center_card.grid(row=0, column=1, sticky='nsew', padx=5, pady=5)

        # Treeview for strategies
        strategy_tree = ttk.Treeview(center_card, columns=('category', 'description'), show='tree headings', height=10)
        strategy_tree.heading('#0', text='Стратегия')
        strategy_tree.heading('category', text='Категория')
        strategy_tree.heading('description', text='Описание')
        strategy_tree.column('#0', width=200)
        strategy_tree.column('category', width=100)
        strategy_tree.column('description', width=150)
        strategy_tree.pack(fill='both', expand=True)

        categories = {}
        for filename, cat, desc in STRATEGIES_INFO:
            if cat not in categories:
                categories[cat] = strategy_tree.insert('', 'end', text=cat, open=True)
            strategy_tree.insert(categories[cat], 'end', text=filename, values=(cat, desc))

        ttk.Separator(center_card, orient='horizontal').pack(fill='x', pady=5)
        info_btn = ttk.Button(center_card, text="Просмотреть все bat-файлы", command=self._show_all_scripts)
        info_btn.pack(fill='x', pady=2)

        # --- Right: Tools & Actions ---
        right_card = ttk.LabelFrame(top_frame, text="  ⚡ Действия  ", padding=10)
        right_card.grid(row=0, column=2, sticky='nsew', padx=(5, 0), pady=5)

        # Big action button area
        auto_btn = ttk.Button(right_card, text="🔄 Обновить всё\nIPSet + Hosts + Настройки",
                              command=self._update_everything, style='Green.TButton')
        auto_btn.pack(fill='x', pady=(0, 8))

        ttk.Separator(right_card, orient='horizontal').pack(fill='x', pady=5)

        ttk.Label(right_card, text="HOSTS & DNS", font=('Segoe UI', 9, 'bold')).pack(anchor='w')
        ttk.Button(right_card, text="Обновить hosts", command=self._update_hosts).pack(fill='x', pady=3)
        ttk.Button(right_card, text="Настроить DoH", command=self._setup_doh).pack(fill='x', pady=3)
        ttk.Button(right_card, text="Открыть /etc/hosts", command=self._open_hosts).pack(fill='x', pady=3)

        ttk.Separator(right_card, orient='horizontal').pack(fill='x', pady=5)
        ttk.Label(right_card, text="SYSTEM", font=('Segoe UI', 9, 'bold')).pack(anchor='w')
        ttk.Button(right_card, text="Проверить сеть", command=self._net_diagnostic).pack(fill='x', pady=3)
        ttk.Button(right_card, text="Диагностика", command=self._run_diagnostic).pack(fill='x', pady=3)

        ttk.Separator(right_card, orient='horizontal').pack(fill='x', pady=5)
        ttk.Label(right_card, text="AUTO-START", font=('Segoe UI', 9, 'bold')).pack(anchor='w')

        self.auto_start_var = tk.BooleanVar()
        ttk.Checkbutton(right_card, text="Автозапуск при старте",
                        variable=self.auto_start_var, command=self._toggle_autostart).pack(anchor='w', pady=5)
        ttk.Button(right_card, text="Установить службу", command=self._install_service).pack(fill='x', pady=3)
        ttk.Button(right_card, text="Удалить службу", command=self._remove_service, style='Red.TButton').pack(fill='x', pady=3)

        # --- Bottom: Output Log ---
        bottom_pane = ttk.Frame(main_pane)
        main_pane.add(bottom_pane, weight=1)

        # Progress bar
        self.progressbar = ttk.Progressbar(bottom_pane, mode='indeterminate')

        # Scrolled text output
        txt_frame = ttk.Frame(bottom_pane)
        txt_frame.pack(fill='both', expand=True, padx=5, pady=5)

        self.output = scrolledtext.ScrolledText(txt_frame, font=('Consolas', 9),
                                                 bg='#1e1e2e', fg='#a6e3a1',
                                                 wrap='word', state='disabled',
                                                 highlightthickness=0)
        self.output.pack(fill='both', expand=True, side='left')

        btn_clear = ttk.Button(txt_frame, text="Очистить", command=lambda: self._output_clear())
        btn_clear.pack(side='right', fill='y', padx=3, pady=5)

        # Style tweaks for treeview
        s = style
        s.configure('Treeview', rowheight=22, font=('Segoe UI', 9))
        s.configure('Treeview.Heading', font=('Segoe UI', 9, 'bold'))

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
        self._append_log("\n🔄 ОБНОВЛЕНИЕ ВСЕГО...\n")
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
