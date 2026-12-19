// garage_show.cs: DeLorean wlatuje prawą bramą garażu, parkuje bokiem (lewe drzwi do gracza) przed środkową bramą, fioletowe światła. Zmienia stan: przesuwa auto, zmienia jego światła, potem uruchamia flycar.cs.
// Gdy gracz wsiądzie: autopilot wyprowadza auto lewą bramą w górę i oddaje lot flycar.cs (Docs/Experimental/flycar.cs, sam przejmuje lot bez grawitacji).
// Bramy w garażu (raycast 2026-12-12): ściana z ≈ 10, lewa x ≈ -12, środkowa x ≈ -6, prawa x ≈ 0; podłoga y = 0, sufit 6,1.
// Stop: usuń obiekt "__GarageShow".
var CI = System.Globalization.CultureInfo.InvariantCulture;
var old = GameObject.Find("__GarageShow"); if (old != null) UnityEngine.Object.Destroy(old);
var flag = new GameObject("__GarageShow");
// DeLorean "Time Machine" = configVersion 3 folderu IAC 2583260605 (iac_spawn 2583260605:3, w oknie IAC "Version 4"; od 2026-12-17, wcześniej 2); ver=0 to zwykły
int wantVer = ArgInt("ver", 3);
Il2CppCMS.Core.Car.CarLoader car = null;
foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>()) if (cl != null && cl.CarID == "car_delorean-deadbob777" && cl.configVersion == wantVer && cl.GetModel() != null) car = cl;
if (car == null) { Print("no DeLorean ver " + wantVer + ": run iac_spawn 2583260605:" + wantVer + " first"); UnityEngine.Object.Destroy(flag); return; }
var root = car.GetModel().transform.parent;
var model = car.GetModel().GetComponentInParent<Il2CppCMS.Core.Car.Model.CarModel>();
float xL = ArgFloat("xL", -12f), xM = ArgFloat("xM", -6f), xR = ArgFloat("xR", 0f), zPark = ArgFloat("zPark", 5f);
var purple = new Color(0.65f, 0.1f, 1f);
void Say(string s) { CMS2026SimpleConsole.ConsoleAPI.Print("[garage_show] " + s); }

// fioletowe światła: Light w aucie + emisja szkieł lamp (jeśli shader ma _EmissiveColor)
foreach (var l in root.GetComponentsInChildren<Light>(true)) l.color = purple;
foreach (var r in root.GetComponentsInChildren<Renderer>(true))
{
    var n = r.gameObject.name.ToLowerInvariant(); if (!n.Contains("headlight") && !n.Contains("taillight")) continue;
    foreach (var m in r.materials) if (m != null && m.name.Contains("lights") && m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", purple * 40f);
}
if (!car.AreLightsOn) car.ToggleLights(true, true);
foreach (var l in root.GetComponentsInChildren<Light>(true)) l.color = purple;

Behaviour net = null;
foreach (var cp in root.GetComponents<Component>()) if (cp != null && cp.GetIl2CppType().Name == "NetworkTransform") net = cp.TryCast<Behaviour>();
Vector3 fa = root.forward; fa.y = 0; fa.Normalize();
Quaternion fix = Quaternion.Inverse(Quaternion.LookRotation(fa)) * root.rotation;
Quaternion Head(Vector3 dir) { dir.y = 0; return Quaternion.LookRotation(dir.normalized) * fix; }

// trasa wlotu: (punkt, kierunek przodu, czas dojazdu, łuk). Łuk = krzywa Béziera c1/c2, przód auta idzie za styczną:
// wlot prawą bramą i skręt o 90° w lewo jednym płynnym ruchem (wcześniej: przesunięcie w bok i szybki obrót w ok. 1,6 s).
var p0 = root.position;
// prześwit: korzeń auta stoi nad ziemią (DeLorean ver 2 ok. 0,12 m); lądowanie na samą podłogę wbijało koła w podłogę
float GroundY(Vector3 p) { float gy = -99f; foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(root) && h.point.y > gy) gy = h.point.y; return gy; }
float g0 = GroundY(p0), clear = g0 > -98f ? Mathf.Clamp(p0.y - g0, 0.1f, 0.4f) : 0.12f;   // min 0,1: auto posadzone wcześniej za nisko nie przenosi błędu
float gPark = GroundY(new Vector3(xM, 1f, zPark)); float yPark = (gPark > -98f ? gPark : 0f) + ArgFloat("clear", clear);
float turnSecs = ArgFloat("turn", 5.5f);
var Z = Vector3.zero;
var wp = new System.Collections.Generic.List<(Vector3 p, Vector3 dir, float t, bool arc, Vector3 c1, Vector3 c2)> {
    (p0 + Vector3.up * 2.5f, root.forward, 1.5f, false, Z, Z),
    (new Vector3(xR, 4.5f, 21f), new Vector3(xR, 0, 21f) - new Vector3(p0.x, 0, p0.z) + Vector3.back * 0.01f, 2.5f, false, Z, Z),
    (new Vector3(xR, 1.0f, 15f), Vector3.back, 2.0f, false, Z, Z),
    (new Vector3(xM, 1.0f, zPark), Vector3.left, turnSecs, true, new Vector3(xR, 1.0f, 7f), new Vector3(xM + 4.5f, 1.0f, zPark)),
    (new Vector3(xM, yPark, zPark), Vector3.left, 1.6f, false, Z, Z) };

