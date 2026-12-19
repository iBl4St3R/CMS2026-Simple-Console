// Fly FX: przy szybkim locie (flycar) świecące wstęgi z dwóch "silników", dym i poświata. Plus detektor przeszkód (log, gdy coś zatrzyma auto). Zmienia stan: tylko obiekty efektów w scenie, auta nie rusza.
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
