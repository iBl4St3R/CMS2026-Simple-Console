# Agent Bridge: instrukcja dla agentów z innych repo

> Dla agenta pracującego nad modem do Car Mechanic Simulator 2027 (BlastCoreOS, ImportAnyCar, OXL, GlideRail, NPCGarageHelper…). Simple Console wystawia działającą grę na lokalnym porcie: **sam wysyłasz komendy i skrypty C#, robisz zrzuty ekranu, czytasz i klikasz UI Toolkit, czekasz na warunki, restartujesz grę i wczytujesz zapis**, bez proszenia użytkownika.
>
> **Stan: Simple Console 1.5.0 (Bridge protokół 2), 2026-12-12, sprawdzone w grze** (poza wyjątkami w sekcji 9). Szczegóły techniczne: `Docs/Design/agentBridge.md` w tym repo.

Skrypt: `C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh` (Git Bash; wołaj ścieżką absolutną z dowolnego katalogu). Niżej `game.sh` = ta ścieżka.

## 1. Czy gra odpowiada

```
bash game.sh status
```

| Pole | Znaczenie |
|---|---|
| `ready` | **Gra gotowa do testu**: w garażu i scena dokończona (linia gry `[SceneLoader] … Scene loading done`, ten sam sygnał co BlastCoreOS). Używaj tego zamiast `inGame`. |
| `inGame` | jest `TimeManager`; uwaga: `true` już na ekranie ładowania |
| `loading`, `readyForS` | ekran ładowania; ile sekund scena jest gotowa |
| `console`, `bridge`, `endpoints[]` | wersja konsoli, protokół Bridge (2 = 1.5.0), lista endpointów: sprawdź, czy to, czego chcesz użyć, istnieje |
| `sessionId`, `gameStartedUtc`, `uptimeS` | **zmiana `sessionId` = gra była restartowana** (auta w innych miejscach, `Vars` puste, kursory od zera) |
| `melons[]` | mody: `name`, `version`, `dll`, `dllModifiedUtc`, `rebuiltSinceStart` (**`true` = DLL na dysku nowszy niż wczytany: potrzebny restart**) |
| `graphics` | `quality`, `resolution`, `fullScreenMode`, `vSync`, `targetFps`, `msaa`, `pipeline`, `fps` (od nich zależą rendery) |
| `scene`, `scenes`, `gameMode`, `gameTime`, `gameDay`, `timeScale`, `replReady`, `consoleVisible`, `logCursor`, `melonCursor`, `busy`, `statusAgeMs` | jak w 1.4.0; `busy` = trwa zadanie wieloklatkowe; duże `statusAgeMs` = gra nie odświeża klatek |

Brak `agent_token.txt` albo brak odpowiedzi (kod wyjścia 2): gra nie działa albo Bridge wyłączony. Jeśli gra nie działa, możesz ją uruchomić sam (sekcja 6). Jeśli działa, a Bridge jest wyłączony: poproś użytkownika o `agent_bridge on` + `agent_bridge confirm`.

## 2. `game.sh`: wszystkie komendy

Flagi na początku: `--text` (czytelnie: output, `ERROR:`, `EXCEPTION:`, `MELON:`, potem pola), `--lines` (samo output / linie logu). Kod wyjścia: **0** ok, **1** `ok:false`, **2** brak gry/Bridge. Parametry `k=v` idą do zapytania (URL-encoding robi skrypt). Ścieżki plików Windows (`C:\…`) i uniksowe działają.

