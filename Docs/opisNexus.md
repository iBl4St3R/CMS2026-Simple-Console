[center][size=6][b]CMS2027 Simple Console[/b][/size]
[i]In-game developer console for Car Mechanic Simulator 2027[/i][/center]

[line]

[center][color=orange][url=https://github.com/iBl4St3R/CMS2026-Simple-Console/releases][img]https://img.shields.io/badge/GitHub-Full%20Changelog-181717?style=for-the-badge&logo=github[/img][/url][/color][/center]

[center]
[color=skyblue][b]Version:[/b] 1.5.2[/color] | [color=green][b]MelonLoader:[/b] v0.7.2+[/color] | [color=orange][b]Game:[/b] CMS2027[/color]
[/center]

[color=yellow][b]□ NOTICE[/b][/color]
[quote]Once the full game is available to play, this tool will no longer support the demo in any capacity.[/quote]
[line]

[size=4][b]What is Simple Console?[/b][/size]

A lightweight developer console built for Car Mechanic Simulator 2027. Toggle it with [b]F7[/b] at any time: in the garage, in the car or in the menu.

Supports C# REPL scripting, command history, Tab autocomplete, mod integration API, and a built-in config panel. Everything runs on UIToolkit with an IMGUI fallback.

[color=orange][b]NEW in 1.5.0:[/b][/color]
[list]
[*][b]Agent Bridge 2[/b] for modders: your AI agent can now take screenshots, read and click the game UI, wait for events, read the logs of all mods, run mod self tests and even restart the game and load a save by itself. See the [b]Agent Bridge[/b] section below. Still OFF by default.[/*]
[*][b]Video Profiles[/b]: save your Video settings as named profiles and load them back (Settings > Video, key [b]1[/b], needs UITK Framework).[/*]
[*][b]summondelorian[/b]: a little something to relax, see below.[/*]
[/list]
[line]

[size=4][b]Roadmap[/b][/size]
One shared roadmap for all my CMS2027 mods. The picture shows the current stage, click it to open the full interactive roadmap.
[center][url=https://ibl4st3r.github.io/CMS2027ModdingRoadmap/Roadmap.html][img]https://raw.githubusercontent.com/iBl4St3R/CMS2027ModdingRoadmap/refs/heads/main/GLOBAL.png[/img][/url]
[url=https://ibl4st3r.github.io/CMS2027ModdingRoadmap/Roadmap.html][b]Open the roadmap[/b][/url][/center]
[line]

[size=4][b]Requirements[/b][/size]

[list]
[*]Car Mechanic Simulator 2027 (Demo or Full)[/*]
[*]MelonLoader v0.7.2+[/*]
[*][url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5]_CMS2026_UITK_Framework v0.3.1+[/url] (optional, for REPL scripts with UI and Video Profiles)[/*]
[/list]
[line]

[size=4][b]Basic Installation[/b][/size]
[list=1]
[*]Install MelonLoader v0.7.2 ([url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url])[/*]
[*]Place CMS2026SimpleConsole.dll and its folder in Mods/ [/*]
[*]Launch the game and press [b]F7[/b][/*]
[/list]
[line]
[center][size=5][b]📦 Full Installation / Vollständige Installation / Installation Complète / Instalación Completa / 完整安装 / Pełna Instalacja[/b][/size][/center]

🇬🇧 [b]English[/b]
[spoiler]
[b]Step 1: Install MelonLoader[/b]
You need the modding base. Install [url=https://melonwiki.xyz/]MelonLoader[/url] (v0.7.2 or newer) [[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]] for Car Mechanic Simulator 2027 before doing anything else.
[b]Step 2: Install Simple Console[/b]
Download the latest version of Simple Console from this page.
Place the [font=Courier New]CMS2026SimpleConsole.dll[/font] file directly into the [font=Courier New]Mods[/font] folder inside your main game directory.
[code]
📁 Game Folder
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]Step 3: Install REPL Dependencies[/b] [color=red](Mandatory for scripts)[/color]
Download the [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]Optional REPL Dependencies[/url] file from the mod page.
Extract the files and place them into the [font=Courier New]UserLibs[/font] folder inside your game directory.
[code]
📁 Game Folder
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]Step 4: Install the UITK Framework[/b]
Download the latest [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url].
Place the [font=Courier New]_CMS2026_UITK_Framework.dll[/font] file into your [font=Courier New]Mods[/font] folder.
[code]
📁 Game Folder
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]Step 5: Run the Scripts in-game![/b]
[list=1]
[*]Launch the game and load into your garage.[/*]
[*]Press [b]F7[/b] to open the Simple Console.[/*]
[*]Open the console's [b]Config[/b] panel and enable [b]C# REPL[/b].[/*]
[*]Type [font=Courier New]carspawner.cs[/font][/*]
[/list]
[/spoiler]

🇩🇪 [b]Deutsch[/b]
[spoiler]
[b]Schritt 1: MelonLoader installieren[/b]
Du brauchst die Modding-Basis. Installiere [url=https://melonwiki.xyz/]MelonLoader[/url] (v0.7.2 oder neuer)[[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]] für Car Mechanic Simulator 2027, bevor du etwas anderes tust.
[b]Schritt 2: Simple Console installieren[/b]
Lade die neueste Version der Simple Console von dieser Seite herunter.
Lege die Datei [font=Courier New]CMS2026SimpleConsole.dll[/font] direkt in den [font=Courier New]Mods[/font]-Ordner im Hauptverzeichnis des Spiels.
[code]
📁 Spielordner
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]Schritt 3: REPL-Abhängigkeiten installieren[/b] [color=red](Pflicht für Skripte)[/color]
Lade die [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]optionalen REPL-Abhängigkeiten[/url] von der Mod-Seite herunter.
Entpacke die Dateien und lege sie in den [font=Courier New]UserLibs[/font]-Ordner im Spielverzeichnis.
[code]
📁 Spielordner
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]Schritt 4: UITK Framework installieren[/b]
Lade das neueste [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url] herunter.
Lege die Datei [font=Courier New]_CMS2026_UITK_Framework.dll[/font] in deinen [font=Courier New]Mods[/font]-Ordner.
[code]
📁 Spielordner
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]Schritt 5: Skripte im Spiel ausführen![/b]
[list=1]
[*]Starte das Spiel und lade deine Garage.[/*]
[*]Drücke [b]F7[/b], um die Simple Console zu öffnen.[/*]
[*]Öffne das [b]Konfig[/b]-Panel der Konsole und aktiviere [b]C# REPL[/b].[/*]
[*]Tippe [font=Courier New]carspawner.cs[/font] [b]ODER[/b] [font=Courier New]perfmonitor.cs[/font] in die Konsole und drücke [b]Enter[/b], um die Tools zu starten![/*]
[/list]
[/spoiler]

🇫🇷 [b]Français[/b]
[spoiler]
[b]Étape 1 : Installer MelonLoader[/b]
Vous avez besoin de la base de modding. Installez [url=https://melonwiki.xyz/]MelonLoader[/url] (v0.7.2 ou plus récent)[[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]] pour Car Mechanic Simulator 2027 avant de faire quoi que ce soit d'autre.
[b]Étape 2 : Simple Console[/b]
Téléchargez la dernière version de Simple Console depuis cette page.
Placez le fichier [font=Courier New]CMS2026SimpleConsole.dll[/font] directement dans le dossier [font=Courier New]Mods[/font] situé dans le répertoire principal du jeu.
[code]
📁 Dossier du jeu
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]Étape 3 : Installer les dépendances REPL[/b] [color=red](Obligatoire pour les scripts)[/color]
Téléchargez le fichier des [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]dépendances REPL optionnelles[/url] depuis la page du mod.
Extrayez les fichiers et placez-les dans le dossier [font=Courier New]UserLibs[/font] de votre répertoire de jeu.
[code]
📁 Dossier du jeu
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]Étape 4 : Installer le framework UITK[/b]
Téléchargez le dernier [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url].
Placez le fichier [font=Courier New]_CMS2026_UITK_Framework.dll[/font] dans votre dossier [font=Courier New]Mods[/font].
[code]
📁 Dossier du jeu
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]Étape 5 : Lancer les scripts en jeu ![/b]
[list=1]
[*]Lancez le jeu et chargez votre garage.[/*]
[*]Appuyez sur [b]F7[/b] pour ouvrir la Simple Console.[/*]
[*]Ouvrez le panneau [b]Config[/b] de la console et activez [b]C# REPL[/b].[/*]
[*]Tapez [font=Courier New]carspawner.cs[/font] [b]OU[/b] [font=Courier New]perfmonitor.cs[/font] dans la console et appuyez sur [b]Entrée[/b] pour lancer les outils ![/*]
[/list]
[/spoiler]

🇪🇸 [b]Español[/b]
[spoiler]
[b]Paso 1: Instalar MelonLoader[/b]
Necesitas la base de modding. Instala [url=https://melonwiki.xyz/]MelonLoader[/url] (v0.7.2 o más reciente)[[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]] para Car Mechanic Simulator 2027 antes de hacer cualquier otra cosa.
[b]Paso 2: Instalar Simple Console[/b]
Descarga la última versión de Simple Console desde esta página.
Coloca el archivo [font=Courier New]CMS2026SimpleConsole.dll[/font] directamente en la carpeta [font=Courier New]Mods[/font] dentro del directorio principal del juego.
[code]
📁 Carpeta del juego
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]Paso 3: Instalar las dependencias REPL[/b] [color=red](Obligatorio para los scripts)[/color]
Descarga el archivo de [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]dependencias REPL opcionales[/url] desde la página del mod.
Extrae los archivos y colócalos en la carpeta [font=Courier New]UserLibs[/font] dentro del directorio del juego.
[code]
📁 Carpeta del juego
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]Paso 4: Instalar el framework UITK[/b]
Descarga el último [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url].
Coloca el archivo [font=Courier New]_CMS2026_UITK_Framework.dll[/font] en tu carpeta [font=Courier New]Mods[/font].
[code]
📁 Carpeta del juego
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]Paso 5: ¡Ejecutar los scripts en el juego![/b]
[list=1]
[*]Inicia el juego y carga tu garaje.[/*]
[*]Pulsa [b]F7[/b] para abrir la Simple Console.[/*]
[*]Abre el panel [b]Config[/b] de la consola y activa [b]C# REPL[/b].[/*]
[*]Escribe [font=Courier New]carspawner.cs[/font] [b]O[/b] [font=Courier New]perfmonitor.cs[/font] en la consola y pulsa [b]Enter[/b] para iniciar las herramientas.[/*]
[/list]
[/spoiler]

🇨🇳 [b]中文[/b]
[spoiler]
[b]第 1 步：安装 MelonLoader[/b]
你需要先安装模组基础框架。在执行其他操作之前，请为《Car Mechanic Simulator 2027》安装 [url=https://melonwiki.xyz/]MelonLoader[/url]（v0.7.2 或更新版本）[[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]]。
[b]第 2 步：安装 Simple Console[/b]
从本页面下载最新版本的 Simple Console。
将 [font=Courier New]CMS2026SimpleConsole.dll[/font] 文件直接放入游戏主目录下的 [font=Courier New]Mods[/font] 文件夹中。
[code]
📁 游戏目录
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]第 3 步：安装 REPL 依赖项[/b] [color=red]（运行脚本必需）[/color]
从模组页面下载 [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]可选 REPL 依赖项[/url] 文件。
解压文件并将其放入游戏目录下的 [font=Courier New]UserLibs[/font] 文件夹中。
[code]
📁 游戏目录
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]第 4 步：安装 UITK 框架[/b]
下载最新版本的 [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url]。
将 [font=Courier New]_CMS2026_UITK_Framework.dll[/font] 文件放入你的 [font=Courier New]Mods[/font] 文件夹中。
[code]
📁 游戏目录
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]第 5 步：在游戏中运行脚本！[/b]
[list=1]
[*]启动游戏并进入你的车库。[/*]
[*]按下 [b]F7[/b] 键打开 Simple Console。[/*]
[*]打开控制台的 [b]Config[/b] 面板并启用 [b]C# REPL[/b]。[/*]
[*]在控制台中输入 [font=Courier New]carspawner.cs[/font] [b]或[/b] [font=Courier New]perfmonitor.cs[/font]，然后按 [b]Enter[/b] 键启动工具！[/*]
[/list]
[/spoiler]

🇵🇱 [b]Polski[/b]
[spoiler]
[b]Krok 1: Zainstaluj MelonLoader[/b]
Potrzebujesz bazy do modowania. Zainstaluj [url=https://melonwiki.xyz/]MelonLoader[/url] (v0.7.2 lub nowszy)[[url=https://www.nexusmods.com/carmechanicsimulator2027/articles/23]Installation Guide[/url]] dla Car Mechanic Simulator 2027, zanim zrobisz cokolwiek innego.
[b]Krok 2: Zainstaluj Simple Console[/b]
Pobierz najnowszą wersję Simple Console z tej strony.
Umieść plik [font=Courier New]CMS2026SimpleConsole.dll[/font] bezpośrednio w folderze [font=Courier New]Mods[/font] wewnątrz głównego katalogu gry.
[code]
📁 Folder gry
┗ 📁 Mods
       📄 CMS2026SimpleConsole.dll
       📁 CMS2026SimpleConsole
             📄 apiReadme.md
             📄 carspawner.cs
             📄 PerfMonitor.cs
             📄 SampleScript.cs[/code]

[b]Krok 3: Zainstaluj zależności REPL[/b] [color=red](Wymagane do skryptów)[/color]
Pobierz plik [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/2?tab=files&file_id=16]opcjonalnych zależności REPL[/url] ze strony moda.
Rozpakuj pliki i umieść je w folderze [font=Courier New]UserLibs[/font] wewnątrz katalogu gry.
[code]
📁 Folder gry
┗ 📁 UserLibs
       📄 Microsoft.CodeAnalysis.CSharp.dll
       📄 Microsoft.CodeAnalysis.dll
       📄 System.Collections.Immutable.dll
       📄 System.Reflection.Metadata.dll
       📄 System.Runtime.CompilerServices.Unsafe.dll[/code]

[b]Krok 4: Zainstaluj framework UITK[/b]
Pobierz najnowszy [url=https://www.nexusmods.com/carmechanicsimulator2027/mods/5?tab=files]UITK Framework[/url].
Umieść plik [font=Courier New]_CMS2026_UITK_Framework.dll[/font] w swoim folderze [font=Courier New]Mods[/font].
[code]
📁 Folder gry
┗ 📁 Mods
       📄 _CMS2026_UITK_Framework.dll[/code]

[b]Krok 5: Uruchom skrypty w grze![/b]
[list=1]
[*]Uruchom grę i wejdź do swojego garażu.[/*]
[*]Naciśnij [b]F7[/b], aby otworzyć Simple Console.[/*]
[*]Otwórz panel [b]Config[/b] w konsoli i włącz [b]C# REPL[/b].[/*]
[*]Wpisz [font=Courier New]carspawner.cs[/font] [b]LUB[/b] [font=Courier New]perfmonitor.cs[/font] w konsoli i naciśnij [b]Enter[/b], aby uruchomić narzędzia![/*]
[/list]
[/spoiler]
[line]


[size=4][b]Controls[/b][/size]

[b]F7[/b] — Toggle console
[b]Tab[/b] — Cycle through autocomplete suggestions
[b]Up / Down[/b] — Browse command history (last 200 commands)
[b]Enter[/b] — Submit command

[line]

[size=4][b]Commands[/b][/size]

[b]help[/b] — List all available commands
[b]addmoney [n][/b] — Add money (default 10000)
[b]setmoney <n>[/b] — Set exact money amount
[b]addexp [n][/b] — Add EXP (default 1000)
[b]charspeed <n>[/b] — Set player walk speed
[b]allskills[/b] — Unlock all player skills
[b]timescale <n>[/b] — Set game speed (0.1–10.0)
[b]settime <HHMM>[/b] — Set in-game time (e.g. [font=Courier New]settime 1320[/font])
[b]addtime <n>[/b] — Skip forward/back N hours
[b]savetp <name>[/b] — Save current position as teleport
[b]tp <name>[/b] — Teleport to saved position
[b]listtp[/b] — List all saved teleports
[b]removetp <name>[/b] — Remove a saved teleport
[b]stealcustomercar <idx>[/b] — Take ownership of a customer car
[b]showgaragecars[/b] — List cars in the garage
[b]showparkingcars[/b] — List cars on the parking lot
[b]removedemowalls[/b] — Disable demo map restrictions
[b]resetscene[/b] — Reload the garage scene
[b]save[/b] — Save current game state
[b]find <name>[/b] — Search GameObjects by name
[b]inspectobj[/b] — Inspect object under the crosshair
[b]dumpobj[/b] — Copy object hierarchy to clipboard
[b]gamelocation[/b] — Open game install folder
[b]savelocation[/b] — Open save files folder
[b]modslocation[/b] — Open Mods folder
[b]carslocation[/b] — Open StreamingAssets/Cars folder
[b]run / eval <C# code>[/b] — Execute C# code [i](REPL required)[/i]
[b]runfile script.cs[/b] — Run script from mod folder [i](REPL required)[/i]
[b]agent_bridge [on|confirm|off][/b] — Local connection for AI coding agents (see Agent Bridge below)
[b]videoprofiles[/b] — Open or close the Video Profiles panel in Settings > Video [i](UITK Framework required)[/i]
[b]summondelorian [gate][/b] — The DeLorean Time Machine flies to you, alias [font=Courier New]delorian[/font] [i](Import Any Car required)[/i]
[b]flycar[/b] — Flight mode for any car you drive (CapsLock in the car)

[line]

[size=4][b]REPL Scripts[/b][/size]

Two ready-to-use scripts are included, run them by typing their filename directly.

[size=3][b]perfmonitor.cs[/b][/size]

Real-time performance overlay: FPS counter, frame time graph and GPU utilization readout. Built on top of the [font=Courier New]GpuPdh[/font] helper that is available in every REPL script by default.

[center]
[i]  [img]https://staticdelivery.nexusmods.com/mods/9031/images/2/2-1776255979-289547760.gif[/img] [/i][/center]

[list]
[*]Live FPS and frame time chart[/*]
[*]GPU 3D engine utilization via Windows PDH (NVIDIA / AMD / Intel)[/*]
[*]Spike detection[/*]
[*]Type [font=Courier New]perfmonitor.cs[/font] in console to launch[/*]
[/list]
[size=3][b]carspawner.cs[/b][/size]

Full car management panel: browse all available cars, spawn them into the garage, inspect live car data, and modify it in real time.


[center][i][img]https://staticdelivery.nexusmods.com/mods/9031/images/2/2-1776255968-1370469461.gif[/img][/i][/center]

[list]
[*]One-click spawn into garage or parking[/*]
[*]Live inspector: change color, dust level, and all individual part states on the fly[/*]
[*]Parking lot list with remove[/*]
[*]Type [font=Courier New]carspawner.cs[/font] in console to launch[/*]
[/list]
[line]

[size=4][b]summondelorian (just for fun)[/b][/size]

[youtube]PAeyEYLTwkw[/youtube]

Type [font=Courier New]delorian[/font] and the DeLorean Time Machine from [b]Import Any Car[/b] flies to you, lands and waits. Get in, press [b]CapsLock[/b] and fly: [b]Space[/b] up, [b]Ctrl[/b] down, [b]Shift[/b] turbo, fly down low to drive again. [font=Courier New]flycar[/font] does the same for any car. Needs Import Any Car with the DeLorean DMC-12 installed.

[line]

[size=4][b]Agent Bridge (for modders, updated in 1.5.0)[/b][/size]
[size=4][b][img width=777]https://staticdelivery.nexusmods.com/mods/9031/images/2/2-1796217923-206409514.gif[/img][/b][/size]

[b]What is it?[/b]
Agent Bridge connects Simple Console to an AI coding agent that runs on your own PC, for example [b]Claude Code[/b], Codex or Cursor. The agent sends console commands and C# REPL scripts to the running game and reads the result by itself. You only start the game and say what to test.

[color=yellow][b]If you only play the game, you do not need it.[/b][/color] Agent Bridge is OFF by default and changes nothing until you turn it on.

[b]New in 1.5.0[/b]
[list]
[*][b]Screenshots[/b] of the game view (scale, crop, crop to a UI element, hide UI).[/*]
[*][b]UI inspection and input[/b]: UI Toolkit and game menus (UGUI): find elements and texts, click, type and press keys like a player.[/*]
[*][b]Waiting[/b] for a scene, the game being ready, a log line of any mod, game time, frames or a C# expression.[/*]
[*][b]Logs of all mods[/b]: every response also carries the MelonLoader lines and exceptions from that request.[/*]
[*][b]Restart without help[/b]: save and quit, load a save slot; camera shots saved by name survive a restart.[/*]
[*][b]Mod self tests[/b]: register them with [font=Courier New]ConsoleAPI.RegisterTest[/font], the agent runs them.[/*]
[*][b]REPL helpers[/b] in every script: [font=Courier New]Args[/font], [font=Courier New]Vars[/font], [font=Courier New]Result[/font], [font=Courier New]Async[/font], [font=Courier New]RenderView[/font] and more.[/*]
[/list]
[b]How it works[/b]
[list]
[*]The console opens a small local server on [font=Courier New]127.0.0.1:7891[/font]. Only programs on your own computer can reach it, never your network or the internet.[/*]
[*]Each time it starts, a new random access token is written to [font=Courier New]Mods/CMS2026SimpleConsole/agent_token.txt[/font]. Every request must send this token. The file is deleted when the bridge stops.[/*]
[*]While it is on, the console title shows [color=orange][b]● AGENT LINK ON[/b][/color] and every agent action is printed in the console log with the [font=Courier New][AGENT][/font] tag, so you always see what the agent does.[/*]
[*]The game keeps running when it is in the background (alt tab), so the agent can work while you are in your code editor.[/*]
[/list]
[b]How to connect your agent[/b]
[list=1]
[*]Start the game through Steam and load your garage.[/*]
[*]Press [b]F7[/b] and type [font=Courier New]agent_bridge on[/font]. Read the warning, then type [font=Courier New]agent_bridge confirm[/font].
Or open the [b]Config[/b] panel and click the [b]Agent Bridge[/b] button twice (OFF, CONFIRM, ON).[/*]
[*]For C# scripts the REPL must work: REPL Dependencies installed and [b]C# REPL[/b] enabled in Config. Console commands work without it.[/*]
[*]Tell your agent how to reach the game. Copy the text below into its project instructions file ([font=Courier New]CLAUDE.md[/font], [font=Courier New]AGENTS.md[/font] or similar). Replace [font=Courier New]<GAME FOLDER>[/font] with your game folder.[/*]
[*]Ask the agent to check the connection (it should call [font=Courier New]/status[/font]). From now on you can ask it to test your mod in the game.[/*]
[/list]
[spoiler]
[code]
## Testing in the running game (Simple Console Agent Bridge 1.5.0+)
While Agent Bridge is on, the game listens on http://127.0.0.1:7891
Token: read it from "<GAME FOLDER>/Mods/CMS2026SimpleConsole/agent_token.txt"
(it changes every time the bridge starts) and send it in the header X-Agent-Token.

GET  /status              version, scene, ready (game ready to test), mods, endpoints
POST /command             body = console command line(s); returns what they printed
POST /eval                body = C# REPL script (same format as runfile scripts)
GET  /log?since=N         console log from cursor N (since=-50 = last 50 lines)
GET  /melonlog?since=N    MelonLoader log of all mods (&grep=, &mod=)
GET  /screenshot          PNG of the game view (scale, crop, hideUi=1); returns path
GET  /ui/find, /ui/tree   UI Toolkit elements; POST /ui/click, /ui/type, /ui/key
GET  /ugui/find           texts in game menus; POST /ugui/click
POST /wait                wait for ready=1, scene=, log=, melon=, frames=, gameTime=
GET  /tests, POST /test   run self tests registered by mods
POST /cam?action=save|restore&name=X   player position and view
POST /quit?save=1, POST /load?slot=N   restart the game without the user

Responses are JSON: {"ok":true,"output":[...],"errors":[...],"melon":[...],"exceptions":[...]}
ok:false means something is in "errors" (unknown command, compile error, exception).
Full endpoint list: README on https://github.com/iBl4St3R/CMS2026-Simple-Console

Rules:
- One request at a time, 30 s limit, body limit 256 KB. Use Print(...) or Result(...) in scripts.
- Before testing, wait for "ready": true in /status (or POST /wait ready=1).
- After rebuilding a mod the game must be restarted (/status shows rebuiltSinceStart).
- No token file or no answer: ask me to turn on Agent Bridge (agent_bridge on, then agent_bridge confirm).
- Ask me before tests that change the game state (money, cars, saves).
- Do not turn Agent Bridge off unless I ask.[/code]
[/spoiler]

A ready helper script for Git Bash ([font=Courier New]Scripts/game.sh[/font]: status, cmd, eval, shot, ui, wait, test, restart and more) is on [url=https://github.com/iBl4St3R/CMS2026-Simple-Console]GitHub[/url]. If your game is not in the default Steam folder, set [font=Courier New]GAME_DIR[/font] before using it.

[b]Keep it on between game starts[/b]
By default the bridge turns itself off when the game closes. If you work with an agent every day, set [b]Turn Agent Bridge off when the game closes[/b] to OFF in the Config panel. It will then start by itself at every launch (the AGENT LINK ON mark is still shown).

[b]Turn it off[/b]
Type [font=Courier New]agent_bridge off[/font], or click the button in Config, or just close the game (default setting).

[color=red][b]Safety[/b][/color]
[quote]While Agent Bridge is on, any program on this computer that can read the token file can run console commands and C# code in your game. Turn it on only when you work with an agent, turn it off when you are done, and never share [font=Courier New]agent_token.txt[/font]. Make a backup of your save before letting an agent run tests that change the game.[/quote]
[line]

[size=5][b]KNOWN BUGS[/b][/size]

[list]
[*][b]Centered Cursor Bug:[/b]
While driving, entering the game menu ([b]ESC[/b]) might cause the cursor to "stick" to the center of the screen.
[b]Workaround:[/b] Simply open the console ([b]F7[/b]). This releases the cursor, allowing you to move it normally.[/*]
[/list]
[size=4][b]Mod Integration[/b][/size]

Other mods can register commands and appear in the Mods panel without a hard dependency:

[code]
var api = AppDomain.CurrentDomain.GetAssemblies()
.SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
.FirstOrDefault(t => t.FullName == "CMS2026SimpleConsole.ConsoleAPI");

// Register a command
api?.GetMethod("RegisterCommand")
?.Invoke(null, new object[] {
"mymod_hello", "Says hello", (Action<string[]>)(args => { }) });

// Register your mod in the Mods panel
api?.GetMethod("RegisterMod")
?.Invoke(null, new object[] {
"MyModAssembly", "My Mod", "Author",
"Does cool things",
"https://github.com/...",
"https://nexusmods.com/...",
null });

// Print to console output
api?.GetMethod("Print", new[] { typeof(string), typeof(string) })
?.Invoke(null, new object[] { "Hello from MyMod!", "MyMod" });[/code]
[line]

[center]Made by [b]Blaster[/b] · [url=https://github.com/iBl4St3R/CMS2026-Simple-Console]GitHub[/url][/center]
