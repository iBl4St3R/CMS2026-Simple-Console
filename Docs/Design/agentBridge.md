# Agent Bridge: konsola dostępna dla agenta AI

> Stan: **etap 1 zaimplementowany 2026-11-28** (wersja 1.4.0, czeka na test w grze: `Docs/playtestGoals.md`). Pomysł użytkownika z 2026-11-25, spisany przez agenta OXL (`Docs/SimpleConsole_agentBridge.md`, przeniesiony tutaj). Wzór z innej gry: `C:\Users\usmat\source\repos\StudioBridge` (`HttpApiServer.cs`, `AuthGuard.cs`).

## 1. Problem

Agent bada grę tak: pisze skrypt REPL, prosi użytkownika "odpal `runfile …`", użytkownik wpisuje, wraca, pisze "ok", agent grepuje `Latest.log`. Jedna pętla to kilka minut i praca użytkownika (przy porcie OXL na 2027 kilkanaście pętli).

## 2. Rozwiązanie

Konsola wystawia lokalny port HTTP (opcja, domyślnie wyłączona). Agent sam wysyła komendy i skrypty i dostaje wynik w odpowiedzi.

- **Użytkownik:** uruchamia grę przez Steam, wczytuje zapis, włącza Agent Bridge, pisze agentowi "jestem w grze".
- **Agent:** `bash Scripts/game.sh status`, potem sam testuje. Użytkownika potrzebuje do oceny wyglądu i restartu gry po przebudowie DLL (IL2CPP ładuje DLL raz).

## 3. Decyzje (2026-11-28)

| Pytanie | Decyzja |
|---|---|
| Port, nazwa | `7891` (`agent_bridge_port`), "Agent Bridge", komenda `agent_bridge` |
| `/eval` w etapie 1 | tak |
| Publiczna wersja | tak, na Nexusie, domyślnie wyłączony, z ostrzeżeniem |
| Wydanie | 1.4.0 |

## 4. Bezpieczeństwo (zaimplementowane)

1. Domyślnie wyłączony (`agent_bridge_enabled = false`).
2. Włączenie dwuetapowe: `agent_bridge on` wypisuje ostrzeżenie, `agent_bridge confirm` w ciągu 60 s włącza. W panelu Config przycisk OFF → CONFIRM → ON (dwa kliknięcia), pod nim stałe ostrzeżenie.
3. Tylko `127.0.0.1` (`TcpListener(IPAddress.Loopback)`); z adresu LAN połączenie odrzucone (sprawdzone harnessem).
4. Token: 32 losowe bajty (hex) przy każdym starcie, w `Mods/CMS2026SimpleConsole/agent_token.txt`; plik usuwany przy wyłączeniu, przy wyjściu z gry i przy starcie konsoli (po crashu). Nagłówek `X-Agent-Token`, porównanie w stałym czasie.
5. Żądania z nagłówkiem `Origin` (przeglądarka) → 403; `Host` musi być `127.0.0.1`/`localhost` (DNS rebinding).
6. Znacznik `AGENT LINK ON` w tytule konsoli (UITK i IMGUI). Każda komenda agenta w logu jako `[AGENT] > …`, skrypt jako `[AGENT] eval: <pierwsza linia> (+N lines)`.
7. `agent_bridge_off_on_exit = true` (domyślnie): przy wyjściu z gry `agent_bridge_enabled` wraca na `false`. Gdy `false`, Bridge startuje sam przy następnym uruchomieniu (log o tym mówi).
8. Limity: treść 256 KB, nagłówki 16 KB, 30 s na odpowiedź, jedno żądanie naraz (połączenia obsługiwane po kolei).

## 5. API (etap 1)

Wszystkie odpowiedzi JSON z polem `ok`; błąd: `{"ok":false,"error":"…"}` z kodem HTTP (401 token, 403 Origin/Host, 404, 405, 411 chunked, 413, 504 timeout).

| Endpoint | Wątek | Odpowiedź |
|---|---|---|
| `GET /status` | nasłuchu (migawka z głównego co 0,5 s) | `console`, `scene`, `scenes`, `gameMode`, `inGame` (jest `TimeManager`), `gameTime` "HH:MM", `gameDay`, `timeScale`, `replReady`, `consoleVisible`, `frame`, `logCursor`, `mods[]`, `statusAgeMs` (duże = gra nie odświeża klatek, np. ładowanie) |
| `POST /command` | główny | treść = linia komendy (kilka linii = kilka komend po kolei; linie `__…` pomijane). `{ok, output[], errors[], ms, logCursor}` |
| `POST /eval` | główny | treść = skrypt REPL (jak `runfile`). Jak wyżej; błędy kompilacji mają `[script line N]` |
| `GET /log?since=N&max=M` | nasłuchu | `{from, next, end, truncated, lines[]}`; `since<0` = ostatnie N linii; bufor 5000 linii, `max` do 2000 |