| Co | Wywołanie |
|---|---|
| Stan | `game.sh status` |
| Komenda konsoli | `game.sh cmd "addmoney 5000"` (kilka linii = kilka komend) |
| Skrypt REPL | `game.sh eval probe_x.cs car=car_ferrari458 sub=0 [--out <folder>] [--timeout 60]` |
| Krótki kod | `game.sh evals 'Print(Time.timeScale.ToString());' [k=v]` (jedna linia bez średnika = wyrażenie; dwie linie = instrukcje) |
| Log konsoli | `game.sh log [since]` (domyślnie ostatnie 50) |
| **Log MelonLoadera (wszystkie mody)** | `game.sh mlog [since] [regex] [mod]`, np. `game.sh --lines mlog -200 'IAC:PARTS'` |
| **Zrzut ekranu** | `game.sh shot [plik] [scale=0.5] [x= y= w= h=] [name=…/text=…/path=… pad=8] [hideUi=1] [hideConsole=0] [rt=<RenderTexture>] [--out <folder>]` |
| **UI Toolkit** | `game.sh ui panels`, `ui tree [panel=] [root=] [depth=]`, `ui find text=Sell`, `ui click name=…`, `ui scroll text=… dy=5`, `ui scroll to text=…` (1.5.2), `ui type name=… -- "tekst"`, `ui key key=Enter` |
| **Czekanie** | `game.sh wait ready=1 timeout=60`, `game.sh wait 'melon=\[BlastCoreOS:BANK\].*rate paid' timeout=60`, `game.sh wait timeout=20 -- 'FindCar("car_x") != null'` |
| **Testy modów** | `game.sh tests`, `game.sh test BlastCoreOS [nazwa]` |
| **Wyjście z gry** | `game.sh quit [save]` |
| **Start gry** | `game.sh launch` (Steam), `game.sh waitgame [s]` |
| **Wczytanie zapisu** | `game.sh load <slot\|nazwa>` (z ekranu tytułowego lub menu) |
| **Pełny restart** | `game.sh restart [save] [--build '<komenda>'] [--load N]` |
| **Ujęcie kamery** | `game.sh cam save <nazwa>`, `cam restore <nazwa>`, `cam list`, `cam delete <nazwa>` |
| **Klik w UGUI (menu gry, okna gry)** | `game.sh ugui find text=Continue [contains=1] [name=…]`, `game.sh ugui click text=Continue | name=… | x= y=` |

Każda odpowiedź `/command`, `/eval` i reszty zadań w grze ma pola:
`ok`, `output[]` (konsola: `Print`, `ConsoleAPI.Print`, komunikaty komend, wyjątki Unity), `errors[]`, `ms`, `logCursor`, **`melon[]`** (linie MelonLoadera innych modów z czasu żądania, np. `[19:01:15.556] [BlastCoreOS] [BlastCoreOS:BANK] …`, maks. 300), `melonCursor`, **`exceptions[]`** (`[Unity:EXC]`, `[Unity:ERR]`, błędy MelonLoadera z tego żądania). **Jedno wywołanie = wynik + logi moda + wyjątki**, bez grepowania `Latest.log`.

## 3. Skrypty REPL: nowe pomocniki (bez prefiksu, w każdym skrypcie)

Szablon ma od 1.5.0 `using static CMS2026SimpleConsole.AgentRepl;`. Zasady pisania skryptów: `C:/Users/usmat/source/repos/CMS2026-Simple-Console/REPL_CONTEXT.md`.

**Zanim napiszesz sondę**, sprawdź, czy ktoś już tego nie zbadał: `bash C:/Users/usmat/source/repos/_AgentHub/scripts/find.sh <słowa>` (skrypty i notatki ze wszystkich repo). Cudzy skrypt przeczytaj przed uruchomieniem.

| Pomocnik | Co robi |
|---|---|
| `Args`, `Arg("k", def)`, `ArgInt`, `ArgFloat`, `ArgBool` | argumenty z `game.sh eval plik.cs k=v` (klucze bez wielkości liter, liczby w kulturze niezmiennej). **Jeden plik sondy zamiast kopii i `sed`.** |
| `Vars["klucz"]` | słownik żywy między skryptami do restartu gry (np. `Vars["win"] = okno`). Obiekty Unity w nim mogą zostać zniszczone: sprawdzaj `== null`. |
| `OutDir`, `OutPath("plik.png")` | folder wyjścia podany przez agenta (`--out`, czyli `_out=`); domyślnie `Mods/CMS2026SimpleConsole/AgentShots`. **Bez ścieżek scratchpada na sztywno.** |
| `Result(obj)` | pole `result` w odpowiedzi jako czysty JSON (liczby, tekst, listy, słowniki, typy anonimowe `new { a = 1 }`, `Vector2/3`, `Rect`) |
| `Async(IEnumerator)`, `Frames(n)` | skrypt wieloklatkowy; **odpowiedź czeka na koniec korutyny** (limit `--timeout`, domyślnie 30 s, maks. 120). Wyjątek w korutynie trafia do `errors`. |
| `RenderView(pos, lookAt, "plik.png", fov=40, w=1280, h=800, frames=8)` | render z tymczasowej kamery (ustawienia z `Camera.main`, `frames` renderów pod TAA), PNG, sprzątanie; zwraca pełną ścieżkę |
| `SaveTex(tex, "plik.png", maxSize=0)` | dowolna tekstura (też nieczytelna, RenderTexture) do PNG przez blit |
| `FindCar("car_ferrari458")` | `CarLoader` z modelem albo `null` |
| `MatInfo(material)` | shader, kolejka, słowa kluczowe, tekstury z rozmiarem, skalą i offsetem |
| `InGame` | jak `inGame` w status |

