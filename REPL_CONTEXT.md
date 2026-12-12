# CMS2026 Simple Console REPL: kontekst dla AI

> Aktualne dla wersji 1.5.0 (2026-12-12), sprawdzone z `ReplEvaluator.cs`. Gra: Car Mechanic Simulator 2027 (Unity 6, IL2CPP, MelonLoader 0.7.2).

## Jak skrypt jest uruchamiany

- Roslyn kompiluje skrypt w grze. Tekst skryptu jest **ciałem** metody `public static void Execute()` w klasie `public static class __Repl`.
- Wolno: instrukcje, zmienne, lambdy, funkcje lokalne, `return;`.
- **Nie wolno:** `using` na górze skryptu, deklaracje klas i structów, atrybuty, własne metody rozszerzające.
- Wyjście: `Print("tekst")` i `Log("tekst")` (oba `Action<string>`). Trafia do konsoli i do `MelonLoader/Latest.log` z prefiksem `[CMS2027_Simple__Console]`.
- Jedna linia bez średnika na końcu, która jest wyrażeniem, wypisuje swój wynik sama: `eval Time.timeScale`.
- Uruchomienie: `run <kod>` / `eval <kod>`, `runfile <plik.cs>` albo samo wpisanie `plik.cs`. Ścieżka absolutna działa; względna liczy się od `Mods/CMS2026SimpleConsole/`.
- REPL musi być włączony (`repl_enabled` w panelu Config, restart gry) i wymaga bibliotek Roslyn w `UserLibs`.
- Błąd kompilacji: `[REPL] Compile error: <opis>  (<pozycja w szablonie>)  [script line N]`; `N` to linia w skrypcie.
- Agent AI może wysłać skrypt bez użytkownika przez Agent Bridge (`POST /eval`, README).

## Usingi w szablonie (nie pisz ich)

```
System, System.Linq, UnityEngine, UnityEngine.SceneManagement, UnityEngine.UI,
System.Runtime.InteropServices, Il2CppCMS.Player, Il2CppCMS.Player.Controller,
Il2CppCMS.Scenes.Loader, Il2CppCMS.Core.Car, Il2CppCMS.SaveSystem.Containers.Car,
Il2CppInterop.Runtime
+ using static CMS2026SimpleConsole.AgentRepl   (od 1.5.0, pomocniki niżej)
```

Do tego namespace'y zarejestrowane przez inne mody (`ReplEvaluator.RegisterNamespace`). **Brak** m.in. `System.Collections.Generic`, `System.Reflection`, `Il2Cpp`, `Il2CppCMS.Shared`, `MelonLoader`: pisz pełne nazwy (`System.Collections.Generic.List<int>`, `System.Reflection.BindingFlags.Public`, `Il2Cpp.CarDebug`, `MelonLoader.MelonCoroutines`).

## Referencje

Interop gry (`Assembly-CSharp`, `UnityEngine.CoreModule`, `PhysicsModule`, `InputLegacyModule`, `IMGUIModule`, `UIElementsModule`, `TextRenderingModule`, `UIModule`, `UI`, `Unity.TextMeshPro`, `ImageConversionModule`, Fusion, UniTask, `Il2Cppmscorlib`), MelonLoader, Il2CppInterop, Roslyn, biblioteki .NET oraz **każdy DLL moda z `Mods/`** (log: `[REPL] Mod ref added: …`). Typy z innych modów są więc dostępne po pełnej nazwie. Typy spoza tej listy: refleksja po `FullName`.

## Helper w szablonie

Jedyny helper to `GpuPdh` (obciążenie GPU przez Windows PDH, używa go `perfmonitor.cs`):

```csharp
float gpu = GpuPdh.GetUsage();   // 0-100, -1 przy pierwszym wywołaniu albo błędzie
GpuPdh.Cleanup();
```

Helperów `Box()`, `IlCast<T>()`, `GetCarLoaders()`, `GetCarDebug()` z wcześniejszych wersji tego pliku **nie ma**.

## Pomocniki AgentRepl (od 1.5.0, bez prefiksu)

Klasa `CMS2026SimpleConsole.AgentRepl` (DLL konsoli jest w referencjach). Opis z przykładami: `Docs/AgentBridge_ForAgents.md` §3.

- `Args`, `Arg("k", def)`, `ArgInt`, `ArgFloat`, `ArgBool`: argumenty z `/eval?k=v` (`game.sh eval plik.cs k=v`); poza Bridge puste.
- `Vars["k"]`: słownik żywy między skryptami do restartu gry.
- `OutDir`, `OutPath("plik")`: folder wyjścia (`--out` agenta, domyślnie `Mods/CMS2026SimpleConsole/AgentShots`).
- `Result(obj)`: pole `result` (JSON) w odpowiedzi `/eval`.
- `Async(IEnumerator)`, `Frames(n)`: korutyna; odpowiedź Bridge czeka na jej koniec. Funkcja lokalna `System.Collections.IEnumerator Go() { yield return Frames(2); }`, potem `Async(Go());`.
- `RenderView(pos, lookAt, "plik.png", fov, w, h, frames)`, `SaveTex(tex, "plik.png", maxSize)`, `FindCar(carId)`, `MatInfo(material)`, `InGame`.
- Nie nazywaj własnych funkcji lokalnych tak samo, jeśli chcesz użyć pomocnika (lokalna nazwa wygrywa).

## Wzorce

```csharp
// Obiekty w scenie (typ z referencji)
var loaders = UnityEngine.Object.FindObjectsOfType<CarLoader>(true);   // Il2CppCMS.Core.Car
for (int i = 0; i < loaders.Length; i++)
    Print($"[{i}] {loaders[i].CarID}");

// Komponent z namespace Il2Cpp (brak usinga)
var dbg = loaders[0].gameObject.GetComponent<Il2Cpp.CarDebug>();

// Pieniądze
Il2CppCMS.Shared.SharedGameDataManager.AddMoney(1000);
Print("Balance: " + Il2CppCMS.Shared.SharedGameDataManager.Instance.money);

// Typ spoza referencji: szukanie po FullName, potem obiekt w scenie
var t = AppDomain.CurrentDomain.GetAssemblies()
    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
    .FirstOrDefault(x => x.FullName == "Il2CppCMS.Core.TimeManagement.TimeManager");
var raw = UnityEngine.Object.FindObjectOfType(Il2CppType.From(t));
var tm = t.GetConstructor(new[] { typeof(IntPtr) }).Invoke(new object[] { raw.Pointer });
Print("Hour: " + t.GetMethod("GetCurrentHour").Invoke(tm, null));

// Korutyna
MelonLoader.MelonCoroutines.Start(MyRoutine());
System.Collections.IEnumerator MyRoutine() { yield return new WaitForSeconds(1f); Print("done"); }
```

## Wskazówki

- Unity API tylko z głównego wątku (skrypt i tak na nim działa); nie twórz własnych wątków dla obiektów gry.
- Tablice IL2CPP (`Il2CppReferenceArray<T>`) iteruj pętlą `for` po `.Length`.
- Każdą sekcję owijaj w `try { … } catch (Exception ex) { Print(ex.Message); }`, żeby jeden wyjątek nie ukrył reszty wyników.
- Wypisuj dane z etykietą (`Print("[probe] money=" + …)`), żeby grep w logu był jednoznaczny.
- Zmiana stanu gry (auta, zapis): każ zapisać grę przed uruchomieniem.
