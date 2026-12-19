# Publikacja (Nexus i GitHub)

> Strona Nexusa: Car Mechanic Simulator 2027 → Simple Console (publiczna, wersja 1.5.0 od 2026-12-12; opis strony: `Docs/opisNexus.md`, changelog: `Docs/changelog.md`). README ma instrukcję instalacji w 6 językach. Uwaga ze strony: po wydaniu pełnej gry konsola przestanie wspierać demo.

## Historia wydań

**1.5.2** (przygotowana 2026-12-18, niewydana): `save`, `resetscene`, `unstore` i `/quit?save=1` robią pełny zapis gry (`SaveLoadHelper.PerformFullSave`, jak autozapis; wcześniej w pliku zostawał stary zegar i paczki), z czekaniem na potwierdzenie; Bridge: `/ui/scroll`, pole `clipped`. `resetscene` naprawione: `LoadScene("Garage", default)` rzucało NullReference i scena się nie przeładowywała, teraz `SceneLoader.StartLoadingScene(SceneType.Garage, true, false)`. **Wpływ na mody:** nazwy komend i API bez zmian; `save` przez Bridge odpowiada dopiero po zapisie, a `/quit?save=1` nie zamyka gry po nieudanym zapisie (parametr `saveWait` usunięty). Do sprawdzenia w grze: G25, G26.

**1.5.1** (2026-12-17, poprawka): `summondelorian` bierze DeLoreana configVersion 3 ("Version 4" w oknie IAC) zamiast 2; `flycar` rozpoznaje dysze Time Machine także po `underbody4`. Opis Nexusa: sekcja Roadmap (wspólna z ImportAnyCar). **Wpływ na mody: brak.** Niesprawdzone w grze: G24.

**1.5.0** (wydana na Nexusie 2026-12-12; paczka: DLL + `apiReadme.md`, `carspawner.cs`, `PerfMonitor.cs`, `SampleScript.cs`, bez cfg, tokena, `AgentShots`, `VideoProfiles`, `agent_cams.txt`; UserLibs bez zmian, Roslyn 4.4): Agent Bridge etap 2, Video Profiles i `summondelorian`/`flycar`. Szczegóły: Agent Bridge etap 2 (`Docs/Design/agentBridge.md` §7) i Video Profiles (niezacommitowane zmiany użytkownika). **Wpływ na mody:** API tylko dodane (`ConsoleAPI.RegisterTest`, `RegisterTestRoutine`, `UnregisterTest`, publiczna klasa `AgentRepl`); szablon REPL ma nowy `using static CMS2026SimpleConsole.AgentRepl;` i referencję do DLL konsoli, więc **kopie `_check.sh` w innych repo trzeba uzupełnić o ten using** (inaczej skrypty z `Args`/`Result` nie przejdą lokalnej kontroli; w grze działają). Stare skrypty bez zmian (lokalne zmienne przesłaniają pomocniki). `ExecuteCommand(string)`, nazwy komend, `ConsoleComponent`, `Renderer.IsVisible` bez zmian. Nowe: folder `Mods/CMS2026SimpleConsole/AgentShots/` (nie pakować), klucz cfg `agent_autoload_slot`, referencje csproj `ScreenCaptureModule`, `ImageConversionModule`.

**1.4.0** (wydana na Nexusie 2026-11-28; paczka: DLL + `apiReadme.md`, `carspawner.cs`, `PerfMonitor.cs`, `SampleScript.cs`, bez cfg i tokena): Agent Bridge etap 1 (`Docs/Design/agentBridge.md`): komenda `agent_bridge`, port HTTP `127.0.0.1:7891` (`/status`, `/command`, `/eval`, `/log`), klucze cfg `agent_bridge_*`, sekcja w panelu Config, znacznik `AGENT LINK ON`; błędy kompilacji REPL z `[script line N]`. **Wpływ na mody: brak** (API, refleksja, szablon REPL, nazwy komend bez zmian; `ExecuteCommand(string)` ma tę samą sygnaturę). Nowe: komenda wbudowana `agent_bridge`, plik `agent_token.txt` w folderze moda (nie pakować). README: badge 1.4.0, sekcja Agent Bridge.

