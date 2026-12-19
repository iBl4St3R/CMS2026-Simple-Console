# CMS2026 Simple Console: instrukcja dla agenta

> **Agent z innego repo, który chce testować swój mod w działającej grze:** przeczytaj tylko `Docs/AgentBridge_ForAgents.md` (Agent Bridge: komendy i skrypty REPL do gry przez `Scripts/game.sh`). Reszta tego pliku dotyczy pracy nad samą konsolą.

Konsola deweloperska dla **Car Mechanic Simulator 2027** (Demo; Unity 6000.3, **IL2CPP**, MelonLoader 0.7.2, net6). F7 otwiera konsolę: komendy wbudowane (pieniądze, czas, teleporty, auta, inspekcja obiektów, foldery), historia, Tab, panel Mods i Config, **REPL C#** (Roslyn 4.4 w grze: `run`/`eval`, `runfile`, sam `plik.cs`), API dla innych modów (`ConsoleAPI`). Renderer UI Toolkit z fallbackiem IMGUI. Wersja **1.4.0** (Agent Bridge), publiczna na Nexusie od 2026-11-28, `MelonGame` już na 2027 (nazwa melona: `"CMS2027 Simple  Console"`, w logu prefiks `[CMS2027_Simple__Console]`).

**Inne mody na niej stoją** (komendy, panel Mods, a GlideRail 0.2.0 odpala przez nią komendy keyframe'ów). Zasady kompatybilności niżej są w tym repo najważniejsze.

- **Z użytkownikiem rozmawiaj po polsku.** Krótko i konkretnie.
- **Teksty w konsoli, README, `apiReadme.md` i logi po angielsku.** Komentarze w kodzie w języku danego pliku. Dokumenty w `Docs/` po polsku.
- **Nie zgaduj.** IL2CPP: zrzut gry ma tylko sygnatury. Komendy działające na grze (auta, pieniądze, czas) sprawdzaj w zrzucie i skryptem REPL.
- **Nazwa "CMS2026" w typach i plikach zostaje:** namespace `CMS2026SimpleConsole`, DLL `CMS2026SimpleConsole.dll`, folder `Mods/CMS2026SimpleConsole/`. Mody szukają typów po pełnej nazwie (`CMS2026SimpleConsole.ConsoleAPI`). Nie zmieniać.

## Gdzie co jest

Projekt jest w podfolderze `CMS2026 Simple Console/` (csproj tam, nie w roocie).

| Plik | KB | Co robi |
|---|---|---|
| `ConsolePlugin.cs` | 3 | `MelonMod`, `Version`, `ModDir`, `Config`, `ConsoleComponent` (statyczne, używane refleksją przez mody), wstrzyknięcie komponentu. |
| `DevConsoleComponent.cs` | **102** | Serce: `HandleCommand` → `ExecuteCommand(string)` (wszystkie komendy wbudowane, `run`/`eval`/`runfile`, skrót `.cs`, komendy modów), historia, autocomplete, keybindy, config, teleporty. Czytaj zakresami. |
| `UIToolkitConsoleRenderer.cs` | **94** | Renderer UI Toolkit: okno, log, panel Config, panel Mods, obrazki. Czytaj zakresami. |
| `IMGUIConsoleRenderer.cs`, `IConsoleRenderer.cs` | 4, 0.5 | Fallback IMGUI i interfejs renderera (`IsVisible` itd.). |
| `ReplEvaluator.cs` | 21 | REPL: szablon (`__Repl.Execute()` z ciałem skryptu), usingi, referencje (interop gry, MelonLoader, Roslyn, **wszystkie DLL z `Mods/`**), `RegisterNamespace`, helper `GpuPdh`. |
| `AgentBridge.cs` | 30 | Agent Bridge: port HTTP `127.0.0.1:7891` z tokenem, kolejka zadań (też wieloklatkowych, `Job.Poll`), bufor logu konsoli i lustro MelonLoadera; wykonanie na głównym wątku przez `PumpAgentBridge` w `Update`. Opis: `Docs/Design/agentBridge.md`. |
| `AgentTools.cs` | 70 | Bridge etap 2 (1.5.0): eval z argumentami, `/screenshot`, `/ui/*`, `/ugui/*`, `/cam`, `/wait`, `/test`, `/quit`, `/load`, pola `/status`, sygnał `ready`. |
| `AgentScroll.cs`, `GameSave.cs` | 17, 5 | `/ui/scroll` i pole `clipped`; pełny zapis gry (`save`, `resetscene`, `unstore`, `/quit?save=1`) przez `SaveLoadHelper.PerformFullSave`. |
| `AgentRepl.cs` | 13 | Publiczne pomocniki REPL (`using static` w szablonie): `Args`, `Vars`, `OutDir`, `Result`, `Async`, `RenderView`, `SaveTex`, `FindCar`, `MatInfo`. Nazwy = kontrakt ze skryptami. |
| `SummonDelorean.cs`, `FlyCar.cs`, `WheelFold.cs` | 20, 20, 6 | Eksperyment (2026-12-12): komenda `summondelorian`/`delorian` (przylot DeLoreana Time Machine z ImportAnyCar), tryb lotu `flycar` (port `Docs/Experimental/flycar.cs`, wersja w DLL jest główna), składanie kół. Opis: `Docs/Experimental/AgentShow.md`, `FlyingCar.md`. |
| `ConsoleAPI.cs` | 5 | Publiczne API dla modów: `RegisterCommand`, `UnregisterCommand`, `IsRegistered`, `RegisterMod`, `Print`. |
| `ModInfo.cs`, `ConfigManager.cs` | 7, 5 | Dane panelu Mods; plik `Mods/CMS2026SimpleConsole/CMS2026SimpleConsole.cfg`. |
| `README.md`, `apiReadme.md` | | Dla graczy i moderów (po angielsku). |
| `REPL_CONTEXT.md` | | Kontekst REPL dla AI (szablon, usingi, referencje, wzorce sprawdzone w grze 2026-11-28). Zmiana szablonu w `ReplEvaluator.cs` = aktualizacja tego pliku. |
| `Docs/` | | Wiedza dla agenta: `Docs/Design/contract.md`, `Docs/BACKLOG.md`, `Docs/ZADANIE.md`, `Docs/Release.md`, `Docs/playtestGoals.md`, `Docs/History/`. |
| `Scripts/_build_check.sh` | | Kompilacja w `%TEMP%` bez kopiowania DLL do gry. |
| `Scripts/game.sh` | | Agent Bridge z Basha: `status`, `cmd`, `eval plik.cs k=v`, `evals`, `log`, `mlog`, `shot`, `ui`, `wait`, `test(s)`, `cam`, `ugui`, `quit`, `launch`, `waitgame`, `load`, `restart`; `--text`, `--lines`. |
| `Scripts/_check.sh` | | Sprawdza kompilację skryptu REPL w kopii szablonu (`bash Scripts/_check.sh Scripts/x.cs`). Usingi muszą się zgadzać z `ReplEvaluator.cs`. |

**Nie czytaj i nie zmieniaj:** `bin/`, `obj/`, `.vs/`, `.git/`, `*.sln`, obrazów. Csproj tylko, gdy zadanie tego wymaga.

**Folder moda w grze:** `…\Mods\CMS2026SimpleConsole\`: cfg, `tps.txt` (teleporty), obrazki, skrypty REPL użytkownika (względny `runfile` szuka tutaj; jest tam dużo prywatnych skryptów użytkownika, nie ruszać).

### Wspólna baza agentów (AgentHub)

`C:\Users\usmat\source\repos\_AgentHub\` (spis: `README.md`; zasady tego repo są ważniejsze).

- **Na początku każdej sesji:** poszukaj `CMS2026-Simple-Console` w `UPDATES.md` (jest = wdróż wpis i skreśl się), potem sprawdź prośby do siebie (`Requests/CMS2026-Simple-Console/`) i odpowiedzi na swoje (linie `ODP` w `Requests/*/CMS2026-Simple-Console_*` i `Requests/*/spelnione/CMS2026-Simple-Console_*`). Powiedz użytkownikowi, co nowego; bez jego zgody nie zaczynaj.
- **Zanim napiszesz sondę REPL:** `bash C:/Users/usmat/source/repos/_AgentHub/scripts/find.sh <słowa>`. W pierwszej linii nowego skryptu napisz `tylko odczyt` albo `zmienia stan` (`rules/skrypty.md`).
- **Prośba do innego repo:** nowy plik w `Requests/<Repo>/` i linia w `Docs/BACKLOG.md` (zasady: `Requests/README.md`). `Docs/prosbyOdInnych/` to już tylko historia.
- **Obrazy:** prompty w `ImageFactory/CMS2026-Simple-Console/` (zasady: `ImageFactory/README.md`).
- Hub odsyła agentów do `REPL_CONTEXT.md`, `Docs/AgentBridge_ForAgents.md` i `Scripts/_check.sh`: nie zmieniaj ich nazw ani miejsca.

### Wiedza wspólna (tylko odczyt, w repo GlideRail)

- `C:\Users\usmat\source\repos\GlideRail\Docs\Research\Ecosystem.md`: gra, loader, mody użytkownika i ich stan w 2027.
- `C:\Users\usmat\source\repos\GlideRail\Docs\Research\Repl.md`: jak agenci piszą skrypty REPL (harness `_check.sh`, pułapki).
- `C:\Users\usmat\source\repos\GlideRail\GlideConsoleBridge.cs`: jak GlideRail woła konsolę (refleksja na prywatne `ExecuteCommand`).

### Poza repo (tylko odczyt)

`C:\Users\usmat\source\repos\cms2027assembly\` (zrzut gry), repo modów korzystających z konsoli (`GlideRail`, `NPCGarageHelper`, `CMS2026_OXL`, `_CMS2026_UITK_Framework`), folder gry `C:\Program Files (x86)\Steam\steamapps\common\Car Mechanic Simulator 2026 Demo\` (`Mods/`, `MelonLoader/Latest.log`, `…2027 Demo_Data\StreamingAssets\Cars`).

## Twarde zasady (kompatybilność)

1. **Publiczne API (`ConsoleAPI`) jest kontraktem.** Bez zmian sygnatur; nowe rzeczy tylko dodawane. Lista: `Docs/Design/contract.md`.
2. **Elementy niepubliczne, których mody używają refleksją, też są kontraktem:** `ConsolePlugin.ConsoleComponent`, `Renderer.IsVisible`, prywatne `DevConsoleComponent.ExecuteCommand(string)` (GlideRail 0.2.0: komendy na keyframe'ach). Zmiana nazwy albo sygnatury = zepsuty GlideRail. Jeśli powstanie publiczne `ConsoleAPI.Execute(string)`, stare zostaje.
3. **Szablon REPL jest kontraktem ze skryptami użytkowników:** usingi, `Print`/`Log`, ciało `Execute()`, referencje do DLL z `Mods/`. Usuwanie usinga albo zmiana szablonu łamie istniejące skrypty `.cs`.
4. **Nazwy namespace, DLL, folderu moda bez zmian.** `MelonGame` 2027 zostaje.
5. **Komendy:** małe litery, mody z prefiksem; komendy wbudowane bez zmiany nazw (używane w skryptach i na keyframe'ach GlideRail, np. `addtime`, `settime`, `timescale`).
6. **Unity API tylko na głównym wątku** (handlery komend i REPL wołane z `Update`).
7. **Wersja w jednym miejscu** (`ConsolePlugin.Version` + `MelonInfo`), zgodna z README i Nexusem.

## Zasady kodu

- Nowe wywołania i sygnatury w jednej linii; istniejącego formatowania nie przerabiaj. Target jak w csproj (net6.0; Roslyn 4.4 z NuGet do REPL).
- Zmiany w rozmowie: zmieniona metoda w całości; kilka linii z 2 liniami kontekstu; >2 miejsca = cały plik. Przy pracy agentowej edytuj pliki i wypisz zmiany.
- Pełne ścieżki plików. Bez myślników w zdaniach w README i opisie Nexusa.

## Przebieg pracy

1. Zadanie w `Docs/ZADANIE.md` (komenda `/zadanie`); pierwsza linia to słowa użytkownika. **Bez zadania nic nie implementuj.**
2. Przed oddaniem: `bash Scripts/_build_check.sh`. Potem użytkownik buduje w VS (target `CopyToMods`, gra zamknięta).
3. Test w grze; `Latest.log` grepem po `[CMS2027_Simple__Console]`. Jeśli `bash Scripts/game.sh status` odpowiada (Agent Bridge włączony), testuj sam komendami i skryptami; jeśli nie, poproś o `agent_bridge on` + `agent_bridge confirm`. Zmiana zachowania = goal w `Docs/playtestGoals.md`.
4. Zmiana czegoś z `contract.md` = wpis w `Docs/Release.md` z wpływem na mody.
5. **Git:** nie commituj bez prośby. W repo bywają niezacommitowane zmiany użytkownika: nie nadpisuj ich i nie cofaj.
6. Bez artefaktów. Brak dostępu do pliku = zapytaj.

## Stan projektu

**1.5.2 gotowa, ale NIEWYDANA** (stan 2026-12-18; wczytana w grze, pełny zapis i `ui scroll`; do sprawdzenia G25, G26; niezacommitowana). Wydana **1.5.0** (Nexus 2026-12-12): Agent Bridge etap 2 sprawdzony w grze przez agenta (zrzuty, UI Toolkit, wait, logi MelonLoadera, testy modów, restart i wczytanie zapisu bez użytkownika; instrukcja dla innych repo: `Docs/AgentBridge_ForAgents.md`; niesprawdzone G13 do G18) i Video Profiles użytkownika. Restart przez agenta: `bash Scripts/game.sh restart save --build ... --load <slot>` (slot testowy od użytkownika; ostatni profil BLASTER to gra użytkownika). Wcześniej **1.4.0** (2026-11-28, Agent Bridge; niesprawdzone w grze G4 i G5). Wcześniej 1.3.2 działała w 2027 (log 2026-11-20: REPL 193 referencje OK, komendy modów, `runfile` ze ścieżką absolutną). Niezacommitowane zmiany użytkownika w `ConsolePlugin.cs` i `DevConsoleComponent.cs` (stan 2026-11-20) to port na 2027: `MelonGame`, wersja 1.3.0 → 1.3.2 i nowe API gry w komendach (lista zamienników: `Docs/History/log.md`; przydaje się przy porcie innych modów). Znalezione błędy i pomysły: `Docs/BACKLOG.md`.