Przykład (porównanie przed/po w kilku liniach):

```csharp
// probe_trunk.cs; użycie: game.sh eval probe_trunk.cs car=car_ferrari458 part=window_trunk --out <scratchpad>
var car = FindCar(Arg("car")); if (car == null) { Print("no car " + Arg("car")); return; }
var root = car.GetModel().transform;
var mr = root.GetComponentsInChildren<MeshRenderer>(true).First(r => r.gameObject.name == Arg("part"));
var c = mr.bounds.center;
var before = RenderView(c - root.forward * 3.2f + Vector3.up * 0.6f, c, "before.png");
Print(MatInfo(mr.sharedMaterial));
Result(new { before, part = mr.name });
```

Wieloklatkowo (kliknij, poczekaj, odczytaj):

```csharp
System.Collections.IEnumerator Go()
{
    Print("start " + Time.frameCount);
    yield return Frames(2);
    yield return new WaitForSeconds(1f);
    Result(new { frame = Time.frameCount });
}
Async(Go());
```

Kontrola kompilacji poza grą: `bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/_check.sh plik.cs` (ma już ten using). **Jeśli masz własną kopię `_check.sh`**, dopisz w niej po `using System.Runtime.InteropServices;` linię `using static CMS2026SimpleConsole.AgentRepl;` (referencja do `Mods/CMS2026SimpleConsole.dll` już tam jest) i przesuń "minus 15" na "minus 16".

## 4. Zrzuty ekranu i obraz

- `game.sh shot` zwraca `path`, `width`, `height`, `screen`, `crop`. Otwórz PNG narzędziem do obrazów (Read). Zrzut robiony na końcu klatki; **konsola ukrywana na czas zrzutu** (`hideConsole=0`, żeby ją zostawić), `hideUi=1` chowa wszystkie panele UI Toolkit (np. frameworka).
- `scale=0.5` (mniej tokenów; dla 2560x1080 daje 1280x540), wycinek `x= y= w= h=` w pikselach ekranu od lewego górnego rogu, albo **wycinek elementu UI**: `name=`/`text=`/`path=` (+ `panel=`, `pad=`). Element w odpowiedzi (`element`).
- `rt=<nazwa RenderTexture>`: zapis samej tekstury (np. monitor world-space). Zła nazwa = lista dostępnych w `renderTextures`.
- Domyślny folder `Mods/CMS2026SimpleConsole/AgentShots` (trzymane 100 najnowszych `shot_*.png`); `--out <folder>` albo `file=` z pełną ścieżką zapisuje gdzie indziej (bez sprzątania).
- Render z dowolnej kamery: `RenderView` w skrypcie (sekcja 3).

## 5. UI Toolkit: fakty zamiast oceny obrazka

