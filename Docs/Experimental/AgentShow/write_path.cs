// write_path.cs: Claude "pisze" ścieżkę GlideRail na żywo: kamera sama leci do każdego punktu, KF dopisuje się w panelu,. Zmienia stan: kasuje keyframe'y otwartej ścieżki GlideRail i wpisuje nowe, rusza kamerą.
// potem gęste KF kamery goniącej latającego DeLoreana, na końcu wpisuje komendy w inspektorze KF (litera po literze).
//  drift=<s> fly=<s> flyLen=<s> glide=<s lotu kamery między KF przy pisaniu>
var BF = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var melon = MelonLoader.MelonMod.RegisteredMelons.First(m => m.Info.Name == "GlideRail");
var sess = melon.GetType().GetField("_session", BF).GetValue(melon);
var st = sess.GetType();
var kfs = (System.Collections.Generic.List<GlideRail.GlideKeyframe>)st.GetField("_keyframes", BF).GetValue(sess);
var panel = st.GetField("_panel", BF).GetValue(sess);
var ci = System.Globalization.CultureInfo.InvariantCulture;
void Hud(string s) { if (!Vars.ContainsKey("hudSay")) return; ((Action<string>)Vars["hudSay"])(s); }

// pozycje aut (środek bryły), rząd od +x do -x
var cars = new System.Collections.Generic.List<(string id, Vector3 c)>();
foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>())
{
    if (cl == null || cl.GetModel() == null) continue; var t = cl.GetModel().transform; var b = new Bounds(t.position, Vector3.zero);
    foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); cars.Add((cl.CarID, b.center));
}
cars.Sort((a, b) => b.c.x.CompareTo(a.c.x));
Vector3 mid = Vector3.zero; foreach (var c in cars) mid += c.c; mid /= cars.Count;
Vector3 CarC(string id) => cars.First(c => c.id == id).c;

float driftAt = ArgFloat("drift", 18f), flyAt = ArgFloat("fly", 25f), flyLen = ArgFloat("flyLen", 34f);
var plan = new System.Collections.Generic.List<(Vector3 p, Vector3 look, float sd, string cmd, string say)>();
plan.Add((mid + new Vector3(16f, 10f, 18f), mid, 0f, "", "KF 1: crane shot, whole lineup"));
plan.Add((cars[0].c + new Vector3(6f, 1.5f, 6f), cars[0].c, 4f, "claude_sunset 2045 7", "KF 2: drop to the first car  +  command: sunset"));
for (int i = 0; i < cars.Count; i++)
    plan.Add((cars[i].c + new Vector3(1.2f, 0.4f, 3.6f), cars[i].c + new Vector3(-0.6f, 0f, 0f), 2.4f, i == 2 ? "claude_lights" : "", "KF " + (3 + i) + ": low pass, " + cars[i].id.Replace("car_", "").Replace("-deadbob777", "")));
float tA = 0f; foreach (var k in plan) tA += k.sd;
var mcl = CarC("car_mclarenf1-deadbob777");
plan.Add((mcl + new Vector3(-7f, 2.2f, 13f), mcl + new Vector3(2f, 0f, 3f), Mathf.Max(1.5f, driftAt + 0.4f - tA), "", "KF: wide shot for the McLaren burnout"));
plan.Add((mcl + new Vector3(27.5f, 1.3f, 16.5f), mcl + new Vector3(9f, 0.3f, 12f), driftAt + 5.5f - (driftAt + 0.4f), "", "KF: follow the drift onto the road"));
var dlc = CarC("car_delorean-deadbob777");
float tB = 0f; foreach (var k in plan) tB += k.sd;
plan.Add((dlc + new Vector3(4f, 1.2f, 6.5f), dlc + Vector3.up * 0.6f, Mathf.Max(1.5f, flyAt - tB), "claude_skytrack", "KF: DeLorean close-up"));
plan.Add((dlc + new Vector3(-5f, 2.5f, 7.5f), dlc + Vector3.up * 2.5f, 3.4f, "", "KF: watch it lift off"));

// kamera goniąca: z tych samych danych co nagranie auta (drive.cs)
var fp = new System.Collections.Generic.List<(float t, Vector3 p)>();
Vector3 delta = Vars.ContainsKey("flyDelta") ? (Vector3)Vars["flyDelta"] : Vector3.zero;
foreach (var line in System.IO.File.ReadAllLines(@"C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\flightpath.csv"))
{
    if (line.StartsWith("t")) continue; var c = line.Split(';'); float t = float.Parse(c[0], ci); if (t > flyLen + 1f) break;
    var p = new Vector3(float.Parse(c[1], ci), float.Parse(c[2], ci), float.Parse(c[3], ci));
    fp.Add((t, p + delta * (1f - Mathf.SmoothStep(0f, 1f, t / 3.5f))));
}
Vector3 FP(float t) { int i = 1; while (i < fp.Count - 1 && fp[i].t < t) i++; return Vector3.Lerp(fp[i - 1].p, fp[i].p, Mathf.InverseLerp(fp[i - 1].t, fp[i].t, t)); }
var chase = new System.Collections.Generic.List<(Vector3 p, Vector3 look, float sd, string cmd, string say)>();
float step = ArgFloat("step", 0.25f), prevT = flyAt + 3.4f;
float chaseFrom = ArgFloat("chaseFrom", 6f);
Vector3 smDir = (FP(chaseFrom + 0.5f) - FP(chaseFrom - 0.5f)).normalized;
for (float ft = chaseFrom; ft <= flyLen; ft += step)
{
    Vector3 p = FP(ft), v = (FP(ft + 0.3f) - FP(ft - 0.3f)) / 0.6f; Vector3 dir = v.sqrMagnitude > 1f ? v.normalized : smDir;
    smDir = Vector3.Slerp(smDir, dir, 0.35f).normalized;
    Vector3 flat = new Vector3(smDir.x, 0f, smDir.z).normalized;
    float back = Mathf.Lerp(8f, 14f, Mathf.Clamp01(v.magnitude / 90f));
    chase.Add((p - flat * back + Vector3.up * 3.2f, p + smDir * 6f, (flyAt + ft) - prevT, chase.Count == 0 ? "claude_trails 40" : "", ""));
    prevT = flyAt + ft;
}
var endP = FP(flyLen);
chase.Add((endP + new Vector3(0f, 45f, 0f) - new Vector3(smDir.x, 0, smDir.z) * 40f, endP + smDir * 40f, 3.5f, "", ""));

