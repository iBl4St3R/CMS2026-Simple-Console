// Fly Recorder: F3 = start/stop nagrywania lotu auta, F4 = odtworzenie nagrania (start/stop). Zmienia stan: F3 nadpisuje flightpath.csv, F4 steruje fizyką auta.
// Nagranie: pozycja + obrót Rigidbody auta co krok fizyki, zapis do flightpath.csv obok tego skryptu.
// Odtwarzanie: auto płynnie przechodzi z bieżącej pozycji na początek nagrania (2 s) i leci po ścieżce;
// sterowanie przez prędkość (Rigidbody zostaje dynamiczny, więc kamera, efekty i Sky Track działają jak przy locie).
// Podczas odtwarzania istnieje obiekt "__FlyReplay" (flycar.cs wtedy nie steruje). Usunięcie skryptu: obiekt "__FlyRec".
string file = @"C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\flightpath.csv";
var inv = System.Globalization.CultureInfo.InvariantCulture;

var oldRec = GameObject.Find("__FlyRec");
if (oldRec != null) UnityEngine.Object.Destroy(oldRec);
var flag = new GameObject("__FlyRec");

Rigidbody CarRb() {
    var phys = GameObject.Find("SceneCarPhysicsManager"); if (phys == null) return null;
    var car = phys.transform.Find("Car (Owner 1)"); if (car == null) return null;
    var rb = car.GetComponent<Rigidbody>(); return (rb != null && !rb.isKinematic) ? rb : null;
}

var recT = new System.Collections.Generic.List<float>();
var recP = new System.Collections.Generic.List<Vector3>();
var recR = new System.Collections.Generic.List<Quaternion>();
bool recording = false, playing = false;
bool f3 = false, f4 = false;
float recStart = 0;

void LoadFile() {
    recT.Clear(); recP.Clear(); recR.Clear();
    if (!System.IO.File.Exists(file)) return;
    foreach (var line in System.IO.File.ReadAllLines(file)) {
        if (line.StartsWith("t")) continue;
        var s = line.Split(';'); if (s.Length < 8) continue;
        recT.Add(float.Parse(s[0], inv));
        recP.Add(new Vector3(float.Parse(s[1], inv), float.Parse(s[2], inv), float.Parse(s[3], inv)));
        recR.Add(new Quaternion(float.Parse(s[4], inv), float.Parse(s[5], inv), float.Parse(s[6], inv), float.Parse(s[7], inv)));
    }
}
void SaveFile() {
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("t;px;py;pz;rx;ry;rz;rw");
    for (int i = 0; i < recT.Count; i++) {
        var p = recP[i]; var r = recR[i];
        sb.AppendLine(string.Join(";", new[] { recT[i], p.x, p.y, p.z, r.x, r.y, r.z, r.w }.Select(v => v.ToString("R", inv))));
    }
    System.IO.File.WriteAllText(file, sb.ToString());
}
float PathLength() { float L = 0; for (int i = 1; i < recP.Count; i++) L += (recP[i] - recP[i - 1]).magnitude; return L; }

LoadFile();
Print($"[flyrec] ready: F3 record, F4 replay. Saved path: {(recT.Count > 0 ? $"{recT.Count} samples, {recT[recT.Count - 1]:F1}s, {PathLength():F0} m" : "none")}");

MelonLoader.MelonCoroutines.Start(InputLoop());
MelonLoader.MelonCoroutines.Start(PhysicsLoop());

System.Collections.IEnumerator InputLoop() {
    while (flag != null) {
        if (Input.GetKeyDown(KeyCode.F3)) f3 = true;
        if (Input.GetKeyDown(KeyCode.F4)) f4 = true;
        yield return null;
    }
}