- `ui panels`: wszystkie `UIDocument` (`panel` = nazwa GameObjectu, duplikaty z `#2`), `shown`, `sortingOrder`, `rect`. Panele bez `UIDocument` i UI w UGUI (menu gry) **nie są widoczne** w `/ui`.
- `ui tree panel=<panel> [root=<name|.klasa|ścieżka>] [depth=6] [all=1] [max=1500]`: drzewo; ukryte elementy są na liście, ale bez dzieci (chyba że `all=1`).
- `ui find` po `name=` (dokładnie), `text=` (fragment; `exact=1`), `class=`, `type=` (np. `Button`), `panel=`, `path=`.
- Węzeł: `path` (np. `UITK_Panel_X/0/3/1`, stabilna w obrębie klatki, do `path=`), `type`, `name`, `classes`, `text` (Label/Button/TextField), `rect` (współrzędne panelu), `shown` (widoczny łącznie z przodkami: `display`, `visible`, `opacity`, rozmiar), `enabled`, `childCount`, **`overflow`**: `elided` (tekst ucięty wielokropkiem), `x` (tekst szerszy niż pole), `y` (zawijany tekst wyższy niż pole), `parent` (element wychodzi poza rodzica).
- `ui click <selektor> [nth=0] [button=right] [double=1] [dx= dy=] [frames=2] [force=1] [mode=submit]`: **jak gracz**: PointerDown/PointerUp w środku elementu przez `panel.visualTree.SendEvent`, więc trafia ten element, który jest na wierzchu (zakryty przycisk nie dostanie kliku). Dopasowania widoczne mają pierwszeństwo przed ukrytymi. Niewidoczny albo wyłączony = błąd (`force=1` mimo to). `mode=submit` = `NavigationSubmitEvent` prosto do elementu. Po kliku czeka `frames` klatek, więc logi i wyjątki z handlera są w tej samej odpowiedzi.
- `ui scroll <selektor> [dy=3] [dx=0] [steps=1]` (1.5.2; też `x= y=` w jednostkach panelu zamiast selektora): **kółko myszy jak gracz**: `WheelEvent` przez panel w środku widocznej części elementu. `dy` w jednostkach `WheelEvent.delta.y`, dodatnie = w dół; `steps` = ile zdarzeń, jedno na klatkę. Odpowiedź: `moved` (o ile pikseli panelu zjechała treść, `movedX` w poziomie), `hit` (co było pod kółkiem), `element` po przewinięciu. **`moved:0` + `note` = nic się nie przewinęło** (koniec treści albo nic tu nie słucha kółka).
- `ui scroll to <selektor> [steps=80]` (1.5.2): przewija w pionie, aż cały element jest widoczny (wyższy od widoku: górna krawędź do góry). Odpowiedź: `visible`, `moved`, `steps`, `element`. Nie da się go pokazać = błąd (kod wyjścia 1). Działa z oknami, które same słuchają `WheelEvent` (BlastCoreOS); okno konsoli czyta kółko z `Input`, więc go nie przewiniesz.
- **`clipped`** w `ui find` i `ui click` (1.5.2): `full` = element jest w drzewie, ale cały poza widokiem (najpierw `ui scroll to`, bo klik trafi w coś innego), `partial` = widać część; brak pola = cały widoczny.
- `ui type <selektor> -- "tekst"` (albo `value=`): fokus i `value` pola TextField (też TextField w środku kontenera); `append=1`, `submit=1` (Enter po wpisaniu). Bez selektora: element z fokusem.
- `ui key key=Enter|Escape|Tab|Space|Backspace|Up|Down|Left|Right|A..Z|F1.. [shift=1 ctrl=1 alt=1] [selektor]`: KeyDown/KeyUp do elementu albo do fokusu.
- Pułapka IL2CPP w Twoich skryptach testowych: delegat `add_clicked` z lambdy skryptu może zostać zebrany przez GC (`Object was garbage collected in IL2CPP domain`); trzymaj referencję albo testuj na prawdziwych panelach moda.

## 5a. Okna gry (UGUI) i ujęcie kamery

- **UGUI** (menu główne, menu pauzy, okna gry, HUD): `ugui find` zwraca widoczne napisy (TMP i `Text`) z `path` (hierarchia obiektów) i `rect` (piksele ekranu od lewego górnego rogu, jak na zrzucie). `ugui click text=… [contains=1] [name=<fragment ścieżki>] [nth=]` albo `x= y=`: raycast EventSystemu w środku napisu i PointerDown, PointerUp, PointerClick na trafionym obiekcie, **jak klik gracza** (zakryty przycisk nie dostanie kliku; wtedy `warning`). Odpowiedź: `hits` (co jest pod punktem), `clicked`. Klika tylko UI; obiektów 3D w świecie gry nie (gra ma do nich własne raycasty i klawisz E).
- Sprawdzone: menu pauzy otwarte `WindowManager.Instance.Show(WindowID.PauseQuit, false)` i zamknięte `ugui click text=Continue` oraz kliknięciem po współrzędnych.
- **Ujęcie:** `cam save <nazwa>` zapisuje pozycję gracza, pochylenie i obrót kamery (plik `Mods/CMS2026SimpleConsole/agent_cams.txt`, przetrwa restart gry). `cam restore <nazwa>` przenosi gracza i ustawia kamerę (przez `PlayerMovement.QueueTeleport`, czeka, aż teleport się wykona; `warning`, gdy zapis jest z innej sceny). Typowo: użytkownik ustawia scenę (np. podniesiona klapa), agent `cam save klapa`, potem po każdej zmianie `cam restore klapa` i `shot`.

