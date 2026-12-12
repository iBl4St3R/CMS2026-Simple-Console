# Kolor auta w locie: lakier i materiały karoserii (CMS2027 Demo)

Sprawdzone w grze 2026-12-12 skryptami REPL i zrzutami (`RenderView`), na DeLoreanie Time Machine (ImportAnyCar `2583260605`, wersja 2) i autach CMS2021 z IAC.

## Dwa sposoby

| Sposób | Kiedy działa | Jak |
|---|---|---|
| Lakier gry | auta lakierowane (F50, McLaren, Countach, Veyron) | `CarLoader.SetColorAndPaintTypeOnAllParts(Color, Il2Cpp.PaintType, true)`; trwale dla gry: `SetCurrentColor(Color)`, `SetCurrentPaintType(pt)`. Odczyt: `CarLoader.CurrentPaintType` (DeLorean: `Gloss`). Fala tęczy przez 5 aut co 0,08 s przy 30 FPS bez problemu (`AgentShow/wave.cs`). |
| `_Color` materiału | części z gołego metalu, których lakier gry nie rusza (DeLorean: stal) | `material.SetColor("_Color", c)` na instancjach materiałów auta; co klatkę bez kosztu. Tylko wygląd, gra tego nie zapisuje. |

**DeLorean ma karoserię ze stali, nie z lakieru:** `SetColorAndPaintTypeOnAllParts` nie zmienia nic widocznego.

## Materiały karoserii DeLoreana (shader `CMS25/CarGeneralShader26`)

- `body_brushedaluminium`: duże panele (`body`, `hood`, `door_*`).
- `body_steel`: panele i błotniki (`fender_*`, `door_*`). Uwaga: `body_steel_black` to coś innego (czarne elementy); dopasowywać nazwę dokładnie (`body_steel` albo `body_steel (Instance)`).
- `body_silvermat`: listwy i drobne elementy.
- Razem 33 instancje w Time Machine. Oryginał `_Color` = biały (1, 1, 1, 1), na nim wracać.
- Nazwy mają sufiks ` (Instance)`: to instancje tego auta, więc zmiana nie przechodzi na inne auta tego modelu.

Wynik: `_Color` mnoży albedo, przy `_Metal` = 1 daje kolorowy metal (mocny, połyskliwy). Alternatywa: `_SolidColor` + `_SolidWeight` (0..1) daje bardziej matowy, płaski kolor; po użyciu `_SolidWeight` = 0.

Inne właściwości shadera warte uwagi: `_Smoothness` (0,63), `_Dirtness`, `_Dust`, `_RustWeight`, `_SolidFlashing` / `_SolidFlashingForce` (miganie, niesprawdzone), `_EmissionColor`.

## Kod (REPL)

```csharp
var root = car.GetModel().transform.parent;   // korzeń car_<id>
var mats = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
    .Where(m => m != null && m.HasProperty("_Color") && (m.name.StartsWith("body_brushedaluminium") || m.name.StartsWith("body_silvermat") || m.name == "body_steel (Instance)"))
    .Distinct().ToArray();
foreach (var m in mats) m.SetColor("_Color", Color.HSVToRGB(hue, 0.85f, 1f));   // na koniec Color.white
```

## Światła

Fioletowe światła (`AgentShow/garage_show.cs`, `summondelorian`): `Light` w dzieciach korzenia (`l.color`), emisja szkieł lamp: renderery `headlight*` / `taillight*`, materiały z `lights` w nazwie, `_EmissiveColor` = kolor × 40; najpierw `CarLoader.ToggleLights(true, true)`, gdy `!AreLightsOn`, potem jeszcze raz kolor `Light` (włączenie może je odtworzyć).

## Gdzie użyte

`CMS2026 Simple Console/SummonDelorean.cs` (`Rainbow`, `PurpleLights`): tęcza w czasie przylotu i wylotu autopilotem, po wylądowaniu biały.
