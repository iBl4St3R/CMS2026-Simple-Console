// cmds.cs: komendy konsoli dopisane przez agenta w locie (do keyframe'ów GlideRail). Zmienia stan: rejestruje komendy claude_*, które zmieniają czas gry i światła aut oraz tworzą obiekty w scenie.
var ids = new[] { "car_ferrarif50-deadbob777", "car_mclarenf1-deadbob777", "car_lamborghinicountach", "car_veyron", "car_delorean-deadbob777" };
Vars["showIds"] = ids;
System.Collections.IEnumerator Sunset(int fromMin, int toMin, float secs)
{
    var tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
    float t0 = Time.time; int last = -1;
    while (tm != null && Time.time - t0 <= secs)
    {
        float u = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / secs); int m = Mathf.RoundToInt(Mathf.Lerp(fromMin, toMin, u));
        if (m != last) { tm.SetTime((byte)(m / 60), (byte)(m % 60), true); last = m; }
        yield return null;
    }
    if (tm != null) tm.SetTime((byte)(toMin / 60), (byte)(toMin % 60), true);
}
Action<string[]> sunset = a => {
    int to = a.Length > 1 ? int.Parse(a[1]) : 2045; float secs = a.Length > 2 ? float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : 5f;
    var tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
    MelonLoader.MelonCoroutines.Start(Sunset(ArgInt("from", 1050), to / 100 * 60 + to % 100, secs));
    CMS2026SimpleConsole.ConsoleAPI.Print("[claude] sunset -> " + to + " in " + secs + " s");
};
Action<string[]> lights = a => {
    bool on = a.Length < 2 || a[1] != "off"; int n = 0;
    foreach (var id in (string[])Vars["showIds"]) { var c = FindCar(id); if (c == null) continue; if (c.AreLightsOn != on) c.ToggleLights(false, true); n++; }
    CMS2026SimpleConsole.ConsoleAPI.Print("[claude] headlights " + (on ? "ON" : "OFF") + " on " + n + " cars");
};
Vars["cmd_sunset"] = sunset; Vars["cmd_lights"] = lights;
CMS2026SimpleConsole.ConsoleAPI.UnregisterCommand("claude_sunset"); CMS2026SimpleConsole.ConsoleAPI.RegisterCommand("claude_sunset", "claude_sunset <HHMM> <secs>: smooth time lapse (added live by Claude)", sunset);
CMS2026SimpleConsole.ConsoleAPI.UnregisterCommand("claude_lights"); CMS2026SimpleConsole.ConsoleAPI.RegisterCommand("claude_lights", "claude_lights [off]: headlights of the show cars (added live by Claude)", lights);
System.Collections.IEnumerator Trails(float secs, Color color, string carId)
{
    var old = GameObject.Find("__ClaudeTrails"); if (old != null) UnityEngine.Object.Destroy(old);
    var rootGo = new GameObject("__ClaudeTrails");
    var mat = new Material(Shader.Find("HDRP/Unlit")); mat.SetColor("_UnlitColor", color);
    var car = FindCar(carId); if (car == null) yield break;
    var tr = car.GetModel().transform.parent;
    var lamps = tr.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.name.ToLower().Contains("taillight")).ToArray();
    Vector3[] lp;
    var anchors = new Transform[] { tr, tr };
    if (lamps.Length >= 2) { anchors = lamps.Take(2).Select(r => r.transform).ToArray(); lp = lamps.Take(2).Select(r => r.transform.InverseTransformPoint(r.bounds.center - tr.forward * 0.08f)).ToArray(); }
    else { var lights = tr.GetComponentsInChildren<Light>(true).Where(l => l.gameObject.name.Contains("Taillight")).ToArray(); lp = lights.Length >= 2 ? lights.Take(2).Select(l => tr.InverseTransformPoint(l.transform.position)).ToArray() : new[] { new Vector3(-0.55f, 0.6f, -2.0f), new Vector3(0.55f, 0.6f, -2.0f) }; }
    CMS2026SimpleConsole.ConsoleAPI.Print("[claude] trails from " + (lamps.Length >= 2 ? "taillight parts" : "fallback points") + ": " + string.Join(" ", lp.Select(v => v.ToString("F2"))));
    var segs = new System.Collections.Generic.List<(Transform t, float born, float w)>();
    var prev = new Vector3[2]; for (int k = 0; k < 2; k++) prev[k] = anchors[k].TransformPoint(lp[k]);
    float t0 = Time.time;
    while (rootGo != null && Time.time - t0 < secs && anchors[0] != null)
    {
        for (int k = 0; k < 2; k++)
        {
            var now = anchors[k].TransformPoint(lp[k]); var d = now - prev[k];
            if (d.magnitude > 0.05f && d.magnitude < 30f)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.Destroy(c.GetComponent<Collider>());
                var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c.transform.SetParent(rootGo.transform, false); c.transform.position = (now + prev[k]) * 0.5f; c.transform.rotation = Quaternion.LookRotation(d);
                segs.Add((c.transform, Time.time, 0.16f)); c.transform.localScale = new Vector3(0.16f, 0.16f, d.magnitude + 0.1f);
            }
            prev[k] = now;
        }
        for (int i = segs.Count - 1; i >= 0; i--)
        {
            float age = Time.time - segs[i].born;
            if (age > 0.7f) { UnityEngine.Object.Destroy(segs[i].t.gameObject); segs.RemoveAt(i); continue; }
            var s = segs[i].t.localScale; float w = segs[i].w * (1f - age / 0.7f); segs[i].t.localScale = new Vector3(w, w, s.z);
        }
        yield return null;
    }
    if (rootGo != null) UnityEngine.Object.Destroy(rootGo);
}
Action<string[]> trails = a => { float secs = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 30f; var col = a.Length > 2 && a[2] == "blue" ? new Color(0.5f, 2.8f, 5f) : new Color(6f, 0.25f, 0.15f); MelonLoader.MelonCoroutines.Start(Trails(secs, col, a.Length > 3 ? a[3] : "car_delorean-deadbob777")); CMS2026SimpleConsole.ConsoleAPI.Print("[claude] DeLorean trails for " + secs + " s"); };
Vars["cmd_trails"] = trails;
CMS2026SimpleConsole.ConsoleAPI.UnregisterCommand("claude_trails"); CMS2026SimpleConsole.ConsoleAPI.RegisterCommand("claude_trails", "claude_trails <secs> [red|blue] [car_id]: glowing trails from the taillights (added live by Claude)", trails);
Action<string[]> sky = a => {
    var old = GameObject.Find("__SkyTrack"); if (old != null) UnityEngine.Object.Destroy(old);
    if (a.Length > 1 && a[1] == "off") { CMS2026SimpleConsole.ConsoleAPI.Print("[claude] Sky Track removed"); return; }
    var comp = CMS2026SimpleConsole.ConsolePlugin.ConsoleComponent;
    comp.GetType().GetMethod("ExecuteCommand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(comp, new object[] { @"runfile C:\Users\usmat\source\repos\CMS2026-Simple-Console\Docs\Experimental\AgentShow\skytrack_dl.cs" });
};
Vars["cmd_sky"] = sky;
CMS2026SimpleConsole.ConsoleAPI.UnregisterCommand("claude_skytrack"); CMS2026SimpleConsole.ConsoleAPI.RegisterCommand("claude_skytrack", "claude_skytrack [off]: 25 rings on the recorded 5 km flight (added live by Claude)", sky);
Result("registered claude_sunset, claude_lights, claude_trails, claude_skytrack");
