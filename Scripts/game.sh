#!/usr/bin/env bash
# Agent Bridge (Simple Console 1.4.0+, większość komend od 1.5.0): rozmowa agenta z działającą grą przez 127.0.0.1.
# Instrukcja: Docs/AgentBridge_ForAgents.md. Użycie (Git Bash), [k=v] = parametry zapytania:
#   game.sh status                              # stan gry, wersja Bridge, endpointy, sesja, mody z datą DLL
#   game.sh cmd "addmoney 5000"                 # komenda konsoli (kilka linii = kilka komend)
#   game.sh eval plik.cs [k=v ...] [--out DIR] [--timeout S]   # skrypt REPL; k=v trafia do Args w skrypcie
#   game.sh evals '<kod>' [k=v ...]             # skrypt REPL z argumentu
#   game.sh log [since]                         # log konsoli od kursora (domyślnie ostatnie 50 linii)
#   game.sh mlog [since] [grep] [mod]           # log MelonLoadera (wszystkie mody) od kursora
#   game.sh shot [plik] [k=v ...]               # zrzut ekranu (scale=0.5, x= y= w= h=, name=/text=/path= wycinek elementu UI, hideUi=1, rt=<RenderTexture>)
#   game.sh ui panels|tree|find|click|type|key [k=v ...] [-- treść]   # UI Toolkit (panel= name= text= class= path= depth= key= ...)
#   game.sh ui scroll <selektor|x= y=> [dy=3] [dx=0] [steps=1]   # kółko myszy nad elementem (dy dodatnie = w dół); moved=0 = nic się nie przewinęło
#   game.sh ui scroll to <selektor>             # przewijaj, aż element będzie widoczny
#   game.sh wait k=v ... [-- '<wyrażenie C#>']  # czekanie: scene= inGame=1 log= melon= frames= seconds= gameTime=HH:MM gameDay=N timeout=S
#   game.sh tests | test [mod] [name]           # testy zarejestrowane przez mody (ConsoleAPI.RegisterTest)
#   game.sh cam save|restore|delete <nazwa> | cam list   # ujęcie gracza (pozycja + pochylenie i obrót kamery), plik agent_cams.txt
#   game.sh ugui find [text=… contains=1 name=…] | ugui click text=…|name=…|x= y= [nth= button=right double=1]   # UGUI (menu gry, okna gry)
#   game.sh quit [save]                         # (zapis gry i) zamknięcie gry; odpowiedź przed wyjściem
#   game.sh launch                              # start gry przez Steam (steam://rungameid)
#   game.sh waitgame [S]                        # czekaj, aż Bridge odpowie (po starcie gry), domyślnie 240 s
#   game.sh load <slot|nazwa>                  # z ekranu tytułowego / menu wczytaj profil (slot od 0 jak w Singleplayer), czeka na ready
#   game.sh restart [save] [--build "<komenda>"] [--load N]   # quit, koniec procesu, (budowanie), launch, waitgame, (load)
# Flagi globalne (na początku): --text (czytelny wynik zamiast JSON), --lines (samo output po linii).
# Kod wyjścia: 0 ok, 1 ok:false, 2 Bridge wyłączony / gra nie odpowiada.
set -uo pipefail

GAME="${GAME_DIR:-C:/Program Files (x86)/Steam/steamapps/common/Car Mechanic Simulator 2026 Demo}"
TOKEN_FILE="$GAME/Mods/CMS2026SimpleConsole/agent_token.txt"
PORT="${AGENT_BRIDGE_PORT:-7891}"
URL="http://127.0.0.1:$PORT"
APPID="${STEAM_APPID:-4307740}"
EXE_NAME="Car Mechanic Simulator 2027 Demo.exe"

MODE=json
while [ $# -gt 0 ]; do
  case "$1" in
    --text) MODE=text; shift ;;
    --lines) MODE=lines; shift ;;
    *) break ;;
  esac
done

winpath() { if command -v cygpath >/dev/null 2>&1; then cygpath -m -a "$1"; else printf '%s' "$1"; fi; }

