dobra przygotujemy nastepne wydanie ale przedtem trzeba zrobic feature ktory jest gdzies opisany chodzi o wystawienie gry dla agenta podczas runtime masz to gdzeis opisane w dokumentach

Decyzje (2026-11-28): Agent Bridge wg `Docs/SimpleConsole_agentBridge.md`, **etap 1** (`/status`, `/command`, `/eval`, `/log`, token, ostrzeżenie, domyślnie wyłączony), w publicznej wersji, port 7891, komenda `agent_bridge on/off`, wydanie **1.4.0**.

## Dla agenta: zanim zaczniesz (przygotowane 2026-11-20)

Ten plik nie zawiera jeszcze zadania. **Nie zmieniaj kodu, dopóki użytkownik nie wpisze zadania w pierwszej linii.**

Przeczytaj: `CLAUDE.md`, `Docs/Design/contract.md` (API, refleksja modów, szablon REPL), `Docs/BACKLOG.md` (błędy z logu 2026-11-20, pomysły), `Docs/History/log.md` (zamienniki API gry z portu na 2027).

## Pytania do użytkownika na start

1. Czy niezacommitowany port 2027 (`ConsolePlugin.cs`, `DevConsoleComponent.cs`) jest już wydany na Nexusie jako 1.3.2?
2. Czy poprawiamy `carslocation` (stary folder `…2026 Demo_Data`) i brak `horse.png` (`BACKLOG.md` pkt 1–2)?
3. Czy dodajemy publiczne `ConsoleAPI.Execute(string)` (pkt 4), żeby GlideRail nie wołał prywatnej metody?
4. Czy aktualizujemy `REPL_CONTEXT.md` albo dodajemy opisane tam helpery do szablonu (pkt 5)?

## Wynik

2026-11-28: Agent Bridge etap 1 zaimplementowany (opis: `Docs/Design/agentBridge.md`), wersja 1.4.0, `_build_check.sh` OK, serwer przetestowany poza grą harnessem + curl. Do zrobienia: build w VS i goale G1–G5 w `Docs/playtestGoals.md`.
