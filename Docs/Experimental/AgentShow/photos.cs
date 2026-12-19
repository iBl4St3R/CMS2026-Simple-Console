// photos.cs: 4 rendery aut z wyliczonych kątów -> panel galerii (Vars["gallery"]); mode=clear usuwa. Tylko odczyt gry; tworzy własny panel UI i pliki PNG w OutDir.
if (Vars.ContainsKey("gallery")) { (Vars["gallery"] as CMS2026UITKFramework.UIPanel)?.Destroy(); Vars.Remove("gallery"); }
if (Arg("mode", "") == "clear") return;
var ids = new[] { "car_ferrarif50-deadbob777", "car_mclarenf1-deadbob777", "car_lamborghinicountach", "car_veyron", "car_delorean-deadbob777" };
var cs = new System.Collections.Generic.List<Vector3>();
foreach (var id in ids) { var c = FindCar(id); if (c == null) continue; var t = c.GetModel().transform; var b = new Bounds(t.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); cs.Add(b.center); }
Vector3 mid = Vector3.zero; foreach (var v in cs) mid += v; mid /= cs.Count;
var shots = new (Vector3 p, Vector3 l, float fov, string cap)[] {
  (mid + new Vector3(0f, 2.6f, 12f), mid, 48f, "The lineup"),
  (cs[0] + new Vector3(3.2f, 0.45f, 3.6f), cs[0] + new Vector3(-0.3f, 0.1f, 0f), 38f, "Ferrari F50"),
  (cs[2] + new Vector3(-2.2f, 0.4f, 4.2f), cs[2], 36f, "Lamborghini Countach"),
  (cs[3] + new Vector3(2.8f, 1.6f, 4.2f), cs[3], 36f, "Bugatti Veyron") };
var p = CMS2026UITKFramework.FrameworkAPI.CreatePanel("CLAUDE PHOTO STUDIO  //  4 camera angles computed from car positions", 900f, 110f, 1480f, 820f, 30001);
var col = new Texture2D(2560, 1280, TextureFormat.RGBA32, false);
var imgs = new System.Collections.Generic.List<string>();
for (int i = 0; i < shots.Length; i++)
{
    var path = RenderView(shots[i].p, shots[i].l, "studio_" + i + ".png", shots[i].fov, 1280, 640, 12);
    imgs.Add(path);
    var tex = new Texture2D(2, 2); ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(path));
    col.SetPixels32((i % 2) * 1280, (1 - i / 2) * 640, 1280, 640, tex.GetPixels32()); UnityEngine.Object.Destroy(tex);
}
col.Apply(); System.IO.File.WriteAllBytes(OutPath("studio_collage.png"), ImageConversion.EncodeToPNG(col));
var cap = p.AddLabel("The lineup  |  Ferrari F50  |  Lamborghini Countach  |  Bugatti Veyron", new Color(1f, 0.62f, 0.25f), 32f); cap.SetFontSize(20);
p.AddImage(col, 1440f, 720f);
p.SetVisible(true); Vars["gallery"] = p;
Result(imgs);
