#!/bin/bash
# ZapretManager — Сборка Windows-версии (C# WinForms)
# Запускать из корня проекта zapretV1_UI

set -e

echo "============================================"
echo "  ZapretManager Builder"
echo "============================================"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ZAPRET_DIR="$SCRIPT_DIR/windows/zapret_files"
APP_DIR="$SCRIPT_DIR/windows/ZapretUI"

# Step 1: Copy source files
echo "[1/4] Копирование исходных файлов zapret..."
if [ ! -d "$SCRIPT_DIR/src_original" ]; then
    echo "  ⚠ Папка src_original не найдена."
    echo "  Склонируйте репозиторий в: $SCRIPT_DIR/src_original/"
    git clone https://github.com/flowseal/zapret-discord-youtube.git "$SCRIPT_DIR/src_original" 2>/dev/null || true
fi

if [ -d "$SCRIPT_DIR/src_original" ]; then
    # Clean destination
    rm -rf "$ZAPRET_DIR"/*
    mkdir -p "$ZAPRET_DIR/bin" "$ZAPRET_DIR/lua" "$ZAPRET_DIR/lists" "$ZAPRET_DIR/utils" "$ZAPRET_DIR/.service"

    # Copy core directories
    cp -r "$SCRIPT_DIR/src_original/bin"/* "$ZAPRET_DIR/bin/" 2>/dev/null
    cp -r "$SCRIPT_DIR/src_original/lua"/* "$ZAPRET_DIR/lua/" 2>/dev/null
    cp -r "$SCRIPT_DIR/src_original/lists"/* "$ZAPRET_DIR/lists/" 2>/dev/null
    cp -r "$SCRIPT_DIR/src_original/utils"/* "$ZAPRET_DIR/utils/" 2>/dev/null
    cp -r "$SCRIPT_DIR/src_original/.service"/* "$ZAPRET_DIR/.service/" 2>/dev/null

    # Copy strategy bat files
    python3 -c "
import os, shutil
src = '$SCRIPT_DIR/src_original'
dst = '$ZAPRET_DIR'
for f in os.listdir(src):
    if f.endswith('.bat') and f != 'service.bat':
        shutil.copy2(os.path.join(src, f), dst)
"
    echo "  ✓ Скопировано $(ls "$ZAPRET_DIR"/*.bat 2>/dev/null | wc -l) стратегий"
else
    echo "  ⚠ Исходники не найдены"
fi

# Step 2: Install .NET SDK (check)
echo "[2/4] Проверка .NET SDK..."
if dotnet --version &>/dev/null; then
    echo "  ✓ .NET SDK установлен: $(dotnet --version)"
else
    echo "  ✗ .NET SDK не найден. Установите:"
    echo "    Ubuntu/Debian: sudo apt install dotnet-sdk-8.0"
    echo "    Or: https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
fi

# Step 3: Build
echo "[3/4] Компиляция..."
cd "$APP_DIR"
dotnet build -c Release -o "$SCRIPT_DIR/windows/release" 2>&1 | tail -5

if [ $? -eq 0 ]; then
    echo "  ✓ Сборка завершена!"
else
    echo "  ✗ Ошибка сборки"
    exit 1
fi

# Step 4: Summary
echo "[4/4] Результат:"
echo "  Приложение: $SCRIPT_DIR/windows/release/ZapretManager.exe"
echo "  Источники:  $APP_DIR/*.cs"
echo "  Батники:   $ZAPRET_DIR/"
echo ""
echo "============================================"
echo "  Для запуска на Windows:"
echo "  Скопируйте папку release в Windows,"
echo "  запустите ZapretManager.exe от имени администратора"
echo "============================================"
