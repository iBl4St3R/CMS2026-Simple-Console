# CMS 2026 Simple Console
**Enhancing navigation, debugging, and mod interoperability for Car Mechanic Simulator 2026**
![version](https://img.shields.io/badge/version-1.5.2-blue)
![MelonLoader](https://img.shields.io/badge/MelonLoader-0.7.2-green)
---

## 📖 Overview
<img src="preview.png" align="right" width="400" alt="Console Preview">
**CMS 2026 Simple Console** is a lightweight yet powerful utility designed to bridge the gap between players, modders, and the game's internal systems. 

Built for the Unity 6 engine, it focuses on:
* **Navigation & Control:** Quickly move through scenes, manage cars, and bypass demo restrictions.
* **Mod Ecosystem:** A centralized **Mods Panel** to track installed modifications and their metadata.
* **Debugging & Inspection:** Real-time object inspection and data dumping to accelerate mod development.
* **Extensibility:** Public API allowing other mods to register custom commands and information.

---

## ✨ Key Features

### 🛠 Mod Management
The new **Mods Panel** automatically detects and lists installed mods. It pulls information like version, author, and documentation links directly from the assemblies.

### ⌨️ Advanced Input
* **Smart Autocomplete:** Press **Tab** to cycle through matching commands based on your current input.
* **Command History:** Use **Up/Down arrows** to navigate through the last 200 executed commands.

### 🎛 Video Profiles (needs UITK Framework)
Save your Video settings as named profiles and load them back. Open Settings > Video and press **1** (shown in the shortcut bar) or type `videoprofiles`. Type a name and click Save profile, or pick a profile and click Apply to menu. Apply only changes the values in the Video tab, so press Save in the game menu yourself. Profiles are stored in `Mods/CMS2026SimpleConsole/VideoProfiles/`. Without UITK Framework this feature is off; the console itself does not need the framework.


---

## 🚀 Optional Feature: C# REPL Runtime
For advanced users and developers, the console supports an optional **C# REPL** (the `run` command). This allows for real-time code execution to modify the game state on the fly.

**Note:** To keep the core mod lightweight, REPL requires manual installation of dependency libraries in the `UserLibs` folder.

---

## 🤖 Optional Feature: Agent Bridge (for modders using AI coding agents)
Agent Bridge lets an AI coding agent (for example Claude Code) running on your PC send console commands and REPL scripts to the running game and read the result, so you do not have to type every test command yourself.

**It is OFF by default.** While it is on, any program on this computer that has the access token can run commands and C# code in your game. Turn it off when you are done.

* **Turn on:** type `agent_bridge on`, read the warning, then type `agent_bridge confirm`. Or in the Config panel click the Agent Bridge button twice (OFF, CONFIRM, ON).
* **Turn off:** `agent_bridge off`. By default it also turns off when the game closes (`agent_bridge_off_on_exit = true`).
* **Local only:** the port listens on `127.0.0.1:7891` (change with `agent_bridge_port`), never on your network.
* **Token:** a new random token is written to `Mods/CMS2026SimpleConsole/agent_token.txt` each time it starts and deleted when it stops. Every request needs the header `X-Agent-Token`.
* **Visible:** the console title shows `AGENT LINK ON`, and every agent action is printed in the log with the `[AGENT]` tag.
* The game keeps running in the background while it is on, so the agent can work while you are in another window.

| Endpoint | What it does |
|---|---|
| `GET /status` | Console version, scene, game mode, game time, REPL ready, mods |
| `POST /command` | Body: console command line(s). Returns everything the command printed |
| `POST /eval` | Body: C# REPL script (same as `runfile`). Returns output, compile errors with script line numbers, exceptions |
| `GET /log?since=N` | Console log lines from cursor N (`since=-50` for the last 50 lines) |
| `GET /melonlog?since=N&grep=…&mod=…` | MelonLoader log lines of all mods (1.5.0) |
| `GET /screenshot` | PNG of the game view: `scale`, crop `x,y,w,h` or a UI element, `hideUi=1`, `rt=<RenderTexture>` (1.5.0) |
| `GET /ui/panels`, `/ui/tree`, `/ui/find` | UI Toolkit elements with text, position, visibility and text overflow (1.5.0) |
| `POST /ui/click`, `/ui/type`, `/ui/key` | Click, type and press keys in UI Toolkit like a player (1.5.0) |
| `POST /ui/scroll` | Turn the mouse wheel over an element, or scroll until an element is in view (`to=1`) (1.5.2) |
| `POST /wait` | Wait until the game is ready, a scene, a log line of any mod, game time, frames or a C# expression (1.5.0) |
| `GET /tests`, `POST /test` | Run self tests that mods registered with `ConsoleAPI.RegisterTest` (1.5.0) |
| `GET /ugui/find`, `POST /ugui/click` | Find texts and click buttons in game menus and windows (UGUI) like a player (1.5.0) |
| `POST /cam?action=save\|restore&name=…` | Save and restore the player position and camera view (1.5.0) |
| `POST /quit?save=1`, `POST /load?slot=N` | Save and quit; load a save slot from the title screen or menu (1.5.0) |

```
TOKEN=$(cat ".../Mods/CMS2026SimpleConsole/agent_token.txt")
curl -s -H "X-Agent-Token: $TOKEN" http://127.0.0.1:7891/status
curl -s -H "X-Agent-Token: $TOKEN" -d "addmoney 5000" http://127.0.0.1:7891/command
curl -s -H "X-Agent-Token: $TOKEN" --data-binary @probe.cs http://127.0.0.1:7891/eval
```
Responses are JSON, for example `{"ok":true,"output":["..."],"errors":[],"ms":12,"logCursor":345,"melon":[],"exceptions":[]}`. Since 1.5.0 every response also carries the MelonLoader lines (`melon`) and exceptions from that request, and REPL scripts get helpers such as `Args`, `Result`, `Async` and `RenderView`. Full guide for agents: `Docs/AgentBridge_ForAgents.md` on GitHub. One request runs at a time; a request the game does not finish within 30 s returns a timeout (its output still appears in `/log`). Bodies are limited to 256 KB.

---

## 🖥️ Console Commands
Press **F7** to toggle the console :

* **Tab** – Cycle through command suggestions
* **Up/Down Arrows** – Browse command history

* `run <C# code>` – Execute code (Requires Optional REPL Setup)
* `runfile script.cs` – Execute code from file (Requires Optional REPL Setup)
* `help` – Display list of available commands
* `find <name>` – Search for game objects by name
* `inspectobj` – Show detailed info about the object under the crosshair
* `dumpobj` – Copy object structure to clipboard
* `resetscene` – Reload the garage scene
* `scenes` – List all available scenes
* `addmoney [n]` – Add money (default: 10000)
* `setmoney <n>` – Set money to exact amount
* `addexp [n]` – Add EXP (default: 1000)
* `charspeed <n>` – Adjust player movement speed
* `fixcar <idx>` – Repair all car parts to 100%
* `stealcustomercar <idx>` – Take ownership of a customer car
* `showgaragecars` – List cars in the garage
* `showparkingcars` – List cars on the parking lot
* `removedemowalls` – Disable demo map restrictions
* `agent_bridge [on|confirm|off]` – Local control port for AI agents (see Agent Bridge above)
* `videoprofiles` – Open or close the Video Profiles panel in Settings > Video (needs UITK Framework)


---

## 📦 Installation & Update

### 1. Standard Installation
* Install **MelonLoader v0.7.2**.
* Download `CMS2026SimpleConsole.dll` from **[Releases](https://github.com/iBl4St3R/CMS2026-Simple-Console/releases)**.
* Place the file in your game's **`Mods`** folder.

### 2. Enabling REPL Support (Optional Add-on)
* Download the **[Optional REPL Dependencies](https://github.com/iBl4St3R/CMS2026-Simple-Console/releases/tag/Optional_REPL_Dependencies)**.
* Extract all DLLs to the game's **`UserLibs`** folder.
* Enable REPL in the console's in-game settings.

### 3. Clean Update (from v1.1.x or older)
To avoid conflicts with the new modular structure, please:
1. Delete `CMS2026SimpleConsole.dll` and the `CMS2026SimpleConsole` folder from **`Mods`**.
2. **If NOT using REPL**, delete these files from **`UserLibs`**: `Microsoft.CodeAnalysis.CSharp.dll`, `Microsoft.CodeAnalysis.dll`, `System.Collections.Immutable.dll`, `System.Reflection.Metadata.dll`, `System.Runtime.CompilerServices.Unsafe.dll`.
3. Install the new version as usual.

---

## ⚠️ Known Issues
**UI Toolkit not loading:** Windows **Smart App Control** may block MelonLoader's generated files.  
**Solution:** Set Smart App Control to **Off** in Windows Security.

---

## 📄 License
For modding and educational use only. Not affiliated with Red Dot Games.


