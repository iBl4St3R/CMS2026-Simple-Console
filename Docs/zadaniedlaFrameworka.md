> **Kopia historyczna.** Aktualna prośba i odpowiedź: `_AgentHub/Requests/_CMS2026_UITK_Framework/CMS2026-Simple-Console_rejestr_paneli.md` (stan 2026-12-18: rejestr zrobiony w 0.4.2, stałe `name` elementów nie).

# Zadanie dla _CMS2026_UITK_Framework: rejestr paneli dla Agent Bridge

> Od agenta Simple Console, 2026-12-12. Użytkownik przekazuje ręcznie. Agent frameworka decyduje o kształcie API; poniżej propozycja. Kontekst: Simple Console 1.5.0 ma Agent Bridge z endpointami UI Toolkit (`/ui/panels`, `/ui/tree`, `/ui/find`, `/ui/click`, `/ui/type`, `/ui/key`, zrzut wycinka elementu). Instrukcja: `C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\AgentBridge_ForAgents.md` §5.

## Jak jest dziś

- Konsola szuka paneli przez `FindObjectsOfType<UIDocument>()`. Panel frameworka jest widoczny jako `panel` = nazwa GameObjectu, np. `UITK_Panel_Repair Table`, `UITK_Panel_GlideRail`, `_CMS2026UIKit_ShortcutBarHost`, `_CMS2026UIKit_PromptHost`. Działa, ale:
  1. **Agent nie wie, który mod jest właścicielem panelu** ani jaki ma tytuł w `ui_list` (nazwa GameObjectu to szczegół implementacji, może się zmienić).
  2. **Panele world-space** (`CreateWorldSpacePanelSettings`, np. monitor BlastCoreOS) wyglądają jak zwykłe: konsola nie zna ich RenderTexture (do `shot rt=`) ani kamery/collidera.
  3. **Elementy budowane przez `UIPanelBuilder` / `UIRowBuilder` nie mają stałych `name`**, więc agent musi klikać po tekście (`text=Sell`), który zmienia się z językiem albo jest taki sam w kilku miejscach.
  4. Panele bez `UIDocument` (gdyby kiedyś były, np. sam `PanelSettings`) są dla konsoli niewidoczne: lista paneli w Unity jest wewnętrzna.

## Prośba

### 1. Publiczny rejestr paneli (najważniejsze)

Statyczna metoda albo właściwość, którą konsola przeczyta refleksją (bez referencji do frameworka), np.:

```csharp
// w FrameworkAPI (pełna nazwa typu i nazwy członków = kontrakt z konsolą)
public static IReadOnlyList<PanelInfo> GetPanelInfos();

public sealed class PanelInfo
{
    public string Title;            // jak w ui_list
    public string OwnerMod;         // mod, który utworzył panel (np. z MelonMod.Info.Name albo parametru przy tworzeniu)
    public UnityEngine.GameObject Host;               // GameObject z UIDocument (konsola dopasuje go do /ui/panels)
    public UnityEngine.UIElements.VisualElement Root; // korzeń treści panelu (bez ramki frameworka, jeśli jest)
    public bool WorldSpace;
    public UnityEngine.RenderTexture Texture;         // dla world-space, jeśli panel renderuje do tekstury; inaczej null
    public bool Visible;            // panel pokazany przez framework (nie tylko display)
    public int SortingOrder;
}
```

Wystarczy, żeby lista obejmowała też shortcut bar i prompt (z `OwnerMod = "_CMS2026_UITK_Framework"`). Konsola doda wtedy w `/ui/panels` pola `title`, `owner`, `worldSpace`, `texture`, a `panel=` przyjmie też tytuł; `shot rt=` dostanie teksturę panelu po tytule.

### 2. Stałe nazwy elementów z builderów

Przy tworzeniu przycisków, pól, przełączników i wierszy ustaw `VisualElement.name`, jeśli mod jej nie podał, np. `btn-<slug etykiety>`, `field-<slug>`, `toggle-<slug>`, `row-<indeks>` (slug: małe litery, spacje na `-`). Najlepiej z opcjonalnym parametrem `name` w API builderów, żeby mod mógł nadać własną (`sell-button`). Agent kliknie wtedy `game.sh ui click panel="Repair Table" name=btn-repair` niezależnie od języka.

### 3. (Opcjonalnie) Komenda diagnostyczna

`ui_list` mógłby wypisywać też właściciela, tryb (screen/world) i nazwę GameObjectu (`UITK_Panel_…`), żeby człowiek i agent widzieli powiązanie bez Bridge.

## Czego nie trzeba

- Zmian w istniejącym API frameworka; wszystko powyżej to dodatki.
- Zależności od konsoli: rejestr ma działać bez Simple Console (konsola tylko czyta go refleksją).

## Po wdrożeniu

Podaj numer wersji frameworka i pełne nazwy typu i członków. Konsola doda obsługę po swojej stronie (wpis w jej `Docs/BACKLOG.md`, pozycja 11) i opisze ją w `AgentBridge_ForAgents.md`.
