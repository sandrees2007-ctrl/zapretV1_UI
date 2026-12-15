# ZapretManager — Windows Edition

GUI-приложение для удобного управления стратегиями обхода блокировок Zapret.

## Возможности

- 🔍 **Авто-поиск лучшей стратегии** — тестирует все стратегии и показывает рабочую
- 🔓 **Выбор сервисов** — отметьте что нужно разблокировать (YouTube, Discord и др.)
- 💾 **Установка на автозапуск** — стратегия запускается при старте Windows
- 🛠 **Диагностика** — проверка конфликтов, кэша Discord, прокси и др.
- 📋 **Обновление списков** — IPSet, hosts из репозитория

## Требования

- Windows 10/11
- .NET 8.0 Runtime (или SDK для сборки)
- Права администратора

## Быстрый старт

```bash
# Собрать приложение
cd zapretV1_UI
./windows/build.sh

# Запустить (от имени администратора!)
# Запустите ZapretManager.exe как администратор
```

## Для разработчиков

```bash
cd windows/ZapretUI
dotnet build -c Release
dotnet run
```

## Структура

```
zapret_files/     ← исходные файлы zapret (bat, bin, lua, lists)
ZapretUI/         ← исходники C# WinForms
ZapretManager.sln ← решение Visual Studio
build.sh          ← скрипт сборки
```
