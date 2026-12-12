# Latające auto (spinner mode) + efekty lotu

Eksperyment z 2026-11-29, sprawdzony w grze (CMS2027 Demo, Simple Console 1.4.0, Lacroix Modiquer). Skrypty REPL, bez zmian w kodzie konsoli.

## Pliki

- `flycar.cs`: tryb lotu (v2, płynny).
- `flyfx.cs`: efekty przy szybkim locie + detektor przeszkód. Wymaga działającego `flycar.cs`.

**Od 2026-12-12 tryb lotu jest w DLL konsoli** (`CMS2026 Simple Console/FlyCar.cs`, komenda `flycar`, uruchamiany też przez `summondelorian`), razem ze składaniem kół (`WheelFold.cs`: felga + tarcza/bęben, auto fizyczne i zaparkowane). `flycar.cs` zostaje jako skrypt do eksperymentów (bez tarcz w składaniu); obie wersje używają `__FlyCarFlag`, więc się zastępują.

Uruchomienie skryptu: `runfile C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\flycar.cs`, potem to samo z `flyfx.cs` (albo `bash Scripts/game.sh eval <plik>`). Ponowne uruchomienie zastępuje poprzednią instancję.

## Sterowanie

| Klawisz | Akcja |
|---|---|
| CapsLock albo F9 (w aucie) | lot włącz / wyłącz (v6; wyłączenie = grawitacja wraca) |
| opadanie nisko nad ziemię (bez Space) | lądowanie, zwykła jazda (od v4) |
| W / S | przód / tył |
| A / D | skręt (auto przechyla się) |
| Space / Left Ctrl | góra / dół (w zwykłej jeździe Space to ręczny gry) |
| Left Shift | turbo (95 m/s zamiast 38; w jeździe turbo gry) |

Koła (v6): wysoko (ponad 2,5 m nad wysokością jazdy, `foldUp=`) składają się w 0,9 s (`foldSecs=`) o 90° wokół osi przód-tył, zewnętrzną stroną w dół, 0,08 m w górę i 0,15 m do środka (`tuck=`); poniżej 1,6 m (`foldDown=`) i po wyłączeniu lotu wracają. Felga (`Model/Wheels/<FL..RR>/<rim>`) przechodzi na ten czas pod własny punkt obrotu `__Fold<FL..RR>` (gra kręci i skręca `FL` itd.). Sprawdzone zrzutem na latającym aucie. Białe krążki poświaty pod kołami usunięte; w zawisie co 1,5 do 4 s krótki wyrzut dymu (też wysoko).

Zawis (v6, 2026-12-12): auto prawie stojące w powietrzu (bez W/S, wolniej niż 8 m/s, ponad 0,8 m nad wysokością jazdy) kołysze się jak statek: falowanie w pionie z okresem ok. 5 s (ok. ±0,3 m), przechył na boki 2,5° i przód/tył 1,5°; `wobble=` skaluje (0 = wyłączone). Ściany mapy wyłącza sam skrypt.

Wysiadka z auta wyłącza lot sama. v4 (2026-12-12): start i lądowanie same, dym odrzutu w dół spod kół i niebieska poświata przy starcie i zawisie; argumenty `hold=` (czas Space), `land=` (wysokość lądowania nad wysokością jazdy, 0,5 m), `smoke=0`. v6 (prośba użytkownika): start tylko CapsLock / F9, bo Space to ręczny, a Shift turbo w zwykłej jeździe (v4/v5 startowały przytrzymaniem Space / Shift); nos nie pochyla się od prędkości. Od v5 w locie niebieskie smugi z dysz Time Machine (bloki wentylów, ±0,365; 0,855; −2,26 w układzie korzenia; auto rozpoznawane po materiale `plutonium glow_iac`), w innych autach z tylnych świateł. Materiał dymu: `DustPuffParticle` (tylko gdy gra kurzy) albo `DustMote` (`Shader Graphs/ParticleUnlit`, alpha z koloru wierzchołków, więc każdy kłąb ma własny mesh).

## Jak to działa