if (Vars.ContainsKey("cmd_trails")) { }
System.Collections.IEnumerator Trails(Transform tr, float secs)
{
    var holder = new GameObject("__GarageShowTrails"); holder.transform.SetParent(flag.transform, false);
    var mat = new Material(Shader.Find("HDRP/Unlit")); mat.SetColor("_UnlitColor", new Color(3.5f, 0.4f, 6f));
    var lamps = tr.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.name.ToLower().Contains("taillight")).Take(2).ToArray();
    if (lamps.Length < 2) yield break;
    var anchors = lamps.Select(r => r.transform).ToArray(); var local = lamps.Select(r => r.transform.InverseTransformPoint(r.bounds.center - tr.forward * 0.08f)).ToArray();
    var prev = new Vector3[2]; for (int k = 0; k < 2; k++) prev[k] = anchors[k].TransformPoint(local[k]);
    var segs = new System.Collections.Generic.List<(Transform t, float born)>(); float t0 = Time.time;
    while (holder != null && anchors[0] != null && (Time.time - t0 < secs || segs.Count > 0))
    {
        for (int k = 0; k < 2 && Time.time - t0 < secs; k++)
        {
            var now = anchors[k].TransformPoint(local[k]); var d = now - prev[k];
            if (d.magnitude > 0.05f && d.magnitude < 30f)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.Destroy(c.GetComponent<Collider>());
                var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c.transform.SetParent(holder.transform, false); c.transform.position = (now + prev[k]) * 0.5f; c.transform.rotation = Quaternion.LookRotation(d);
                c.transform.localScale = new Vector3(0.16f, 0.16f, d.magnitude + 0.1f); segs.Add((c.transform, Time.time));
            }
            prev[k] = now;
        }
        for (int i = segs.Count - 1; i >= 0; i--)
        {
            float age = Time.time - segs[i].born;
            if (segs[i].t == null || age > 0.7f) { if (segs[i].t != null) UnityEngine.Object.Destroy(segs[i].t.gameObject); segs.RemoveAt(i); continue; }
            var s = segs[i].t.localScale; float w = 0.16f * (1f - age / 0.7f); segs[i].t.localScale = new Vector3(w, w, s.z);
        }
        yield return null;
    }
    if (holder != null) UnityEngine.Object.Destroy(holder);
}
Rigidbody DrivenRb()
{
    var phys = GameObject.Find("SceneCarPhysicsManager"); var c = phys != null ? phys.transform.Find("Car (Owner 1)") : null;
    var rb = c != null ? c.GetComponent<Rigidbody>() : null; return rb != null && !rb.isKinematic ? rb : null;
}

