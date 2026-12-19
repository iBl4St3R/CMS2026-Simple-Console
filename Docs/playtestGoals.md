# Goale do sprawdzenia w grze

## Zasady

- Jeden goal = jedno lub dwa zdania: co zrobić w grze i co ma się stać.
- `UA:` na końcu = potrzebna odpowiedź użytkownika (wpisuje ją po dwukropku). `OUA:` = wystarczy `MelonLoader/Latest.log` (agent sprawdza grepem; użytkownik może dopisać uwagi).
- Numeracja ciągła od G1, numerów nie używamy ponownie. Nowy goal dostaje "Następny numer" i podbija go.
- Goal działa: usuń go, wniosek do `Docs/Design/` albo `Docs/Research/`. Nie działa: poprawka z nowym goalem albo wpis w `Docs/BACKLOG.md`. Brak danych: zostaje.
- Przed testem: zamknij grę, zbuduj w VS (DLL kopiuje się sam), uruchom grę.

Następny numer: **G27**

## Agent Bridge (1.4.0, 2026-11-28)

- **G4** Panel Config, sekcja AGENT BRIDGE: przycisk OFF → (klik) CONFIRM → (klik) ON i odwrotnie OFF; znacznik w tytule znika po wyłączeniu, `agent_token.txt` usunięty. UA:
- **G5** Z włączonym Bridge zamknij grę (`exit`) i uruchom ponownie: Bridge wyłączony, `agent_bridge_enabled = false` w cfg, brak `agent_token.txt`. UA:

## Agent Bridge etap 2 (1.5.0, 2026-12-12)

Reszta etapu 2 sprawdzona przez agenta w grze (`Docs/Design/agentBridge.md` §7).

- **G13** Agent: `game.sh ui tree` na prawdziwym, widocznym panelu moda (np. okno BlastCoreOS w trybie 2D) z za długim napisem: element ma `overflow` (`elided`/`x`/`y`), a krótkie napisy nie. OUA:
- **G14** Agent: `game.sh load <nazwa profilu>` (po nazwie, nie slocie) z menu wczytuje ten profil. OUA:
- **G15** `agent_autoload_slot = <slot testowy>` w cfg, start gry przez Steam: konsola sama wczytuje ten slot (`[AGENT] load: …` w logu), `status` ma `ready:true`. Potem wróć do -1. OUA:
- **G16** Agent: `game.sh shot hideUi=1` przy otwartym panelu frameworka: panelu nie ma na zrzucie, a po zrzucie panel znowu widać. UA:
- **G17** Agent: `game.sh shot rt=<nazwa>` dla monitora world-space (BlastCoreOS, jeśli renderuje do RenderTexture): PNG z samym ekranem monitora. OUA:
- **G18** Agent: `game.sh cmd "addtime 2"` w trakcie `game.sh wait gameTime=<za godzinę>`: nie da się (jedno żądanie naraz), więc test przez `timescale` albo czekanie w grze; `wait gameTime=` kończy się `met:true` o czasie. OUA:

## Pełny zapis (1.5.2, 2026-12-18)

- **G25** Kup część z dostawą, wpisz `save` (w logu `[Save] Game saved (… ms).`), wyjdź bez zapisu i wczytaj: paczka jest, zegar się zgadza. UA:
- **G26** (po przebudowie DLL z 2026-12-18 wieczór) `resetscene`: w logu `[Save] Game saved`, potem ekran ładowania i garaż z tymi samymi autami i zegarem. `game.sh quit save`: najpierw zapis, potem wyjście. Sama metoda przeładowania sprawdzona przez REPL. OUA:

## summondelorian (2026-12-12, prośba użytkownika)

- **G19** Gracz w garażu, DeLorean ImportAnyCar configVersion 3 ("Version 4" w oknie IAC, "Time Machine") (`iac_spawn 2583260605:3`, od 2026-12-17; wcześniej 2; inne wersje są pomijane) na parkingu: `summondelorian` (dowolna wielkość liter): auto unosi się, leci łukiem ze smugami z tylnych świateł, przy lądowaniu przed środkową bramą (−5,4; 17) obraca się o 90° w lewo płynnie przez całe opadanie (ok. 3 s), staje kołami na ziemi (nie w niej: prześwit z parkingu, ok. 0,12 m), otwiera lewe drzwi, w konsoli "Landed. Hop in!" i sam uruchamia `flycar.cs` (z `Mods/CMS2026SimpleConsole/`, inaczej z repo; nie drugi raz). Smugi w locie z dysz na tyle (bloki wentylów), nie z tylnych świateł. Gracz wsiada, Left Shift przytrzymany podnosi auto; auto po kilku sekundach nie wraca na parking (NetworkTransform). UA:
- **G21** Gracz w hali garażu (x od −24 do 9, z < 10), DeLorean na zewnątrz: `summondelorian` ("…, into the garage") leci nisko (ok. 1,6 m), z fioletowymi światłami i karoserią w tęczy, wlatuje prawą skrajną bramą (x 0), łukiem siada bokiem przed środkową bramą od środka (−6; 5, przód −x), po lądowaniu biały, `flycar.cs` uruchomiony. Gracz wsiada: po 1 s autopilot (tęcza, bez sterowania) wynosi auto lewą bramą (x −12) na ok. 2,6 m, potem "You have control". Gracz na zewnątrz blisko garażu (do 50 m): lot nisko nad ziemią i autami, lądowanie 9 m przed graczem; dalej: lot wysoko. Auto w garażu, gracz na zewnątrz: najpierw wylot najbliższą bramą prosto przez otwór. Kilka wezwań z rzędu: auto nie ląduje coraz wyżej. UA:
- **G22** `delori` + Tab podpowiada `delorian`, `summ` + Tab `summondelorian`; `delorian` działa jak `summondelorian`. Lądowanie bez lagu przy otwieraniu drzwi (`flycar.cs` kompiluje się przy wpisaniu komendy). W aucie: Space i Shift w jeździe nic nie podnoszą, CapsLock = lot (Space w górę, Ctrl w dół, Shift turbo), opadanie nisko = jazda. UA:
- **G23** Bez żadnego skryptu w `Mods/` (tylko DLL): `delorian` → przylot ze złożonymi kołami (felgi i tarcze/bębny poziomo pod autem), rozkładanie w czasie opadania, lądowanie na kołach. W hali: autopilot wylotu składa koła i oddaje lot na ok. 3,6 m ze złożonymi kołami. W aucie CapsLock = lot (konsola schowana); wysoko koła się składają, przy ziemi rozkładają. `flycar` w dowolnym aucie: to samo bez przylotu. UA:
- **G20** Bez DeLoreana Time Machine w scenie: `summondelorian` spawnuje go (`iac_spawn 2583260605:3`) i dopiero wtedy przylatuje. `summondelorian here`: ląduje 9 m przed graczem. W aucie: "Leave the car first." UA:
- **G24** (2026-12-17) Domyślny DeLorean to configVersion 3 ("Version 4" w oknie ImportAnyCar). Stoi na parkingu (spawn z IAC, np. −51,8; 0; 7,2): `delorian` bierze właśnie to auto (bez spawnu nowego). Bez niego w scenie: spawnuje `iac_spawn 2583260605:3`. Po wejściu CapsLock = lot; smugi z dysz nad tylnymi światłami (nie z lamp), choć osłona silnika v3 nie ma materiału `plutonium*` (rozpoznanie po `underbody4`). UA:
