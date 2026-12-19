// Spinner mode v6 (2026-12-12): CapsLock (albo F9) w aucie = lot włącz/wyłącz; nisko nad ziemią przy opadaniu auto samo wraca do jazdy. Zmienia stan: fizyka auta w locie, wyłącza niewidzialne ściany mapy do przeładowania sceny.
// W locie: W/S przód/tył, A/D skręt, Space w górę, LeftCtrl w dół, LeftShift turbo. W zwykłej jeździe Space (ręczny) i Shift (turbo) działają jak w grze. Smugi z dysz Time Machine (albo z tyłu auta).
// Dym odrzutu w dół spod kół i niebieska poświata przy starcie i zawisie (sci-fi). Pauza przy odtwarzaniu (marker "__FlyReplay", flyrec.cs, garage_show.cs).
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

float holdToFly = ArgFloat("hold", 0.45f);      // v6: nieużywane (start tylko CapsLock / F9), zostaje dla zgodności argumentów
float landAbove = ArgFloat("land", 0.5f);       // lądowanie, gdy auto jest niżej niż tyle nad wysokością jazdy
bool smokeOn = ArgBool("smoke", true);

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
bool replayWas = false;
float h0 = 0.15f, spaceT = 0f, liftTime = -10f, thrust = 0f, groundY = 0f; bool armed = false; int lowSteps = 0; bool needRelease = false;

// wysokość nad ziemią (od pozycji auta, bez własnych colliderów); groundY = y punktu trafienia
float Height(out float gy) {
    var o = rb.position + Vector3.up * 1.5f; float best = 999f;
    var hits = Physics.RaycastAll(o, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore);
    for (int i = 0; i < hits.Length; i++) { var c = hits[i].collider; if (c == null || c.attachedRigidbody == rb || c.transform.IsChildOf(rb.transform)) continue; if (hits[i].distance < best) best = hits[i].distance; }
    gy = best < 999f ? o.y - best : rb.position.y - 50f;
    return best - 1.5f;
}

// niewidzialne ściany mapy (FlyingCar.md): MeshCollider wokół mapy 584×64×534 m i blok nad portem; wracają po przeładowaniu sceny, więc wyłączane przy starcie skryptu i każdym starcie lotu
void DisableMapWalls() {
    foreach (var n in new[] { "Garage_Exterior_Border_Collider", "Garage_Dock_Collider_1" }) { var g = GameObject.Find(n); if (g != null) foreach (var c in g.GetComponents<Collider>()) if (c.enabled) { c.enabled = false; Print("[flycar] map wall off: " + n); } }
}
DisableMapWalls();
void StartFlying(bool fromAir) {
    DisableMapWalls();
    flying = true; armed = fromAir; lowSteps = 0;
    rb.useGravity = false;
    rb.interpolation = RigidbodyInterpolation.Interpolate;
    yaw = rb.rotation.eulerAngles.y; roll = 0; pitch = 0;
    vel = rb.linearVelocity + (fromAir ? Vector3.zero : Vector3.up * 5f);
    if (!fromAir) liftTime = Time.time;
    if (flyingMarker == null) flyingMarker = new GameObject("__FlyCarFlying");
}
void StopFlying(string why) {
    flying = false;
    if (rb != null) { rb.useGravity = true; rb.angularVelocity = Vector3.zero; }
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    Print("[flycar] " + why);
}

