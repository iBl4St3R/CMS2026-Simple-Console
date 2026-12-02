# Sky Track: tor z pierścieniami w powietrzu

Eksperyment z 2026-11-29, uruchomiony w grze (CMS2027 Demo, Simple Console 1.4.0), potem wyłączony na prośbę użytkownika. Wymaga `flycar.cs` (`FlyingCar.md`). Wyglądu (kolory `HDRP/Unlit`, położenie pierścieni) nie potwierdzono.

## Pliki i uruchomienie

- `skytrack.cs`: `runfile C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\skytrack.cs`.
- Usunięcie: `Object.Destroy(GameObject.Find("__SkyTrack"))` (korutyny kończą się same).
- F10: restart wyścigu.
- F6: pokaż / ukryj HUD (napis SKY TRACK i liczniki).

## Zasady

- 14 pierścieni (promień 7 m, 22 segmenty z kostek): biały START przy garażu → port, suwnice, między dźwigami kontenerowymi, nad kabiną `Container_Ship_1` → łuk nad wodą → różowa META przy garażu.
- Kolory: zielony = następny, żółty = kolejny, niebieski = reszta; pod następnym słup światła.
- Checkpoint: odcinek ruchu auta przecina płaszczyznę pierścienia w odległości < R − 0,8 m od środka; liczy się tylko następny pierścień.
- Hitboxy (miękkie): auto w promieniu 2,7 m od segmentu ramy → segment dostaje Rigidbody i odpada (czerwony, znika po 8 s), +2 s kary (raz na 0,8 s). Segmenty nie mają aktywnych colliderów, póki nie odpadną (żeby nie bić się z prędkością ustawianą przez `flycar.cs`).
- HUD: `Canvas` overlay + `UnityEngine.UI.Text` z fontem `LegacyRuntime.ttf` (checkpoint, czas, odległość, km/h, kara, rekord). Rekord tylko w pamięci.

## Pozycje

Wysokość = max(podane minimum, teren pod spodem + 10 m z raycastu z góry). Kontenerowiec nie ma collidera (raycast trafia w wodę), więc pierścień nad nim ma ręczne minimum 60 m (kabina sięga ok. 49 m).

## Kod: skytrack.cs

