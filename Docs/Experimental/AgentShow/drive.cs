// drive.cs: syntetyczne nagrania aut dla odtwarzacza GlideRail (bez jazdy gracza). Zmienia stan: kasuje nagrania aut w GlideRail i wpisuje własne; same auta ruszają dopiero przy odtwarzaniu.
//  drift=<s filmu>  McLaren: burnout, wyjazd, drift w prawo na drogę, odjazd (dym z tylnych opon)
//  fly=<s filmu> flyLen=<s>  DeLorean: unosi się, obraca, potem lot z Docs/Experimental/flightpath.csv
var BF = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var melon = MelonLoader.MelonMod.RegisteredMelons.First(m => m.Info.Name == "GlideRail");
var sess = melon.GetType().GetField("_session", BF).GetValue(melon);
var rec = (GlideRail.GlideCarRecorder)sess.GetType().GetField("_car", BF).GetValue(sess);
rec.Cars.Clear();
var ci = System.Globalization.CultureInfo.InvariantCulture;
int S = GlideRail.GlideCarTake.Stride;
var info = new System.Collections.Generic.List<string>();

Transform RootOf(string id) { var c = FindCar(id); return c == null ? null : c.GetModel().transform.parent; }
void AddFrame(GlideRail.GlideCarTake tk, float t, Vector3 p, Quaternion q, float steer, float spinF, float spinR, Quaternion sw)
{
    var d = tk.Data; d.Add(t); d.Add(p.x); d.Add(p.y); d.Add(p.z); d.Add(q.x); d.Add(q.y); d.Add(q.z); d.Add(q.w);
    for (int k = 0; k < 4; k++) { d.Add(0f); d.Add(0f); d.Add(0f); d.Add(k < 2 ? steer : 0f); d.Add(k < 2 ? spinF : spinR); }
    d.Add(sw.x); d.Add(sw.y); d.Add(sw.z); d.Add(sw.w);
}
void AddTire(GlideRail.GlideCarTake tk, float sxR, float syR)
{
    for (int k = 0; k < 4; k++) { bool rear = k >= 2; tk.Tire.Add(rear ? sxR : 0f); tk.Tire.Add(rear ? syR : 0f); tk.Tire.Add(1f); tk.Tire.Add(1f); }
}
GlideRail.GlideCarEntry Register(Transform root, GlideRail.GlideCarTake tk)
{
    var e = rec.Add(root.name); e.Take = tk; e.Plays = true; e.SmokePct = 100; return e;
}

