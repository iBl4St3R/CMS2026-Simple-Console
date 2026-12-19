// hud.cs: panel narracji agenta. mode=init|say|clear, text=..., code=... (linie rozdzielone " | "). Tylko odczyt gry; tworzy własny panel UI.
var mode = Arg("mode", "say");
var p = Vars.ContainsKey("hud") ? Vars["hud"] as CMS2026UITKFramework.UIPanel : null;
if (mode == "clear") { if (p != null) p.Destroy(); Vars.Remove("hud"); Vars.Remove("hudSay"); return; }
if (p == null || mode == "init")
{
    if (p != null) p.Destroy();
    p = CMS2026UITKFramework.FrameworkAPI.CreatePanel("CLAUDE  //  live in your game", 30f, 90f, 880f, 820f, 30000);
    var t = p.AddLabel("AI agent driving Car Mechanic Simulator 2027", new Color(1f, 0.62f, 0.25f), 40f); t.SetFontSize(26);
    var s = p.AddLabel("Simple Console Agent Bridge  |  no recompiling, no restarts", new Color(0.7f, 0.7f, 0.75f), 28f); s.SetFontSize(17);
    p.AddHeader("Now running");
    var code = new System.Collections.Generic.List<CMS2026UITKFramework.UILabelHandle>();
    for (int i = 0; i < 6; i++) { var l = p.AddLabel("", new Color(0.55f, 0.85f, 1f), 30f); l.SetFontSize(17); code.Add(l); }
    p.AddHeader("What I'm doing");
    var lines = new System.Collections.Generic.List<CMS2026UITKFramework.UILabelHandle>();
    for (int i = 0; i < 8; i++) { var l = p.AddLabel("", Color.white, 38f); l.SetFontSize(i == 0 ? 23 : 18); lines.Add(l); }
    var hist = new System.Collections.Generic.List<string>();
    Action<string> say = txt =>
    {
        if (!string.IsNullOrEmpty(txt)) hist.Insert(0, txt);
        for (int i = 0; i < lines.Count; i++)
        {
            if (i < hist.Count) { lines[i].SetText((i == 0 ? "> " : "   ") + hist[i]); float a = Mathf.Max(0.3f, 0.85f - i * 0.08f); lines[i].SetColor(i == 0 ? new Color(0.45f, 1f, 0.6f) : new Color(a, a, a)); }
            else lines[i].SetText("");
        }
    };
    Action<string> showCode = c =>
    {
        var cl = (c ?? "").Split(new[] { " | " }, StringSplitOptions.None);
        for (int i = 0; i < code.Count; i++) code[i].SetText(i < cl.Length ? cl[i] : "");
    };
    Vars["hud"] = p; Vars["hudSay"] = say; Vars["hudCode"] = showCode;
}
if (Args.ContainsKey("code")) ((Action<string>)Vars["hudCode"])(Arg("code", ""));
((Action<string>)Vars["hudSay"])(Arg("text", ""));
p.SetVisible(true);
