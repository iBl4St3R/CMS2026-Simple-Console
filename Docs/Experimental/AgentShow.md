# Agent Show: auta z CMS2021, GlideRail pisany przez agenta, latający DeLorean

Eksperyment z 2026-12-12 (Simple Console 1.5.0, Agent Bridge, GlideRail 0.3.0, ImportAnyCar 1.0.2, UITK Framework 0.4.1), sprawdzony w grze przez agenta zrzutami. Wszystko skryptami REPL przez `Scripts/game.sh`, bez zmian w kodzie modów. Skrypty: `Docs/Experimental/AgentShow/`.

## Co działa (sprawdzone)

| Krok | Skrypt / komenda | Wynik |
|---|---|---|
| Panel narracji agenta (framework UITK) | `game.sh eval hud.cs mode=init text=… code="linia1 \| linia2"` | panel "CLAUDE // live in your game": sekcja "Now running" (kod/komenda) i historia kroków; `Vars["hudSay"]` i `Vars["hudCode"]` (Action<string>) dla innych skryptów; `mode=clear` usuwa |
| 5 aut z CMS2021 | `iac_spawn 3795134407` (F50), `2592082400` (McLaren F1), `3643990967` (Countach), `2583260605` (DeLorean), `3642431179` (Veyron) | 5 aut w 1,6 s (pierwszy raz F50 ok. 2,6 s: budowa silnika V12 z części 2021). Miejsca w kolejności spawnu: x = −34,4 / −37,7 / −41,2 / −44,7 / −48,2, z ≈ 7,3 (parking przed warsztatem, strona otwarta to +z). **DeLorean spawnowany jako 4. stoi tam, gdzie zaczyna się nagrany lot (`flightpath.csv`).** |
| Usunięcie aut | `reset.cs` | `CarLoader.DeleteCar(Il2Cpp.DeleteCarReason.PlayerInteraction)` |
| Lakier | `paint.cs car=… type=Chrome r= g= b=`, `wave.cs secs=6 type=Metallic` | `CarLoader.SetColorAndPaintTypeOnAllParts(Color, Il2Cpp.PaintType, true)`; fala tęczy przez 5 aut co 0,08 s przy 30 FPS bez problemu. Chrom na DeLoreanie prawie niewidoczny (i tak stalowy). |
| Światła | `claude_lights [off]` (komenda z `cmds.cs`) | `CarLoader.AreLightsOn`, `ToggleLights(instant, disableAutoLights)` |
| Płynny zachód słońca | `claude_sunset 2045 7` | `TimeManager.SetTime(byte h, byte m, true)` co klatkę w korutynie (17:30 → 20:45). Złota godzina + światła aut wygląda najlepiej. |
| Obrotowa platforma | `spin.cs car=… secs=6 lift=1.9 turns=1 [shot=1]` | Obracać trzeba **korzeń `car_<id>`** (`GetModel().transform.parent`, ma `NetworkTransform`, wyłączyć na czas ruchu). **`CarLoader.transform` stoi w (0,0,0)**: obrót loadera kręci auto po okręgu wokół środka mapy. Lift 1,9 m, żeby nie wchodziło w sąsiadów. |
| Galeria zdjęć | `photos.cs` | 4× `RenderView` z kątów liczonych z pozycji aut, sklejone w kolaż 2560×1280 (`SetPixels32`), pokazane `panel.AddImage(tex, 1440, 720)`. `mode=clear` usuwa. |
| Komendy konsoli dopisane w locie | `cmds.cs` | `claude_sunset`, `claude_lights`, `claude_trails`, `claude_skytrack`. Handlery w `Vars`, żeby żyły. |
| Smugi z tylnych świateł | `claude_trails <s> [red\|blue] [car_id]` | szuka rendererów `taillight*` (DeLorean: `taillight_left/right`, ±0,52; 0,65; −2,03 w układzie auta), zapasowo `Light` `carTaillight(Clone)`, potem narożniki. Punkty przypięte do transformów lamp. Kostki HDRP/Unlit (czerwień HDR 6; 0,25; 0,15), życie 0,7 s. `claude_trails 0` kończy. Uruchamiaj, gdy auto już jest tam, gdzie będzie leciało (szuka auta przy wywołaniu). |
| GlideRail pisany przez agenta | `write_path.cs drift=18 fly=25 glide=0.5` | otwiera panel, kamera sama leci do każdego punktu, `AddKeyframe`, potem 122 KF kamery goniącej (co 0,25 s) z danych lotu, potem **wpisuje komendy w inspektorze KF litera po literze** (`_txtCmd.SetValue`, `SaveCommand`). Wynik: 133 KF, 62,4 s, 4 komendy. |
| Burnout + drift McLarena | `drive.cs drift=18` | syntetyczne `GlideCarTake` (32 liczby na ramkę, 30 Hz): bączek w miejscu, gdy auto stoi tyłem do drogi, wyjazd, łuk w prawo z nadsterownością, odjazd po drodze +x. Dym i ślady z tablicy `Tire` (tylne koła, poślizg ≥ 9 m/s, nawierzchnia 1). |
| Lot DeLoreana | `drive.cs fly=25 flyLen=34` | `flightpath.csv` jako nagranie auta GlideRail; pierwsze 3,5 s przejście z pozycji na parkingu (pozycja i obrót, SmoothStep). Ok. 340 km/h nad portem. |
| Pierścienie Sky Track na lot DeLoreana | `claude_skytrack [off]` → `skytrack_dl.cs` | kopia `skytrack_path.cs`, checkpointy liczone z korzenia DeLoreana (zamiast `Car (Owner 1)`), prędkość z przesunięcia. Do lotu gracza używaj oryginału `skytrack_path.cs`. |
| Odtwarzanie i wyłączenie | `cine.cs mode=play`, `glide_off.cs` | `StartCinematicPlay(0)` przez refleksję; `glide_off.cs`: stop, `Player.End()` aut, `Cars.Clear()`, zamknięcie panelu, ukrycie toru. |