// ── McLaren: burnout + drift ──
float driftAt = ArgFloat("drift", -1f);
var mc = driftAt >= 0 ? RootOf("car_mclarenf1-deadbob777") : null;
if (mc != null)
{
    var steerT = GlideRail.GlideCarRecorder.FindSteer(mc); var sw = steerT != null ? steerT.localRotation : Quaternion.identity;
    var tk = new GlideRail.GlideCarTake { RootName = mc.name, SteerName = steerT != null ? steerT.name : "", Offset = driftAt };
    Vector3 p0 = mc.position; Quaternion r0 = mc.rotation;
    Vector3 fa = mc.forward; fa.y = 0; fa.Normalize(); Vector3 f0 = Vector3.forward; Vector3 right0 = Vector3.Cross(Vector3.up, f0);
    float pivot = Vector3.SignedAngle(fa, f0, Vector3.up);
    Quaternion fix = Quaternion.Inverse(Quaternion.LookRotation(fa)) * r0;   // korzeń względem kierunku jazdy
    float straight = 6.5f, R = 6.5f, arc = Mathf.PI * 0.5f * R;
    Vector3 center = p0 + f0 * straight + right0 * R;
    (Vector3 pos, Vector3 dir) At(float s)
    {
        if (s <= straight) return (p0 + f0 * s, f0);
        if (s <= straight + arc) { float a = (s - straight) / R; Vector3 fromC = -right0 * Mathf.Cos(a) + f0 * Mathf.Sin(a); return (center + fromC * R, (f0 * Mathf.Cos(a) + right0 * Mathf.Sin(a)).normalized); }
        return (center + f0 * R + right0 * (s - straight - arc), right0);
    }
    float V(float t) => t < 1.6f ? 0.25f : t < 3.4f ? Mathf.Lerp(0.25f, 8f, (t - 1.6f) / 1.8f) : t < 5f ? 8f : Mathf.Min(19f, 8f + (t - 5f) * 4.5f);
    float s = 0f, spinF = 0f, spinR = 0f, dt = 1f / 30f, wheelR = 0.34f, T = ArgFloat("driftLen", 7.5f);
    for (float t = 0f; t <= T + 1e-4f; t += dt)
    {
        var (pos, dir) = At(s);
        bool inArc = s > straight - 1f && s < straight + arc + 3f;
        float drift = inArc ? Mathf.Sin(Mathf.Clamp01((s - straight + 1f) / (arc + 4f)) * Mathf.PI) * 28f : 0f;  // nadsterowność, stopnie
        float steer = s > straight - 1.5f && s < straight + arc ? -12f : 0f;                                   // kontra
        float burn = t < 1.6f ? 14f : t < 3.4f ? Mathf.Lerp(14f, 4f, (t - 1.6f) / 1.8f) : 0f;
        float side = inArc ? Mathf.Lerp(0f, 11f, drift / 28f) : 0f;
        float piv = pivot * (1f - Mathf.SmoothStep(0f, 1f, t / 1.8f));               // bączek w miejscu, gdy auto stało tyłem do drogi
        if (Mathf.Abs(pivot) > 30f && t < 1.8f) side = 12f;
        var q = Quaternion.AngleAxis(drift - piv, Vector3.up) * Quaternion.LookRotation(dir) * fix;
        AddFrame(tk, t, pos, q, steer, spinF, spinR, sw);
        AddTire(tk, -side, -burn);
        float v = V(t); s += v * dt;
        spinF += v * dt / (2f * Mathf.PI * wheelR) * 360f;
        spinR += (v + burn) * dt / (2f * Mathf.PI * wheelR) * 360f;
    }
    Register(mc, tk);
    info.Add("drift " + tk.Frames + " frames " + tk.Duration.ToString("F1", ci) + "s, end " + At(s).pos);
}

// ── DeLorean: lot z nagrania ──
float flyAt = ArgFloat("fly", -1f);
var dl = flyAt >= 0 ? RootOf("car_delorean-deadbob777") : null;
if (dl != null)
{
    var steerT = GlideRail.GlideCarRecorder.FindSteer(dl); var sw = steerT != null ? steerT.localRotation : Quaternion.identity;
    var tk = new GlideRail.GlideCarTake { RootName = dl.name, SteerName = steerT != null ? steerT.name : "", Offset = flyAt };
    var lines = System.IO.File.ReadAllLines(@"C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\flightpath.csv");
    float flyLen = ArgFloat("flyLen", 34f), blend = 3.5f, lastT = -1f;
    Vector3 dl0 = dl.position; Quaternion dr0 = dl.rotation; Vector3 delta = Vector3.zero; bool first = true; float lift = ArgFloat("lift", 0f);
    foreach (var line in lines)
    {
        if (line.StartsWith("t")) continue;
        var c = line.Split(';'); float t = float.Parse(c[0], ci); if (t > flyLen) break; if (t - lastT < 1f / 30f - 1e-4f) continue; lastT = t;
        var p = new Vector3(float.Parse(c[1], ci), float.Parse(c[2], ci), float.Parse(c[3], ci));
        var q = new Quaternion(float.Parse(c[4], ci), float.Parse(c[5], ci), float.Parse(c[6], ci), float.Parse(c[7], ci));
        if (first) { delta = dl0 - p; first = false; }
        float u = Mathf.SmoothStep(0f, 1f, t / blend);
        var pos = p + delta * (1f - u);
        var rot = Quaternion.Slerp(dr0, q, u);
        AddFrame(tk, t, pos, rot, 0f, 0f, 0f, sw);
    }
    Register(dl, tk);
    Vars["flyDelta"] = delta;
    info.Add("fly " + tk.Frames + " frames " + tk.Duration.ToString("F1", ci) + "s delta " + delta);
}
Result(info);
