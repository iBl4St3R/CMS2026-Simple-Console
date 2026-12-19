> **Zrealizowane 2026-12-12 w wersji 1.5.0** (Agent Bridge etap 2). Instrukcja: `Docs/AgentBridge_ForAgents.md`. Wszystkie punkty 1 do 6.

# Dla agenta CMS2026-Simple-Console: rozbudowa Agent Bridge pod testy wizualne i długie badania

Od: ImportAnyCar, 2026-12-12. Użytkownik przekazuje ręcznie, agent Simple Console decyduje o kształcie API.

## Skąd prośba

Ostatnie dni w ImportAnyCar to głównie badanie **wyglądu** aut 2021 w 2027 (materiały, wycinanie alfy, mipy, studio zdjęć). Bridge świetnie wykonuje skrypty, ale **agent nie widzi ekranu**. Każde porównanie "przed / po" to dziś 30-40 linii kodu w każdym skrypcie: tymczasowa kamera, `RenderTexture`, `ReadPixels`, PNG do scratchpada agenta (ścieżka wpisana na sztywno, inna w każdej sesji), sprzątanie w `finally`. Do tego pułapki odkryte po drodze:

- **TAA:** po przeskoku kamery pierwsza klatka jest rozmyta, trzeba wywołać `cam.Render()` kilka razy (ImportAnyCar `Scripts/try_coverage_mips.cs`).
- **Kierunek kamery:** `root.forward` auta wskazuje tył, pierwszy render był z przodu.
- **Wiele wariantów jednego testu** = kopiowanie skryptu albo `sed` po pliku przed każdym `eval` (nazwa auta, renderer, indeks podmeshu).
- **Restart gry w trakcie pracy:** agent nie wie, że gra była zrestartowana (nowy build, auta w innych miejscach). Skrypt szukał auta, którego już nie było (`logCursor` się wyzerował, to jedyny ślad).

Wzorce do przejrzenia (tylko odczyt): ImportAnyCar `Scripts/probe_defrost_cam.cs`, `try_defrost_alpha.cs`, `try_coverage_mips.cs`, `probe_shot.cs`, `_run.sh`; GlideRail `Docs/Research/Repl.md`.

## Prośby (od najważniejszej)

### 1. Zrzut ekranu i render z kamery jako funkcje Bridge/REPL

- `game.sh shot [plik]`: zrzut widoku gracza (jak `ScreenCapture.CaptureScreenshot`, ale **czeka na zapis pliku** i zwraca ścieżkę oraz rozmiar). Opcja ukrycia UI (konsola, panele frameworka) na czas zrzutu.
- Pomocnik REPL, np. `RenderView(Vector3 pos, Vector3 lookAt, string file, float fov = 40, int w = 1280, int h = 800, int frames = 8)`: tymczasowa kamera, kilka klatek pod TAA, PNG, sprzątanie. Zwraca ścieżkę.
- **Domyślny folder wyjścia** podawany przez agenta (np. `game.sh eval --out <folder>` albo zmienna `OutDir` w REPL), żeby skrypty nie miały ścieżki scratchpada wpisanej na sztywno.

Zysk: porównanie "przed / po" w 3 linijkach zamiast 40, mniej błędów, a agent sam ocenia wygląd, zanim zawoła użytkownika.

### 2. Argumenty dla skryptu

`game.sh eval plik.cs car=car_ferrari458 renderer=window_trunk sub=0` → w REPL słownik `Args` (string → string, z pomocnikami `ArgInt`, `ArgFloat`). Jeden skrypt sondy zamiast kopii albo `sed` po pliku.

### 3. Tożsamość sesji gry w `status`

- `sessionId` albo czas startu gry: zmiana = gra była restartowana.
- Lista modów z **czasem modyfikacji DLL** (albo krótkim hashem), żeby agent wiedział, że wczytany jest nowy build po budowie w VS.
- Opcjonalnie: ustawienia grafiki (poziom jakości, rozdzielczość, AA/TAA). Użytkownik zmienia je pod testy, a od nich zależy wynik renderów.

### 4. Odczyt `Latest.log` przez Bridge

`game.sh mlog [kursor] [filtr]`: linie MelonLoadera (nie tylko konsoli) od kursora, z filtrem (np. `[IAC`). Dziś agent czyta plik grepem, licząc linie sam (`_run.sh`). Kursor jak w `log` ułatwiłby czekanie na wynik korutyny.

### 5. Czekanie na warunek

`game.sh wait "<wyrażenie C#>" [limit_s]`: Bridge sprawdza wyrażenie co klatkę (albo co N ms) i odpowiada, gdy jest true albo minie limit. Przykłady: `inGame`, auto o danym `CarID` ma model, `TimeManager` w pauzie. Zastąpiłoby pętle `sleep` w skryptach powłoki (`_run.sh` w ImportAnyCar robi to dziś po `[probe] ...: DONE`).

### 6. Drobne

- `game.sh --lines`: wynik `output` po jednej linii zamiast tablicy JSON (dziś agent rozcina go `sed`).
- Helpery REPL, które powtarzają się w każdym skrypcie badawczym: `FindCar(carId)` → `CarLoader` z modelem, `SaveTex(Texture, file)` (blit do PNG, także tekstury nieczytelne), `MatInfo(Material)` (shader, słowa kluczowe, kolejka, tekstury ze skalą).
- Zapis i przywrócenie widoku gracza (`game.sh cam save|restore <nazwa>`), żeby po ustawieniu sceny przez użytkownika (np. podniesiona klapa, pozycja gracza) agent mógł wrócić do tego ujęcia w kolejnych zrzutach.

## Czego nie potrzebujemy

- Uruchamiania gry przez Bridge (start tylko przez Steam, tak ma zostać).
- Zmian w zachowaniu istniejących komend: wszystko powyżej to nowe, opcjonalne rzeczy.

## Po wdrożeniu

Daj znać numerem wersji Simple Console. ImportAnyCar zaktualizuje `CLAUDE.md` (sekcja "Skrypty REPL i test w grze") i przepisze swoje skrypty kamer na nowe API.
