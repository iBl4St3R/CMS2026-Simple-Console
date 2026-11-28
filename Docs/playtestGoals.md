# Goale do sprawdzenia w grze

## Zasady

- Jeden goal = jedno lub dwa zdania: co zrobić w grze i co ma się stać.
- `UA:` na końcu = potrzebna odpowiedź użytkownika (wpisuje ją po dwukropku). `OUA:` = wystarczy `MelonLoader/Latest.log` (agent sprawdza grepem; użytkownik może dopisać uwagi).
- Numeracja ciągła od G1, numerów nie używamy ponownie. Nowy goal dostaje "Następny numer" i podbija go.
- Goal działa: usuń go, wniosek do `Docs/Design/` albo `Docs/Research/`. Nie działa: poprawka z nowym goalem albo wpis w `Docs/BACKLOG.md`. Brak danych: zostaje.
- Przed testem: zamknij grę, zbuduj w VS (DLL kopiuje się sam), uruchom grę.

Następny numer: **G9**

## Poprawki 1.4.0 (2026-11-28)

- **G7** Wpisz `carslocation`: otwiera się Explorer w `…\Car Mechanic Simulator 2027 Demo_Data\StreamingAssets\Cars`. UA:
- **G8** Kliknij Copy Log i wklej do notatnika: linie bez `<color=…>`, np. `[12:09:27] [Config] Loaded 17 options …`. UA:

## Agent Bridge (1.4.0, 2026-11-28)

- **G4** Panel Config, sekcja AGENT BRIDGE: przycisk OFF → (klik) CONFIRM → (klik) ON i odwrotnie OFF; znacznik w tytule znika po wyłączeniu, `agent_token.txt` usunięty. UA:
- **G5** Z włączonym Bridge zamknij grę (`exit`) i uruchom ponownie: Bridge wyłączony, `agent_bridge_enabled = false` w cfg, brak `agent_token.txt`. UA:
