> **Zrealizowane 2026-12-18 w wersji 1.5.2** (`GameSave.cs`): `save`, `resetscene`, `unstore` i `/quit?save=1` wołają `PerformFullSave(true, false)` i czekają na potwierdzenie gry. Sprawdzone w grze: zegar w zapisie zgadza się z grą (243 ms). Paczka po wczytaniu: goal G25.

# Simple Console: komenda `save` zapisuje tylko część gry

Znalezione w EParts 2026-12-18. `PerformSave()` w `DevConsoleComponent.cs` (komenda `save`) woła `GarageLoader.SaveState()` i `SaveManager.SaveCurrentProfile()`. To nie odświeża `CommonState`, czyli **zegara i paczek** (`TimeState`, `DeliveryState`), a być może też innych jego części.

**Skutek dla gracza:** gra zgłasza `OnSaveEnded`, więc mody zatwierdzają swoje dane (bank BlastCoreOS, zamówienia EParts), ale paczka jest w zapisie stara. Po wczytaniu pieniądze są pobrane, a paczki nie ma. Widzieliśmy to: dwie paczki ($6 758 i $312) zniknęły, zegar cofnął się z 14:06 na 13:20. Na placu dostaw zostały po nich **puste pudełka** ("ITEMS: 2", "PICK UP THE PACKAGE"), których nie da się podnieść: widok paczek jest w stanie garażu i się zapisał, zawartość nie.

**Pomiar** (`EParts/Scripts/probe_save.cs`, dane profilu w pamięci; gra 14:36, 2 paczki):

| Zapis | Zegar w zapisie | Paczki |
|---|---|---|
| przed | 13:20 | 1 |
| komenda `save` | 13:20 (źle) | 1 (źle) |
| `SaveLoadHelper.PerformFullSave(true, false)` | 14:36 | 2 |

**Prośba:** w `PerformSave()` wołać `Il2CppCMS.SaveSystem.Helpers.SaveLoadHelper.PerformFullSave(true, false)` (zwraca `UniTask`; koniec zapisu: `SaveManager.Instance.IsSaveInProgress == false`). Sprawdzić też inne miejsca, które zapisują grę: `SaveAndResetRoutine`, `/quit` z `save`, `game.sh restart save`. Z drugim argumentem `true` (autozapis) metoda nic nie zapisała przy otwartym komputerze (`IsAutoSaveBlocked`), więc do komendy się nie nadaje.

**Test:** kupić część z dostawą od razu, `save`, wyjść bez zapisu, wczytać: paczka jest, zegar się zgadza.