- `output` = wszystko, co przeszło przez `AddLog` w czasie żądania (`Print` REPL, `ConsoleAPI.Print` modów, komunikaty komend), bez tagów `<color>`. `errors` = linie `[ERR]`, `[?] Unknown command`, `[REPL] Compile error`, `[REPL] Runtime exception` (+ linia stosu), `[REPL] REPL is not active`, `[runfile] File not found`.
- Wyjście asynchroniczne (korutyny: `tp`, `resetscene`, zapis) pojawia się później: `GET /log?since=<logCursor z odpowiedzi>`.
- Logi innych modów przez `MelonLogger` (np. `[OXL:ITEMS]`) nie idą przez konsolę: agent czyta `MelonLoader/Latest.log` jak dotąd.
- Timeout 504: "did not pick up" = nic się nie wykonało (ładowanie, gra zamrożona); "still running" = skrypt dalej trwa na głównym wątku, wynik w `/log`.

## 6. Kod

- `AgentBridge.cs`: `TcpListener` na loopback, własny minimalny parser HTTP/1.1 (`Content-Length`, `Expect: 100-continue`, `Connection: close`). Nie `HttpListener`: na Windows to http.sys, który dla `127.0.0.1` wymaga uprawnień admina (URL ACL). Żądania do `ConcurrentQueue`, wątek czeka na `ManualResetEventSlim` (30 s); porzucone przed startem nie są wykonywane (`Interlocked` na stanie zadania).
- `DevConsoleComponent.cs`: `PumpAgentBridge()` na początku `Update` (jedno żądanie na klatkę, też w trakcie key-bindingu), `RunAgentJob` (komendy przez `ExecuteCommand`, skrypty przez `_repl.Evaluate`), `BuildAgentStatusJson`, `CmdAgentBridge`, `_bridge?.OnLogLine(line)` w `AddLog`. Komendy agenta nie trafiają do historii (strzałki).
- Włączony Bridge ustawia `Application.runInBackground = true` (gra bez fokusu dalej odświeża klatki, bo użytkownik siedzi w terminalu); wyłączenie przywraca poprzednią wartość.
- `ReplEvaluator.Evaluate`: do błędu kompilacji dopisane `[script line N]` (linia w treści skryptu zamiast w szablonie). Tekst błędu i szablon bez zmian.
- Config: `agent_bridge_enabled` (false), `agent_bridge_port` (7891), `agent_bridge_off_on_exit` (true).
- `ConsolePlugin.OnApplicationQuit` → `ConsoleComponent.OnGameQuit()` (zamyka port, usuwa token).
- Helper dla agentów: `Scripts/game.sh` (status / cmd / eval / evals / log). Skopiuj do repo modów; w ich `CLAUDE.md`: "jeśli `game.sh status` odpowiada, testuj sam; jeśli nie, poproś o `agent_bridge on` + `agent_bridge confirm`". W `.claude/settings.json` można zezwolić na `bash Scripts/game.sh:*`.

Test poza grą (2026-11-28): `AgentBridge.cs` skompilowany w konsolowym harnessie (net8), `curl`: 401 bez/z złym tokenem, 403 z `Origin`, 200 `/status`, `/command`, `/eval`, `/log` (kursor, `since=-2`), 413 dla 300 KB, 405, 404, `Expect: 100-continue` OK, 504 po 30 s, LAN odrzucony.

Test w grze (2026-11-28, garaż): `/status` (`inGame`, `gameTime`, `replReady`, mody; `statusAgeMs` ~140 ms przy fokusie na terminalu, więc `runInBackground` działa), `/command addmoney 100`, `/eval` z wynikiem, błąd kompilacji z `[script line 2]`, wyjątek w `errors` z linią stosu, `/log` z kursorem. Działa.

Na stałe (bez komend przy każdym starcie): w Config "Turn Agent Bridge off when the game closes" = OFF.

## 7. Etap 2 (1.5.0, 2026-12-12, protokół `bridge: 2`)

