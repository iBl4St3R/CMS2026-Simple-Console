# Kontrakt: co mody i skrypty biorą z konsoli

> Stan 2026-11-20, z grepa po repo modów użytkownika i z kodu konsoli. Odświeżaj grepem przed każdą zmianą.

## Publiczne API (`CMS2026SimpleConsole.ConsoleAPI`)

| Członek | Kto używa |
|---|---|
| `RegisterCommand(string name, string description, Action<string[]> handler)` → `bool` | GlideRail, NPCGarageHelper, CMS2026_OXL, framework UI (`ui_list`, `ui_resize`); wszystkie przez refleksję po nazwie |
| `RegisterMod(assemblyName, displayName, author, description, gitHubUrl, nexusUrl, version)` → `bool` | GlideRail, inne (refleksja) |
| `Print(string message, string source = "")`, `Print(string message)` | GlideRail (refleksja: `GetMethod("Print", new[]{string, string})`), inne |
| `UnregisterCommand(string)`, `IsRegistered(string)` | (opisane w `apiReadme.md`) |
| `RegisterTest(string mod, string name, Func<string> run)`, `RegisterTestRoutine(string mod, string name, Func<IEnumerator> routine)`, `UnregisterTest(string mod, string name)` → `bool` | od 1.5.0, testy dla Agent Bridge `/test` (jeszcze nikt) |
| `internal static event OnPrint` | wewnętrzne |

Mody szukają typu przez `GetTypes()` / `GetType("CMS2026SimpleConsole.ConsoleAPI")`. **Pełna nazwa typu i nazwy metod są kontraktem.** Rejestracja tej samej nazwy drugi raz jest ignorowana; nazwy komend zapisywane małymi literami (`GlideRailPlay` → `gliderailplay`).

## Elementy niepubliczne używane refleksją (też kontrakt)

| Element | Kto | Po co |
|---|---|---|
| `ConsolePlugin.ConsoleComponent` (public static) → `.Renderer` → `.IsVisible` | GlideRail | nie pokazywać popupów, gdy konsola jest otwarta |
| `DevConsoleComponent.ExecuteCommand(string)` (**private**) | GlideRail 0.2.0 (`GlideConsoleBridge.Execute`) | komendy na keyframe'ach: linia wykonywana tak, jakby gracz wpisał ją i nacisnął Enter |

Brak publicznego "wykonaj komendę" to główny powód refleksji na prywatną metodę (`Docs/BACKLOG.md`).

## Szablon REPL (`ReplEvaluator`)

- Skrypt = ciało `public static void Execute()` w `public static class __Repl`; dostępne `Print` i `Log` (`Action<string>`). Wyjście trafia do konsoli i do `Latest.log`.
- Usingi w szablonie: `System`, `System.Linq`, `UnityEngine`, `UnityEngine.SceneManagement`, `UnityEngine.UI`, `System.Runtime.InteropServices`, `Il2CppCMS.Player`, `Il2CppCMS.Player.Controller`, `Il2CppCMS.Scenes.Loader`, `Il2CppCMS.Core.Car`, `Il2CppCMS.SaveSystem.Containers.Car`, `Il2CppInterop.Runtime` + zarejestrowane przez `ReplEvaluator.RegisterNamespace(string)`.
- Referencje: interop gry, MelonLoader, Il2CppInterop, Roslyn, **każdy DLL z `Mods/`** (log: `Mod ref added: …`).
- `runfile <ścieżka>`: ścieżka absolutna działa; względna od `Mods/CMS2026SimpleConsole/`. Wpisanie `nazwa.cs` = `runfile`.
- Helper `GpuPdh` (`GetUsage`, `Cleanup`) dostępny w każdym skrypcie (używa `perfmonitor.cs`).
- Od 1.5.0: `using static CMS2026SimpleConsole.AgentRepl;` i referencja do `CMS2026SimpleConsole.dll`: pomocniki `Args`, `Arg*`, `Vars`, `OutDir`, `OutPath`, `Result`, `Async`, `Frames`, `InGame`, `RenderView`, `SaveTex`, `FindCar`, `MatInfo` (publiczna klasa `AgentRepl`; nazwy są kontraktem ze skryptami agentów). Lokalna zmienna o tej samej nazwie w starym skrypcie przesłania pomocnika, więc stare skrypty działają.
- Agenci w innych repo kompilują skrypty w kopii tego szablonu (`Scripts/_check.sh`, np. w GlideRail): **zmiana szablonu = zaktualizować te kopie** (lista usingów jest w nich wpisana na sztywno).

## Komendy wbudowane, na których stoją skrypty i ścieżki GlideRail

`addtime`, `settime`, `timescale`, `addmoney`, `setmoney`, `tp`, `savetp`, `resetscene`, `removedemowalls`, `run`/`eval`, `runfile`. Zmiana nazwy albo składni łamie zapisane ścieżki GlideRail z komendami na keyframe'ach.

## Agent Bridge (od 1.4.0, kontrakt z agentami i `Scripts/game.sh` w repo modów)

Port `127.0.0.1:7891`, nagłówek `X-Agent-Token`, plik `Mods/CMS2026SimpleConsole/agent_token.txt`, endpointy `/status`, `/command`, `/eval`, `/log?since=N` i kształt JSON (`ok`, `output`, `errors`, `ms`, `logCursor`; `/log`: `from`, `next`, `end`, `truncated`, `lines`). Pola tylko dodawać. Komenda `agent_bridge on|confirm|off|status`. Opis: `Docs/Design/agentBridge.md`.

Od 1.5.0 (protokół `bridge: 2`): endpointy `/melonlog`, `/screenshot`, `/ui/panels|tree|find|click|type|key`, `/ugui/find|click`, `/cam`, `/wait`, `/tests`, `/test`, `/quit`, `/load`; plik `agent_cams.txt`; nowe pola w status i w odpowiedziach zadań (`melon`, `melonCursor`, `exceptions`, `result`, `outDir`); parametry `/eval` (`k=v`, `_out`, `_timeout`); cfg `agent_autoload_slot`. Kontrakt z `Docs/AgentBridge_ForAgents.md` i `Scripts/game.sh` (komendy `shot`, `ui`, `wait`, `mlog`, `test(s)`, `cam`, `ugui`, `quit`, `launch`, `waitgame`, `load`, `restart`, flagi `--text`, `--lines`, kody wyjścia 0/1/2).