// ---- efekty odrzutu: dym w dół spod kół + poświata ----
var unlit = Shader.Find("HDRP/Unlit");
var glowMat = new Material(unlit); glowMat.SetColor("_UnlitColor", Color.black);
Material smokeMat = null;
if (smokeOn) {
    var rends = UnityEngine.Object.FindObjectsOfType<Renderer>(true);
    for (int i = 0; i < rends.Length; i++) { var m = rends[i].sharedMaterial; if (m != null && m.name == "DustPuffParticle") { smokeMat = new Material(m); break; } }
    // DustPuffParticle bywa w scenie tylko, gdy gra kurzy; zapasowo DustMote (Shader Graphs/ParticleUnlit, alpha z koloru wierzchołków)
    if (smokeMat == null) { var dm = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x != null && x.name == "DustMote"); if (dm != null) smokeMat = new Material(dm); }
    if (smokeMat == null) Print("[flycar] smoke material not found, smoke off");
}
var quad = new Mesh();
quad.vertices = new Vector3[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
quad.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
quad.colors = new Color[] { Color.white, Color.white, Color.white, Color.white };
quad.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
quad.RecalculateNormals(); quad.RecalculateBounds();
var puffs = new System.Collections.Generic.List<Transform>(); var pBorn = new System.Collections.Generic.List<float>(); var pVel = new System.Collections.Generic.List<Vector3>();
var pMesh = new System.Collections.Generic.List<Mesh>(); var pCols = new Color[4];
var pSize = new System.Collections.Generic.List<float>(); var pGround = new System.Collections.Generic.List<float>(); var pSpread = new System.Collections.Generic.List<bool>();
var mpb = new MaterialPropertyBlock(); float puffLife = 1.6f;
var fxRoot = new GameObject("fx"); fxRoot.transform.SetParent(flag.transform, false);
int GetPuff() {
    for (int i = 0; i < puffs.Count; i++) if (!puffs[i].gameObject.activeSelf) { puffs[i].gameObject.SetActive(true); return i; }
    var g = new GameObject("thrustPuff"); g.transform.SetParent(fxRoot.transform, false);
    var pm = UnityEngine.Object.Instantiate(quad); g.AddComponent<MeshFilter>().sharedMesh = pm; pMesh.Add(pm);   // własny mesh: alpha w kolorach wierzchołków
    var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = smokeMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    puffs.Add(g.transform); pBorn.Add(0); pVel.Add(Vector3.zero); pSize.Add(1); pGround.Add(0); pSpread.Add(false);
    return puffs.Count - 1;
}
// smugi z dysz: Time Machine (DeLorean IAC ver 2) ma bloki wentylów nad tylnymi światłami (część meshu engine_cover_openable),
// środki tylnych ścian w układzie korzenia auta (±0,365; 0,855; −2,26), zmierzone z wierzchołków 2026-12-12. Inne auta: tylne światła albo tył.
var vents = new Vector3[2];
var trailMat = new Material(unlit); trailMat.SetColor("_UnlitColor", new Color(0.5f, 2.2f, 6f));
var trailSegs = new System.Collections.Generic.List<(Transform t, float born, float w)>();
var trailPrev = new Vector3[2]; bool trailHas = false;
void SetupVents() {
    vents[0] = new Vector3(-0.5f, 0.6f, -2.0f); vents[1] = new Vector3(0.5f, 0.6f, -2.0f);
    Transform best = null; float bd = 3f;
    foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>()) {
        if (cl == null || cl.GetModel() == null) continue; var r0 = cl.GetModel().transform.parent; if (r0 == null) continue;
        float d = (r0.position - rb.position).magnitude; if (d < bd) { bd = d; best = r0; }
    }
    if (best == null) return;
    var rends = best.GetComponentsInChildren<Renderer>(true);
    if (rends.Any(x => x.gameObject.name == "engine_cover_openable" && x.sharedMaterials.Any(m => m != null && m.name.StartsWith("plutonium")))) {
        vents[0] = rb.transform.InverseTransformPoint(best.TransformPoint(new Vector3(-0.365f, 0.855f, -2.26f)));
        vents[1] = rb.transform.InverseTransformPoint(best.TransformPoint(new Vector3(0.365f, 0.855f, -2.26f)));
        return;
    }
    var lamps = rends.Where(x => x.gameObject.name.ToLowerInvariant().Contains("taillight")).OrderBy(x => best.InverseTransformPoint(x.bounds.center).x).Take(2).ToArray();
    if (lamps.Length == 2) for (int k = 0; k < 2; k++) vents[k] = rb.transform.InverseTransformPoint(lamps[k].bounds.center - best.forward * 0.08f);
}
var wheels = new System.Collections.Generic.List<Vector3>();
var glows = new System.Collections.Generic.List<Transform>();
Transform glowCar = null;
void SetupWheels() {
    wheels.Clear();
    var wc = rb.transform.Find("WheelColliders");
    if (wc != null) for (int i = 0; i < wc.childCount; i++) wheels.Add(rb.transform.InverseTransformPoint(wc.GetChild(i).position));
    if (wheels.Count == 0) { wheels.Add(new Vector3(-0.8f, 0.2f, 1.25f)); wheels.Add(new Vector3(0.8f, 0.2f, 1.25f)); wheels.Add(new Vector3(-0.8f, 0.2f, -1.2f)); wheels.Add(new Vector3(0.8f, 0.2f, -1.2f)); }
    SetupVents();
    // v6: bez świecących krążków pod kołami (użytkownik: "dziwne białe krążki w oponach"); stare z poprzednich wersji skryptu usuwane
    foreach (var t in rb.transform.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "__FlyCarThrustGlow") UnityEngine.Object.Destroy(t.gameObject);
    glowCar = rb.transform;
}

