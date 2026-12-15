#!/bin/bash
# Zapret Manager Wrapper — Autostart
cd "/home/hantox/Projects/zapretV1_UI/linux"
python3 zapret_manager.py &

# Also update hosts after boot
sleep 30
curl -s "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/hosts" \
     -o /tmp/zapret_hosts_update.txt 2>/dev/null