Kolejność pełnego pokazu: `hud.cs mode=init`, spawn 5 aut (DeLorean 4.), `cmds.cs`, `drive.cs drift=18 fly=25`, `settime 1730`, `claude_lights off`, `write_path.cs drift=18 fly=25`, `cine.cs mode=play`, po 63 s `glide_off.cs`. Punkt widokowy gracza: `game.sh cam restore demo_stage` (−41,2; −0,05; 19,5; pitch 10; yaw 180).

## Pułapki (ważne dla innych skryptów i modów)

- **`ConsoleAPI.RegisterCommand` nie podmienia istniejącej komendy** (zwraca `false`, zostaje stary handler). Przy ponownym uruchomieniu skryptu: najpierw `UnregisterCommand`.
- **GlideRail przesuwa "starts at" aut (`Take.Offset`) przy edycji KF** (po `ClearKeyframes`/dodawaniu: 18 → 14, 25 → 21). Po zbudowaniu ścieżki ustaw offsety jeszcze raz. Kandydat do BACKLOG GlideRail.
- **GlideRail `AddKeyframe` po zaznaczeniu KF** (`SelectKeyframe` ustawia `_scenePosed`) wstawia KF "w sekundę sceny", a nie na koniec. Przed dodawaniem: `_scenePosed = false`.
- Pole komendy inspektora (`GlideInspector._txtCmd`) istnieje dopiero po otwarciu inspektora; `Close` niszczy panel, więc uchwyt pobierać po każdym `SelectKeyframe`.
- Kamera goniąca z KF: kierunek startowy z trasy (`FP(t+0,5) − FP(t−0,5)`), start od 6. s lotu: auto odlatuje w −z nad warsztatem, wcześniejsza kamera z tyłu stała za budynkiem.
- `List<>` w REPL jest niejednoznaczne: pisać `System.Collections.Generic.List<>`. `ConsoleAPI` w skrypcie: pełna nazwa `CMS2026SimpleConsole.ConsoleAPI`.
- Wyjątek w `MelonCoroutines.Start` z handlera komendy przepada bez śladu w logu: logikę testować najpierw synchronicznie w `eval` z `try/catch`.
- Gra nie ma `bc` w Git Bash: czasy liczyć `awk`.