// ---- składanie kół w locie (jak w Powrocie do przyszłości 2) ----
// Gra obraca Model/Wheels/<FL|FR|RL|RR> (kręcenie, skręt, zawieszenie). Na czas składania felga (pierwsze dziecko koła, np. rim_130_c21) przechodzi
// pod własny punkt obrotu "__FoldFL" (rodzeństwo koła, bez kręcenia; co klatkę bierze lokalną pozycję koła) i obraca się wokół osi przód-tył o 90°
// (zewnętrzną stroną w dół). Wysoko (ponad foldUp m nad wysokością jazdy) składa się, nisko i po wyłączeniu lotu wraca, potem felga wraca pod koło.
float foldUp = ArgFloat("foldUp", 2.5f), foldDown = ArgFloat("foldDown", 1.6f), foldSecs = ArgFloat("foldSecs", 0.9f);
float foldK = 0f; bool foldWant = false; float lastAbove = 0f, hoverNow = 0f, burstUntil = 0f, nextBurst = 0f;
float tuck = ArgFloat("tuck", 0.15f);   // złożone koła chowane do środka auta (prośba użytkownika: "chować trochę w środek")
var foldRims = new System.Collections.Generic.List<(Transform wheel, Transform rim, Transform pivot, Quaternion rot0, float side)>();
bool FoldAttach() {
    if (rb == null) return false;
    var ws = rb.transform.Find("Model/Wheels"); if (ws == null) return false;
    foreach (var name in new[] { "FL", "FR", "RL", "RR" }) {
        var w = ws.Find(name); if (w == null || w.childCount == 0) continue;
        var rim = w.GetChild(0);
        var pv = new GameObject("__Fold" + name).transform; pv.SetParent(ws, false); pv.localPosition = w.localPosition; pv.localRotation = Quaternion.identity;
        var rot0 = rim.localRotation;
        rim.SetParent(pv, false);
        foldRims.Add((w, rim, pv, rot0, name.EndsWith("L") ? 1f : -1f));
    }
    return foldRims.Count > 0;
}
void FoldDetach() {
    foreach (var f in foldRims) {
        if (f.rim != null && f.wheel != null) { f.rim.SetParent(f.wheel, false); f.rim.localRotation = f.rot0; }
        if (f.pivot != null) UnityEngine.Object.Destroy(f.pivot.gameObject);
    }
    foldRims.Clear();
}
void FoldUpdate(float dt) {
    if (flying && lastAbove > foldUp) foldWant = true;
    if (!flying || lastAbove < foldDown) foldWant = false;
    foldK = Mathf.MoveTowards(foldK, foldWant ? 1f : 0f, dt / foldSecs);
    if (foldK > 0f && foldRims.Count == 0 && !FoldAttach()) return;
    if (foldK <= 0f) { if (foldRims.Count > 0) FoldDetach(); return; }
    float a = 90f * Mathf.SmoothStep(0f, 1f, foldK);
    foreach (var f in foldRims) {
        if (f.pivot == null || f.wheel == null || f.rim == null) continue;
        f.pivot.localPosition = f.wheel.localPosition + new Vector3(tuck * f.side, 0.08f, 0f) * Mathf.SmoothStep(0f, 1f, foldK);   // w górę i do środka (lewe +x, prawe −x)
        f.rim.localRotation = Quaternion.Euler(0f, 0f, a * f.side) * f.rot0;           // lewe: zewnętrzna strona (−x) w dół, prawe (+x) w dół
    }
}

