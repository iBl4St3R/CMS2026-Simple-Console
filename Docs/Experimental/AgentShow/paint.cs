// paint.cs car=<id> type=Chrome r= g= b=. Zmienia stan: lakier całego auta.
var c = FindCar(Arg("car")); if (c == null) { Print("no car"); return; }
var pt = (Il2Cpp.PaintType)Enum.Parse(typeof(Il2Cpp.PaintType), Arg("type", "Gloss"));
var col = new Color(ArgFloat("r", 1f), ArgFloat("g", 1f), ArgFloat("b", 1f));
c.SetColorAndPaintTypeOnAllParts(col, pt, true);
c.SetCurrentPaintType(pt); c.SetCurrentColor(col);
if (ArgBool("shot", false)) { var t = c.GetModel().transform; var b = new Bounds(t.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); Result(RenderView(b.center + new Vector3(3f, 1.2f, 4.5f), b.center, Arg("car") + "_" + Arg("type") + ".png", 40, 960, 540)); }
