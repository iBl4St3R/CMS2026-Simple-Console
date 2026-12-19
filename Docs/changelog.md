Version 1.5.2
Fixed
"save" now saves the whole game the same way the game's own autosave does. Before, the in game clock and parcels were saved in an old state, so after loading a delivery could be gone while the money was already spent. "resetscene" and "unstore" use the same full save.
"resetscene" reloads the garage again. It saved the game but the reload itself failed with an error.
"save" reports success only after the game confirms that saving has finished.
Agent Bridge: save and quit does not close the game if saving failed.
New (Agent Bridge)
Mouse wheel in UI Toolkit: scroll over an element or until an element is in view (POST /ui/scroll). /ui/find shows when an element is out of view ("clipped").
Compatibility
No changes to command names, APIs or the REPL template.
Version 1.5.1
Fixed
"delorian" / "summondelorian" now uses the DeLorean Time Machine shown as Version 4 in the Import Any Car window. The one already in your garage flies to you instead of a second car being spawned; if there is none, Version 4 is spawned.
Flying the Version 4 Time Machine: the light trails come from the rear vents again (they came from the tail lights).
Compatibility
No changes to commands, APIs or the REPL template.
Version 1.5.0
New: Agent Bridge 2 (for modders who test with an AI coding agent)
Screenshots of the game view (GET /screenshot).
UI Toolkit and game menus (UGUI): find, click, type and press keys like a player (/ui/*, /ugui/*).
Waiting for a scene, game ready, a log line of any mod, game time or frames (POST /wait).
Logs of all mods (GET /melonlog); every response also includes MelonLoader lines and exceptions.
Restart without help: save and quit (POST /quit), load a save slot (POST /load), camera shots by name (/cam).
Mod self tests: ConsoleAPI.RegisterTest, run by the agent with POST /test.
REPL helpers in every script: Args, Vars, Result, Async, RenderView, SaveTex, FindCar, MatInfo.
/status shows whether the game is ready, a session id, mod DLL dates and graphics settings.
New: Video Profiles (needs UITK Framework)
Save Video settings as named profiles and load them back: Settings > Video, key 1 or "videoprofiles". Nothing is saved until you press Save in the game menu.
New: summondelorian (just for fun)
"delorian" calls the DeLorean Time Machine from Import Any Car; get in and press CapsLock to fly. "flycar" lets any car fly.
Compatibility
No changes to existing commands or APIs. Existing mods and scripts work as before.
Version 1.4.0
New: Agent Bridge (optional, OFF by default)
Lets an AI coding agent on your PC (for example Claude Code) send console commands and C# REPL scripts to the running game and get the result back. Made for modders who test mods with an AI agent, so you no longer have to type every test command yourself.
Turn on with "agent_bridge on" and then "agent_bridge confirm", or with the Agent Bridge button in the Config panel (click twice: OFF, CONFIRM, ON). Turn off with "agent_bridge off".
Local only: listens on 127.0.0.1:7891, never on your network. A new random access token is created in Mods/CMS2026SimpleConsole/agent_token.txt each time it starts and is deleted when it stops.
The console title shows "AGENT LINK ON" while it is on, and every agent action is printed in the log with the [AGENT] tag.
By default it turns itself off when the game closes. Set "Turn Agent Bridge off when the game closes" to OFF in the Config panel to keep it on between game starts.
While it is on, the game keeps running when it is in the background (alt tab), so the agent can work while you are in another window.
Endpoints: GET /status, POST /command, POST /eval, GET /log. See the mod description or README for how to connect your agent.
Improved
REPL compile errors now also show the line number in your script ([script line N]).
"Copy Log" now copies plain text without color tags.
REPL_CONTEXT.md (REPL guide for AI assistants) updated to the current script template.
Fixed
"carslocation" opens the Cars folder of CMS 2027 (it looked for the old 2026 folder).
Compatibility
No changes to the mod API, the REPL template or command names. Existing mods and scripts work as before.
Version 1.3.2
Fixed mod name
Updated carspawner.cs: Added 2 new cars
Fixed mod initialization/activation: Adjusted code to match modified assembly methods in the demo version
Version 1.3.1
github
Version 1.3.0
view on github
Version 1.2.0
Mods Panel: Added a new tab that lists all your installed mods with their version, author, and links.
Autocomplete (Tab): You can now press Tab to cycle through commands that match what you're typing.
Command History: Use the Up/Down arrows to quickly find your previous commands (stores up to 200).
Optional REPL: The C# run feature is now optional. Toggle it in the settings if you need it (requires UserLibs files).
Fixes & Tweaks
UI Improvements: Fixed text alignment in the title bar and input field for a cleaner look.
Performance Boost: The console now handles log limits better, separating what's kept in memory from what's actually rendered.
Live Updates: Config changes (like log limits) now apply instantly without needing a restart.
For Modders
Added ConsoleAPI.RegisterMod() so other mods can easily show up in the new Mods panel.
Version 1.1.0
New Features — Console & UI
- Config panel — in-game configuration panel with full settings support; all options can be changed without editing the .cfg file manually
- About panel — credits, links to GitHub and Nexus Mods etc
- Renderer switcher — select between UIToolkit and IMGUI renderer directly from the console UI
- Click-to-copy — click any log line to instantly copy it to clipboard (UIToolkit only)
- Unity Rich Text support — log lines with embedded color tags from the game engine are rendered correctly
- Image support — UIToolkit renderer supports embedded textures
New Features — Functionality
- Unity log capture — the console can now intercept and display all Unity engine logs including warnings, errors, and exceptions; configurable via config panel
- Standalone input lock — new keybind to lock game input independently of the console visibility, with conflict resolution rules when the console is also open
- runfile <script.cs> — execute C# scripts directly from the mod folder without copy-pasting code into the console
- External mod support — other mods can register their own commands into the console, both via direct reference and via reflection (no hard dependency required)
New Commands
- helpadv — show advanced commands in a separate list
- exit — quit the game
- save — save the current game state
- gamelocation — open the game installation folder in Explorer
- savelocation — open the save files folder in Explorer
- modslocation — open the Mods folder in Explorer
- carslocation — open the StreamingAssets/Cars folder in Explorer
Developer
- SampleScript.cs included in the release — demonstrates REPL capabilities including player info, car inspection, raycast and money/EXP commands
- Mod integration guide included — full documentation on how other mods can hook into the console
Bug Fixes
- Fixed overlapping log labels caused by multiline Unity log entries containing n
- Fixed UIToolkit ghost panel remaining visible on screen when renderer initialization failed mid-build
- Fixed Clickable constructor crash in AppendLabel when UIToolkit attempted to attach click handlers to Labels