// przejęcie lotu z poprzedniej wersji skryptu (auto w powietrzu bez grawitacji)
rb = FindCarRb();
if (rb != null && !rb.useGravity) { SetupWheels(); StartFlying(true); Print("[flycar] v6 took over the flight"); }
else Print("[flycar] v6 armed: in a car press CapsLock to fly (Space up, Ctrl down, Shift turbo); fly down low to land, CapsLock = flight off");

MelonLoader.MelonCoroutines.Start(InputLoop());
MelonLoader.MelonCoroutines.Start(PhysicsLoop());
MelonLoader.MelonCoroutines.Start(FxLoop());

System.Collections.IEnumerator InputLoop() {
    while (flag != null) {
        fwdIn = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        turnIn = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        upIn = (Input.GetKey(KeyCode.Space) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f);
        boost = Input.GetKey(KeyCode.LeftShift);   // v6: Shift turbo, Space ręczny w jeździe (prośba użytkownika), start lotu tylko CapsLock
        if (Input.GetKeyDown(KeyCode.F9) || Input.GetKeyDown(KeyCode.CapsLock)) togglePressed = true;
        yield return null;
    }
}

System.Collections.IEnumerator PhysicsLoop() {
    yield return new WaitForFixedUpdate();
    while (flag != null) {
        float dt = Time.fixedDeltaTime;
        if (togglePressed) {
            togglePressed = false;
            if (!flying) {
                rb = FindCarRb();
                if (rb == null) Print("[flycar] not in a car (no active car physics)");
                else { SetupWheels(); StartFlying(false); Print("[flycar] LIFT OFF"); }
            } else StopFlying("flight off, gravity back");
        }
        // odtwarzanie nagranego lotu (flyrec.cs, garage_show.cs) przejmuje auto: tu tylko pauza i płynny powrót sterowania po końcu
        bool replay = GameObject.Find("__FlyReplay") != null;
        if (replay) { replayWas = true; }
        else if (replayWas) {
            replayWas = false; rb = FindCarRb();
            if (rb != null) { SetupWheels(); yaw = rb.rotation.eulerAngles.y; vel = rb.linearVelocity; pitch = 0; roll = 0; if (!rb.useGravity && !flying) { StartFlying(true); Print("[flycar] took over the flight"); } }
        }
        if (!flying && !replay) {
            // na ziemi: wysokość jazdy (h0) i start przytrzymaniem Space
            rb = FindCarRb();
            if (rb == null) { spaceT = 0f; needRelease = false; }
            else {
                float gy; float h = Height(out gy);
                if (Mathf.Abs(rb.linearVelocity.y) < 0.6f && h < 1.5f) h0 = Mathf.Lerp(h0, h, 0.1f);
                if (upIn > 0f) { if (!needRelease) spaceT += dt; } else { spaceT = 0f; needRelease = false; }
                // v6: bez startu przytrzymaniem klawisza (Space to ręczny, Shift turbo); start tylko CapsLock / F9
            }
        }
        if (flying && !replay) {
            if (rb == null || rb.isKinematic) StopFlying("left the car, flight off");
            else {
                float h = Height(out groundY);
                if (h > h0 + 1.2f) armed = true;
                float maxSpeed = boost ? 95f : 38f;
                yaw += turnIn * 70f * dt;
                var heading = Quaternion.Euler(0, yaw, 0);
                Vector3 target = heading * Vector3.forward * (fwdIn * maxSpeed) + Vector3.up * (upIn * (boost ? 20f : 12f));
                // zawis (prośba użytkownika): bez W/S i bez góra/dół auto wyraźnie faluje w pionie (ok. ±0,3 m); w ruchu zostaje lekkie falowanie
                var hvel = vel; hvel.y = 0f;
                float hoverK = Mathf.Clamp01(1f - hvel.magnitude / 8f) * (fwdIn == 0f ? 1f : 0.3f) * Mathf.Clamp01((h - h0 - 0.8f) / 1.5f);
                if (upIn == 0) target.y += Mathf.Sin(Time.time * 1.2f) * (0.15f + 0.3f * hoverK * ArgFloat("wobble", 1f));   // jak statek: okres ok. 5 s, w zawisie ok. ±0,3 m
                if (Time.time - liftTime < 1.2f) target.y = Mathf.Max(target.y, 4f);              // start: najpierw w górę
                float above = h - h0; lastAbove = above; hoverNow = hoverK;
                if (above < 3f && target.y < 0f) target.y = Mathf.Max(target.y, -(1.2f + above * 1.5f)); // miękkie podejście do ziemi
                vel = Vector3.Lerp(vel, target, 1f - Mathf.Exp(-1.8f * dt));
                float fwdSpeed = Vector3.Dot(vel, heading * Vector3.forward);
                // v5: bez pochylania nosa w dół od prędkości (użytkownik: "dziwnie przechyla się do przodu"), tylko lekko przy wznoszeniu/opadaniu
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(-vel.y * 0.25f, -4f, 3f), 1f - Mathf.Exp(-2.5f * dt));
                roll = Mathf.Lerp(roll, -turnIn * 20f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 15f + 0.3f), 1f - Mathf.Exp(-2.5f * dt));
                if (above < 1.5f) { pitch *= Mathf.Clamp01(above / 1.5f); roll *= Mathf.Clamp01(above / 1.5f); } // przy ziemi auto się poziomuje
                rb.useGravity = false;
                rb.linearVelocity = vel;
                // obrót w stronę celu przez prędkość kątową (bez teleportu rotacji)
                // zawis: auto prawie stoi w powietrzu, więc kołysze się lekko na boki i przód/tył (zanika z prędkością)
                float wob = hoverK * ArgFloat("wobble", 1f);
                var targetRot = Quaternion.Euler(pitch + wob * 1.5f * Mathf.Sin(Time.time * 0.7f + 1f), yaw, roll + wob * 2.5f * Mathf.Sin(Time.time * 0.9f));
                var delta = targetRot * Quaternion.Inverse(rb.rotation);
                float ang; Vector3 axis;
                delta.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                if (float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.01f) rb.angularVelocity = Vector3.zero;
                else rb.angularVelocity = axis.normalized * (ang * Mathf.Deg2Rad / dt * 0.35f);
                // lądowanie: bardzo nisko, bez Space, nie w górę
                if (armed && above < landAbove && upIn <= 0f && vel.y < 0.5f) lowSteps++; else lowSteps = 0;
                if (lowSteps >= 3) { needRelease = true; StopFlying("touchdown: normal driving (CapsLock to fly)"); }
            }
        }
        // siła odrzutu do efektów: start (2,5 s) + zawis nisko i wolno
        float target01 = 0f;
        if (flying && rb != null && !replay) {
            float burst = Mathf.Clamp01(1f - (Time.time - liftTime) / 2.5f);
            var hv = rb.linearVelocity; hv.y = 0f;
            float hover = Mathf.Clamp01(1f - hv.magnitude / 30f) * Mathf.Clamp01(1f - (groundY > -1000f ? (rb.position.y - groundY) : 99f) / 14f);
            target01 = Mathf.Max(burst, hover * 0.75f + (upIn > 0f ? 0.25f : 0f));
        }
        thrust = Mathf.Lerp(thrust, target01, 1f - Mathf.Exp(-4f * dt));
        // dym: spod kół w dół
        // okazjonalne kłęby w zawisie (też wysoko): co 1,5 do 4 s krótki wyrzut 0,35 s
        if (flying && hoverNow > 0.5f && Time.time > nextBurst) { burstUntil = Time.time + 0.35f; nextBurst = Time.time + UnityEngine.Random.Range(1.5f, 4f); }
        bool bursting = flying && Time.time < burstUntil;
        if (bursting) thrust = Mathf.Max(thrust, 0.55f);
        if (smokeMat != null && rb != null && thrust > 0.04f && flying) {
            var t = rb.transform;
            for (int w = 0; w < wheels.Count; w++) {
                if (UnityEngine.Random.value > thrust * 0.4f) continue;
                int pi = GetPuff();
                puffs[pi].position = t.TransformPoint(wheels[w] + Vector3.down * 0.25f) + UnityEngine.Random.insideUnitSphere * 0.12f;
                pBorn[pi] = Time.time; pSpread[pi] = false; pGround[pi] = groundY;
                pVel[pi] = -t.up * (6f + 7f * thrust) + UnityEngine.Random.insideUnitSphere * 0.9f + rb.linearVelocity * 0.25f;
                pSize[pi] = 0.45f + 0.5f * thrust;
            }
        }
        yield return new WaitForFixedUpdate();
    }
    if (flying && rb != null && !rb.isKinematic) rb.useGravity = true;
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    FoldDetach();   // felgi wracają pod koła, gdy skrypt jest zatrzymany w locie
    Print("[flycar] stopped");
}

