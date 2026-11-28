# Dziennik odkryć

> Krótkie wpisy z datą: co ustalono, skąd, gdzie zapisano wniosek. Nowe wpisy na końcu.

## 2026-11-20: setup dokumentacji dla agentów

- Struktura dokumentacji na wzór GlideRail (`CLAUDE.md`, `Docs/`, `.claude/`, `Scripts/_build_check.sh`). Kod nietknięty.
- Konsola 1.3.2 działa w 2027 (log: REPL 193 referencje OK, `runfile` ze ścieżką absolutną, komendy modów).
- **Port konsoli na 2027 (niezacommitowany diff użytkownika) to źródło potwierdzonych zamienników API gry**, użytych też w dokumentach portu NPC, TheBucket i OXL:
  - `SharedGameDataManager.Instance.AddMoneyRpc(x)` → statyczne `SharedGameDataManager.AddMoney(x)`; ustawianie: `SharedGameDataManager.SetMoney(x)`.
  - `SceneLoader.Instance.LoadScene("Garage")` → `LoadScene("Garage", default)` (nowy drugi parametr).
  - `CarLoader.orderConnection` → `connectedOrderId`; `SetCustomerCar(false, 0)` → właściwość `CustomerCar = false` + `connectedOrderId = 0`.
  - `Il2CppCMS.Core.OrderGenerator` → `Il2CppCMS.Core.Orders.OrderGenerator`; `CancelJob(id, false)` → `CancelOrder(id, false)`.
  - `CarLoader.Dev_RepairAllBody()` → `RepairAllBodyParts()`; `SetConditionAll(1f)` (refleksja) → `CarLoaderExtension.SetRandomPartsConditions(car, 1f, 1f)` + `CarLoaderExtension.SetInteriorCondition(car, 1f)` + `car.SetConditionOnDetails(1f)`.
- Błędy w logu: `carslocation` (stary folder `…2026 Demo_Data`), brak `horse.png` (`Docs/BACKLOG.md`).
