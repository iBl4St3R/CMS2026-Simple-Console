#!/usr/bin/env bash
# Agent Bridge (Simple Console 1.4.0+): rozmowa agenta z działającą grą przez 127.0.0.1.
# Użycie (Git Bash):
#   bash Scripts/game.sh status                 # czy gra odpowiada (scena, czas gry, REPL)
#   bash Scripts/game.sh cmd "addmoney 5000"    # komenda konsoli (kilka linii = kilka komend)
#   bash Scripts/game.sh eval Scripts/probe.cs  # skrypt REPL z pliku
#   bash Scripts/game.sh evals 'Print(Time.timeScale.ToString());'   # skrypt REPL z argumentu
#   bash Scripts/game.sh log [since]            # log konsoli od kursora (domyślnie ostatnie 50 linii)
# Brak tokenu albo brak odpowiedzi = Agent Bridge wyłączony: poproś użytkownika o 'agent_bridge on' + 'agent_bridge confirm'.
set -euo pipefail

GAME="${GAME_DIR:-C:/Program Files (x86)/Steam/steamapps/common/Car Mechanic Simulator 2026 Demo}"
TOKEN_FILE="$GAME/Mods/CMS2026SimpleConsole/agent_token.txt"
PORT="${AGENT_BRIDGE_PORT:-7891}"
URL="http://127.0.0.1:$PORT"

if [ ! -f "$TOKEN_FILE" ]; then
  echo '{"ok":false,"error":"Agent Bridge is off (no agent_token.txt). Ask the user to run: agent_bridge on, then agent_bridge confirm."}'
  exit 2
fi
TOKEN="$(tr -d '\r\n' < "$TOKEN_FILE")"
C=(curl -s --max-time 40 -H "X-Agent-Token: $TOKEN")

case "${1:-status}" in
  status) "${C[@]}" "$URL/status" ;;
  cmd)    "${C[@]}" --data-binary "${2:?command}" "$URL/command" ;;
  eval)   "${C[@]}" --data-binary @"${2:?file.cs}" "$URL/eval" ;;
  evals)  "${C[@]}" --data-binary "${2:?code}" "$URL/eval" ;;
  log)    "${C[@]}" "$URL/log?since=${2:--50}" ;;
  *) echo "usage: game.sh status|cmd <line>|eval <file.cs>|evals <code>|log [since]"; exit 1 ;;
esac
echo
