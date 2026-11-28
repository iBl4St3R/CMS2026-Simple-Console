# Publikacja (Nexus i GitHub)

> Strona Nexusa: Car Mechanic Simulator 2027 → Simple Console (publiczna, wersja 1.3.2, ok. 1160 pobrań). README ma instrukcję instalacji w 6 językach. Uwaga ze strony: po wydaniu pełnej gry konsola przestanie wspierać demo.

## Historia wydań

**1.3.2** (port na 2027: `MelonGame` 2027, nowe API pieniędzy, scen, zamówień i stanu auta w komendach; niezacommitowane 2026-11-20). **1.3.1**: poprawka kursora i przełączania menu (commit `a46bf49`). Wcześniej: `RegisterNamespace` i auto-print wyrażeń w REPL (commit `d1ce7e1`).

## Checklista wydania

1. Wersja w `MelonInfo` = `ConsolePlugin.Version` = README = Nexus.
2. `MelonGame` 2027 (obie nazwy); namespace, DLL i folder `CMS2026SimpleConsole` bez zmian.
3. `bash Scripts/_build_check.sh` bez błędów, build Release; paczka: `CMS2026SimpleConsole.dll` + folder `CMS2026SimpleConsole` (cfg, obrazki, przykładowe skrypty `perfmonitor.cs`, `carspawner.cs`; bez prywatnych skryptów użytkownika). Roslyn w `UserLibs` wg instrukcji instalacji.
4. **Wpływ na mody:** `Docs/Design/contract.md` (API, refleksja, szablon REPL, komendy wbudowane) sprawdzony.
5. Brak tymczasowych flag (lista niżej).
6. README, `apiReadme.md`, opis: bez myślników w zdaniach, changelog.

## Sprawdzić przed wydaniem (tymczasowe rzeczy w kodzie)

(pusto)
