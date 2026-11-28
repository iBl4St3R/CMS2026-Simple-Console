Przeczytaj Docs/ZADANIE.md i wykonaj opisane tam zadania zgodnie z CLAUDE.md.

- Pierwsza linia pliku w nawiasach kwadratowych `[ … ]` to wiadomość ode mnie (moimi słowami, co robimy). Czytaj ją pierwszą i nigdy jej nie zmieniaj ani nie usuwaj; resztę pliku tworzysz i aktualizujesz Ty.
- Najpierw krótko wypisz plan: co zrobisz i które pliki ruszysz. Jeśli coś jest niejasne albo wymaga mojej decyzji, zapytaj, zanim zaczniesz zmieniać kod.
- Jeśli zadanie odwołuje się do testu, przeczytaj MelonLoader/Latest.log (ścieżka w CLAUDE.md) grepem po słowach z opisu, po `[CMS2027_Simple__Console]` i numerach goali oraz odpowiedzi UA: / OUA: w Docs/playtestGoals.md.
- Gdy zachowania gry nie da się ustalić z sygnatur, napisz skrypt REPL w Scripts/ (zasady: C:\Users\usmat\source\repos\GlideRail\Docs\Research\Repl.md), sprawdź go `bash Scripts/_check.sh Scripts/<nazwa>.cs` i daj mi pełną komendę `runfile C:\Users\usmat\source\repos\CMS2026-Simple-Console\Scripts\<nazwa>.cs`.
- Przed oddaniem zmian w kodzie uruchom `bash Scripts/_build_check.sh`.
- Do każdej zmiany zachowania dopisz goal w Docs/playtestGoals.md (zasady na górze pliku).
- Jeśli zmieniasz coś z Docs/Design/contract.md (ConsoleAPI, ExecuteCommand, Renderer.IsVisible, szablon REPL), sprawdź użycia w repo GlideRail, NPCGarageHelper, CMS2026_OXL i BlastCoreOS, nie edytuj ich, a wpływ na mody zapisz w Docs/Release.md.
- Na koniec dopisz w Docs/ZADANIE.md sekcję "## Wynik": zmienione pliki (1 linia na plik), nowe albo zmienione publiczne API (z wpływem na mody z Docs/Design/contract.md) i numery nowych goali.
- Zaktualizuj Docs/BACKLOG.md: odhacz zrobione, dopisz nowe znaleziska.
- Po etapie czekaj na "dalej".