- Fizyka auta w jeździe: `SceneCarPhysicsManager/Car (Owner 1)` (Rigidbody, `CMSVehicleController`, Fusion `NetworkTransform`). Na postoju Rigidbody jest kinematyczny, w jeździe nie: po tym skrypt poznaje, że gracz siedzi w aucie.
- Lot: `useGravity = false`, co krok fizyki `linearVelocity` = prędkość docelowa (z bezwładnością), obrót przez `angularVelocity` w stronę celu (yaw z A/D, pitch z prędkości, roll ze skrętu).
- **Rwanie (v1):** ustawianie `rb.rotation` i prędkości w `Update` (47 FPS) przy fizyce co 0,02 s i `Interpolate` dawało szarpanie. **v2:** sterowanie w `yield return new WaitForFixedUpdate()` (MelonCoroutines to obsługuje, 51 kroków/s), obrót tylko przez `angularVelocity`. Wejście czytane w osobnej korutynie co klatkę (F9 przez `GetKeyDown` w kroku fizyki by ginęło).
- Znaczniki w scenie: `__FlyCarFlag` (skrypt działa; usunięcie = stop), `__FlyCarFlying` (trwa lot; używa go `flyfx.cs`).

## Efekty (`flyfx.cs`)

- Od ok. 65 km/h, skala do ok. 320 km/h.
- Wstęgi światła z dwóch punktów z tyłu auta: segmenty z kostek (`HDRP/Unlit`), pula obiektów, zwężają się przez 0,55 s. `TrailRenderer` jest wycięty z builda gry (`FindObjectsOfType<TrailRenderer>` rzuca wyjątek), stąd własne segmenty.
- Dym: kwadraty z kolorami wierzchołków, materiał `DustPuffParticle` (shader `CMS21/ParticleUnlitSoft`, przezroczysty) skopiowany ze sceny, alpha przez `MaterialPropertyBlock` `_Color`, billboard do kamery. `ParticleSystem` nie jest w referencjach REPL.
- Poświata: kopia pierwszego światła punktowego ze sceny (ma `HDAdditionalLightData`, w HDRP nowe `Light` bez niego to ryzyko).
- Detektor: gdy prędkość zadana > 12 m/s, a rzeczywista < 25% przez 8 kroków, wypisuje `[flyfx] BLOCKED` z pozycją, colliderami w pobliżu (`OverlapSphere`) i `rb.SweepTest`.

## Niewidzialne ściany mapy (znalezione detektorem)

| Obiekt | Co | Decyzja |
|---|---|---|
| `!Garage/Buildings/Exterior/Colliders/Garage_Exterior_Border_Collider` | MeshCollider wokół mapy, 584×64×534 m, renderer wyłączony | wyłączony collider |
| `!Garage/Buildings/Dock/Garage_Dock_Collider_1` | blok nad portem, wierzch 8–13 m nad podłogą, renderer wyłączony | wyłączony collider |
| `Garage_Exterior_Collider_1/_2` | podłoga/teren (y ≈ 0) | **nie ruszać**, inaczej spadanie pod mapę |
| `PlayerVehiclePositionResetZone`, `PlayerPositionResetZone` | triggery 30–50 m pod mapą (reset po spadnięciu) | nie są ścianami |

Wyłączenie (do przeładowania sceny; od 2026-12-12 robi to sam `flycar.cs` przy starcie skryptu i każdym starcie lotu, `DisableMapWalls`):

```csharp
foreach (var n in new[] { "Garage_Exterior_Border_Collider", "Garage_Dock_Collider_1" }) { var g = GameObject.Find(n); if (g != null) foreach (var c in g.GetComponents<Collider>()) c.enabled = false; }
```

Uwaga przy szukaniu: oba collidery mają komponent `MeshRenderer` (wyłączony), więc filtr "collider bez renderera" ich nie znajduje; trzeba sprawdzać `renderer.enabled`. `removedemowalls` ich nie obejmuje (w 2027 zgłasza `Not found: Garage_Exterior_Demo_Collider`, `Garage_Exterior_Demo_Wall_Blocked_1`).

## Pułapki REPL z tej sesji