## 6. Restart bez użytkownika

Wymaga: w Config "Turn Agent Bridge off when the game closes" = OFF (`agent_bridge_off_on_exit = false`), wtedy Bridge startuje sam z grą.

```
bash game.sh restart save --build 'dotnet build "C:/Users/usmat/source/repos/<repo>/<proj>.csproj" -nologo -v q' --load 0
```

Kolejno: `/quit?save=1` (pełny zapis jak komenda `save`, czeka na potwierdzenie gry, odpowiedź, potem `Application.Quit`; od 1.5.2 **nieudany zapis = gra się nie zamyka**, `"quitting":false` i kod wyjścia 1), czekanie na koniec procesu, budowanie (Twoja komenda; błąd = gra nie startuje), `launch` (`steam://rungameid/4307740`; start przez Steam działa z MelonLoaderem, sprawdzone), `waitgame`, `load`. Cały cykl w testach: ok. 50 s.

- `game.sh load <slot>`: slot od 0 w kolejności z listy Singleplayer (sprawdzone na slocie 0); `load <nazwa>` po napisie przycisku (best effort). Kroki w logu (`[AGENT] load: …`). Kończy się, gdy `ready`. **Nie wczytuj zapisu użytkownika bez zgody: zapytaj, który slot jest testowy.**
- `agent_autoload_slot = N` w cfg (domyślnie -1 = wyłączone): po każdym starcie gry z włączonym Bridge konsola sama wczytuje slot N.
- Po wczytaniu gra bez fokusu potrafi otworzyć menu pauzy: `game.sh ugui click text=Continue`.
- Budowanie sam: tylko gdy użytkownik się zgodził (kopiuje DLL do `Mods`), gra musi być zamknięta.

## 7. Czekanie na warunek (`/wait`)

`game.sh wait k=v … [-- '<wyrażenie C#>']`. Wszystkie podane warunki muszą być spełnione naraz:

| Parametr | Warunek |
|---|---|
| `ready=1`, `readyFor=S` | gra gotowa (sekcja 1), od co najmniej S s |
| `inGame=1/0`, `scene=<fragment>` | jak w status |
| `log=<regex>` (`logSince=N`) | linia konsoli od kursora (domyślnie od początku żądania) |
| `melon=<regex>` (`melonSince=N`) | linia MelonLoadera dowolnego moda |
| `frames=N`, `seconds=S` | co najmniej N klatek / S sekund |
| `gameTime=HH:MM`, `gameDay=N` | najbliższe HH:MM czasu gry (dziś albo jutro) / dzień gry |
| treść = wyrażenie C# | kompilowane raz (pomocniki z sekcji 3 dostępne), sprawdzane co klatkę |
| `timeout=S` (domyślnie 30, maks. 120), `soft=1` | limit; po limicie `ok:false` (kod 1), z `soft=1` `ok:true` i `met:false` |

Odpowiedź: `met`, `waitedMs`, `frames`, `match` (pasująca linia), `reason`. Przykład: `game.sh cmd "addtime 24"` i `game.sh wait 'melon=BANK.*rate paid' timeout=30`.

## 8. Testy w kodzie moda (`/test`)

W modzie (refleksja jak przy komendach albo referencja do `CMS2026SimpleConsole.dll`):

```csharp
ConsoleAPI.RegisterTest("BlastCoreOS", "bank_daily_rate", () => Bank.Rate > 0 ? null : "no daily rate");   // null = OK, tekst = powód
ConsoleAPI.RegisterTestRoutine("BlastCoreOS", "mail_arrives", () => MailRoutine());                         // IEnumerator; wyjątek = błąd
ConsoleAPI.UnregisterTest("BlastCoreOS", "bank_daily_rate");
```

Refleksja: `GetMethod("RegisterTest", new[] { typeof(string), typeof(string), typeof(Func<string>) })`. Ta sama nazwa drugi raz zastępuje test. `game.sh test BlastCoreOS` uruchamia po kolei: `tests[] {mod, name, ok, ms, error}`, `passed`, `failed`; każdy błąd w `errors` (kod wyjścia 1). `testTimeout=S` na test (domyślnie 30). W konsoli `[TEST] PASS/FAIL …`.

## 9. Czego nie ma / na co uważać

