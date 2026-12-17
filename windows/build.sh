#!/bin/bash

set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
SOURCE_DIR="$ROOT_DIR/src_original"
ZAPRET_DIR="$SCRIPT_DIR/zapret_files"
APP_DIR="$SCRIPT_DIR/ZapretUI"
RELEASE_DIR="$SCRIPT_DIR/release"

echo "ZapretManager — сборка Windows-версии"

if [ ! -d "$SOURCE_DIR" ]; then
    echo "[1/4] Загрузка исходников Zapret..."
    git clone https://github.com/flowseal/zapret-discord-youtube.git "$SOURCE_DIR"
else
    echo "[1/4] Исходники Zapret найдены."
fi

mkdir -p "$ZAPRET_DIR/bin" "$ZAPRET_DIR/lua" "$ZAPRET_DIR/lists" "$ZAPRET_DIR/utils" "$ZAPRET_DIR/.service"
cp -r "$SOURCE_DIR/bin"/* "$ZAPRET_DIR/bin/" 2>/dev/null || true
cp -r "$SOURCE_DIR/lua"/* "$ZAPRET_DIR/lua/" 2>/dev/null || true
cp -r "$SOURCE_DIR/lists"/* "$ZAPRET_DIR/lists/" 2>/dev/null || true
cp -r "$SOURCE_DIR/utils"/* "$ZAPRET_DIR/utils/" 2>/dev/null || true
cp -r "$SOURCE_DIR/.service"/* "$ZAPRET_DIR/.service/" 2>/dev/null || true

python3 - "$SOURCE_DIR" "$ZAPRET_DIR" <<'PY'
import shutil
import sys
from pathlib import Path

source = Path(sys.argv[1])
destination = Path(sys.argv[2])
for path in source.glob('*.bat'):
    # service.bat is required by the strategy bats (status, game filter, youtube WS, user lists)
    shutil.copy2(path, destination / path.name)
PY

echo "[2/4] Проверка .NET SDK..."
if ! dotnet --version &>/dev/null; then
    echo "Не найден .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
fi

echo "[3/4] Компиляция..."
dotnet build "$APP_DIR/ZapretUI.csproj" -c Release -o "$RELEASE_DIR" -p:EnableWindowsTargeting=true

echo "[4/4] Готово: $RELEASE_DIR/ZapretManager.exe"