System.Collections.IEnumerator FxLoop() {
    while (flag != null) {
        float now = Time.time; var cam = Camera.main;
        try { FoldUpdate(Time.deltaTime); } catch (Exception e) { Print("[flycar] wheel fold: " + e.Message); FoldDetach(); foldK = 0f; foldWant = false; foldUp = 1e9f; }   // błąd: składanie wyłączone do końca
        // smugi z dysz w locie: grubsze przy boost
        if (flying && rb != null && glowCar == rb.transform) {
            for (int k = 0; k < 2; k++) {
                var p = rb.transform.TransformPoint(vents[k]);
                var d = p - trailPrev[k];
                if (trailHas && d.magnitude > 0.04f && d.magnitude < 30f) {
                    var c = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.Destroy(c.GetComponent<Collider>());
                    var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = trailMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    c.transform.SetParent(fxRoot.transform, false);
                    float w = boost ? 0.24f : 0.17f;
                    c.transform.position = (p + trailPrev[k]) * 0.5f; c.transform.rotation = Quaternion.LookRotation(d);
                    c.transform.localScale = new Vector3(w, w, d.magnitude + 0.05f);
                    trailSegs.Add((c.transform, now, w));
                }
                trailPrev[k] = p;
            }
            trailHas = true;
        } else trailHas = false;
        for (int i = trailSegs.Count - 1; i >= 0; i--) {
            float age = now - trailSegs[i].born;
            if (trailSegs[i].t == null || age > 0.6f) { if (trailSegs[i].t != null) UnityEngine.Object.Destroy(trailSegs[i].t.gameObject); trailSegs.RemoveAt(i); continue; }
            var s = trailSegs[i].t.localScale; float ww = trailSegs[i].w * (1f - age / 0.6f); trailSegs[i].t.localScale = new Vector3(ww, ww, s.z);
        }
        for (int i = 0; i < puffs.Count; i++) {
            if (!puffs[i].gameObject.activeSelf) continue;
            float a = (now - pBorn[i]) / puffLife;
            if (a >= 1f) { puffs[i].gameObject.SetActive(false); continue; }
            var p = puffs[i].position; var v = pVel[i];
            // przy ziemi strumień rozchodzi się na boki
            if (!pSpread[i] && p.y <= pGround[i] + 0.3f && v.y < 0f) {
                pSpread[i] = true;
                var c = glowCar != null ? glowCar.position : p; var out2 = p - c; out2.y = 0f;
                if (out2.sqrMagnitude < 0.01f) out2 = UnityEngine.Random.insideUnitSphere; out2.y = 0f;
                v = out2.normalized * (-v.y * 0.75f + 1.5f) + new Vector3(v.x, 0f, v.z) * 0.3f + Vector3.up * 0.4f;
                p.y = pGround[i] + 0.3f;
            }
            p += v * Time.deltaTime;
            v = v * (1f - 1.6f * Time.deltaTime) + Vector3.up * 0.5f * Time.deltaTime;
            puffs[i].position = p; pVel[i] = v;
            float s = pSize[i] * (1f + a * (pSpread[i] ? 3.5f : 2.2f));
            puffs[i].localScale = new Vector3(s, s, s);
            if (cam != null) puffs[i].rotation = Quaternion.LookRotation(p - cam.transform.position);
            var pc = new Color(0.78f, 0.81f, 0.86f, 0.32f * (1f - a) * Mathf.Clamp01(a * 8f));
            mpb.SetColor("_Color", pc); for (int k = 0; k < 4; k++) pCols[k] = pc; pMesh[i].colors = pCols;
            puffs[i].GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }
        yield return null;
    }
}
