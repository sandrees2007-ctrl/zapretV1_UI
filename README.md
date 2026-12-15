# ZapretManager — GUI для обхода блокировок

Удобный графический интерфейс для управления стратегиями обхода DPI из репозитория
[flowseal/zapret-discord-youtube](https://github.com/flowseal/zapret-discord-youtube).

Создано две версии, разделённых по ОС:

## 📁 Структура проекта

```
zapretV1_UI/
├── src_original/         ← Исходники из GitHub (загружены автоматически)
│
├── windows/              ← Windows-версия (C# WinForms → .exe)
│   ├── ZapretUI/         │   ZapretUI.sln         ← Решение Visual Studio
│   │   ├── Program.cs    │   MainForm.cs/.Designer ← UI исходники
│   │   ├── app.manifest  ← Требует админ права
│   │   └── ZapretUI.csproj
│   ├── zapret_files/     │   Все bat/binary/lua файлы
│   ├── build.sh          ← Сборка
│   └── README.md
│
└── linux/                ← Linux-версия (Python + Tkinter)
    ├── zapret_manager.py ← Основное приложение
    ├── zapret_wrapper.sh ← Скрипт автозапуска systemd
    ├── ZapretManager.desktop ← Запись в системное меню
    └── README.md
```

## 🪟 Windows — что умеет

| Функция | Описание |
|---------|----------|
| **Авто-поиск лучшей стратегии** | Тестирует все 24+ бат-стратегии и показывает рабочую |
| **Выбор сервисов** | YouTube, Discord, Telegram, Steam и др. |
| **Запуск выбранной стратегии** | Клик по стратегии → запуск батника |
| **Установка на автозапуск** | Создаёт службу Windows `zapret` |
| **Автозапуск при включении ПК** | Через Task Scheduler или chkimg |
| **Удаление службы** | Очищает службу WinDivert/zapret |
| **Обновление IPSet** | Скачивает актуальный список IP |
| **Обновление hosts** | Для починки Telegram Web и голосового Discord |
| **Диагностика** | Проверяет BFE, прокси, AdGuard, CheckPoint, конфликты |
| **Очистка кэша Discord** | Удаляет Cache/CodeCache/GPUcache папки |

### Как собрать

```bash
cd zapretV1_UI
./windows/build.sh
# Результат: windows/release/ZapretManager.exe
```

### Как запустить

```
ZapretManager.exe  ← от имени Администратора!
```

## 🐧 Linux — что умеет

| Функция | Описание |
|---------|----------|
| **Выбор сервисов** | Те же чекбоксы для целевых сайтов |
| **DNS-over-HTTPS** | Настройка через systemd-resolved (Google, Cloudflare, Quad9...) |
| **Обновление hosts** | Из репозитория zapret |
| **Автозапуск** | systemd user-служба с обновлением hosts при старте |
| **Диагностика сети** | Проверка подключения, DNS, брандмауэра, локальных служб |
| **Проверка DoH** | Показывает текущую настройку encrypted DNS |

### Как запустить

```bash
cd zapretV1_UI/linux
python3 zapret_manager.py
```

## 🎯 Основная идея

Пользователь открывает программу и видит три главные зоны:

```
┌─────────────────────────────────────────────┐
│ ZAPRET MANAGER        ● zapret — РАБОТАЕТ   │ ← статус
├─────────────┬─────────────┬─────────────────┤
│ Сервисы     │ Стратегии   │ Действия        │
│ [x] YouTube │ ...general  │ 🔍 Авто-тест    │
│ [x] Discord │ ...ALT      │ ▶ Запустить     │
│ [ ] Telegram│ ...FAKE     │ 💾 На автозапуск│
│             │             │ 🗑 Удалить        │
│ [✓] Select  │             │ 📋 Обновить IPSet│
│             │             │ ───               │
├─────────────┴─────────────┴─────────────────┤
│                                             │
│   🔍 АВТОПОИСК ЛУЧШЕЙ СТРАТЕГИИ...          │
│   [████████████░░░░░░░░░░░░] 72%           │
│                                             │
│   [ТЕСТ] general.bat...                     │
│     ✓ general.bat: РАБОТАЕТ                │
│   [ТЕСТ] general (ALT)...                   │
│     ✗ general (ALT): НЕ РАБОТАЕТ           │
│   ...                                       │
│                                             │
│   ======================================    │
│   РЕЗУЛЬТАТЫ:                               │
│   ✓ 5 стратегий работают                  │
│   ★ general.bat                             │
│   ★ general (ALT10)                         │
│   ...                                       │
└─────────────────────────────────────────────┘
```

## ⚙️ Что под капотом

### Windows
- **Технология**: C# .NET 8 WinForms
- **Права**: администратор (app.manifest требует elevation)
- **Взаимодействие**: запускает PowerShell для тестов, `sc.exe` для служб, 
  парсит bat-файлы для сборки аргументов winws2.exe

### Linux
- **Технология**: Python 3 + tkinter (GUI)
- **Без зависимостей**: стандартная библиотека + tkinter
- **Взаимодействие**: subprocess для systemctl, curl, ping, resolvectl
# zapretV1_UI
