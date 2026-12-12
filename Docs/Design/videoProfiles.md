# Video Profiles (niewydane, potwierdzone w grze 2026-12-12)

Kod: `CMS2026 Simple Console/VideoProfiles.cs`, wołany z `DevConsoleComponent.Update` (`VideoProfiles.Tick(_renderer.IsVisible)`). Goale G11, G12 przeszły.

## Zasady

- **UITK Framework tylko refleksją** (assembly `_CMS2026_UITK_Framework`, typy `FrameworkAPI`, `UIShortcutBar`, `UIPanel`). Konsola nie ma do niego referencji i nigdy nie będzie go wymagać. Bez frameworka: brak panelu, skrótu i komendy `videoprofiles`.
- Skrót `[1] Video Profiles` na pasku frameworka tylko w aktywnej zakładce Video; klawisz `Alpha1`; ignorowany przy otwartej konsoli i przy fokusie w polu tekstowym panelu (`UIPanel.IsTextInputFocused`). Pasek chowany po wyjściu tylko, jeśli był schowany wcześniej (współdzielony z innymi modami).
- Apply zmienia tylko wartości w menu (temp settings gry); zapis robi gracz przyciskiem Save.
- Profile: `Mods/CMS2026SimpleConsole/VideoProfiles/<nazwa>.txt`, linia `SettingType|btn/sw|indeks|tekst`.

## Fakty o grze (sprawdzone REPL-em)

- `Il2CppCMS.Scenes.MainMenu.Settings.VideoSettingsTab`: aktywna zakładka = `isActive`, pozycje w `settingsButtons` (23 w Demo: `SettingsButton` albo `SettingsSwitch`).
- `SettingsButton`: wartość `selector.selectorLogic.GetDisplayValue()` / `GetValueForEvent()`; ustawienie `SetOption(index, true)` (odpala event, gra widzi zmianę, `SettingsChanged()` = true).
- `SettingsSwitch`: `OnButtonClick(1)` = Yes, `OnButtonClick(0)` = No. Ustawienie `currentValue` + `UpdateValue(true)` NIE działa (UpdateValue czyta z temp settings i nadpisuje).
- Preset `Quality` ustawiany pierwszy, żeby nie nadpisał pojedynczych wartości. Rozdzielczość szukana po tekście, gdy indeks się nie zgadza.