- DLL konsoli nie jest referencją REPL: typy `CMS2026SimpleConsole.*` tylko refleksją po `FullName` (chowanie konsoli: `ConsolePlugin.ConsoleComponent` → pole `_renderer` → `SetVisible(false)`).
- Jednolinijkowy skrypt zaczynający się od `foreach` i bez `;` na końcu jest brany za wyrażenie (błąd kompilacji); zacząć od deklaracji zmiennej.
- Render pipeline: HDRP. Działa `HDRP/Unlit` (`_UnlitColor`), nie ma URP ani `Unlit/Color`.

## Kod: flycar.cs

```csharp
// Spinner mode v2: F9 w aucie włącza/wyłącza lot. W/S przód/tył, A/D skręt, Space w górę, LeftCtrl w dół, LeftShift boost.
// Fizyka w kroku FixedUpdate, obrót przez angularVelocity (interpolacja Rigidbody zostaje gładka).
// Zatrzymanie: usuń obiekt "__FlyCarFlag" albo zmień scenę. Stan lotu dla innych skryptów: obiekt "__FlyCarFlying" istnieje = lot.
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
try {
    var pt = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).First(x => x.FullName == "CMS2026SimpleConsole.ConsolePlugin");
    var pm = pt.GetProperty("ConsoleComponent", BF); var pf = pt.GetField("ConsoleComponent", BF);
    object comp = pm != null ? pm.GetValue(null) : pf.GetValue(null);
    var r = comp.GetType().GetField("_renderer", BF).GetValue(comp);
    r.GetType().GetMethod("SetVisible").Invoke(r, new object[] { false });
} catch (Exception ex) { Print("[flycar] hide console: " + ex.Message); }

var old = GameObject.Find("__FlyCarFlag");
if (old != null) UnityEngine.Object.Destroy(old);
var flag = new GameObject("__FlyCarFlag");

Rigidbody FindCarRb() {
    var phys = GameObject.Find("SceneCarPhysicsManager");
    if (phys == null) return null;
    var car = phys.transform.Find("Car (Owner 1)");
    if (car == null) return null;
    var rb = car.GetComponent<Rigidbody>();
    return (rb != null && !rb.isKinematic) ? rb : null;
}

// wejście czytane co klatkę, fizyka co krok
float fwdIn = 0, turnIn = 0, upIn = 0; bool boost = false; bool togglePressed = false;
bool flying = false;
Rigidbody rb = null;
float yaw = 0, roll = 0, pitch = 0;
Vector3 vel = Vector3.zero;
GameObject flyingMarker = null;

void StartFlying(bool fromAir) {
    flying = true;
    rb.useGravity = false;
    rb.interpolation = RigidbodyInterpolation.Interpolate;
    yaw = rb.rotation.eulerAngles.y; roll = 0; pitch = 0;
    vel = rb.linearVelocity + (fromAir ? Vector3.zero : Vector3.up * 6f);
    if (flyingMarker == null) flyingMarker = new GameObject("__FlyCarFlying");
}
void StopFlying(string why) {
    flying = false;
    if (rb != null) rb.useGravity = true;
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    Print("[flycar] " + why);
}

// przejęcie lotu z poprzedniej wersji skryptu (auto w powietrzu bez grawitacji)
rb = FindCarRb();
if (rb != null && !rb.useGravity) { StartFlying(true); Print("[flycar] v2 took over the flight"); }
else Print("[flycar] v2 armed: get in the car and press F9");

MelonLoader.MelonCoroutines.Start(InputLoop());
MelonLoader.MelonCoroutines.Start(PhysicsLoop());

System.Collections.IEnumerator InputLoop() {
    while (flag != null) {
        fwdIn = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        turnIn = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        upIn = (Input.GetKey(KeyCode.Space) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f);
        boost = Input.GetKey(KeyCode.LeftShift);
        if (Input.GetKeyDown(KeyCode.F9)) togglePressed = true;
        yield return null;
    }
}

System.Collections.IEnumerator PhysicsLoop() {
    yield return new WaitForFixedUpdate();
    while (flag != null) {
        if (togglePressed) {
            togglePressed = false;
            if (!flying) {
                rb = FindCarRb();
                if (rb == null) Print("[flycar] not in a car (no active car physics)");
                else { StartFlying(false); Print("[flycar] LIFT OFF"); }
            } else StopFlying("flight off, gravity back");
        }
        if (flying) {
            if (rb == null || rb.isKinematic) StopFlying("left the car, flight off");
            else {
                float dt = Time.fixedDeltaTime;
                float maxSpeed = boost ? 95f : 38f;
                yaw += turnIn * 70f * dt;
                var heading = Quaternion.Euler(0, yaw, 0);
                Vector3 target = heading * Vector3.forward * (fwdIn * maxSpeed) + Vector3.up * (upIn * (boost ? 20f : 12f));
                if (upIn == 0) target.y += Mathf.Sin(Time.time * 1.7f) * 0.4f;
                vel = Vector3.Lerp(vel, target, 1f - Mathf.Exp(-1.8f * dt));
                float fwdSpeed = Vector3.Dot(vel, heading * Vector3.forward);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(fwdSpeed / maxSpeed, -1f, 1f) * 6f - vel.y * 0.5f, 1f - Mathf.Exp(-2.5f * dt));
                roll = Mathf.Lerp(roll, -turnIn * 20f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 15f + 0.3f), 1f - Mathf.Exp(-2.5f * dt));
                rb.useGravity = false;
                rb.linearVelocity = vel;
                // obrót w stronę celu przez prędkość kątową (bez teleportu rotacji)
                var targetRot = Quaternion.Euler(pitch, yaw, roll);
                var delta = targetRot * Quaternion.Inverse(rb.rotation);
                float ang; Vector3 axis;
                delta.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                if (float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.01f) rb.angularVelocity = Vector3.zero;
                else rb.angularVelocity = axis.normalized * (ang * Mathf.Deg2Rad / dt * 0.35f);
            }
        }
        yield return new WaitForFixedUpdate();
    }
    if (flying && rb != null && !rb.isKinematic) rb.useGravity = true;
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    Print("[flycar] stopped");
}
```