**1.3.2** (port na 2027: `MelonGame` 2027, nowe API pieniędzy, scen, zamówień i stanu auta w komendach; niezacommitowane 2026-11-20). **1.3.1**: poprawka kursora i przełączania menu (commit `a46bf49`). Wcześniej: `RegisterNamespace` i auto-print wyrażeń w REPL (commit `d1ce7e1`).

## Changelog 1.4.0 (wydany na Nexusie; GitHub release do zrobienia, jeśli jeszcze nie ma)

Testy w grze 2026-11-28: włączenie komendą, znacznik w tytule, `/status`, `/command`, `/eval`, `/log`, autostart po restarcie, praca z grą w tle (alt-tab), `carslocation` (folder 2027) i Copy Log bez tagów `<color>` (sprawdzone przez Bridge). Niesprawdzone: G4 (przycisk w Config tam i z powrotem), G5 (wyłączenie przy zamknięciu gry).

```
v1.4.0
New: Agent Bridge (optional, OFF by default)
* Lets an AI coding agent on your PC (for example Claude Code) send console commands and C# REPL scripts to the running game and get the result back. Made for modders who test mods with an AI agent, so you no longer have to type every test command yourself.
* Turn on with "agent_bridge on" and then "agent_bridge confirm", or with the Agent Bridge button in the Config panel (click twice: OFF, CONFIRM, ON). Turn off with "agent_bridge off".
* Local only: listens on 127.0.0.1:7891, never on your network. A new random access token is created in Mods/CMS2026SimpleConsole/agent_token.txt each time it starts and is deleted when it stops.
* The console title shows "AGENT LINK ON" while it is on, and every agent action is printed in the log with the [AGENT] tag.
* By default it turns itself off when the game closes. Set "Turn Agent Bridge off when the game closes" to OFF in the Config panel to keep it on between game starts.
* While it is on, the game keeps running when it is in the background (alt tab), so the agent can work while you are in another window.
* Endpoints: GET /status, POST /command, POST /eval, GET /log. See README for details.
Improved
* REPL compile errors now also show the line number in your script ([script line N]).
* "Copy Log" now copies plain text without color tags.
* REPL_CONTEXT.md (REPL guide for AI assistants) updated to the current script template.
Fixed
* "carslocation" opens the Cars folder of CMS 2027 (it looked for the old 2026 folder).
Compatibility
* No changes to the mod API, the REPL template or command names. Existing mods and scripts work as before.
```

**Uwaga dla graczy (np. na stronę Nexusa, sekcja FAQ):**

```
What is Agent Bridge?
A developer option for modders who work with an AI coding assistant. If you only play the game, you do not need it: leave it OFF (the default). While it is on, any program on this computer that has the access token can run commands and C# code in your game, so turn it off when you are done.
```

## Checklista wydania

1. Wersja w `MelonInfo` = `ConsolePlugin.Version` = README = Nexus.
2. `MelonGame` 2027 (obie nazwy); namespace, DLL i folder `CMS2026SimpleConsole` bez zmian.
3. `bash Scripts/_build_check.sh` bez błędów, build Release; paczka: `CMS2026SimpleConsole.dll` + folder `CMS2026SimpleConsole` (cfg, obrazki, przykładowe skrypty `perfmonitor.cs`, `carspawner.cs`; bez prywatnych skryptów użytkownika). Roslyn w `UserLibs` wg instrukcji instalacji.
4. **Wpływ na mody:** `Docs/Design/contract.md` (API, refleksja, szablon REPL, komendy wbudowane) sprawdzony.
5. Brak tymczasowych flag (lista niżej).
6. README, `apiReadme.md`, opis: bez myślników w zdaniach, changelog.

## Sprawdzić przed wydaniem (tymczasowe rzeczy w kodzie)

- 1.4.0: wydana; przy następnych paczkach dalej bez cfg (tworzy się sam) i bez `agent_token.txt`.