System.Collections.IEnumerator Go()
{
    if (!(bool)st.GetField("_flyActive", BF).GetValue(sess)) st.GetMethod("TogglePanel", BF).Invoke(sess, null);
    yield return Frames(3);
    var camGo = (GameObject)st.GetField("_mainCam", BF).GetValue(sess);
    var cam = camGo.transform; var sync = st.GetMethod("SyncAnglesFromCamera", BF);
    st.GetMethod("ClearKeyframes", BF).Invoke(sess, null);
    st.GetField("_runCommands", BF).SetValue(sess, true);
    var add = st.GetMethod("AddKeyframe", BF); var changed = panel.GetType().GetMethod("OnKeyframesChanged", BF); var refresh = st.GetMethod("RefreshDebugVisuals", BF);
    float glide = ArgFloat("glide", 1.1f);
    for (int i = 0; i < plan.Count; i++)
    {
        Hud("GlideRail  " + plan[i].say);
        Vector3 a = cam.position; Quaternion qa = cam.rotation; Vector3 b = plan[i].p; Quaternion qb = Quaternion.LookRotation(plan[i].look - b);
        float t0 = Time.time;
        while (Time.time - t0 < glide) { float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / glide); cam.position = Vector3.Lerp(a, b, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.5f; cam.rotation = Quaternion.Slerp(qa, qb, u); sync.Invoke(sess, null); yield return null; }
        cam.position = b; cam.rotation = qb; sync.Invoke(sess, null);
        st.GetField("_scenePosed", BF).SetValue(sess, false);
        add.Invoke(sess, null);
        var kf = kfs[kfs.Count - 1]; kf.Seg = i == 0 ? 0f : plan[i].sd; kf.Ease = true;
        changed.Invoke(panel, null); refresh.Invoke(sess, null);
        yield return new WaitForSeconds(0.25f);
    }
    Hud("GlideRail  writing " + chase.Count + " chase-cam keyframes from the 5 km flight recording");
    for (int i = 0; i < chase.Count; i++)
    {
        kfs.Add(new GlideRail.GlideKeyframe { Position = chase[i].p, Rotation = Quaternion.LookRotation(chase[i].look - chase[i].p), Seg = chase[i].sd, Ease = i == chase.Count - 1, Command = chase[i].cmd });
        if (i % 6 == 5 || i == chase.Count - 1) { changed.Invoke(panel, null); refresh.Invoke(sess, null); cam.position = chase[i].p; cam.rotation = Quaternion.LookRotation(chase[i].look - chase[i].p); sync.Invoke(sess, null); yield return null; }
    }
    // komendy: wpisywane w inspektorze KF jak przez gracza
    var insp = panel.GetType().GetField("_inspector", BF).GetValue(panel);

    var save = insp.GetType().GetMethod("SaveCommand", BF); var select = panel.GetType().GetMethod("SelectKeyframe", BF);
    for (int i = 0; i < plan.Count; i++)
    {
        if (plan[i].cmd.Length == 0) continue;
        Hud("GlideRail  typing a console command into KF " + (i + 1) + ": " + plan[i].cmd);
        select.Invoke(panel, new object[] { i }); yield return new WaitForSeconds(0.4f);
        var txt = (CMS2026UITKFramework.UITextInputHandle)insp.GetType().GetField("_txtCmd", BF).GetValue(insp);
        for (int n = 1; n <= plan[i].cmd.Length; n++) { txt.SetValue(plan[i].cmd.Substring(0, n)); yield return new WaitForSeconds(0.06f); }
        yield return new WaitForSeconds(0.3f);
        save.Invoke(insp, new object[] { plan[i].cmd }); yield return new WaitForSeconds(0.5f);
        select.Invoke(panel, new object[] { i }); // drugi klik zamyka inspektor
    }
    changed.Invoke(panel, null); refresh.Invoke(sess, null);
    var rec = (GlideRail.GlideCarRecorder)st.GetField("_car", BF).GetValue(sess);
    foreach (var c in rec.Cars) { if (c.CarName.Contains("mclaren")) c.Take.Offset = driftAt; if (c.CarName.Contains("delorean")) c.Take.Offset = flyAt; }
    float total = 0f; foreach (var k in kfs) total += k.Seg;
    Result(new { kfs = kfs.Count, total, plan = plan.Count, chase = chase.Count, cmds = kfs.Count(k => !string.IsNullOrEmpty(k.Command)) });
}
Async(Go());