## Kod: flyfx.cs

```csharp
// Fly FX: przy szybkim locie (flycar) świecące wstęgi z dwóch "silników", dym i poświata. Plus detektor przeszkód (log, gdy coś zatrzyma auto).
// Usunięcie: obiekt "__FlyFX".
var oldFx = GameObject.Find("__FlyFX");
if (oldFx != null) UnityEngine.Object.Destroy(oldFx);
var root = new GameObject("__FlyFX");

var unlit = Shader.Find("HDRP/Unlit");
var matCore = new Material(unlit); matCore.SetColor("_UnlitColor", new Color(0.4f, 2.5f, 4f));
var matHot = new Material(unlit); matHot.SetColor("_UnlitColor", new Color(3f, 4f, 5f));

Material smokeMat = null;
var rends = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
for (int i = 0; i < rends.Length; i++) { var m = rends[i].sharedMaterial; if (m != null && m.name == "DustPuffParticle") { smokeMat = new Material(m); break; } }
if (smokeMat == null) Print("[flyfx] smoke material not found, smoke off");

// kwadrat z kolorami wierzchołków (shader cząsteczek bierze alpha z koloru)
var quad = new Mesh();
quad.vertices = new Vector3[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
quad.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
quad.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
quad.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
quad.RecalculateNormals(); quad.RecalculateBounds();

// pule obiektów
var segPool = new System.Collections.Generic.List<Transform>(); var segBorn = new System.Collections.Generic.List<float>(); var segW = new System.Collections.Generic.List<float>();
var puffPool = new System.Collections.Generic.List<Transform>(); var puffBorn = new System.Collections.Generic.List<float>(); var puffVel = new System.Collections.Generic.List<Vector3>(); var puffSize = new System.Collections.Generic.List<float>();
var mpb = new MaterialPropertyBlock();
float segLife = 0.55f, puffLife = 1.8f;

Transform GetSeg() {
    for (int i = 0; i < segPool.Count; i++) if (!segPool[i].gameObject.activeSelf) { segPool[i].gameObject.SetActive(true); return segPool[i]; }
    var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
    UnityEngine.Object.Destroy(c.GetComponent<Collider>());
    var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = matCore; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    c.transform.SetParent(root.transform, false);
    segPool.Add(c.transform); segBorn.Add(0); segW.Add(0);
    return c.transform;
}
int GetPuff() {
    for (int i = 0; i < puffPool.Count; i++) if (!puffPool[i].gameObject.activeSelf) { puffPool[i].gameObject.SetActive(true); return i; }
    var g = new GameObject("puff");
    g.transform.SetParent(root.transform, false);
    g.AddComponent<MeshFilter>().sharedMesh = quad;
    var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = smokeMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    puffPool.Add(g.transform); puffBorn.Add(0); puffVel.Add(Vector3.zero); puffSize.Add(1);
    return puffPool.Count - 1;
}

// poświata: kopia światła punktowego z gry (ma HDAdditionalLightData)
Light glow = null;
var lights = UnityEngine.Object.FindObjectsOfType<Light>(true);
Light srcLight = null;
for (int i = 0; i < lights.Length; i++) if (lights[i].type == LightType.Point) { srcLight = lights[i]; break; }
float baseIntensity = 0;
if (srcLight != null) {
    var lg = UnityEngine.Object.Instantiate(srcLight.gameObject);
    lg.name = "FlyGlow";
    lg.transform.SetParent(root.transform, false);
    glow = lg.GetComponent<Light>();
    glow.color = new Color(0.3f, 0.75f, 1f);
    glow.range = 14f;
    glow.shadows = LightShadows.None;
    baseIntensity = srcLight.intensity;
    glow.enabled = false;
    lg.SetActive(true);
}

Rigidbody CarRb() {
    var phys = GameObject.Find("SceneCarPhysicsManager"); if (phys == null) return null;
    var car = phys.transform.Find("Car (Owner 1)"); if (car == null) return null;
    var rb = car.GetComponent<Rigidbody>(); return (rb != null && !rb.isKinematic) ? rb : null;
}

var engines = new Vector3[] { new Vector3(-0.5f, 0.55f, -1.95f), new Vector3(0.5f, 0.55f, -1.95f) };
var lastPts = new Vector3[2]; bool hasLast = false;
Vector3 prevPos = Vector3.zero; bool hasPrev = false; int blocked = 0; float lastReport = -10f;

MelonLoader.MelonCoroutines.Start(Loop());
MelonLoader.MelonCoroutines.Start(Animate());
Print("[flyfx] ready: fly fast (over ~70 km/h) for trails, smoke and glow");

System.Collections.IEnumerator Loop() {
    yield return new WaitForFixedUpdate();
    while (root != null) {
        var rb = CarRb();
        bool flying = GameObject.Find("__FlyCarFlying") != null;
        if (rb != null && flying) {
            var t = rb.transform;
            float dt = Time.fixedDeltaTime;
            float speed = hasPrev ? (rb.position - prevPos).magnitude / dt : 0f;
            float cmd = rb.linearVelocity.magnitude;
            float k = Mathf.Clamp01((speed - 18f) / 70f); // 0 przy ~65 km/h, 1 przy ~320 km/h
            // wstęgi
            var pts = new Vector3[2];
            for (int e = 0; e < 2; e++) pts[e] = t.TransformPoint(engines[e]);
            if (k > 0.01f && hasLast) {
                for (int e = 0; e < 2; e++) {
                    var a = lastPts[e]; var b = pts[e];
                    var d = b - a; float len = d.magnitude;
                    if (len < 0.01f || len > 15f) continue;
                    var s = GetSeg();
                    int idx = segPool.IndexOf(s);
                    s.position = (a + b) * 0.5f;
                    s.rotation = Quaternion.LookRotation(d / len, t.up);
                    float w = 0.12f + 0.3f * k;
                    s.localScale = new Vector3(w, w, len + w);
                    s.GetComponent<MeshRenderer>().sharedMaterial = k > 0.6f ? matHot : matCore;
                    segBorn[idx] = Time.time; segW[idx] = w;
                }
            }
            // dym
            if (smokeMat != null && k > 0.05f) {
                int n = k > 0.5f ? 2 : 1;
                for (int e = 0; e < 2; e++) for (int j = 0; j < n; j++) {
                    if (UnityEngine.Random.value > 0.35f + 0.65f * k) continue;
                    int pi = GetPuff();
                    puffPool[pi].position = pts[e] + UnityEngine.Random.insideUnitSphere * 0.3f;
                    puffBorn[pi] = Time.time;
                    puffVel[pi] = -t.forward * (3f + 6f * k) + UnityEngine.Random.insideUnitSphere * 1.2f + Vector3.up * 0.5f;
                    puffSize[pi] = 0.8f + 1.5f * k;
                }
            }
            // poświata
            if (glow != null) {
                glow.enabled = k > 0.01f;
                glow.transform.position = t.TransformPoint(new Vector3(0, 0.4f, -2.6f));
                glow.intensity = baseIntensity * (0.5f + 3f * k) * (1f + Mathf.Sin(Time.time * 40f) * 0.08f);
            }
            for (int e = 0; e < 2; e++) lastPts[e] = pts[e];
            hasLast = true;
            // detektor przeszkód: komenda prędkości duża, a auto stoi
            if (hasPrev && cmd > 12f && speed < cmd * 0.25f) blocked++; else blocked = 0;
            if (blocked == 8 && Time.time - lastReport > 3f) {
                lastReport = Time.time;
                var p = rb.position;
                Print($"[flyfx] BLOCKED at {p} cmd={cmd:F0} m/s real={speed:F1} m/s dir={rb.linearVelocity.normalized}");
                var hits = Physics.OverlapSphere(p + rb.linearVelocity.normalized * 2f, 4f, ~0, QueryTriggerInteraction.Collide);
                var seen = new System.Collections.Generic.HashSet<string>();
                for (int i = 0; i < hits.Length; i++) {
                    var h = hits[i]; if (h.transform.IsChildOf(t)) continue;
                    var tr = h.transform; var path = tr.name; var pp = tr.parent; int dd = 0;
                    while (pp != null && dd < 4) { path = pp.name + "/" + path; pp = pp.parent; dd++; }
                    if (seen.Add(path)) Print($"[flyfx]   near: {path} {h.GetIl2CppType().Name} trig={h.isTrigger} layer={LayerMask.LayerToName(h.gameObject.layer)} rend={(h.GetComponent<Renderer>() != null)} size={h.bounds.size}");
                }
                RaycastHit rh;
                if (rb.SweepTest(rb.linearVelocity.normalized, out rh, 5f, QueryTriggerInteraction.Ignore)) {
                    var tr = rh.collider.transform; var path = tr.name; var pp = tr.parent; int dd = 0;
                    while (pp != null && dd < 4) { path = pp.name + "/" + path; pp = pp.parent; dd++; }
                    Print($"[flyfx]   sweep hit: {path} d={rh.distance:F1} layer={LayerMask.LayerToName(rh.collider.gameObject.layer)}");
                } else Print("[flyfx]   sweep: nothing in front (not a collider, maybe a game script)");
            }
            prevPos = rb.position; hasPrev = true;
        } else {
            hasLast = false; hasPrev = false; blocked = 0;
            if (glow != null) glow.enabled = false;
        }
        yield return new WaitForFixedUpdate();
    }
}

System.Collections.IEnumerator Animate() {
    while (root != null) {
        float now = Time.time;
        var cam = Camera.main;
        for (int i = 0; i < segPool.Count; i++) {
            if (!segPool[i].gameObject.activeSelf) continue;
            float a = (now - segBorn[i]) / segLife;
            if (a >= 1f) { segPool[i].gameObject.SetActive(false); continue; }
            float w = segW[i] * (1f - a);
            var sc = segPool[i].localScale; segPool[i].localScale = new Vector3(w, w, sc.z);
        }
        for (int i = 0; i < puffPool.Count; i++) {
            if (!puffPool[i].gameObject.activeSelf) continue;
            float a = (now - puffBorn[i]) / puffLife;
            if (a >= 1f) { puffPool[i].gameObject.SetActive(false); continue; }
            puffPool[i].position += puffVel[i] * Time.deltaTime;
            puffVel[i] = puffVel[i] * (1f - 1.5f * Time.deltaTime) + Vector3.up * 0.6f * Time.deltaTime;
            float s = puffSize[i] * (1f + a * 3f);
            puffPool[i].localScale = new Vector3(s, s, s);
            if (cam != null) puffPool[i].rotation = Quaternion.LookRotation(puffPool[i].position - cam.transform.position);
            mpb.SetColor("_Color", new Color(0.75f, 0.85f, 1f, 0.55f * (1f - a) * Mathf.Clamp01(a * 6f)));
            puffPool[i].GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }
        yield return null;
    }
}
```