# Wynik: JSON / tekst; kod wyjścia 1 przy ok:false
emit() {
  local resp="$1"
  if [ -z "$resp" ]; then echo '{"ok":false,"error":"No response from the game (not running, loading, or Bridge off)."}'; return 2; fi
  case "$MODE" in
    json) printf '%s\n' "$resp" ;;
    *)
      if command -v node >/dev/null 2>&1; then
        printf '%s' "$resp" | MODE="$MODE" node -e '
          let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{let j;try{j=JSON.parse(s)}catch(e){console.log(s);return}
          const lines=process.env.MODE==="lines";
          for(const l of j.output||[])console.log(l);
          for(const l of j.lines||[])console.log(l);
          if(lines)return;
          for(const l of j.errors||[])console.log("ERROR: "+l);
          for(const l of j.exceptions||[])console.log("EXCEPTION: "+l);
          for(const l of j.melon||[])console.log("MELON: "+l);
          const skip=new Set(["output","errors","exceptions","melon","lines"]);
          for(const k of Object.keys(j))if(!skip.has(k))console.log(k+": "+(typeof j[k]==="object"?JSON.stringify(j[k]):j[k]));});'
      else printf '%s\n' "$resp"; fi ;;
  esac
  case "$resp" in '{"ok":false'*) return 1 ;; esac
  return 0
}

need_token() {
  if [ ! -f "$TOKEN_FILE" ]; then
    echo '{"ok":false,"error":"Agent Bridge is off (no agent_token.txt). Ask the user to run: agent_bridge on, then agent_bridge confirm."}'
    exit 2
  fi
  TOKEN="$(tr -d '\r\n' < "$TOKEN_FILE")"
}

# req METODA ŚCIEŻKA MAX_S [curl args...]; zbiera k=v z QARGS
req() {
  local method="$1" path="$2" maxs="$3"; shift 3
  local qa=()
  for kv in "${QARGS[@]+"${QARGS[@]}"}"; do qa+=(--url-query "$kv"); done
  curl -s --max-time "$maxs" -X "$method" -H "X-Agent-Token: $TOKEN" "${qa[@]+"${qa[@]}"}" "$@" "$URL$path"
}

# Rozdziela argumenty: k=v → QARGS, "-- reszta" → BODY, --out/--timeout → parametry specjalne
QARGS=(); BODY=""; POS=(); OUT=""; TMO=""; BUILD=""; LOAD=""
split_args() {
  while [ $# -gt 0 ]; do
    case "$1" in
      --) shift; BODY="$*"; break ;;
      --out) OUT="$(winpath "$2")"; shift 2 ;;
      --timeout) TMO="$2"; shift 2 ;;
      --build) BUILD="$2"; shift 2 ;;
      --load) LOAD="$2"; shift 2 ;;
      *=*) QARGS+=("$1"); shift ;;
      *) POS+=("$1"); shift ;;
    esac
  done
}

game_running() { tasklist //FI "IMAGENAME eq $EXE_NAME" 2>/dev/null | grep -qi "Car Mechanic"; }

wait_game() {
  local limit="${1:-240}" t=0
  while [ "$t" -lt "$limit" ]; do
    if [ -f "$TOKEN_FILE" ]; then
      TOKEN="$(tr -d '\r\n' < "$TOKEN_FILE")"
      local r; r="$(curl -s --max-time 5 -H "X-Agent-Token: $TOKEN" "$URL/status")"
      case "$r" in '{"ok":true'*) emit "$r"; return $? ;; esac
    fi
    sleep 3; t=$((t + 3))
  done
  echo "{\"ok\":false,\"error\":\"Game/Bridge did not answer in $limit s. Is agent_bridge_off_on_exit = false (Bridge starts by itself)?\"}"
  return 2
}

launch_game() {
  if game_running; then echo '{"ok":false,"error":"Game is already running."}'; return 1; fi
  cmd.exe //c start "" "steam://rungameid/$APPID" >/dev/null 2>&1
  echo "{\"ok\":true,\"launched\":\"steam://rungameid/$APPID\"}"
}

