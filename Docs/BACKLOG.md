# Backlog

> Otwarte znaleziska i pomysły. Zrobione przenoś do `Docs/History/backlog-done.md` (z datą). Źródło początkowe: `Latest.log` 2026-11-20, przegląd kodu, opis Nexusa, praca nad GlideRail 0.2.0. **Wszystko poniżej to informacje, nie zadania:** realizacja tylko na polecenie użytkownika.

## Znane z opisu Nexusa

3. **Kursor przyklejony do środka ekranu** po wejściu w menu (ESC) podczas jazdy; obejście: otworzyć konsolę F7. Status w opisie: "fix in the next version". Użytkownik 2026-11-28: na razie ignorujemy.

## Pomysły / dług

4. **Publiczne `ConsoleAPI.Execute(string line)`** (z wynikiem `bool`), żeby mody nie wołały refleksją prywatnego `ExecuteCommand` (GlideRail 0.2.0). Prywatna metoda musi zostać (GlideRail jej szuka); GlideRail może potem przejść na publiczną. Wyjaśnione użytkownikowi 2026-11-28, decyzja otwarta.
6. **Brak `System.Collections.Generic` i `System.Reflection` w usingach szablonu:** skrypty piszą pełne nazwy. Dodanie usingów jest wsteczne zgodne (do rozważenia, czy nie koliduje z typami `Il2CppSystem`).
7. **Nazwa melona z podwójną spacją** (`"CMS2027 Simple  Console"` → prefiks logu `CMS2027_Simple__Console`). Kosmetyka; zmiana nazwy melona może mieć wpływ na zapisane preferencje MelonLoadera, więc tylko świadomie.
8. **`DevConsoleComponent.cs` i `UIToolkitConsoleRenderer.cs` (ok. 100 KB każdy):** kandydaci na `partial class` bez zmiany API.

## Celowo bez zmian

- **Brak `horse.png`** (`[Heart] File not found` przy starcie): easter egg użytkownika, zostaje jak jest. Nie zgłaszać jako błąd.