Źródło: prośby BlastCoreOS (`Docs/prosbadosimpleconsole.md`) i ImportAnyCar (`Docs/prosbadoSimpleConsole2.md`). Instrukcja dla agentów z innych repo: `Docs/AgentBridge_ForAgents.md` (pełna lista parametrów).

### Architektura

- **Zadania wieloklatkowe:** `AgentBridge.Job` ma `Poll` (wołane co klatkę, `true` = koniec), `OnAbort`, `AfterFinish`, `Extra` (dodatkowe pola JSON). `Pump` najpierw prowadzi aktywne zadanie, dopiero potem bierze nowe. Limit: 30 s; `/wait`, `/test`, `/eval?_timeout=` do 120 s; `/load` 120 s. Wątek HTTP czeka limit + 5 s.
- **Przechwytywanie:** `output` jak w 1.4.0 (przez cały czas zadania, też w następnych klatkach). Nowe pola w każdej odpowiedzi zadania: `melon[]` (linie MelonLoadera z czasu żądania, bez linii samej konsoli, maks. 300), `melonCursor`, `exceptions[]` (`[Unity:EXC]`, `[Unity:ERR]`, błędy MelonLoadera). `ok` liczony jak dotąd plus błędy zadania (`Job.Fail`).
- **Lustro MelonLoadera:** `MelonLogger.MsgDrawingCallbackHandler`, `WarningCallbackHandler`, `ErrorCallbackHandler` (sprawdzone w grze: sekcja = nazwa melona, np. `CMS2027_Simple__Console`), bufor 5000 linii z kursorem, `GET /melonlog?since&max&grep&mod&own`.
- **Pliki:** `AgentBridge.cs` (HTTP, kolejka, bufory), `AgentTools.cs` (wszystkie endpointy poza `/command`: eval z argumentami, screenshot, ui, wait, test, quit, load, pola status, `ready`), `AgentRepl.cs` (publiczne pomocniki REPL). `DevConsoleComponent.RunAgentJob(Job)`: `command` jak dawniej, reszta do `AgentTools.Execute` z obiektem `AgentTools.Host` (delegaty; typ wstrzyknięty do IL2CPP nie implementuje interfejsu).
- **`ready`:** `Application.logMessageReceivedThreaded` szuka linii gry `[SceneLoader] … Scene loading done` (sygnał BlastCoreOS), `ConsolePlugin.OnSceneWasLoaded` go zeruje (przychodzi jeszcze w trakcie ekranu ładowania), plus `TimeManager` i brak `SceneLoader.IsLoadingScene` / aktywnego `SceneLoaderUI`. `inGame` jest `true` już na ekranie ładowania (sprawdzone).

### Endpointy