## Czego nie sprawdzono

- Smugi przy aucie prowadzonym przez gracza (`flycar.cs`): punkty są przypięte do transformów lamp, więc powinny iść za autem, jeśli gra nie podmienia modelu przy wsiadaniu.
- Dźwięk silnika i kierowca w odtwarzaniu syntetycznym: brak (szablon dźwięku i ułożenie kierowcy GlideRail bierze z jazdy gracza).

## Garaż: przylot, parkowanie, wylot (2026-12-12)

- `AgentShow/land.cs x= z= yaw= secs=`: lot korzenia auta po krzywej Béziera i lądowanie (grunt z raycastu). **Po ponownym włączeniu `NetworkTransform` auto zostaje w nowym miejscu** (sprawdzone po 3 s), więc przestawianie korzenia jest trwałe.
- `AgentShow/garage_show.cs`: przylot przez prawą bramę, parkowanie bokiem przed środkową (−6; 0; 5, przód −x, lewe drzwi do gracza stojącego przy z ≈ 0), fioletowe `Light` auta i smugi, `CarModel.OpenPart("door_front_left", false, true)` (skrzydło mewy działa). Po wejściu gracza (`SceneCarPhysicsManager/Car (Owner 1)`, Rigidbody nie kinematyczny) autopilot (prędkość Rigidbody w `WaitForFixedUpdate`, marker `__FlyReplay` wstrzymuje flycar) wyprowadza auto lewą bramą (x −12) na 13 m i odpala `runfile …/flycar.cs`, który przejmuje lot sam (auto bez grawitacji). Część z autopilotem **niesprawdzona** w chwili zapisu.
- Bramy garażu (raycast poziomy z z = 2 na y = 1,5): ściana z ≈ 10, otwory x ≈ [−13,5; −10,5] (lewa), [−7,5; −4,5] (środkowa), [−1,5; 1,5] (prawa); podłoga y = 0 (`Garage_Collider_1_Floor`), sufit 6,1; plac przed bramami od z ≈ 11 (y −0,10), płot z = 31,8.
- Natywna komenda **`summondelorian [here]`** w konsoli (`CMS2026 Simple Console/SummonDelorean.cs` + `case` w `DevConsoleComponent.ExecuteCommand`): przylot przed bramę (−5,4; 17) albo 9 m przed gracza, obrót o 90° w lewo przy lądowaniu, lewe drzwi otwarte, smugi czerwone. Kompiluje się (`_build_check.sh`), w grze niesprawdzona (G19, G20); wersja z wlotem do garażu i fioletem jest na razie tylko w `garage_show.cs`.

## Następne zadanie (po /clear): HUD na przedniej szybie DeLoreana od środka

Co już wiadomo:
- DeLorean: `car_delorean-deadbob777` (folder IAC `2583260605`), korzeń `car_delorean-deadbob777` (`FindCar(id).GetModel().transform.parent`). Szyba: renderer **`window_front`** (materiały `body_plastic, body_mirror, body_gum, body_glass`), środek w układzie korzenia (0,00; 0,80; 0,49), rozmiar bounds 1,57 × 0,36 × 0,92. Inne szyby `window_door_front_left/right`, `window_body_*`. Kierownica: `GlideCarRecorder.FindSteer(root)` (`steeringWheel` albo `IAC_SteeringPivot`). Przód auta = `root.forward` (DeLorean na parkingu stał przodem do +z).
- W jeździe fizyka jest w `SceneCarPhysicsManager/Car (Owner 1)` (Rigidbody); model widoczny w aucie trzeba sprawdzić (czy to ten sam `car_<id>` co na parkingu, czy kopia), np. `Camera.main.transform.position` vs pozycja `window_front` w trakcie jazdy.
- Materiały świecące: `new Material(Shader.Find("HDRP/Unlit"))` + `_UnlitColor` z jasnością HDR > 1 (sprawdzone: smugi, pierścienie). Tekst w świecie: framework UITK ma `WorldMarker.cs` (sprawdzić API w `_CMS2026_UITK_Framework`), alternatywa: RenderTexture z panelu UI na quadzie, albo `TextMesh`/Canvas world-space (`Canvas` + `UnityEngine.UI.Text` z `LegacyRuntime.ttf` działa w trybie overlay, `skytrack_path.cs`).
- Narzędzia: `RenderView(pos, lookAt, plik)` do zrzutu z wnętrza auta bez jazdy; `game.sh shot` gdy gracz siedzi w aucie; `Vars` na obiekty między skryptami; korutyny przez `MelonLoader.MelonCoroutines.Start` (wyjątek w środku przepada bez logu: testuj synchronicznie w `try/catch`).
- Komendy z REPL rejestruj z `UnregisterCommand` przed `RegisterCommand` (inaczej zostaje stary handler).

