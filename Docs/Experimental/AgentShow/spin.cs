// spin.cs car= secs= lift= turns= : obrotowa platforma (korzeń car_<id>), na końcu powrót na miejsce. Zmienia stan: na czas obrotu przesuwa auto i wyłącza NetworkTransform.
var c = FindCar(Arg("car", "car_lamborghinicountach")); if (c == null) { Print("no car"); return; }
var tr = c.GetModel().transform.parent;
var p0 = tr.position; var r0 = tr.rotation; float secs = ArgFloat("secs", 6f), lift = ArgFloat("lift", 0.6f), turns = ArgFloat("turns", 1f);
var behs = new System.Collections.Generic.List<Behaviour>();
foreach (var cp in tr.GetComponents<Component>()) if (cp != null && cp.GetIl2CppType().Name == "NetworkTransform") { var b = cp.TryCast<Behaviour>(); if (b != null && b.enabled) { b.enabled = false; behs.Add(b); } }
System.Collections.IEnumerator Go()
{
    float t0 = Time.time; bool shot = false;
    while (Time.time - t0 < secs)
    {
        float t = Time.time - t0; float up = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, secs - t) / 1.2f);
        tr.position = p0 + Vector3.up * lift * up;
        tr.rotation = Quaternion.Euler(0f, 360f * turns * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 1.2f) / (secs - 2.4f))), 0f) * r0;
        if (ArgBool("shot", false) && !shot && t > secs * 0.4f) { shot = true; RenderView(p0 + new Vector3(2f, 2.2f, 7f), p0 + Vector3.up * 0.8f, "spin.png", 45, 960, 540); }
        yield return null;
    }
    tr.position = p0; tr.rotation = r0; foreach (var b in behs) if (b != null) b.enabled = true;
    Result(new { root = tr.name, nt = behs.Count });
}
Async(Go());
