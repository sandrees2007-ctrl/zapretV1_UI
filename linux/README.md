# Zapret V1 UI — Linux

Приложение на Python / Tkinter с интерфейсом Zapret V1 UI (чёрно-фиолетовая тема,
боковая навигация, страницы «Главная», «Пресеты и хосты», «Игры и YouTube»,
«Диагностика и логи», «Настройки», переключатель «Простой вид / Эксперт»).

## Возможности

- выбор сервисов (карточки), проверка отклика и быстрые пресеты;
- запуск/остановка выбранной стратегии через Linux-движок `nfqws` и `nftables`
  (Windows-компоненты `winws2.exe` и WinDivert на Linux не используются);
- автоподбор стратегии перебором `general*.bat` с проверкой выбранных сервисов;
- сторож соединения (проверка каждые 15 минут и автоподбор при обрыве);
- Game Filter (режимы и диапазоны портов TCP/UDP), YouTube WS (4 режима);
- IPSet (режимы «Загружен / Выкл / Любой IP», обновление списка), обновление hosts
  (с возможностью записать в `/etc/hosts` через `pkexec`), пользовательские списки;
- замена активных фейков (`ACTIVE_DISCORD_UDP.bin`, `ACTIVE_GAME_UDP.bin`);
- диагностика (root, файлы Zapret и `nfqws`, `systemd-resolved`, прокси, `nftables`,
  DoH, конфликтующие службы, VPN, пути, списки), проверка сети и обновлений;
- настройка DoH через `systemd-resolved`;
- автозапуск при входе в систему (файл `~/.config/autostart/zapret-v1-ui.desktop`,
  запуск свёрнутым в трей);
- системная служба `zapret-v1-ui.service` (установка/остановка/удаление через `pkexec`);
- **сворачивание в системный трей при закрытии окна**: приложение продолжает
  работать, а в меню значка в трее есть пункт **«Открыть Zapret V1 UI»** (клик по
  значку также открывает окно) и пункт «Выход».

## Требования

- Python 3.8+;
- Tkinter (в Debian/Ubuntu — `python3-tk`, в Arch — `tk`);
- для системного трея: GTK3 и AppIndicator (`python3-gi`,
  `gir1.2-ayatanaappindicator3-0.1` или `gir1.2-appindicator3-0.1`);
- для обхода на Linux: Linux-сборка zapret с утилитой `nfqws`, `nftables` и права
  root (запрашиваются через `pkexec`);
- `systemd` для настроек `systemd-resolved` и службы.

Установка Tkinter и зависимостей трея:

```bash
# Debian / Ubuntu
sudo apt install python3-tk python3-gi gir1.2-ayatanaappindicator3-0.1

# Arch Linux
sudo pacman -S tk libayatana-appindicator
```

## Запуск

Из корня репозитория:

```bash
python3 linux/zapret_manager.py
```

Запуск сразу свёрнутым в трей:

```bash
python3 linux/zapret_manager.py --minimized
```

Также можно использовать ярлык `ZapretManager.desktop`.

## Файлы

- `zapret_manager.py` — интерфейс и логика приложения;
- `zapret_core.py` — работа со стратегиями, списками, IPSet, hosts, фейками, службой;
- `zapret_runner.py` — запуск `nfqws` и правил `nftables` от root;
- `zapret_tray.py` — значок и меню в системном трее (StatusNotifierItem / AppIndicator);
- `zapret_icon.png` — иконка приложения и трея.
