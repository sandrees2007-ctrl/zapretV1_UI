#!/bin/bash
# Запуск Zapret V1 UI (Linux) свёрнутым в системный трей.
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PYTHON=/usr/bin/python3
[ -x "$PYTHON" ] || PYTHON=python3
exec "$PYTHON" "$SCRIPT_DIR/zapret_manager.py" --minimized "$@"