CMD="${1:-status}"; [ $# -gt 0 ] && shift
case "$CMD" in
  launch)   launch_game; exit $? ;;
  waitgame) wait_game "${1:-240}"; exit $? ;;
  restart)
    split_args "$@"
    if game_running; then
      need_token
      save=0; [ "${POS[0]:-}" = "save" ] && save=1
      QARGS=("save=$save"); resp="$(req POST /quit 40)"
      # Nieudany zapis: gra zostaje otwarta, nic nie ginie
      case "$resp" in *'"quitting":false'*) emit "$resp"; exit 1 ;; esac
      for i in $(seq 1 60); do game_running || break; sleep 2; done
      if game_running; then echo '{"ok":false,"error":"Game did not exit in 120 s."}'; exit 1; fi
    fi
    if [ -n "$BUILD" ]; then echo "[restart] build: $BUILD"; bash -c "$BUILD" || { echo '{"ok":false,"error":"Build failed, game not started."}'; exit 1; }; fi
    launch_game >/dev/null; wait_game 300 >/dev/null || { echo "{\"ok\":false,\"error\":\"Game did not come up.\"}"; exit 2; }
    if [ -n "$LOAD" ]; then need_token; QARGS=("slot=$LOAD"); emit "$(req POST /load 140 --data-binary "")"; exit $?; fi
    need_token; emit "$(req GET /status 10)"; exit $? ;;
esac

need_token
case "$CMD" in
  status) emit "$(req GET /status 10)" ;;
  cmd)    emit "$(req POST /command 40 --data-binary "${1:?command}")" ;;
  eval|evals)
    src="${1:?file.cs or code}"; shift
    split_args "$@"
    [ -n "$OUT" ] && QARGS+=("_out=$OUT")
    [ -n "$TMO" ] && QARGS+=("_timeout=$TMO")
    maxs=$(( ${TMO:-30} + 15 ))
    if [ "$CMD" = "eval" ]; then emit "$(req POST /eval "$maxs" --data-binary @"$(winpath "$src")")"
    else emit "$(req POST /eval "$maxs" --data-binary "$src")"; fi ;;
  log)    emit "$(req GET "/log?since=${1:--50}" 10)" ;;
  mlog)
    QARGS=("since=${1:--50}"); [ -n "${2:-}" ] && QARGS+=("grep=$2"); [ -n "${3:-}" ] && QARGS+=("mod=$3")
    emit "$(req GET /melonlog 10)" ;;
  shot)
    split_args "$@"
    [ -n "${POS[0]:-}" ] && QARGS+=("file=$(winpath "${POS[0]}")")
    [ -n "$OUT" ] && QARGS+=("out=$OUT")
    emit "$(req GET /screenshot 45)" ;;
  ui)
    sub="${1:?panels|tree|find|click|scroll|type|key}"; shift
    split_args "$@"
    [ "$sub" = "scroll" ] && [ "${POS[0]:-}" = "to" ] && QARGS+=("to=1")
    case "$sub" in
      panels|tree|find) emit "$(req GET "/ui/$sub" 40)" ;;
      click|scroll|type|key) emit "$(req POST "/ui/$sub" 40 --data-binary "$BODY")" ;;
      *) echo "usage: game.sh ui panels|tree|find|click|scroll [to]|type|key [k=v ...] [-- body]"; exit 1 ;;
    esac ;;
  wait)
    split_args "$@"
    t=30; for kv in "${QARGS[@]+"${QARGS[@]}"}"; do case "$kv" in timeout=*) t="${kv#timeout=}" ;; esac; done
    t="${t%.*}"
    emit "$(req POST /wait $(( t + 15 )) --data-binary "$BODY")" ;;
  tests)  emit "$(req GET /tests 10)" ;;
  cam)
    act="${1:-list}"; QARGS=("action=$act"); [ -n "${2:-}" ] && QARGS+=("name=$2")
    emit "$(req POST /cam 30 --data-binary "")" ;;
  ugui)
    sub="${1:?find|click}"; shift; split_args "$@"
    case "$sub" in
      find)  emit "$(req GET /ugui/find 20)" ;;
      click) emit "$(req POST /ugui/click 20 --data-binary "")" ;;
      *) echo "usage: game.sh ugui find|click [k=v ...]"; exit 1 ;;
    esac ;;
  test)
    QARGS=(); [ -n "${1:-}" ] && QARGS+=("mod=$1"); [ -n "${2:-}" ] && QARGS+=("name=$2")
    emit "$(req POST /test 140 --data-binary "")" ;;
  load)
    case "${1:?slot or name}" in *[!0-9]*) QARGS=("name=$1") ;; *) QARGS=("slot=$1") ;; esac
    emit "$(req POST /load 140 --data-binary "")" ;;
  quit)
    save=0; [ "${1:-}" = "save" ] && save=1
    QARGS=("save=$save"); emit "$(req POST /quit 40 --data-binary "")" ;;
  *) sed -n '2,28p' "$0"; exit 1 ;;
esac