| Endpoint | Opis |
|---|---|
| `GET /melonlog` | lustro MelonLoadera (wątek nasłuchu) |
| `POST /eval?k=v&_out=&_timeout=` | parametry bez `_` → `AgentRepl.Args`; `_out` → `OutDir`; pola `result` (z `Result()`), `outDir`; czeka na korutyny `Async` |
| `GET /screenshot` | `ScreenCapture.CaptureScreenshotAsTexture` po `WaitForEndOfFrame` (MelonCoroutines), wycinek i skala na CPU (box filter), konsola ukryta na czas zrzutu; `rt=` = `SaveTex` RenderTexture |
| `GET /ui/panels`, `/ui/tree`, `/ui/find` | `UIDocument` przez `FindObjectsOfType`; typ przez `GetIl2CppType().Name`, klasy z `classList`, `overflow` z `isElided` / `MeasureTextSize` / prostokąta rodzica |
| `POST /ui/click`, `/ui/type`, `/ui/key` | `PointerDownEvent/PointerUpEvent.GetPooled(EventType, pos, …)` do `panel.visualTree.SendEvent` (sprawdzone: `clicked` przycisku się wywołuje; ścieżka gracza z hit-testem); `NavigationSubmitEvent` (`mode=submit`); `KeyDownEvent/KeyUpEvent.GetPooled(char, KeyCode, mods)` |
| `POST /ui/scroll` (1.5.2) | `WheelEvent.GetPooled(Vector3 delta, Vector3 pos, mods)` do `panel.visualTree.SendEvent` (sprawdzone w grze na przeglądarce BlastCoreOS: 1 jednostka = 30 px). `to=1`: widok = najbliższy przodek z `ShouldClip()`, z którego element wystaje; krok z pomiaru px na jednostkę; koniec po 2 krokach bez ruchu. `moved` = największe przesunięcie wśród trafionego elementu, przodków i ich dzieci (treść rusza się więcej niż suwak). Kod: `AgentScroll.cs` |
| `POST /wait` | warunki `ready`, `inGame`, `scene`, `log`, `melon`, `frames`, `seconds`, `gameTime`, `gameDay`, wyrażenie C# (kompilowane przez REPL do `Func<bool>` przez `AgentRepl.__SetWaitPredicate`) |
| `GET /tests`, `POST /test` | `ConsoleAPI.RegisterTest` / `RegisterTestRoutine` |
| `POST /quit?save=1` | `GameSave` (od 1.5.2: `SaveLoadHelper.PerformFullSave(true, false)`, koniec = `OnSaveEnded` i `IsSaveInProgress == false`; błąd zapisu = bez wyjścia), odpowiedź, `Application.Quit` po 0,5 s; pole `bridgeOnNextStart` |
| `GET/POST /cam?action=save\|restore\|list\|delete&name=` | ujęcie: `SimpleKCC.Position` + `GetLookRotation(true, true)` (pitch, yaw) do `agent_cams.txt`; przywrócenie `PlayerMovement.QueueTeleport(pos, Euler(pitch, yaw, 0))`, czeka na `!AwaitingTeleport` + 3 klatki. `SimpleKCC.SetLookRotation` wołane spoza symulacji Fusion jest nadpisywane (sprawdzone), dlatego teleport |
| `GET /ugui/find`, `POST /ugui/click` | napisy `TMP_Text` i `UI.Text` (aktywne, z aktywnym Canvas), prostokąt ekranu z `GetWorldCorners` + `RectTransformUtility.WorldToScreenPoint`; klik: `EventSystem.RaycastAll` w punkcie, `ExecuteEvents.ExecuteHierarchy` pointerDown/Up/Click na pierwszym trafieniu. Sprawdzone na menu pauzy (CONTINUE po tekście i po współrzędnych). Referencje csproj: `UnityEngine.UI`, `UnityEngine.UIModule`, `Unity.TextMeshPro` |
| `POST /load?slot=N\|name=` | ekran tytułowy (`LoadResources.LoadScene()`), menu (`MainMenuManager.OpenPlaySection(true)`), `PlaySection.ContinueButtonAction(buttons[N], N)`, `ContinueGame()`, czekanie na `ready`. Config `agent_autoload_slot` (-1) wrzuca to samo zadanie po starcie gry (`AgentBridge.EnqueueInternal`) |

`/status` dodatkowo: `ready`, `loading`, `readyForS`, `bridge`, `endpoints`, `sessionId` (losowy na proces), `gameStartedUtc`, `uptimeS`, `melons[]` (z `MelonBase.RegisteredMelons`: `dll`, `dllModifiedUtc`, `rebuiltSinceStart`), `graphics`, `melonCursor`, `busy`.

### Szablon REPL

`using static CMS2026SimpleConsole.AgentRepl;` (tylko gdy referencja do własnego DLL się doda; placeholder `{AGENT_USING}`) i referencja do `CMS2026SimpleConsole.dll` (wcześniej celowo pomijanej bez opisanego powodu). Nazwy pomocników sprawdzone w grze na konflikty z typami w usingach szablonu (brak).

### Test w grze 2026-12-12

Pełny cykl agenta bez użytkownika: `save` + `exit`, `dotnet build` (CopyToMods), `steam://rungameid/4307740` (MelonLoader działa), menu, wczytanie profilu slot 0, garaż; drugi raz jedną komendą `game.sh restart save --build … --load 0` w ok. 50 s. Sprawdzone: status (nowe pola, `ready`), `--text`, `--lines`, kod wyjścia 1, ścieżki Windows, `Args`/`Vars`/`Result`/`Async`, zrzut pełny, `scale`, wycinek po elemencie, `ui panels/find/click/type/key`, `wait` (wyrażenie, `log`, `melon`, `soft`, limit), `mlog` z grep i mod, `RegisterTest` (sync, fail, routine), `RenderView` (HDRP), `SaveTex`, `MatInfo`, `/load`. Niesprawdzone: goale w `Docs/playtestGoals.md`.

## 8. Dalej (nie zrobione)

Wejście gracza w świecie (`/input/key`, `/input/mouse`, `lookat`) i rejestr paneli frameworka (`Docs/zadaniedlaFrameworka.md`): `Docs/BACKLOG.md`.
