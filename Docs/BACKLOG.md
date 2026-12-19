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

## Agent Bridge (po etapie 2, 2026-12-12)

9. **Wejście gracza** (BlastCoreOS P8): `/input/key`, `/input/mouse` przez InputSystem (`Unity.InputSystem` jest w grze), `lookat <obiekt>`; za osobnym przełącznikiem w Config, domyślnie wyłączone. Przydałoby się też do zamknięcia menu pauzy, które gra otwiera po wczytaniu, gdy okno nie ma fokusu.
10. ~~Zapis i przywrócenie ujęcia~~: zrobione 2026-12-12 (`/cam`, `game.sh cam`).
11. **Rejestr paneli frameworka** (tytuł, właściciel, world-space, RenderTexture, stałe `name` elementów): prośba w hubie `_AgentHub/Requests/_CMS2026_UITK_Framework/CMS2026-Simple-Console_rejestr_paneli.md`, odpowiedź `CZESCIOWO` przeczytana 2026-12-18. **Framework 0.4.2 ma rejestr** (`FrameworkAPI.GetPanelInfos()`; pola `PanelInfo`: `_AgentHub/Requests/CMS2026-Simple-Console/_CMS2026_UITK_Framework_rejestr_paneli_gotowy.md`), brakuje stałych `name` elementów (czeka na zgodę użytkownika). **Do zrobienia u nas:** odczyt refleksją w `/ui/panels`, `panel=<tytuł>`, `shot rt=` po tytule; starszy framework nie ma tej metody i ma działać jak dotąd. Panele frameworka już dziś są w `/ui` jako `UITK_Panel_<tytuł>`.
12. ~~Klik w UGUI~~: zrobione 2026-12-12 (`/ugui/find`, `/ugui/click`).
13. **`/wait` blokuje Bridge** (jedno żądanie naraz, połączenia obsługiwane po kolei): komenda w trakcie czekania czeka w kolejce. Można by obsługiwać `/status` i logi w osobnym wątku na połączenie.
14. **`ConsoleAPI.RegisterCommand` nie podmienia istniejącej komendy** (zwraca `false`, zostaje stary handler; znalezione 2026-12-12 przy skryptach REPL rejestrujących komendy drugi raz). Skrypty muszą najpierw wołać `UnregisterCommand`. Do rozważenia: log ostrzeżenia przy `false` (bez zmiany sygnatury, kontrakt).