## Etap 1 latającego DeLoreana (2026-12-12 wieczór, prośba użytkownika)

- **Respimy wersję 2 "Time Machine"** (`iac_spawn 2583260605:2`, `config2.txt`: felgi z zielenią, wehikuł z tyłu). Ten sam `CarID` co zwykły (ver 0), rozróżnia je `CarLoader.configVersion`. `summondelorian` i `garage_show.cs` (`ver=`) biorą tylko wersję 2.
- **Obrót o 90° w garażu:** `garage_show.cs` skręca jednym łukiem (Bézier od (xR; 1; 15) przez (xR; 1; 7) i (xM+4,5; 1; zPark), przód za styczną, `turn=5.5` s) zamiast przesunięcia w bok z obrotem w ok. 1,6 s. Sprawdzone zrzutami co 1,5 s. `summondelorian`: obrót rozłożony na całe opadanie (3,6 s), wygładzanie wolniejsze.
- **"Siada za nisko":** korzeń DeLoreana stoi 0,12 m nad ziemią (parking: korzeń 0,02, ziemia −0,10), a lądowanie szło na samą podłogę (0,00), więc koła wchodziły w podłogę. Teraz lądowanie = ziemia + prześwit zmierzony przed startem (min. 0,1 m). Sprawdzone zrzutem z poziomu koła.
- **`flycar.cs` v4:** start przytrzymaniem Space, lądowanie samo nisko nad ziemią, dym odrzutu w dół spod kół (`WheelColliders` fizycznego auta) rozchodzący się po ziemi, niebieska poświata pod kołami. Szczegóły: `FlyingCar.md`. Dym i poświata sprawdzone podglądem na stojącym aucie; sam lot v4 (gracz w aucie) **niesprawdzony przez agenta**.
- Kłęby dymu obracają się do `Camera.main`: na zrzutach z `RenderView` (inna kamera) są widziane bokiem. W podglądzie obracać je do kamery zrzutu.

## Dalej

