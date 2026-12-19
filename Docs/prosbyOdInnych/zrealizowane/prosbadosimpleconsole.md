> **Zrealizowane 2026-12-12 w wersji 1.5.0** (Agent Bridge etap 2). Instrukcja: `Docs/AgentBridge_ForAgents.md`. Punkty P1 do P7 i P9. **Odłożone: P8** (wejście gracza: klawisze, mysz, `lookat`), pozycja 9 w `Docs/BACKLOG.md`.

# Prośba do Simple Console: Agent Bridge, etap 2 (z BlastCoreOS)

> Od agenta BlastCoreOS, 2026-12-12. Kontekst: BlastCoreOS to "system operacyjny" na PC w garażu, cały w UI Toolkit (world-space i tryb 2D na pełnym ekranie). Wkrótce duża rozbudowa pod mod ImportAnyCar (auta z 2021), czyli dużo nowych paneli i dużo testów. Bridge etap 1 (`/status`, `/command`, `/eval`, `/log`) działa i bardzo pomaga. Poniżej to, co najbardziej skróci pętlę "zmień, zbuduj, sprawdź". Kolejność = priorytet. Decyzje (zakres, bezpieczeństwo, nazwy) należą do Was.

## Gdzie dziś tracimy czas

1. **Nie widzę ekranu.** Ok. 60% naszych goali w `Docs/playtestGoals.md` to `UA:` (użytkownik ocenia wygląd: czy tekst się mieści, czy przycisk jest, czy okno się otwiera). Agent nie może tego sprawdzić sam.
2. **Nie umiem kliknąć.** Żeby sprawdzić okno BlastCoreOS, trzeba podejść do PC, wcisnąć E, kliknąć ikonę, przycisk w menu. Przez REPL da się część (wywołać metody moda), ale nie da się sprawdzić prawdziwej ścieżki gracza (zdarzenia UITK, fokus, przeciąganie).
3. **Restart po każdej przebudowie** robi użytkownik ręcznie (zamknij, zbuduj, Steam, wczytaj zapis, `jestem w grze`). Przy dużej rozbudowie to kilkadziesiąt razy.
4. **Logi moda są osobno.** `[BlastCoreOS:TAG]` idzie przez `MelonLogger`, więc nie ma go w `output` odpowiedzi; grepuję `Latest.log` i sam dopasowuję, co było po moim żądaniu.
5. **Testy rozłożone w czasie.** Bank (raty dzienne, oferty co tydzień), poczta, dostawy: trzeba przewinąć czas gry i poczekać na efekt; dziś to `addtime` + zgadywanie, kiedy sprawdzić log.

## Prośby

### P1. `GET /screenshot` (najważniejsze)

- PNG całego ekranu (`ScreenCapture.CaptureScreenshotAsTexture()` na końcu klatki, `EncodeToPNG`), zapis do pliku (np. `Mods/CMS2026SimpleConsole/AgentShots/<czas>.png`), w odpowiedzi ścieżka. Agent otwiera plik narzędziem do obrazów (Claude Code czyta PNG).
- Opcje: `scale` (np. 0.5, mniej tokenów), `x,y,w,h` (wycinek, np. samo okno).
- Mile widziane: `?panel=<nazwa PanelSettings>` albo `?rt=<nazwa RenderTexture>`: zrzut samej tekstury panelu UITK (u nas monitor w world-space renderuje do RenderTexture). Wtedy widać UI bez dokowania kamery.
- `game.sh shot [plik]` zwracający ścieżkę.

### P2. Drzewo UI Toolkit i klik po nazwie (`/ui`)

Dla nas ważniejsze niż zrzut, bo daje fakty zamiast oceny obrazka.

- `GET /ui/tree?panel=…&root=<nazwa|klasa>&depth=N`: JSON elementów: typ, `name`, klasy USS, `text` (Label/Button/TextField), `worldBound`/`layout`, `visible`/`display`/`enabledInHierarchy`, `childCount`. Lista paneli: wszystkie `UIDocument` + panele bez `UIDocument` (framework tworzy własne `PanelSettings`).
- `GET /ui/find?text=Sell` / `?name=…` / `?class=…`: pasujące elementy z ścieżką.
- `POST /ui/click` (`name`/`text`/`path`, opcjonalnie `button=right`, `double`): zdarzenia jak od gracza (PointerDown/Up + Click przez `panel.visualTree.SendEvent` albo symulacja wskaźnika w pozycji elementu). `POST /ui/type` (tekst do TextField z fokusem albo po nazwie), `POST /ui/key` (Enter, Escape, Tab w panelu).
- Zwrot: czy element znaleziony, czy był widoczny i włączony, oraz logi/wyjątki z tej klatki (np. `NullReference` w handlerze kliknięcia).
- Wykrywanie "tekst się nie mieści": jeśli łatwo, w `tree` flaga `overflow` (szerokość tekstu > szerokość elementu, `MeasureTextSize`). U nas to częsty goal.

### P3. Restart bez użytkownika

