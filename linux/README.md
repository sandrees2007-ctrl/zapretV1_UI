# ZapretManager — Linux Edition

GUI-приложение для управления настройками обхода блокировок на Linux.

## Возможности

- 🔓 **Выбор сервисов** — отметьте что нужно разблокировать (YouTube, Discord, Telegram и др.)
- 🌐 **DNS-over-HTTPS** — автонастройка DoH через systemd-resolved
  - Google DNS, Cloudflare DNS, Quad9, AdGuard DNS
- 📄 **Обновление hosts** — актуальный файл из репозитория zapret
- 🔄 **Автозапуск** — служба systemd для автоматического обновления при старте
- 🛠 **Диагностика сети** — проверка подключения, DNS, прокси, брандмауэра
- 💾 **Системный прокси** — управление переменными окружения

## Требования

- Python 3.8+
- systemd (Ubuntu 18.04+, Debian 10+, Arch, Fedora и др.)
- root права для настройки DoH

## Установка

```bash
# Скачайте файлы в папку
mkdir -p ~/zapretV1_UI/linux
cp zapret_manager.py zapret_wrapper.sh ZapretManager.desktop ~/zapretV1_UI/linux/

# Сделайте скрипт исполняемым
chmod +x ~/zapretV1_UI/linux/zapret_wrapper.sh

# Добавьте в меню приложений (опционально)
cp ZapretManager.desktop ~/.local/share/applications/
```

## Запуск

```bash
cd ~/Projects/zapretV1_UI/linux
python3 zapret_manager.py
```

или из меню приложений: `ZapretManager`

## Автозапуск

В приложении включите галочку «Автозапуск при старте» — будет создана
user-служба systemd:

```bash
systemctl --user enable --now zapret-manager.service
```

Настройте DoH одним кликом — выберите провайдер и нажмите «Настроить DoH».

## Структура файлов

```
linux/
├── zapret_manager.py    ← основное приложение
├── zapret_wrapper.sh    ← скрипт автозапуска
├── ZapretManager.desktop ← запись в системное меню
└── README.md            ← этот файл
```

## Сравнение с Windows-версией

| Функция | Windows | Linux |
|---------|---------|-------|
| Авто-тест стратегий | ✓ | ✗ (winws2 только для Windows) |
| Бат-стратегии | ✓ (24 шт) | Информация |
| Установка службы | sc.exe | systemctl |
| Автозапуск при включении | ✓ | ✓ |
| Обход DPI | winws2 + WinDivert | DNS-over-HTTPS |
| Обновление hosts | ✓ | ✓ |
| Обновление IPSet | ✓ | ✓ |
| Настройка DoH | ✗ | ✓ |
| Диагностика сети | ✓ | ✓ |

## Примечание

Здесь не используется winws2.exe / WinDivert (только для Windows).
Для обхода DPI на Linux рекомендуем включить DNS-over-HTTPS в браузере
и/или настроить system-wide DNS через systemd-resolved.
