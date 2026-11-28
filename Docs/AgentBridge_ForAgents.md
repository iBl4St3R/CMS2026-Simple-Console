# Agent Bridge: instrukcja dla agentów z innych repo

> Dla agenta pracującego nad modem do Car Mechanic Simulator 2027 (OXL, BlastCoreOS, GlideRail, NPCGarageHelper…). Simple Console 1.4.0+ wystawia działającą grę na lokalnym porcie: **sam wysyłasz komendy konsoli i skrypty C# do gry i dostajesz wynik**, bez proszenia użytkownika "odpal i daj znać". Szczegóły techniczne: `Docs/Design/agentBridge.md` (to samo repo).

## 1. Sprawdź, czy gra odpowiada

```
bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh status
```

- `{"ok":true, ... "inGame":true ...}`: gra działa, gracz jest w garażu. Testuj sam.
- `"inGame":false`: gra w menu albo ładuje scenę. Poczekaj albo poproś użytkownika o wczytanie zapisu.
- `Agent Bridge is off (no agent_token.txt)` albo brak odpowiedzi (curl exit 7): gra nie działa albo Bridge wyłączony. Poproś użytkownika: "uruchom grę przez Steam i włącz Agent Bridge (`agent_bridge on`, potem `agent_bridge confirm`, albo w Config wyłącz 'Turn Agent Bridge off when the game closes', żeby startował sam)".
- `statusAgeMs` duże (kilka sekund i rośnie): gra nie odświeża klatek (ładowanie, zawieszenie).

Skrypt nie zależy od repo: wołaj go ścieżką absolutną z dowolnego katalogu (albo skopiuj do swojego `Scripts/`).

## 2. Komendy

| Co | Wywołanie |
|---|---|
| Stan gry | `game.sh status` (scena, `gameMode`, `gameTime`, `replReady`, mody z wersjami, `logCursor`) |
| Komenda konsoli | `game.sh cmd "oxl_items parts"` (kilka linii = kilka komend po kolei) |
| Skrypt REPL z pliku | `game.sh eval C:/Users/usmat/source/repos/<repo>/Scripts/probe_x.cs` |
| Krótki kod REPL | `game.sh evals 'Print(Time.timeScale.ToString());'` |
| Log konsoli | `game.sh log` (ostatnie 50 linii), `game.sh log <kursor>` (od kursora) |

Odpowiedź: `{"ok":true,"output":["..."],"errors":[],"ms":12,"logCursor":345}`. `ok:false` = coś w `errors` (`[ERR]`, `[?] Unknown command`, `[REPL] Compile error … [script line N]`, `[REPL] Runtime exception` + linia stosu).

## 3. Rzeczy, o których trzeba wiedzieć

- **Przebudowa moda wymaga restartu gry** (IL2CPP, DLL ładowana raz). Ty nie uruchomisz gry (start z exe psuje MelonLoadera, tylko Steam). Przebieg: poproś o zamknięcie gry, zbuduj, poproś o uruchomienie, czekaj na `status`.
- **Komendy Twojego moda** istnieją tylko, jeśli mod zarejestrował je w `ConsoleAPI.RegisterCommand` (lista: `game.sh cmd help`).
- **Output tylko z konsoli:** w odpowiedzi jest to, co przeszło przez konsolę (`Print` w REPL, `ConsoleAPI.Print`, komunikaty komend). Logi przez `MelonLogger` (np. `[OXL:ITEMS]`) czytaj z `C:/Program Files (x86)/Steam/steamapps/common/Car Mechanic Simulator 2026 Demo/MelonLoader/Latest.log` (grep).
- **Asynchroniczne efekty** (korutyny, `tp`, zapis, dostawy) pojawiają się później: `game.sh log <logCursor z odpowiedzi>`.
- **Timeout 30 s:** "did not pick up" = nic się nie wykonało; "still running" = skrypt trwa, wynik w `game.sh log`.
- **Jedno żądanie naraz.** Nie odpalaj kilku równolegle.
- **REPL:** zasady pisania skryptów (szablon, usingi, czego nie wolno, wzorce): `C:/Users/usmat/source/repos/CMS2026-Simple-Console/REPL_CONTEXT.md`. Skrypty trzymaj w swoim repo (`Scripts/probe_*.cs` tylko odczyt, `Scripts/try_*.cs` zmienia stan gry).
- **Zmiana stanu gry** (pieniądze, auta, zapis): zapytaj użytkownika przed pierwszym takim testem; przy ryzyku zepsucia zapisu poproś o zapis gry przed testem.
- **Czego nie zobaczysz:** ekranu (zrzutów jeszcze nie ma). O wygląd UI pytaj użytkownika.
- **Każda Twoja akcja jest widoczna** w konsoli gracza jako `[AGENT] > …` / `[AGENT] eval: …`. Nie wyłączaj Bridge (`agent_bridge off`) bez prośby: wyłączenie zapisuje się też na następne uruchomienia.

## 4. Do `CLAUDE.md` swojego repo (wklej)

```
## Test w grze (Agent Bridge)
Gra jest dostępna przez Simple Console Agent Bridge. Instrukcja: C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\AgentBridge_ForAgents.md.
Jeśli `bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh status` odpowiada `inGame:true`, testuj sam (komendy, skrypty REPL); jeśli nie, poproś użytkownika o uruchomienie gry i włączenie Agent Bridge.
```

Opcjonalnie w `.claude/settings.json` swojego repo zezwól bez pytania: `"Bash(bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh:*)"`.