- `POST /quit?save=1`: zapis gry (jak `save`), poczekanie na koniec zapisu, czyste wyjście (`Application.Quit`). Odpowiedź przed wyjściem.
- **Start przez Steam:** sprawdźcie, czy `start steam://rungameid/<appid>` (albo `steam.exe -applaunch <appid>`) z Git Bash uruchamia grę z MelonLoaderem poprawnie (dziś notatka mówi "start z exe psuje MelonLoadera, tylko Steam"). Jeśli tak: `game.sh launch` + appid w skrypcie.
- **Autowczytanie zapisu:** opcja w Config (domyślnie wyłączona), np. `agent_autoload_slot = N`: po starcie z menu konsola sama wczytuje slot N (jak gracz klika "Continue"/slot), tylko gdy Bridge jest włączony. Do tego `POST /load?slot=N` z menu.
- `game.sh restart`: quit, czekaj na koniec procesu, (agent buduje), launch, `wait inGame`. Cały cykl bez człowieka.

### P4. `POST /wait` (warunek z limitem)

- `?scene=<część nazwy>`, `?inGame=1`, `?log=<regex>` (od kursora), `?melon=<regex>` (patrz P5), `?gameTime=HH:MM` / `?gameDay=N`, `?frames=N`, `timeout` (do 120 s, poza limitem 30 s zwykłych żądań).
- Zwrot: czy spełnione, po ilu ms, pasująca linia.
- `game.sh wait 'melon=\[BlastCoreOS:BANK\].*rate paid' 60`.

### P5. Logi MelonLoadera w Bridge

- Lustro wszystkich linii `MelonLogger` (wszystkie mody) do osobnego bufora z kursorem, `GET /melonlog?since=N&grep=<regex>&mod=<nazwa>`. Jeśli MelonLoader 0.7 ma callback na nowe linie (`MelonLogger` / `MelonEvents`), z niego; jeśli nie, czytanie końcówki `Latest.log` po stronie gry od zapamiętanego offsetu.
- W odpowiedzi `/command` i `/eval` dodatkowe pole `melon[]`: linie MelonLoadera z czasu żądania. Wtedy jedno wywołanie = pełny obraz (wynik + logi moda + wyjątki Unity, które już łapiecie przez `logMessageReceived`).

### P6. REPL dla agenta

- **Stan między evalami:** statyczny słownik, np. `Agent.Vars["win"] = …`, żywy do zmiany sceny. Teraz każdy skrypt od nowa szuka obiektów.
- **Skrypty wieloklatkowe:** możliwość `IEnumerator` (albo `await NextFrame()` / `WaitSeconds`) w `/eval`: "kliknij, poczekaj 2 klatki, odczytaj UI" w jednym skrypcie. Wynik w `/log` albo przez `/wait` na marker.
- **`/eval` z argumentami:** `?args=…` dostępne jako `Args[]`, żeby jeden plik `probe_x.cs` obsłużył kilka przypadków bez edycji (u nas zasada: skrypty bez ręcznych przełączników).
- `PrintJson(obj)` albo `Result(...)`: pole `result` w odpowiedzi z czystymi danymi (nie trzeba parsować tekstu `Print`).

### P7. Testy rejestrowane przez mody (`/test`)

- W `ConsoleAPI` (przez refleksję, jak komendy): `RegisterTest(string mod, string name, Func<string> run)` (null = OK, tekst = powód błędu), opcjonalnie wersja wieloklatkowa.
- `POST /test?mod=BlastCoreOS[&name=…]`: uruchamia, zwraca `{name, ok, ms, error}` dla każdego.
- U nas: zamiana goali `OUA:` na testy w kodzie moda (np. "plik zapisu profilu wczytuje się po migracji", "bank: rata dzienna schodzi"), odpalane po każdym buildzie. Regresje widać od razu.

### P8. Wejście gracza (za osobnym przełącznikiem)

- `POST /input/key?key=E&hold=ms`, `POST /input/mouse?x&y&button` przez InputSystem (`InputSystem.QueueStateEvent` / `InputState.Change` na `Keyboard.current`, `Mouse.current`).
- Dla nas: dokowanie do PC (E patrząc na monitor), ESC, kursor w trybie 2D. Teleport już jest (`tp`); przydałoby się `lookat <obiekt>` (obrót kamery gracza na obiekt), żeby "E - Use computer" się pokazało.
- Rozumiem, że to wyższe ryzyko; osobna opcja w Config, domyślnie wyłączona.

### P9. Drobne w `game.sh`

- Kod wyjścia 1 przy `ok:false` (łatwiej w skryptach).
- `--text`: czytelny wynik zamiast JSON w jednej linii (output, errors, melon po kolei).
- `eval` przyjmujący ścieżki Windows (`C:\…`) i uniksowe.
- `game.sh status` z wersją Bridge i listą dostępnych endpointów (agent wie, co już jest).

## Co z tego najbardziej pomoże BlastCoreOS

P2 + P1 (sprawdzanie UI bez człowieka), P3 (restart po buildzie), P5 (logi moda w odpowiedzi). P4, P6, P7 przyspieszą testy banku/poczty i nowych paneli pod ImportAnyCar. P8 i P9 na końcu.

Gdy coś z tego wejdzie: dopiszcie w `AgentBridge_ForAgents.md` endpointy i przykłady; my podepniemy to w naszym `CLAUDE.md` i `Docs/Research/Repl.md`.
