// path.cs: tor kamery GlideRail wyliczony z pozycji aut -> linia GlideRailPlay w Vars["glide"]. Tylko odczyt gry; zapisuje Vars i glide.txt w OutDir.
var ids = new[] { "car_ferrarif50-deadbob777", "car_mclarenf1-deadbob777", "car_lamborghinicountach", "car_veyron", "car_delorean-deadbob777" };
var cs = new System.Collections.Generic.List<Vector3>();
foreach (var id in ids) { var c = FindCar(id); if (c == null) continue; var t = c.GetModel().transform; var b = new Bounds(t.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); cs.Add(b.center); }
Vector3 mid = Vector3.zero; foreach (var v in cs) mid += v; mid /= cs.Count;
var kp = new System.Collections.Generic.List<(Vector3 p, Vector3 look, float sd)>();
kp.Add((mid + new Vector3(14f, 9f, 16f), mid, 0f));                         // dzwig, szeroko
kp.Add((cs[0] + new Vector3(5.5f, 1.4f, 5.5f), cs[0], 4f));                 // zjazd do Ferrari
for (int i = 0; i < cs.Count; i++) kp.Add((cs[i] + new Vector3(1.2f, 0.35f, 3.4f), cs[i] + new Vector3(-0.6f, 0f, 0f), i == 0 ? 2.5f : 2.6f)); // nisko wzdluz rzedu
var last = cs[cs.Count - 1];
kp.Add((last + new Vector3(-5f, 1.2f, 4.5f), last, 2.6f));                  // obrot za DeLoreanem
kp.Add((mid + new Vector3(-12f, 4f, 12f), mid, 3f));                       // odjazd
kp.Add((mid + new Vector3(0f, 13f, 15f), mid + new Vector3(0, 0, 1.5f), 4f)); // finał z góry
var ci = System.Globalization.CultureInfo.InvariantCulture; float dur = 0f;
var sb = new System.Text.StringBuilder(); sb.Append("{\"dur\":DUR,\"kfs\":[");
for (int i = 0; i < kp.Count; i++)
{
    var q = Quaternion.LookRotation((kp[i].look - kp[i].p).normalized, Vector3.up); dur += kp[i].sd;
    if (i > 0) sb.Append(',');
    sb.Append("{\"px\":" + kp[i].p.x.ToString("F3", ci) + ",\"py\":" + kp[i].p.y.ToString("F3", ci) + ",\"pz\":" + kp[i].p.z.ToString("F3", ci));
    sb.Append(",\"rx\":" + q.x.ToString("F5", ci) + ",\"ry\":" + q.y.ToString("F5", ci) + ",\"rz\":" + q.z.ToString("F5", ci) + ",\"rw\":" + q.w.ToString("F5", ci));
    sb.Append(",\"sd\":" + kp[i].sd.ToString("F2", ci) + ",\"ease\":1}");
}
sb.Append("]}");
var json = sb.ToString().Replace("DUR", dur.ToString("F2", ci));
var ms = new System.IO.MemoryStream();
using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Compress, true)) { var bytes = System.Text.Encoding.UTF8.GetBytes(json); gz.Write(bytes, 0, bytes.Length); }
var b64 = Convert.ToBase64String(ms.ToArray());
Vars["glide"] = b64;
System.IO.File.WriteAllText(OutPath("glide.txt"), "GlideRailPlay " + b64);
Result(new { kfs = kp.Count, dur, len = b64.Length });