System.Collections.IEnumerator Enter()
{
    try { model?.CloseAll(true, true); } catch { }
    if (net != null) net.enabled = false;
    MelonLoader.MelonCoroutines.Start(Trails(root, 12f));
    Say("DeLorean is coming in through the right gate");
    Vector3 a = root.position; Quaternion qa = root.rotation;
    for (int i = 0; i < wp.Count && flag != null; i++)
    {
        Quaternion qb = Head(wp[i].dir); float t0 = Time.time; var w = wp[i]; Quaternion qArc = qa; Vector3 a0 = a;
        Vector3 Bz(float x) { float y = 1f - x; return y * y * y * a0 + 3f * y * y * x * w.c1 + 3f * y * x * x * w.c2 + x * x * x * w.p; }
        while (Time.time - t0 < w.t && flag != null)
        {
            float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / w.t);
            if (w.arc)
            {
                Vector3 d = Bz(Mathf.Min(1f, u + 0.01f)) - Bz(Mathf.Max(0f, u - 0.01f));
                Quaternion want = d.sqrMagnitude > 1e-6f ? Head(d) : qb;
                qArc = Quaternion.Slerp(qArc, want, 1f - Mathf.Exp(-5f * Time.deltaTime));
                root.SetPositionAndRotation(Bz(u), qArc);
            }
            else root.SetPositionAndRotation(Vector3.Lerp(a, w.p, u), Quaternion.Slerp(qa, qb, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 1.6f))));
            yield return null;
        }
        if (w.arc) { float t1 = Time.time; while (Time.time - t1 < 0.4f && flag != null) { root.rotation = Quaternion.Slerp(root.rotation, qb, 1f - Mathf.Exp(-8f * Time.deltaTime)); yield return null; } }
        a = wp[i].p; qa = qb; root.SetPositionAndRotation(a, qa);
    }
    yield return Frames(2);
    if (net != null) net.enabled = true;
    try { model?.OpenPart("door_front_left", false, true); } catch (Exception e) { Say("door: " + e.Message); }
    Say("parked. Get in: it leaves through the left gate");

    // czekanie na gracza w aucie
    Rigidbody rb = null;
    while (flag != null && (rb = DrivenRb()) == null) yield return new WaitForSeconds(0.25f);
    if (flag == null) yield break;
    yield return new WaitForSeconds(1.2f);
    Say("autopilot: out through the left gate");
    var replay = new GameObject("__FlyReplay");   // flycar.cs nie steruje w tym czasie
    rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
    var start = rb.position;
    var exit = new System.Collections.Generic.List<(Vector3 p, float t)> {
        (start + Vector3.up * 1.2f, 1.6f),
        (new Vector3(xL, 1.3f, zPark), 2.4f),
        (new Vector3(xL, 1.5f, 13f), 2.2f),
        (new Vector3(xL, 6f, 22f), 2.0f),
        (new Vector3(xL, 13f, 28f), 2.0f) };
    MelonLoader.MelonCoroutines.Start(Trails(root, 30f));
    Vector3 from = start; Quaternion q = rb.rotation;
    for (int i = 0; i < exit.Count && flag != null; i++)
    {
        float t0 = Time.time;
        while (Time.time - t0 < exit[i].t && flag != null)
        {
            float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0 + Time.fixedDeltaTime) / exit[i].t);
            var want = Vector3.Lerp(from, exit[i].p, u);
            var v = (want - rb.position) / Time.fixedDeltaTime; rb.linearVelocity = Vector3.ClampMagnitude(v, 40f);
            var flat = exit[i].p - from; flat.y = 0;
            if (flat.sqrMagnitude > 0.5f) q = Quaternion.Slerp(q, Quaternion.LookRotation(flat.normalized), 1f - Mathf.Exp(-4f * Time.fixedDeltaTime));
            rb.MoveRotation(q); rb.angularVelocity = Vector3.zero;
            yield return new WaitForFixedUpdate();
        }
        from = exit[i].p;
    }
    rb.linearVelocity = rb.rotation * Vector3.forward * 4f;
    UnityEngine.Object.Destroy(replay);
    // flycar.cs przejmuje lot (auto bez grawitacji = "took over the flight")
    var comp = CMS2026SimpleConsole.ConsolePlugin.ConsoleComponent;
    comp.GetType().GetMethod("ExecuteCommand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
        .Invoke(comp, new object[] { @"runfile C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\flycar.cs" });
    Say("you have control: W/S, A/D, Space/Ctrl, Shift boost, F9 = land (gravity back)");
}
MelonLoader.MelonCoroutines.Start(Enter());
Result("garage show started");
