# Backlog

> Otwarte znaleziska i pomysły. Zrobione przenoś do `Docs/History/backlog-done.md` (z datą). Źródło początkowe: `Latest.log` 2026-11-20, przegląd kodu, opis Nexusa, praca nad GlideRail 0.2.0. **Wszystko poniżej to informacje, nie zadania:** realizacja tylko na polecenie użytkownika.

## Błędy znalezione w logu 2026-11-20

1. **`carslocation` szuka aut w starym folderze:** `DevConsoleComponent.cs:1156` ma na sztywno `"Car Mechanic Simulator 2026 Demo_Data"`; log: `[Cars] Folder not found: Car Mechanic Simulator 2026 Demo_Data\StreamingAssets\Cars`. W 2027 auta są w `…\Car Mechanic Simulator 2027 Demo_Data\StreamingAssets\Cars`. Lepiej `Application.dataPath` niż nazwa na sztywno. Niezacommitowany port 2027 (stan 2026-11-20) tego nie zmienia.
2. **Brak `horse.png`:** przy starcie `[Heart] File not found: …\Mods\CMS2026SimpleConsole\horse.png` (`UIToolkitConsoleRenderer.cs:1249–1280`). Plik nie jest w folderze moda albo w paczce. Do decyzji: dodać do paczki albo nie logować braku.

## Znane z opisu Nexusa

3. **Kursor przyklejony do środka ekranu** po wejściu w menu (ESC) podczas jazdy; obejście: otworzyć konsolę F7. Status w opisie: "fix in the next version".

## Pomysły / dług

4. **Publiczne `ConsoleAPI.Execute(string line)`** (z wynikiem `bool`), żeby mody nie wołały refleksją prywatnego `ExecuteCommand` (GlideRail 0.2.0). Prywatna metoda musi zostać (GlideRail jej szuka); GlideRail może potem przejść na publiczną.
5. **`REPL_CONTEXT.md` nieaktualny:** opisuje helpery `Box()`, `IlCast<T>()`, `GetCarLoaders()`, `GetCarDebug()`, których szablon nie ma. Albo zaktualizować plik, albo dodać te helpery do szablonu (dodanie nie łamie skryptów).
6. **Brak `System.Collections.Generic` i `System.Reflection` w usingach szablonu:** skrypty piszą pełne nazwy. Dodanie usingów jest wsteczne zgodne (do rozważenia, czy nie koliduje z typami `Il2CppSystem`).
7. **Nazwa melona z podwójną spacją** (`"CMS2027 Simple  Console"` → prefiks logu `CMS2027_Simple__Console`). Kosmetyka; zmiana nazwy melona może mieć wpływ na zapisane preferencje MelonLoadera, więc tylko świadomie.
8. **`DevConsoleComponent.cs` (102 KB) i `UIToolkitConsoleRenderer.cs` (94 KB):** kandydaci na `partial class` bez zmiany API.

## Pytania do użytkownika (zanim agent coś zmieni)

- Czy dodajemy publiczne `ConsoleAPI.Execute` (pkt 4)?
- Co jest w niezacommitowanych zmianach (`ConsolePlugin.cs`, `DevConsoleComponent.cs`): czy to już poprawka pkt 1 lub 3?
- Kolejna wersja: 1.3.3 (poprawki) czy 1.4.0 (nowe API)?
