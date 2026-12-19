> **Zrealizowane 2026-12-18 w wersji 1.5.2** (`AgentScroll.cs`): `ui scroll`, `ui scroll to`, `moved`/`visible`/`hit`, `clipped` w `ui find`. Sprawdzone w grze na crateworks.com. **Nie zrobiono** opcjonalnego `shot full=` (zamiast tego `ui scroll` + `shot`); lista w oknie Mods BlastCoreOS niesprawdzona.

# Simple Console, Agent Bridge: przewijanie (`ui scroll`)

Prośba z EParts, 2026-12-18. Dotyczy `ui` (UI Toolkit) w `/ui/*`, `Scripts/game.sh` i `Docs/AgentBridge_ForAgents.md`.

## Problem

Bridge umie `ui find|click|type|key`, ale nie umie przewijać. Agent widzi na zrzucie tylko pierwszy ekran strony albo listy. Przy teście EParts (panel "WORKSHOP TODAY" w CrateWorks i opona w menu GripHouse są niżej) trzeba było:

- zgadnąć warstwę strony ze ścieżki elementu i skryptem REPL ustawić jej `style.top` (`EParts/Scripts/try_scroll.cs`),
- pogodzić się z tym, że okno o tym nie wie: pasek przewijania stoi w miejscu, nie ma granic (pod stroną widać puste tło), a prawdziwego przewijania to nie sprawdza.

`ui find type=ScrollView` nic nie daje: w przeglądarce BlastCoreOS nie ma `ScrollView`.

## Dlaczego kółko, a nie `ScrollView`

Okna BlastCoreOS przewijają same: słuchają `WheelEvent` (`RegisterCallback`, `TrickleDown`) i przesuwają warstwę. Tak działają przeglądarka (`07 WebBrowser/BlastCoreBrowserWindow.cs`, `WireWheel`), Notepad, Mods, odtwarzacz, edytor zadań i Parts. Jedno zdarzenie kółka wysłane tak jak dziś `ui click` (`panel.visualTree.SendEvent`) powinno więc obsłużyć je wszystkie, bez zmian w BlastCoreOS.

## Prośba

**1. `ui scroll <selektor> [dy=3] [dx=0] [steps=1]`** (najważniejsze)
- Wysyła `WheelEvent` w środek elementu, jak gracz, te same selektory co `ui click` (`name`, `text`, `class`, `path`, `panel`, `nth`) oraz `x= y=`.
- `dy` w jednostkach `WheelEvent.delta.y`, dodatnie = w dół. `steps` = ile zdarzeń, po jednym na klatkę.
- Przykład: w przeglądarce jedna jednostka to 30 px strony, więc `dy=3` daje 90 px.

**2. `ui scroll to <selektor>`**: przewiń, aż element będzie widoczny
- Kręci kółkiem nad obszarem, w którym leży element, aż jego `worldBound` zmieści się w widoku (najbliższy przodek z `overflow: hidden`).
- Element wyższy od widoku: wyrównać do górnej krawędzi.
- Kończy się, gdy element jest widoczny, gdy przez 2 kroki pozycja się nie zmienia (koniec strony) albo po limicie kroków.

**3. Odpowiedź mówi, co się stało:** `moved` (o ile pikseli przesunęła się treść; 0 = nic nie przewinęło), `visible` (dla `to`), `rect` elementu po przewinięciu i `handler`/ścieżka trafionego elementu, jeśli da się ją podać. Zero ruchu nie powinno wyglądać jak sukces.

**4. Miło mieć:**
- `ui find` z polem `visible` albo `clipped`: element jest w drzewie, ale poza widokiem. Dziś wygląda tak samo jak widoczny.
- `shot full=<selektor>`: zrzuty całej przewijanej treści ekran po ekranie, potem powrót na miejsce.

## Na co uważać

- `WheelEvent.GetPooled(...)` przez interop IL2CPP nie był u nas sprawdzany. Gdyby się nie dało go utworzyć, można spróbować drogi przez `UnityEngine.Event` typu `ScrollWheel`.
- Zdarzenie powinno iść przez panel, a nie prosto do elementu, żeby okno na wierzchu zasłaniało to pod spodem (jak w `ui click`).
- Prawdziwy kursor myszy może stać gdzie indziej; pozycja w zdarzeniu ma pochodzić z elementu.
- `game.sh`: dopisać `scroll` do listy POST w `ui)` i do tekstu pomocy.

## Jak sprawdzić

Garaż gotowy, komputer otwarty, w przeglądarce `crateworks.com` (strona wyższa niż widok):

1. `ui scroll text="Look up" dy=5`: treść schodzi o 150 px, pasek przewijania też się rusza.
2. `ui scroll to text="WORKSHOP TODAY"`, potem `shot`: nagłówek panelu jest na zrzucie.
3. `ui scroll text="WORKSHOP TODAY" dy=999`: zatrzymuje się na końcu strony, bez pustego tła. Powtórzone: `moved=0`.
4. `ui scroll` w dół, potem `ui click` przycisku, który był poza ekranem: klik trafia.
5. Lista w oknie Mods BlastCoreOS: przewija się tą samą komendą.