- Etap 2: UI na meshu we wnętrzu (HUD na szybie, wiedza z BlastCoreOS: jak wyświetlić UI na meshu). Granice mapy: zrobione, `flycar.cs` sam wyłącza `Garage_Exterior_Border_Collider` i `Garage_Dock_Collider_1` (wracają po przeładowaniu sceny); czy za ścianą nie ma innej blokady (strefy resetu, skrypt gry), niesprawdzone.
- Etap 3: tryb lotu "myśliwiec".
- **`summondelorian` po buildzie (2026-12-12):** "ląduje w powietrzu": wezwanie, gdy auto już stało w celu ("coming: 0 m"), brało grunt z promienia, który trafiał w samo auto (y 3,56), więc każde wezwanie sadzało je wyżej (zmierzone: korzeń 2,46 m). Teraz `GroundY` pomija collidery auta, w garażu promień spod sufitu (y 4). Gracz w garażu: wlot najbliższą bramą (−12 / −6 / 0) prosto przez otwór (z 13,5 → 6,5), łuk do miejsca 4,5 m przed graczem (z ≤ 5), lewy bok do gracza. Trasa = łamana z krzywych Béziera przebiegana po długości łuku, bez zatrzymań. Trasy sprawdzone rysunkiem kostkami (bramy −6 i −12); sam lot niesprawdzony.
- **Po drugim buildzie (2026-12-12):** "wsiadłem, ale nie lata": `flycar.cs` startował tylko z `garage_show.cs`. Teraz `summondelorian` po lądowaniu sam robi `runfile flycar.cs` (folder moda, zapasowo repo). Start i wznoszenie na Left Shift, boost na Space (`flycar.cs` v5). Smugi z dysz Time Machine: bloki wentylów nad tylnymi światłami są częścią meshu `engine_cover_openable` (15 materiałów); środki tylnych ścian z wierzchołków podsiatki `underbody4` z z < −2,12: x ±0,21…0,52, y 0,69…1,02, z −2,23 (sprawdzone znacznikami na zrzucie). Smugi w locie (flycar) i w czasie przylotu niesprawdzone.
- **Trzeci build (2026-12-12):** trasy `summondelorian`: hala garażu = jak `garage_show.cs` (wlot prawą skrajną bramą, bokiem przed środkową od środka, po wejściu gracza autopilot lewą bramą przez `__FlyReplay`, potem `flycar.cs`), na zewnątrz do 50 m od garażu lot nisko (1,6 m nad ziemią; ziemia z promieni z 6 m, maksimum w oknie ±4 punkty, więc przelot nad autami), dalej wysoko; auto w garażu wylatuje najbliższą bramą. Fioletowe światła i tęcza karoserii w locie (`_Color` stali, opis: `CarColors.md`). `flycar.cs` v5: bez pochylania nosa od prędkości. Niesprawdzone w locie.
- **Czwarty build (2026-12-12):** lag przy otwieraniu drzwi: w tej klatce szła kompilacja `flycar.cs` (Roslyn, 150 do 300 ms) i `PurpleLights` przez `r.materials` (nowe kopie materiałów); teraz `runfile flycar.cs` przy wpisaniu komendy, `sharedMaterials` (to już instancje auta), po lądowaniu tylko kolor `Light`. `flycar.cs` v6: CapsLock / F9 = lot, Space w górę, Ctrl w dół, Shift turbo; w jeździe Space i Shift jak w grze. Alias `delorian` (i `delorean`), oba w autouzupełnianiu.

## Następny etap (po /clear)

Proste UI rysowane przez użytkownika, potem UI na meshu we wnętrzu (HUD na szybie, wiedza z BlastCoreOS) i granice mapy (sekcja "Dalej" wyżej). Kolory i światła auta: `CarColors.md`.
- **Piąty build (2026-12-12):** tryb lotu przeniesiony do DLL (`FlyCar.cs`, komenda `flycar`); `summondelorian` nie potrzebuje już `flycar.cs` (wcześniej `runfile` z repo, czyli na wydanym modzie nie działałoby). Składanie kół wspólne (`WheelFold.cs`, rejestr po transformie auta): przylot (korzeń `car_<id>`: `FLSusp/rim_*` + tarcza, zacisk, jarzmo, klocki / z tyłu bęben i szczęki), autopilot wylotu i lot (fizyczne auto: `Model/Wheels/FL/<felga>` + `Model/Body/FLCaliper`). Oba układy sprawdzone zrzutem kopią logiki w REPL; sama klasa w grze niesprawdzona (wymaga buildu).
- **2026-12-17 (prośba użytkownika): domyślny DeLorean to configVersion 3** ("Version 4" w oknie ImportAnyCar, które pokazuje `configVersion + 1`; config3.txt, różni się od config2 tylko `carValue`). `SummonDelorean.CarVersion = 3`: wcześniej stojąca w garażu v3 była pomijana i komenda spawnowała drugie auto w wersji 2. Osłona silnika v3 (`engine_cover_openable`, 12 materiałów) nie ma `plutonium*`, więc `FlyCar.SetupVents` rozpoznaje dysze także po `underbody4`; geometria dysz zmierzona na v3 taka sama (x 0,21…0,52, y 0,69…1,02, z −2,23). Niesprawdzone w grze (wymaga buildu), G24.