```csharp
// Sky Track: pierścienie w powietrzu nad mapą (garaż -> port -> dźwigi -> kontenerowiec -> powrót), timer, HUD, hitboxy.
// Przelot przez środek następnego pierścienia = checkpoint. Uderzenie w ramę = segmenty odpadają, +2 s kary.
// F10 = restart wyścigu, F6 = pokaż/ukryj HUD. Usunięcie: obiekt "__SkyTrack" (skrypt skytrack_stop) albo zmiana sceny.
var oldTrack = GameObject.Find("__SkyTrack");
if (oldTrack != null) UnityEngine.Object.Destroy(oldTrack);
var root = new GameObject("__SkyTrack");

// punkty toru: x, z, minimalna wysokość (i tak co najmniej 9 m nad tym, co jest pod spodem)
float[,] pts = {
    { -40, -5, 12 }, { 10, -40, 15 }, { 70, -70, 18 }, { 125, -115, 22 }, { 165, -145, 36 },
    { 205, -200, 40 }, { 307, -239, 28 }, { 351, -216, 60 }, { 351, -40, 30 }, { 300, 60, 22 },
    { 220, 140, 18 }, { 130, 120, 15 }, { 50, 70, 12 }, { -20, 45, 10 } };
int N = pts.GetLength(0);
float R = 7f;
int SEG = 22;

var shader = Shader.Find("HDRP/Unlit");
Material MakeMat(Color c) { var m = new Material(shader); m.SetColor("_UnlitColor", c); m.SetColor("_Color", c); return m; }
var matNext = MakeMat(new Color(0.1f, 3f, 0.4f));
var matAfter = MakeMat(new Color(3f, 2.2f, 0.1f));
var matIdle = MakeMat(new Color(0.1f, 1.4f, 3f));
var matDone = MakeMat(new Color(0.6f, 0.6f, 0.6f));
var matStart = MakeMat(new Color(3f, 3f, 3f));
var matFinish = MakeMat(new Color(3f, 0.2f, 1.5f));
var matHit = MakeMat(new Color(4f, 0.2f, 0.1f));

var centers = new Vector3[N];
var normals = new Vector3[N];
var grounds = new float[N];
for (int i = 0; i < N; i++) {
    float x = pts[i, 0], z = pts[i, 1];
    float g = 0f;
    RaycastHit h;
    if (Physics.Raycast(new Vector3(x, 400f, z), Vector3.down, out h, 500f)) g = h.point.y;
    grounds[i] = g;
    centers[i] = new Vector3(x, Mathf.Max(g + R + 3f, pts[i, 2]), z);
}
for (int i = 0; i < N; i++) {
    var a = centers[Mathf.Max(0, i - 1)]; var b = centers[Mathf.Min(N - 1, i + 1)];
    var n = (b - a); if (n.sqrMagnitude < 0.01f) n = Vector3.forward;
    normals[i] = n.normalized;
}

var rings = new Transform[N];
var segs = new System.Collections.Generic.List<Transform>[N];
var beams = new Transform[N];
void BuildRings() {
    for (int i = 0; i < N; i++) {
        if (rings[i] != null) UnityEngine.Object.Destroy(rings[i].gameObject);
        var ring = new GameObject("Ring_" + i).transform;
        ring.SetParent(root.transform, false);
        ring.position = centers[i];
        ring.rotation = Quaternion.LookRotation(normals[i], Vector3.up);
        segs[i] = new System.Collections.Generic.List<Transform>();
        float segLen = 2f * Mathf.PI * R / SEG * 1.05f;
        for (int s = 0; s < SEG; s++) {
            float a = s * Mathf.PI * 2f / SEG;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.GetComponent<Collider>().enabled = false;
            c.transform.SetParent(ring, false);
            c.transform.localPosition = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0);
            c.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
            c.transform.localScale = new Vector3(segLen, 0.9f, 0.9f);
            segs[i].Add(c.transform);
        }
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.Destroy(beam.GetComponent<Collider>());
        beam.transform.SetParent(ring, true);
        float bh = centers[i].y - R - grounds[i];
        beam.transform.position = new Vector3(centers[i].x, grounds[i] + bh / 2f, centers[i].z);
        beam.transform.rotation = Quaternion.identity;
        beam.transform.localScale = new Vector3(0.5f, Mathf.Max(0.1f, bh), 0.5f);
        beams[i] = beam.transform;
        rings[i] = ring;
    }
}
BuildRings();

// HUD
var canvasGo = new GameObject("SkyTrackHUD");
canvasGo.transform.SetParent(root.transform, false);
var canvas = canvasGo.AddComponent<Canvas>();
canvas.renderMode = RenderMode.ScreenSpaceOverlay;
canvas.sortingOrder = 500;
var scaler = canvasGo.AddComponent<CanvasScaler>();
scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new Vector2(1920, 1080);
var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
Text MakeText(Vector2 anchor, Vector2 pos, int size, TextAnchor align) {
    var go = new GameObject("t"); go.transform.SetParent(canvasGo.transform, false);
    var t = go.AddComponent<Text>(); t.font = font; t.fontSize = size; t.alignment = align; t.color = Color.white; t.fontStyle = FontStyle.Bold;
    t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
    var ol = go.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.9f); ol.effectDistance = new Vector2(2, -2);
    var rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600, 100);
    return t;
}
var hudMain = MakeText(new Vector2(0.5f, 1f), new Vector2(0, -60), 44, TextAnchor.MiddleCenter);
var hudSub = MakeText(new Vector2(0.5f, 1f), new Vector2(0, -115), 28, TextAnchor.MiddleCenter);
var hudFlash = MakeText(new Vector2(0.5f, 0.5f), new Vector2(0, 160), 72, TextAnchor.MiddleCenter);
hudFlash.text = "";

int next = 0; bool running = false; float tStart = 0, penalty = 0, best = -1f, flashUntil = 0, lastHit = -10f;
Vector3 prevPos = Vector3.zero; bool hasPrev = false;
var debris = new System.Collections.Generic.List<Transform>();
void Flash(string s, Color c) { hudFlash.text = s; hudFlash.color = c; flashUntil = Time.time + 1.6f; }
string Fmt(float t) { int m = (int)(t / 60); return $"{m:00}:{t - m * 60:00.00}"; }
void Restart() { next = 0; running = false; penalty = 0; BuildRings(); Flash("FLY THROUGH THE WHITE RING", Color.white); }
Restart();

Rigidbody CarRb() {
    var phys = GameObject.Find("SceneCarPhysicsManager"); if (phys == null) return null;
    var car = phys.transform.Find("Car (Owner 1)"); if (car == null) return null;
    var rb = car.GetComponent<Rigidbody>(); return (rb != null && !rb.isKinematic) ? rb : null;
}

bool f10 = false;
MelonLoader.MelonCoroutines.Start(InputLoop());
MelonLoader.MelonCoroutines.Start(Loop());
Print($"[skytrack] {N} rings built, start ring at {centers[0]}. F10 = restart");

System.Collections.IEnumerator InputLoop() {
    while (root != null) {
        if (Input.GetKeyDown(KeyCode.F10)) f10 = true;
        if (Input.GetKeyDown(KeyCode.F6)) canvasGo.SetActive(!canvasGo.activeSelf);
        // kolory i pulsowanie
        for (int i = 0; i < N; i++) {
            if (rings[i] == null) continue;
            Material m = i < next ? matDone : i == next ? (i == 0 ? matStart : i == N - 1 ? matFinish : matNext) : i == next + 1 ? matAfter : matIdle;
            foreach (var s in segs[i]) if (s != null && s.parent == rings[i]) s.GetComponent<MeshRenderer>().sharedMaterial = m;
            beams[i].GetComponent<MeshRenderer>().sharedMaterial = m;
            beams[i].gameObject.SetActive(i == next);
            float sc = i == next ? 1f + Mathf.Sin(Time.time * 5f) * 0.05f : 1f;
            rings[i].localScale = new Vector3(sc, sc, 1f);
            rings[i].gameObject.SetActive(i >= next || i == N - 1);
        }
        if (Time.time > flashUntil) hudFlash.text = "";
        yield return null;
    }
}

System.Collections.IEnumerator Loop() {
    yield return new WaitForFixedUpdate();
    while (root != null) {
        if (f10) { f10 = false; Restart(); }
        var rb = CarRb();
        if (rb != null) {
            var p = rb.position;
            if (hasPrev && next < N) {
                // przelot przez pierścień
                var c = centers[next]; var n = normals[next];
                float d0 = Vector3.Dot(prevPos - c, n), d1 = Vector3.Dot(p - c, n);
                if (d0 < 0 && d1 >= 0) {
                    float k = d0 / (d0 - d1);
                    var hit = Vector3.Lerp(prevPos, p, k);
                    if ((hit - c).magnitude < R - 0.8f) {
                        if (next == 0) { running = true; tStart = Time.time; penalty = 0; Flash("GO GO GO", Color.white); }
                        else if (next == N - 1) {
                            float total = Time.time - tStart + penalty;
                            bool rec = best < 0 || total < best; if (rec) best = total;
                            Flash((rec ? "NEW RECORD " : "FINISH ") + Fmt(total), rec ? new Color(1f, 0.85f, 0.1f) : Color.white);
                            Print($"[skytrack] FINISH {Fmt(total)} (penalty {penalty:F1}s) best {Fmt(best)}");
                            running = false;
                        } else Flash($"CHECKPOINT {next}/{N - 1}", new Color(0.3f, 1f, 0.4f));
                        next++;
                        if (next >= N) MelonLoader.MelonCoroutines.Start(RestartLater());
                    }
                }
            }
            // hitboxy: segmenty ram wszystkich pierścieni w pobliżu
            for (int i = 0; i < N; i++) {
                if (rings[i] == null || !rings[i].gameObject.activeSelf) continue;
                if ((centers[i] - p).sqrMagnitude > 400f) continue;
                bool any = false;
                foreach (var s in segs[i]) {
                    if (s == null || s.parent != rings[i]) continue;
                    if ((s.position - p).sqrMagnitude < 2.7f * 2.7f) {
                        any = true;
                        s.SetParent(root.transform, true);
                        s.GetComponent<MeshRenderer>().sharedMaterial = matHit;
                        var col = s.GetComponent<Collider>(); col.enabled = true;
                        var srb = s.gameObject.AddComponent<Rigidbody>();
                        srb.mass = 5f;
                        srb.linearVelocity = rb.linearVelocity * 0.6f + UnityEngine.Random.insideUnitSphere * 8f + Vector3.up * 4f;
                        srb.angularVelocity = UnityEngine.Random.insideUnitSphere * 12f;
                        debris.Add(s);
                        UnityEngine.Object.Destroy(s.gameObject, 8f);
                    }
                }
                if (any && Time.time - lastHit > 0.8f) {
                    lastHit = Time.time;
                    if (running) penalty += 2f;
                    Flash(running ? "HIT! +2.0s" : "HIT!", new Color(1f, 0.25f, 0.2f));
                }
            }
            prevPos = p; hasPrev = true;

            float tNow = running ? Time.time - tStart + penalty : 0f;
            string status = next == 0 ? "SKY TRACK  |  fly through the WHITE ring to start" : next >= N ? "SKY TRACK  |  finished" : $"CHECKPOINT {next}/{N - 1}   {Fmt(tNow)}";
            hudMain.text = status;
            string dist = next < N ? $"next ring {(centers[next] - p).magnitude:F0} m" : "";
            hudSub.text = $"{dist}    speed {rb.linearVelocity.magnitude * 3.6f:F0} km/h    penalty {penalty:F1}s    best {(best < 0 ? "--:--.--" : Fmt(best))}    F10 restart";
        } else {
            hasPrev = false;
            hudMain.text = "SKY TRACK  |  get in the car (F9 = fly)";
            hudSub.text = best < 0 ? "" : $"best {Fmt(best)}";
        }
        yield return new WaitForFixedUpdate();
    }
}

System.Collections.IEnumerator RestartLater() { yield return new WaitForSeconds(4f); if (root != null) Restart(); }
```