System.Collections.IEnumerator PhysicsLoop() {
    yield return new WaitForFixedUpdate();
    GameObject replayMarker = null, flyMarker = null;
    bool gravWas = true;
    float playT = 0; int idx = 0; Vector3 offP = Vector3.zero; Quaternion offR = Quaternion.identity;
    const float blend = 2f;
    void StopPlay(Rigidbody r, string why) {
        playing = false;
        if (replayMarker != null) UnityEngine.Object.Destroy(replayMarker);
        if (flyMarker != null) UnityEngine.Object.Destroy(flyMarker);
        replayMarker = null; flyMarker = null;
        if (r != null) {
            // flycar.cs w trybie lotu sam wyłączy grawitację; bez lotu wraca stan sprzed odtwarzania
            if (GameObject.Find("__FlyCarFlying") == null) r.useGravity = gravWas;
        }
        Print("[flyrec] replay " + why);
    }
    while (flag != null) {
        var rb = CarRb();
        if (f3) {
            f3 = false;
            if (playing) Print("[flyrec] stop the replay first (F4)");
            else if (!recording) {
                if (rb == null) Print("[flyrec] get in the car first");
                else { recT.Clear(); recP.Clear(); recR.Clear(); recording = true; recStart = Time.fixedTime; Print("[flyrec] RECORDING... (F3 to stop)"); }
            } else {
                recording = false;
                if (recT.Count > 10) { SaveFile(); Print($"[flyrec] saved {recT.Count} samples, {recT[recT.Count - 1]:F1}s, {PathLength():F0} m -> {file}"); }
                else { Print("[flyrec] recording too short, not saved"); LoadFile(); }
            }
        }
        if (f4) {
            f4 = false;
            if (recording) Print("[flyrec] stop recording first (F3)");
            else if (playing) StopPlay(rb, "stopped");
            else if (rb == null) Print("[flyrec] get in the car first");
            else {
                if (recT.Count == 0) LoadFile();
                if (recT.Count < 2) Print("[flyrec] nothing recorded yet (F3)");
                else {
                    playing = true; playT = 0; idx = 0;
                    gravWas = rb.useGravity;
                    offP = rb.position - recP[0];
                    offR = rb.rotation * Quaternion.Inverse(recR[0]);
                    replayMarker = new GameObject("__FlyReplay");
                    if (GameObject.Find("__FlyCarFlying") == null) flyMarker = new GameObject("__FlyCarFlying");
                    Print($"[flyrec] REPLAY {recT[recT.Count - 1]:F1}s");
                }
            }
        }
        if (recording) {
            if (rb == null) { recording = false; Print("[flyrec] left the car, recording stopped (F3 again to save nothing)"); }
            else { recT.Add(Time.fixedTime - recStart); recP.Add(rb.position); recR.Add(rb.rotation); }
        }
        if (playing) {
            if (rb == null) StopPlay(null, "stopped (left the car)");
            else {
                float dt = Time.fixedDeltaTime;
                playT += dt;
                float end = recT[recT.Count - 1];
                if (playT >= end) {
                    rb.linearVelocity = (recP[recP.Count - 1] - recP[recP.Count - 2]) / Mathf.Max(0.001f, recT[recT.Count - 1] - recT[recT.Count - 2]);
                    rb.angularVelocity = Vector3.zero;
                    StopPlay(rb, "finished");
                } else {
                    while (idx < recT.Count - 2 && recT[idx + 1] < playT) idx++;
                    float k = Mathf.InverseLerp(recT[idx], recT[idx + 1], playT);
                    var tp = Vector3.Lerp(recP[idx], recP[idx + 1], k);
                    var tr = Quaternion.Slerp(recR[idx], recR[idx + 1], k);
                    // przejście z bieżącej pozycji na nagraną ścieżkę
                    float b = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(playT / blend));
                    tp += offP * b;
                    tr = Quaternion.Slerp(Quaternion.identity, offR, b) * tr;
                    rb.useGravity = false;
                    var v = (tp - rb.position) / dt;
                    if (v.magnitude > 250f) v = v.normalized * 250f;
                    rb.linearVelocity = v;
                    var delta = tr * Quaternion.Inverse(rb.rotation);
                    float ang; Vector3 axis;
                    delta.ToAngleAxis(out ang, out axis);
                    if (ang > 180f) ang -= 360f;
                    if (float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.01f) rb.angularVelocity = Vector3.zero;
                    else rb.angularVelocity = axis.normalized * (ang * Mathf.Deg2Rad / dt);
                }
            }
        }
        yield return new WaitForFixedUpdate();
    }
    if (playing) StopPlay(CarRb(), "stopped (script removed)");
    Print("[flyrec] stopped");
}