- **Brak wejścia gracza w świecie** (klawisz E, ruch, mysz w 3D, `lookat`): w backlogu konsoli. Menu pauzy zamkniesz `ugui click text=Continue`; dokowanie do PC przez E na razie przez metody gry w REPL albo użytkownika.
- `/ui` widzi tylko UI Toolkit z `UIDocument` (panele frameworka też: `UITK_Panel_<tytuł>`); menu i okna gry są w UGUI: `/ugui`.
- **`save` od 1.5.2** zapisuje wszystko jak autozapis gry (też zegar, paczki, listy zakupów), a odpowiedź przychodzi dopiero po zapisie. Starsze wersje zapisywały garaż i profil ze **starym zegarem i paczkami**.
- **Jedno żądanie naraz**, także `/wait`: w trakcie czekania inne żądania stoją w kolejce. Niczego nie odpalaj równolegle.
- Przebudowa moda = restart gry (IL2CPP). `rebuiltSinceStart:true` w status mówi, że wczytany DLL jest stary.
- `overflow` w drzewie UI sprawdzony tylko na sztucznym panelu (bez czcionki); na prawdziwych panelach traktuj jako wskazówkę.
- Zmiana stanu gry (pieniądze, auta, zapis): pytaj użytkownika przed pierwszym takim testem. Każda akcja agenta jest widoczna w konsoli gracza (`[AGENT] …`).
- Nie wyłączaj Bridge (`agent_bridge off`) bez prośby.

## 10. Do `CLAUDE.md` swojego repo (wklej)

```
## Test w grze (Agent Bridge, Simple Console 1.5.0+)
Instrukcja: C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\AgentBridge_ForAgents.md.
Skrót: bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh status → "ready":true = testuj sam (cmd, eval z k=v, shot, ui, wait, test).
Logi moda są w polu melon[] odpowiedzi (nie grepuj Latest.log). Zrzut: game.sh shot scale=0.5, potem Read PNG.
Restart po buildzie (za zgodą użytkownika, slot testowy od użytkownika): game.sh restart save --build '<dotnet build …>' --load <slot>.
```

W `.claude/settings.json` swojego repo można zezwolić bez pytania: `"Bash(bash C:/Users/usmat/source/repos/CMS2026-Simple-Console/Scripts/game.sh:*)"`.

## Co z próśb zostało zrobione (2026-12-12)

| Prośba | Stan |
|---|---|
| BlastCoreOS P1, ImportAnyCar 1: zrzut, render z kamery, folder wyjścia | zrobione (`/screenshot`, `RenderView`, `SaveTex`, `--out`/`OutDir`) |
| BlastCoreOS P2: drzewo UI, find, click, type, key, overflow | zrobione (tylko `UIDocument`) |
| BlastCoreOS P3: quit z zapisem, start przez Steam, autoload, restart | zrobione (`/quit`, `launch`, `/load`, `agent_autoload_slot`, `restart`) |
| BlastCoreOS P4, ImportAnyCar 5: `/wait` | zrobione (też wyrażenie C# i `ready`) |
| BlastCoreOS P5, ImportAnyCar 4: logi MelonLoadera | zrobione (`/melonlog`, `melon[]` w każdej odpowiedzi) |
| BlastCoreOS P6, ImportAnyCar 2: `Vars`, wieloklatkowe, argumenty, `Result` | zrobione |
| BlastCoreOS P7: testy rejestrowane przez mody | zrobione (`RegisterTest`, `RegisterTestRoutine`) |
| BlastCoreOS P8: wejście gracza w świecie, `lookat` | **nie** (backlog konsoli, planowane jako osobna opcja domyślnie wyłączona) |
| BlastCoreOS P9, ImportAnyCar 6: kod wyjścia, `--text`/`--lines`, ścieżki Windows, wersja i endpointy w status | zrobione |
| ImportAnyCar 3: sesja, daty DLL, grafika | zrobione |
| ImportAnyCar 6: `FindCar`, `SaveTex`, `MatInfo`, `cam save/restore` | zrobione |
| Klik w UGUI (menu i okna gry) | zrobione (`/ugui/find`, `/ugui/click`) |
| Panele frameworka po tytule i właścicielu | framework 0.4.2 ma już rejestr (`FrameworkAPI.GetPanelInfos()`, `ui_list`); odczyt w `/ui` po stronie konsoli jeszcze **niezrobiony** (backlog konsoli, pkt 11) |
