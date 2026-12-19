using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Agent Bridge etap 2 (1.5.0): obsługa endpointów na głównym wątku (eval z argumentami, zrzuty, UI Toolkit,
    /// wait, testy modów, quit) i dodatkowe pola /status. Wołane z DevConsoleComponent.RunAgentJob.
    /// Opis: Docs/Design/agentBridge.md.
    /// </summary>
    internal static partial class AgentTools
    {
        /// <summary>Dostęp do konsoli bez interfejsu na typie wstrzykniętym do IL2CPP.</summary>
        internal sealed class Host
        {
            public Action<string> Log;
            public Func<ReplEvaluator> Repl;
            public Func<bool> GetConsoleVisible;
            public Action<bool> SetConsoleVisible;
            public Func<AgentBridge> Bridge;
            public Func<bool> BridgeAutoStart;
        }

        private static readonly string SessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
        private static DateTime _processStartUtc = DateTime.MinValue;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static DateTime ProcessStartUtc
        {
            get
            {
                if (_processStartUtc == DateTime.MinValue)
                {
                    try { _processStartUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime(); }
                    catch { _processStartUtc = DateTime.UtcNow; }
                }
                return _processStartUtc;
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Dispatch
        // ═════════════════════════════════════════════════════════════════════════
        public static void Execute(AgentBridge.Job job, Host host)
        {
            switch (job.Kind)
            {
                case "eval": Eval(job, host); break;
                case "screenshot": Screenshot(job, host); break;
                case "ui/panels": UiPanels(job); break;
                case "ui/tree": UiTree(job); break;
                case "ui/find": UiFind(job); break;
                case "ui/click": UiClick(job); break;
                case "ui/scroll": UiScroll(job); break;
                case "ui/type": UiType(job); break;
                case "ui/key": UiKey(job); break;
                case "wait": Wait(job, host); break;
                case "tests": ListTests(job); break;
                case "test": RunTests(job); break;
                case "quit": Quit(job, host); break;
                case "load": Load(job, host); break;
                case "cam": Cam(job); break;
                case "ugui/find": UguiFind(job); break;
                case "ugui/click": UguiClick(job); break;
                default: job.Fail("Unknown job: " + job.Kind); break;
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /eval: argumenty, OutDir, Result, Async
        // ═════════════════════════════════════════════════════════════════════════
        private static void Eval(AgentBridge.Job job, Host host)
        {
            string body = job.Body ?? "";
            string[] codeLines = body.Trim().Split('\n');
            string firstLine = codeLines[0].Trim();
            if (firstLine.Length > 80) firstLine = firstLine.Substring(0, 80) + "...";

            var args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in job.Query) if (!kv.Key.StartsWith("_")) args[kv.Key] = kv.Value;
            string argInfo = args.Count > 0 ? "  args: " + string.Join(" ", args.Select(a => a.Key + "=" + a.Value)) : "";
            host.Log($"[AGENT] eval: {firstLine}" + (codeLines.Length > 1 ? $"  (+{codeLines.Length - 1} lines)" : "") + argInfo);

            var repl = host.Repl();
            if (repl == null)
            {
                host.Log("[REPL] REPL is not active.");
                host.Log("[REPL] Enable 'repl_enabled' in Config panel and restart.");
                return;
            }

            AgentRepl.BeginRequest(args, job.Q("_out"));
            int pendingBefore = AgentRepl.Pending;
            try { repl.Evaluate(body); }
            catch { AgentRepl.EndRequest(); throw; }

            Action finish = () =>
            {
                if (AgentRepl.ResultJson != null) job.Field("result", AgentRepl.ResultJson);
                job.Field("outDir", AgentBridge.JsonStr(AgentRepl.OutDir));
                AgentRepl.EndRequest();
            };

            if (AgentRepl.Pending > pendingBefore)
            {
                job.Poll = () => { if (AgentRepl.Pending > pendingBefore) return false; finish(); return true; };
                job.OnAbort = () => AgentRepl.EndRequest();
            }
            else finish();
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /screenshot
        // ═════════════════════════════════════════════════════════════════════════
        private static void Screenshot(AgentBridge.Job job, Host host)
        {
            string outDir = job.Q("out");
            string file = job.Q("file");
            bool defaultDir = string.IsNullOrWhiteSpace(outDir) && (string.IsNullOrWhiteSpace(file) || !Path.IsPathRooted(file));
            string dir = string.IsNullOrWhiteSpace(outDir) ? AgentRepl.DefaultOutDir : outDir;
            if (string.IsNullOrWhiteSpace(file)) file = "shot_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
            string path = Path.IsPathRooted(file) ? file : Path.Combine(dir, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            // ── Tekstura (RenderTexture po nazwie) zamiast ekranu ──
            string rtName = job.Q("rt");
            if (!string.IsNullOrEmpty(rtName))
            {
                RenderTexture found = null;
                var names = new List<string>();
                foreach (var rt in Resources.FindObjectsOfTypeAll<RenderTexture>())
                {
                    if (rt == null) continue;
                    if (names.Count < 60) names.Add($"{rt.name} {rt.width}x{rt.height}");
                    if (found == null && string.Equals(rt.name, rtName, StringComparison.OrdinalIgnoreCase)) found = rt;
                }
                if (found == null) { job.Fail($"RenderTexture '{rtName}' not found."); job.Field("renderTextures", ArrayJson(names)); return; }
                int max = job.QInt("max", 0);
                AgentRepl.SaveTex(found, path, max);
                job.Field("path", AgentBridge.JsonStr(path));
                job.Field("width", found.width.ToString());
                job.Field("height", found.height.ToString());
                return;
            }

            float scale = Mathf.Clamp(job.QFloat("scale", 1f), 0.05f, 1f);
            bool hideConsole = job.QBool("hideConsole", true);
            bool hideUi = job.QBool("hideUi", false);

            // ── Wycinek: x,y,w,h w pikselach ekranu (od lewego górnego rogu) albo element UI ──
            int W = Screen.width, H = Screen.height;
            RectInt crop = new RectInt(0, 0, W, H);
            if (job.Query.ContainsKey("w") && job.Query.ContainsKey("h"))
                crop = new RectInt(job.QInt("x", 0), job.QInt("y", 0), job.QInt("w", W), job.QInt("h", H));
            else if (HasElementQuery(job))
            {
                var el = ResolveOne(job, out string why);
                if (el == null) { job.Fail(why); return; }
                var r = ToScreenRect(el.Element);
                int pad = job.QInt("pad", 8);
                crop = new RectInt((int)r.x - pad, (int)r.y - pad, (int)r.width + 2 * pad, (int)r.height + 2 * pad);
                job.Field("element", NodeJson(el, 0, 0, false));
            }
            crop = ClampRect(crop, W, H);
            if (crop.width <= 0 || crop.height <= 0) { job.Fail("Empty capture area."); return; }

            // ── Ukrycie konsoli / UI na czas zrzutu ──
            bool consoleWasVisible = host.GetConsoleVisible();
            var hidden = new List<(VisualElement el, StyleEnum<DisplayStyle> prev)>();
            Action restore = () =>
            {
                foreach (var h in hidden) { try { h.el.style.display = h.prev; } catch { } }
                hidden.Clear();
                if (hideConsole && consoleWasVisible && !host.GetConsoleVisible()) host.SetConsoleVisible(true);
            };
            if (hideConsole && consoleWasVisible) host.SetConsoleVisible(false);
            if (hideUi)
            {
                foreach (var d in UnityEngine.Object.FindObjectsOfType<UIDocument>())
                {
                    if (d == null || d.gameObject.name == "CMS_UIToolkitConsoleRenderer") continue;
                    var root = d.rootVisualElement;
                    if (root == null) continue;
                    hidden.Add((root, root.style.display));
                    root.style.display = DisplayStyle.None;
                }
            }

            bool done = false;
            string error = null;
            int outW = 0, outH = 0;
            job.OnAbort = restore;
            MelonLoader.MelonCoroutines.Start(CaptureRoutine(crop, scale, path, (w, h, err) => { outW = w; outH = h; error = err; done = true; restore(); }));
            job.Poll = () =>
            {
                if (!done) return false;
                if (error != null) { job.Fail(error); return true; }
                job.Field("path", AgentBridge.JsonStr(path));
                job.Field("width", outW.ToString());
                job.Field("height", outH.ToString());
                job.Field("screen", $"[{W},{H}]");
                job.Field("crop", $"{{\"x\":{crop.x},\"y\":{crop.y},\"w\":{crop.width},\"h\":{crop.height}}}");
                if (defaultDir) PruneShots(Path.GetDirectoryName(path), 100);
                return true;
            };
        }

        private static IEnumerator CaptureRoutine(RectInt crop, float scale, string path, Action<int, int, string> done)
        {
            yield return null;                       // klatka po ukryciu konsoli / UI
            yield return new WaitForEndOfFrame();
            Texture2D full = null, outTex = null;
            try
            {
                full = ScreenCapture.CaptureScreenshotAsTexture();
                if (full == null) { done(0, 0, "ScreenCapture returned null."); yield break; }
                int W = full.width, H = full.height;
                crop = ClampRect(crop, W, H);
                int ow = Math.Max(1, (int)Math.Round(crop.width * scale));
                int oh = Math.Max(1, (int)Math.Round(crop.height * scale));
                byte[] png;
                if (ow == W && oh == H && crop.width == W && crop.height == H)
                {
                    png = ImageConversion.EncodeToPNG(full);
                }
                else
                {
                    Color32[] src = full.GetPixels32();
                    var dst = new Color32[ow * oh];
                    int yb = H - crop.y - crop.height;   // tekstura liczy wiersze od dołu
                    for (int oy = 0; oy < oh; oy++)
                    {
                        int sy0 = yb + (int)((long)oy * crop.height / oh);
                        int sy1 = Math.Max(sy0 + 1, yb + (int)((long)(oy + 1) * crop.height / oh));
                        for (int ox = 0; ox < ow; ox++)
                        {
                            int sx0 = crop.x + (int)((long)ox * crop.width / ow);
                            int sx1 = Math.Max(sx0 + 1, crop.x + (int)((long)(ox + 1) * crop.width / ow));
                            int r = 0, g = 0, b = 0, n = 0;
                            for (int sy = sy0; sy < sy1; sy++)
                            {
                                int row = sy * W;
                                for (int sx = sx0; sx < sx1; sx++)
                                {
                                    var c = src[row + sx];
                                    r += c.r; g += c.g; b += c.b; n++;
                                }
                            }
                            dst[oy * ow + ox] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                        }
                    }
                    outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
                    outTex.SetPixels32(dst);
                    outTex.Apply();
                    png = ImageConversion.EncodeToPNG(outTex);
                }
                File.WriteAllBytes(path, png);
                done(ow, oh, null);
            }
            catch (Exception ex) { done(0, 0, "Capture failed: " + ex.Message); }
            finally
            {
                if (full != null) UnityEngine.Object.Destroy(full);
                if (outTex != null) UnityEngine.Object.Destroy(outTex);
            }
        }

        private static RectInt ClampRect(RectInt r, int W, int H)
        {
            int x0 = Math.Clamp(r.x, 0, W), y0 = Math.Clamp(r.y, 0, H);
            int x1 = Math.Clamp(r.x + r.width, 0, W), y1 = Math.Clamp(r.y + r.height, 0, H);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private static void PruneShots(string dir, int keep)
        {
            try
            {
                var files = new DirectoryInfo(dir).GetFiles("shot_*.png").OrderByDescending(f => f.LastWriteTimeUtc).Skip(keep).ToList();
                foreach (var f in files) f.Delete();
            }
            catch { }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  UI Toolkit: panele, drzewo, szukanie, klik, pisanie, klawisze
        // ═════════════════════════════════════════════════════════════════════════
        internal sealed class UiRef
        {
            public string Panel;
            public string Path;
            public VisualElement Element;
        }

        private static List<(string id, UIDocument doc)> Panels()
        {
            var list = new List<(string, UIDocument)>();
            var seen = new Dictionary<string, int>();
            foreach (var d in UnityEngine.Object.FindObjectsOfType<UIDocument>())
            {
                if (d == null) continue;
                string id = d.gameObject.name;
                if (seen.TryGetValue(id, out int n)) { seen[id] = n + 1; id = id + "#" + (n + 1); }
                else seen[id] = 1;
                list.Add((id, d));
            }
            return list;
        }

        private static void UiPanels(AgentBridge.Job job)
        {
            var sb = new StringBuilder("[");
            bool first = true;
            foreach (var (id, doc) in Panels())
            {
                var root = doc.rootVisualElement;
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"panel\":").Append(AgentBridge.JsonStr(id));
                sb.Append(",\"active\":").Append(doc.isActiveAndEnabled ? "true" : "false");
                sb.Append(",\"sortingOrder\":").Append(doc.panelSettings != null ? doc.panelSettings.sortingOrder.ToString(Inv) : "null");
                sb.Append(",\"worldSpace\":").Append(doc.panelSettings != null && doc.panelSettings.targetTexture != null ? "true" : "false");
                if (root != null)
                {
                    sb.Append(",\"shown\":").Append(IsShown(root) ? "true" : "false");
                    sb.Append(",\"childCount\":").Append(root.childCount);
                    sb.Append(",\"rect\":").Append(RectJson(root.worldBound));
                }
                sb.Append('}');
            }
            sb.Append(']');
            job.Field("panels", sb.ToString());
            job.Field("screen", $"[{Screen.width},{Screen.height}]");
        }

        private static void UiTree(AgentBridge.Job job)
        {
            int depth = Math.Clamp(job.QInt("depth", 6), 0, 40);
            int maxNodes = Math.Clamp(job.QInt("max", 1500), 1, 20000);
            bool all = job.QBool("all", false);
            string panel = job.Q("panel");
            var roots = new List<UiRef>();

            if (job.Query.ContainsKey("root") || job.Query.ContainsKey("path"))
            {
                // root = nazwa, klasa (.klasa) albo ścieżka
                string r = job.Q("root") ?? job.Q("path");
                if (r.Contains('/')) { var one = ResolvePath(r); if (one != null) roots.Add(one); }
                else roots.AddRange(FindAll(panel, m => ElementMatches(m, r)).Take(5));
                if (roots.Count == 0) { job.Fail($"Root '{r}' not found."); return; }
            }
            else
            {
                foreach (var (id, doc) in Panels())
                {
                    if (panel != null && !id.Equals(panel, StringComparison.OrdinalIgnoreCase)) continue;
                    if (doc.rootVisualElement == null) continue;
                    roots.Add(new UiRef { Panel = id, Path = id, Element = doc.rootVisualElement });
                }
                if (panel != null && roots.Count == 0) { job.Fail($"Panel '{panel}' not found. See /ui/panels."); return; }
            }

            int count = 0;
            var sb = new StringBuilder("[");
            for (int i = 0; i < roots.Count; i++)
            {
                if (i > 0) sb.Append(',');
                AppendTree(sb, roots[i], depth, all, maxNodes, ref count);
            }
            sb.Append(']');
            job.Field("tree", sb.ToString());
            job.Field("nodes", count.ToString());
            if (count >= maxNodes) job.Field("truncated", "true");
        }

        private static void AppendTree(StringBuilder sb, UiRef r, int depth, bool all, int maxNodes, ref int count)
        {
            count++;
            var el = r.Element;
            bool shown = IsShown(el);
            string node = NodeJson(r, 0, 0, shown);
            sb.Append(node, 0, node.Length - 1);   // bez zamykającego }
            if (el.childCount > 0 && depth > 0 && (shown || all) && count < maxNodes)
            {
                sb.Append(",\"children\":[");
                for (int i = 0; i < el.childCount && count < maxNodes; i++)
                {
                    if (i > 0) sb.Append(',');
                    AppendTree(sb, new UiRef { Panel = r.Panel, Path = r.Path + "/" + i, Element = el[i] }, depth - 1, all, maxNodes, ref count);
                }
                sb.Append(']');
            }
            sb.Append('}');
        }

        private static void UiFind(AgentBridge.Job job)
        {
            var list = FindByQuery(job);
            int max = Math.Clamp(job.QInt("max", 50), 1, 500);
            var sb = new StringBuilder("[");
            int n = 0;
            foreach (var r in list.Take(max))
            {
                if (n++ > 0) sb.Append(',');
                sb.Append(NodeJson(r, 0, 0, IsShown(r.Element), true));
            }
            sb.Append(']');
            job.Field("matches", sb.ToString());
            job.Field("count", list.Count.ToString());
        }

        private static bool HasElementQuery(AgentBridge.Job job) =>
            job.Query.ContainsKey("path") || job.Query.ContainsKey("name") || job.Query.ContainsKey("text") || job.Query.ContainsKey("class") || job.Query.ContainsKey("type");

        private static List<UiRef> FindByQuery(AgentBridge.Job job)
        {
            string path = job.Q("path");
            if (path != null)
            {
                var one = ResolvePath(path);
                return one != null ? new List<UiRef> { one } : new List<UiRef>();
            }
            string name = job.Q("name"), text = job.Q("text"), cls = job.Q("class"), type = job.Q("type");
            bool exact = job.QBool("exact", false);
            return FindAll(job.Q("panel"), el =>
            {
                if (name != null && el.name != name) return false;
                if (cls != null && !el.ClassListContains(cls)) return false;
                if (type != null && !string.Equals(TypeName(el), type, StringComparison.OrdinalIgnoreCase)) return false;
                if (text != null)
                {
                    string t = TextOf(el);
                    if (t == null) return false;
                    if (exact ? !string.Equals(t.Trim(), text, StringComparison.OrdinalIgnoreCase) : t.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0) return false;
                }
                return true;
            });
        }

        /// <summary>Jeden element do akcji: dopasowania widoczne przed ukrytymi, potem nth.</summary>
        private static UiRef ResolveOne(AgentBridge.Job job, out string why)
        {
            var list = FindByQuery(job);
            if (list.Count == 0) { why = "Element not found (" + DescribeQuery(job) + ")."; return null; }
            var ordered = list.Where(r => IsShown(r.Element)).Concat(list.Where(r => !IsShown(r.Element))).ToList();
            int nth = job.QInt("nth", 0);
            if (nth < 0 || nth >= ordered.Count) { why = $"nth={nth} out of range ({ordered.Count} matches)."; return null; }
            why = null;
            return ordered[nth];
        }

        private static string DescribeQuery(AgentBridge.Job job)
        {
            var parts = new List<string>();
            foreach (var k in new[] { "panel", "path", "name", "text", "class", "type" })
                if (job.Q(k) != null) parts.Add(k + "=" + job.Q(k));
            return string.Join(" ", parts);
        }

        private static List<UiRef> FindAll(string panel, Func<VisualElement, bool> match)
        {
            var res = new List<UiRef>();
            foreach (var (id, doc) in Panels())
            {
                if (panel != null && !id.Equals(panel, StringComparison.OrdinalIgnoreCase)) continue;
                var root = doc.rootVisualElement;
                if (root == null) continue;
                Walk(id, id, root, match, res, 0);
                if (res.Count > 5000) break;
            }
            return res;
        }

        private static void Walk(string panel, string path, VisualElement el, Func<VisualElement, bool> match, List<UiRef> res, int depth)
        {
            if (depth > 60) return;
            bool m = false;
            try { m = match(el); } catch { }
            if (m) res.Add(new UiRef { Panel = panel, Path = path, Element = el });
            int n = el.childCount;
            for (int i = 0; i < n; i++) Walk(panel, path + "/" + i, el[i], match, res, depth + 1);
        }

        private static bool ElementMatches(VisualElement el, string key)
        {
            if (key.StartsWith(".")) return el.ClassListContains(key.Substring(1));
            return el.name == key;
        }

        /// <summary>Ścieżka "Panel/0/3/1" (indeksy dzieci od korzenia dokumentu).</summary>
        private static UiRef ResolvePath(string path)
        {
            var parts = path.Split('/');
            foreach (var (id, doc) in Panels())
            {
                if (!id.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) continue;
                var el = doc.rootVisualElement;
                if (el == null) return null;
                for (int i = 1; i < parts.Length; i++)
                {
                    if (!int.TryParse(parts[i], out int idx) || idx < 0 || idx >= el.childCount) return null;
                    el = el[idx];
                }
                return new UiRef { Panel = id, Path = string.Join("/", new[] { id }.Concat(parts.Skip(1))), Element = el };
            }
            return null;
        }

        private static string TypeName(VisualElement el)
        {
            try { return el.GetIl2CppType().Name; } catch { return el.GetType().Name; }
        }

        private static string TextOf(VisualElement el)
        {
            try
            {
                var tf = el.TryCast<TextField>();
                if (tf != null) return tf.value;
                var te = el.TryCast<TextElement>();
                if (te != null) return te.text;
            }
            catch { }
            return null;
        }

        private static bool IsShown(VisualElement el)
        {
            try
            {
                var wb = el.worldBound;
                if (!el.visible || float.IsNaN(wb.width) || wb.width <= 0 || wb.height <= 0) return false;
                for (var e = el; e != null; e = e.parent)
                {
                    var rs = e.resolvedStyle;
                    if (rs.display == DisplayStyle.None || rs.opacity <= 0.001f) return false;
                }
                return el.panel != null;
            }
            catch { return false; }
        }

        /// <summary>Opis elementu; tekst się nie mieści: "elided", "x" (szerzej niż treść), "y" (wyżej), "parent" (wychodzi poza rodzica).</summary>
        private static string Overflow(VisualElement el)
        {
            try
            {
                var te = el.TryCast<TextElement>();
                if (te != null && !string.IsNullOrEmpty(te.text))
                {
                    if (te.isElided) return "elided";
                    var cr = el.contentRect;
                    var ws = el.resolvedStyle.whiteSpace;
                    bool wrap = ws == WhiteSpace.Normal || ws == WhiteSpace.PreWrap;
                    if (!wrap)
                    {
                        var sz = te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                        if (sz.x > cr.width + 1.5f) return "x";
                    }
                    else
                    {
                        var sz = te.MeasureTextSize(te.text, cr.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                        if (sz.y > cr.height + 1.5f) return "y";
                    }
                }
                var p = el.parent;
                if (p != null)
                {
                    var a = el.worldBound; var b = p.worldBound;
                    if (a.width > 0 && b.width > 0 && (a.xMin < b.xMin - 1.5f || a.xMax > b.xMax + 1.5f || a.yMin < b.yMin - 1.5f || a.yMax > b.yMax + 1.5f)) return "parent";
                }
            }
            catch { }
            return null;
        }

        private static string NodeJson(UiRef r, int unused1, int unused2, bool shown, bool withClipped = false)
        {
            var el = r.Element;
            var sb = new StringBuilder();
            sb.Append("{\"path\":").Append(AgentBridge.JsonStr(r.Path));
            sb.Append(",\"type\":").Append(AgentBridge.JsonStr(TypeName(el)));
            if (!string.IsNullOrEmpty(el.name)) sb.Append(",\"name\":").Append(AgentBridge.JsonStr(el.name));
            try
            {
                var cl = el.classList;
                if (cl != null && cl.Count > 0)
                {
                    var names = new List<string>();
                    for (int i = 0; i < cl.Count; i++) names.Add(cl[i]);
                    sb.Append(",\"classes\":"); AgentBridge.AppendArray(sb, names);
                }
            }
            catch { }
            string text = TextOf(el);
            if (text != null) sb.Append(",\"text\":").Append(AgentBridge.JsonStr(text.Length > 300 ? text.Substring(0, 300) + "..." : text));
            sb.Append(",\"rect\":").Append(RectJson(el.worldBound));
            sb.Append(",\"shown\":").Append(shown || IsShown(el) ? "true" : "false");
            sb.Append(",\"enabled\":").Append(el.enabledInHierarchy ? "true" : "false");
            sb.Append(",\"childCount\":").Append(el.childCount);
            string clipped = withClipped && shown ? Clipped(el) : null;
            if (clipped != null) sb.Append(",\"clipped\":").Append(AgentBridge.JsonStr(clipped));
            string of = Overflow(el);
            if (of != null) sb.Append(",\"overflow\":").Append(AgentBridge.JsonStr(of));
            sb.Append('}');
            return sb.ToString();
        }

        private static string RectJson(Rect r)
        {
            if (float.IsNaN(r.x) || float.IsNaN(r.width)) return "null";
            return "{\"x\":" + Math.Round(r.x, 1).ToString(Inv) + ",\"y\":" + Math.Round(r.y, 1).ToString(Inv) + ",\"w\":" + Math.Round(r.width, 1).ToString(Inv) + ",\"h\":" + Math.Round(r.height, 1).ToString(Inv) + "}";
        }

        /// <summary>Prostokąt elementu w pikselach ekranu (panel może mieć inną skalę niż ekran).</summary>
        private static Rect ToScreenRect(VisualElement el)
        {
            var wb = el.worldBound;
            var vt = el.panel?.visualTree;
            float sx = 1f, sy = 1f;
            if (vt != null)
            {
                var vb = vt.worldBound;
                if (vb.width > 0 && vb.height > 0) { sx = Screen.width / vb.width; sy = Screen.height / vb.height; }
            }
            return new Rect(wb.x * sx, wb.y * sy, wb.width * sx, wb.height * sy);
        }

        private static void UiClick(AgentBridge.Job job)
        {
            var r = ResolveOne(job, out string why);
            if (r == null) { job.Fail(why); return; }
            var el = r.Element;
            bool shown = IsShown(el);
            bool force = job.QBool("force", false);
            job.Field("element", NodeJson(r, 0, 0, shown, true));
            if (!shown && !force) { job.Fail("Element is not visible (use force=1 to click anyway)."); return; }
            if (!el.enabledInHierarchy && !force) { job.Fail("Element is disabled."); return; }

            string btn = (job.Q("button") ?? "left").ToLowerInvariant();
            int button = btn == "right" ? 1 : btn == "middle" ? 2 : 0;
            bool dbl = job.QBool("double", false);
            string mode = (job.Q("mode") ?? "pointer").ToLowerInvariant();

            if (mode == "submit")
            {
                var e = NavigationSubmitEvent.GetPooled();
                e.target = el.Cast<IEventHandler>();
                el.SendEvent(e);
                e.Dispose();
            }
            else
            {
                var wb = el.worldBound;
                var pos = new Vector3(wb.x + (job.Query.ContainsKey("dx") ? job.QFloat("dx", 0) : wb.width / 2f), wb.y + (job.Query.ContainsKey("dy") ? job.QFloat("dy", 0) : wb.height / 2f), 0f);
                var tree = el.panel.visualTree;
                for (int click = 1; click <= (dbl ? 2 : 1); click++)
                {
                    var down = PointerDownEvent.GetPooled(EventType.MouseDown, pos, Vector2.zero, button, click, EventModifiers.None, 0);
                    tree.SendEvent(down); down.Dispose();
                    var up = PointerUpEvent.GetPooled(EventType.MouseUp, pos, Vector2.zero, button, click, EventModifiers.None, 0);
                    tree.SendEvent(up); up.Dispose();
                }
                job.Field("at", $"[{Math.Round(pos.x, 1).ToString(Inv)},{Math.Round(pos.y, 1).ToString(Inv)}]");
            }
            WaitFramesThenDone(job, job.QInt("frames", 2));
        }

        private static void UiType(AgentBridge.Job job)
        {
            VisualElement target = null;
            UiRef r = null;
            if (HasElementQuery(job))
            {
                r = ResolveOne(job, out string why);
                if (r == null) { job.Fail(why); return; }
                target = r.Element;
            }
            else target = FocusedElement(job.Q("panel"));
            if (target == null) { job.Fail("No element given and nothing has focus."); return; }

            TextField tf = target.TryCast<TextField>() ?? FirstTextField(target, 0);   // np. kontener z polem w środku
            if (tf == null) { job.Fail("Target is not a TextField."); return; }

            // Wpisywany tekst: treść żądania albo value= (text= służy do szukania elementu)
            string text = !string.IsNullOrEmpty(job.Body) ? job.Body : (job.Q("value") ?? "");
            tf.Focus();
            tf.value = job.QBool("append", false) ? (tf.value ?? "") + text : text;
            if (job.QBool("submit", false)) SendKey(tf, KeyCode.Return, '\n', EventModifiers.None);
            job.Field("value", AgentBridge.JsonStr(tf.value));
            WaitFramesThenDone(job, job.QInt("frames", 1));
        }

        private static TextField FirstTextField(VisualElement el, int depth)
        {
            if (depth > 30) return null;
            for (int i = 0; i < el.childCount; i++)
            {
                var c = el[i];
                var tf = c.TryCast<TextField>() ?? FirstTextField(c, depth + 1);
                if (tf != null) return tf;
            }
            return null;
        }

        private static void UiKey(AgentBridge.Job job)
        {
            string keyName = job.Q("key");
            if (string.IsNullOrEmpty(keyName)) { job.Fail("Missing key= (Enter, Escape, Tab, Space, Backspace, Up, Down, A..Z, F1..)."); return; }
            if (!TryParseKey(keyName, out KeyCode kc, out char ch)) { job.Fail($"Unknown key '{keyName}'."); return; }

            VisualElement target = null;
            if (HasElementQuery(job))
            {
                var r = ResolveOne(job, out string why);
                if (r == null) { job.Fail(why); return; }
                target = r.Element;
                target.Focus();
            }
            else target = FocusedElement(job.Q("panel"));
            if (target == null) { job.Fail("No element given and nothing has focus in UI Toolkit."); return; }

            var mods = EventModifiers.None;
            if (job.QBool("shift", false)) mods |= EventModifiers.Shift;
            if (job.QBool("ctrl", false)) mods |= EventModifiers.Control;
            if (job.QBool("alt", false)) mods |= EventModifiers.Alt;
            SendKey(target, kc, ch, mods);
            job.Field("target", AgentBridge.JsonStr(TypeName(target) + (string.IsNullOrEmpty(target.name) ? "" : "#" + target.name)));
            WaitFramesThenDone(job, job.QInt("frames", 2));
        }

        private static void SendKey(VisualElement target, KeyCode kc, char ch, EventModifiers mods)
        {
            var down = KeyDownEvent.GetPooled(ch, kc, mods);
            target.SendEvent(down); down.Dispose();
            var up = KeyUpEvent.GetPooled(ch, kc, mods);
            target.SendEvent(up); up.Dispose();
        }

        private static bool TryParseKey(string name, out KeyCode kc, out char ch)
        {
            ch = '\0';
            string n = name.Trim();
            switch (n.ToLowerInvariant())
            {
                case "enter": case "return": kc = KeyCode.Return; ch = '\n'; return true;
                case "esc": case "escape": kc = KeyCode.Escape; return true;
                case "tab": kc = KeyCode.Tab; ch = '\t'; return true;
                case "space": kc = KeyCode.Space; ch = ' '; return true;
                case "backspace": kc = KeyCode.Backspace; return true;
                case "up": kc = KeyCode.UpArrow; return true;
                case "down": kc = KeyCode.DownArrow; return true;
                case "left": kc = KeyCode.LeftArrow; return true;
                case "right": kc = KeyCode.RightArrow; return true;
            }
            if (Enum.TryParse(n, true, out kc))
            {
                if (n.Length == 1) ch = n.ToLowerInvariant()[0];
                return true;
            }
            return false;
        }

        private static VisualElement FocusedElement(string panel)
        {
            foreach (var (id, doc) in Panels())
            {
                if (panel != null && !id.Equals(panel, StringComparison.OrdinalIgnoreCase)) continue;
                var root = doc.rootVisualElement;
                var fc = root?.panel?.focusController;
                var f = fc?.focusedElement;
                if (f == null) continue;
                var ve = f.TryCast<VisualElement>();
                if (ve != null) return ve;
            }
            return null;
        }

        private static void WaitFramesThenDone(AgentBridge.Job job, int frames)
        {
            int left = Math.Clamp(frames, 0, 600);
            if (left == 0) return;
            job.Poll = () => --left <= 0;
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /wait
        // ═════════════════════════════════════════════════════════════════════════
        private static Il2CppCMS.Core.TimeManagement.TimeManager _tm;

        private static Il2CppCMS.Core.TimeManagement.TimeManager Tm()
        {
            if (_tm == null) _tm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>();
            return _tm;
        }

        private static void Wait(AgentBridge.Job job, Host host)
        {
            var bridge = host.Bridge();
            float timeoutS = Mathf.Clamp(job.QFloat("timeout", 30f), 0.1f, AgentBridge.MaxJobTimeoutMs / 1000f);
            var sw = Stopwatch.StartNew();
            int startFrame = Time.frameCount;

            string scene = job.Q("scene");
            string inGameQ = job.Q("inGame");
            string readyQ = job.Q("ready") ?? (job.Query.ContainsKey("readyFor") ? "1" : null);
            float readyFor = job.QFloat("readyFor", 0f);
            Regex logRe = null, melonRe = null;
            try
            {
                if (job.Q("log") != null) logRe = new Regex(job.Q("log"), RegexOptions.IgnoreCase);
                if (job.Q("melon") != null) melonRe = new Regex(job.Q("melon"), RegexOptions.IgnoreCase);
            }
            catch (Exception ex) { job.Fail("Bad regex: " + ex.Message); return; }
            long logSince = long.TryParse(job.Q("logSince"), out long ls) ? ls : bridge.LogCursor;
            long melonSince = long.TryParse(job.Q("melonSince"), out long ms) ? ms : job.MelonFrom;
            int frames = job.QInt("frames", 0);
            float seconds = job.QFloat("seconds", 0f);
            int gameDay = job.QInt("gameDay", -1);
            int gameMin = -1;
            if (job.Q("gameTime") is string gt)
            {
                var p = gt.Split(':');
                if (p.Length != 2 || !int.TryParse(p[0], out int hh) || !int.TryParse(p[1], out int mm)) { job.Fail("gameTime must be HH:MM."); return; }
                gameMin = hh * 60 + mm;
            }
            long targetAbs = -1;   // minuty gry od dnia 0, liczone przy pierwszym odczycie TimeManagera

            // Wyrażenie C# (treść albo expr=): kompilowane raz do Func<bool>
            string expr = !string.IsNullOrWhiteSpace(job.Body) ? job.Body.Trim() : job.Q("expr");
            Func<bool> pred = null;
            if (!string.IsNullOrWhiteSpace(expr))
            {
                var repl = host.Repl();
                if (repl == null) { job.Fail("REPL is not active (needed for an expression)."); return; }
                if (expr.EndsWith(";")) expr = expr.Substring(0, expr.Length - 1);
                AgentRepl.WaitPredicate = null;
                repl.Evaluate("__SetWaitPredicate(() => (" + expr + "));\n// agent wait");
                pred = AgentRepl.WaitPredicate;
                AgentRepl.WaitPredicate = null;
                if (pred == null) { job.Fail("Expression did not compile (see output)."); return; }
            }

            bool any = scene != null || inGameQ != null || readyQ != null || logRe != null || melonRe != null || frames > 0 || seconds > 0 || gameDay >= 0 || gameMin >= 0 || pred != null;
            if (!any) { job.Fail("Nothing to wait for. Use ready=1 (readyFor=S), scene=, inGame=1, log=, melon=, frames=, seconds=, gameTime=HH:MM, gameDay=N or a C# expression in the body."); return; }

            string match = null;
            Func<bool> check = () =>
            {
                if (frames > 0 && Time.frameCount - startFrame < frames) return false;
                if (seconds > 0 && sw.Elapsed.TotalSeconds < seconds) return false;
                if (scene != null)
                {
                    bool found = false;
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                        if (SceneManager.GetSceneAt(i).name.IndexOf(scene, StringComparison.OrdinalIgnoreCase) >= 0 && SceneManager.GetSceneAt(i).isLoaded) found = true;
                    if (!found) return false;
                }
                if (inGameQ != null)
                {
                    bool want = inGameQ == "1" || inGameQ.Equals("true", StringComparison.OrdinalIgnoreCase);
                    if (_tm == null || !_tm) _tm = null;
                    if ((Tm() != null) != want) return false;
                }
                if (readyQ != null)
                {
                    bool want = readyQ == "1" || readyQ.Equals("true", StringComparison.OrdinalIgnoreCase);
                    if (IsReady() != want) return false;
                    if (want && readyFor > 0 && ReadyForS() < readyFor) return false;
                }
                if (gameDay >= 0 || gameMin >= 0)
                {
                    var tm = Tm();
                    if (tm == null) return false;
                    int day = tm.GetCurrentDay();
                    if (gameDay >= 0 && day < gameDay) return false;
                    if (gameMin >= 0)
                    {
                        long now = (long)day * 1440 + tm.GetCurrentHour() * 60 + tm.GetCurrentMinute();
                        if (targetAbs < 0) targetAbs = (long)day * 1440 + gameMin + (now % 1440 >= gameMin ? 1440 : 0);   // najbliższe HH:MM w przyszłości
                        if (now < targetAbs) return false;
                    }
                }
                if (pred != null && !pred()) return false;
                if (logRe != null)
                {
                    var l = bridge.FindLog(logSince, logRe, out _);
                    if (l == null) return false;
                    match = l;
                }
                if (melonRe != null)
                {
                    var l = bridge.FindMelon(melonSince, melonRe);
                    if (l == null) return false;
                    match = l;
                }
                return true;
            };

            Action<bool, string> report = (met, reason) =>
            {
                job.Field("met", met ? "true" : "false");
                job.Field("waitedMs", sw.ElapsedMilliseconds.ToString());
                job.Field("frames", (Time.frameCount - startFrame).ToString());
                if (match != null) job.Field("match", AgentBridge.JsonStr(match));
                if (reason != null) job.Field("reason", AgentBridge.JsonStr(reason));
            };

            job.Poll = () =>
            {
                bool ok;
                try { ok = check(); }
                catch (Exception ex) { report(false, "Expression threw: " + ex.Message); job.Fail("Wait condition threw: " + ex.Message); return true; }
                if (ok) { report(true, null); return true; }
                if (sw.Elapsed.TotalSeconds >= timeoutS)
                {
                    report(false, $"Timed out after {timeoutS.ToString("0.#", Inv)} s.");
                    if (!job.QBool("soft", false)) job.Fail($"Wait timed out after {timeoutS.ToString("0.#", Inv)} s.");
                    return true;
                }
                return false;
            };
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /tests, /test
        // ═════════════════════════════════════════════════════════════════════════
        private static void ListTests(AgentBridge.Job job)
        {
            var sb = new StringBuilder("[");
            bool first = true;
            foreach (var t in ConsoleAPI.GetTests())
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"mod\":").Append(AgentBridge.JsonStr(t.Mod)).Append(",\"name\":").Append(AgentBridge.JsonStr(t.Name)).Append(",\"frames\":").Append(t.Routine != null ? "true" : "false").Append('}');
            }
            job.Field("tests", sb.Append(']').ToString());
        }

        private static void RunTests(AgentBridge.Job job)
        {
            string mod = job.Q("mod"), name = job.Q("name");
            var tests = ConsoleAPI.GetTests().Where(t => (mod == null || t.Mod.Equals(mod, StringComparison.OrdinalIgnoreCase))
                                                      && (name == null || t.Name.Equals(name, StringComparison.OrdinalIgnoreCase))).ToList();
            if (tests.Count == 0) { job.Fail("No tests match" + (mod != null ? " mod=" + mod : "") + (name != null ? " name=" + name : "") + ". See GET /tests."); return; }
            float perTestS = Mathf.Clamp(job.QFloat("testTimeout", 30f), 0.1f, 120f);

            var results = new StringBuilder("[");
            int idx = 0, passed = 0, failed = 0;
            Stopwatch tsw = null;
            bool routineDone = false;
            string routineErr = null;

            Action<ConsoleAPI.TestEntry, bool, string> record = (t, ok, err) =>
            {
                if (results.Length > 1) results.Append(',');
                results.Append("{\"mod\":").Append(AgentBridge.JsonStr(t.Mod)).Append(",\"name\":").Append(AgentBridge.JsonStr(t.Name));
                results.Append(",\"ok\":").Append(ok ? "true" : "false").Append(",\"ms\":").Append(tsw.ElapsedMilliseconds);
                results.Append(",\"error\":").Append(AgentBridge.JsonStr(err)).Append('}');
                if (ok) passed++; else { failed++; job.Fail($"FAIL {t.Mod}/{t.Name}: {err}"); }
                ConsoleAPI.Print($"{(ok ? "PASS" : "FAIL")} {t.Mod}/{t.Name} ({tsw.ElapsedMilliseconds} ms){(ok ? "" : ": " + err)}", "TEST");
            };

            job.Poll = () =>
            {
                // trwa test wieloklatkowy
                if (tsw != null)
                {
                    var cur = tests[idx];
                    if (!routineDone)
                    {
                        if (tsw.Elapsed.TotalSeconds < perTestS) return false;
                        record(cur, false, $"timed out after {perTestS.ToString("0.#", Inv)} s");
                    }
                    else record(cur, routineErr == null, routineErr);
                    tsw = null;
                    idx++;
                }
                // kolejne testy: synchroniczne od razu, wieloklatkowy startuje i czeka
                while (idx < tests.Count)
                {
                    var t = tests[idx];
                    tsw = Stopwatch.StartNew();
                    if (t.Run != null)
                    {
                        string err;
                        try { err = t.Run(); }
                        catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }
                        record(t, err == null, err);
                        tsw = null;
                        idx++;
                        continue;
                    }
                    routineDone = false; routineErr = null;
                    IEnumerator r;
                    try { r = t.Routine(); }
                    catch (Exception ex) { record(t, false, ex.GetType().Name + ": " + ex.Message); tsw = null; idx++; continue; }
                    MelonLoader.MelonCoroutines.Start(RunTestRoutine(r, e => { routineErr = e; routineDone = true; }));
                    return false;
                }
                job.Field("tests", results.ToString() + "]");
                job.Field("passed", passed.ToString());
                job.Field("failed", failed.ToString());
                return true;
            };
        }

        private static IEnumerator RunTestRoutine(IEnumerator r, Action<string> done)
        {
            while (true)
            {
                object cur;
                try
                {
                    if (!r.MoveNext()) break;
                    cur = r.Current;
                }
                catch (Exception ex) { done(ex.GetType().Name == "Exception" ? ex.Message : ex.GetType().Name + ": " + ex.Message); yield break; }
                yield return cur;
            }
            done(null);
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /quit
        // ═════════════════════════════════════════════════════════════════════════
        private static void Quit(AgentBridge.Job job, Host host)
        {
            bool save = job.QBool("save", false);
            if (save)
            {
                if (Tm() == null) { job.Fail("Not in game: nothing to save (use /quit without save=1)."); return; }
            }
            bool saveDone = !save, saveOk = !save;
            if (save) GameSave.Start(host.Log, ok => { saveOk = ok; saveDone = true; });
            job.Poll = () =>
            {
                if (!saveDone) return false;
                if (!saveOk) { job.Field("quitting", "false"); job.Field("saved", "false"); job.Fail("The game was not saved, so it was not closed."); return true; }
                job.Field("quitting", "true");
                job.Field("saved", save ? "true" : "false");
                job.Field("bridgeOnNextStart", host.BridgeAutoStart() ? "true" : "false");
                job.AfterFinish = () => MelonLoader.MelonCoroutines.Start(QuitLater());
                return true;
            };
        }

        private static IEnumerator QuitLater()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Gotowość sceny: linia gry "[SceneLoader] ... Scene loading done" (jak BlastCoreOS),
        //  bo OnSceneWasLoaded i TimeManager pojawiają się jeszcze na ekranie ładowania.
        // ═════════════════════════════════════════════════════════════════════════
        private static volatile bool _loadDone;
        private static float _loadDoneAt = -1f;
        private static volatile bool _loadDonePending;   // ustawiane z wątku logu, przepisywane w Tick
        private static bool _logHooked;

        internal static void HookSceneLoad()
        {
            if (_logHooked) return;
            _logHooked = true;
            Application.add_logMessageReceivedThreaded(new Action<string, string, LogType>((cond, st, type) =>
            {
                if (cond == null || cond.IndexOf("Scene loading done", StringComparison.Ordinal) < 0 || cond.IndexOf("SceneLoader", StringComparison.Ordinal) < 0) return;
                _loadDonePending = true;
            }));
        }

        /// <summary>Z ConsolePlugin.OnSceneWasLoaded: nowa scena w trakcie ładowania.</summary>
        internal static void OnSceneLoadStarted() { _loadDone = false; _loadDonePending = false; _tm = null; }

        /// <summary>Co klatkę z PumpAgentBridge (główny wątek).</summary>
        internal static void Tick()
        {
            if (_loadDonePending) { _loadDonePending = false; _loadDone = true; _loadDoneAt = Time.realtimeSinceStartup; }
        }

        internal static bool IsLoading()
        {
            try
            {
                var sl = Il2CppCMS.Scenes.Loader.SceneLoader.Instance;
                if (sl == null) return false;
                if (sl.IsLoadingScene) return true;
                var ui = sl.SceneLoaderUI;
                return ui != null && ui.gameObject.activeInHierarchy;
            }
            catch { return false; }
        }

        /// <summary>W grze, scena dokończona ("Scene loading done") i brak ekranu ładowania.</summary>
        internal static bool IsReady() => _loadDone && Tm() != null && !IsLoading();

        /// <summary>Jest rozgrywka (TimeManager) i nie trwa ładowanie sceny.</summary>
        internal static bool IsInGame() => Tm() != null && !IsLoading();

        internal static float ReadyForS() => IsReady() && _loadDoneAt >= 0 ? Time.realtimeSinceStartup - _loadDoneAt : -1f;

        // ═════════════════════════════════════════════════════════════════════════
        //  /load: z ekranu tytułowego albo menu wczytuje profil (slot jak w menu Singleplayer, od 0)
        // ═════════════════════════════════════════════════════════════════════════
        private static void Load(AgentBridge.Job job, Host host)
        {
            int slot = job.QInt("slot", -1);
            string name = job.Q("name");
            if (slot < 0 && string.IsNullOrEmpty(name)) { job.Fail("Give slot=N (0 = first profile in Singleplayer) or name=<profile>."); return; }
            if (Tm() != null) { job.Fail("Already in game. Load works from the title screen or the main menu (quit and restart first)."); return; }

            int step = 0;
            float until = 0f;
            string picked = null;
            var log = new List<string>();
            Action<string> note = s => { log.Add(s); host.Log("[AGENT] load: " + s); };

            job.Poll = () =>
            {
                float now = Time.realtimeSinceStartup;
                if (now < until) return false;
                switch (step)
                {
                    case 0: // ekran tytułowy albo menu
                        {
                            var mm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.MainMenu.MainMenuManager>();
                            if (mm != null) { step = 2; until = now + 1f; note("main menu found"); return false; }
                            var lr = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.Other.LoadResources>();
                            if (lr != null && lr.canCheckForInput && !lr.changeLevelInProgress)
                            {
                                lr.StartCoroutine(lr.LoadScene());
                                note("title screen: continue to menu");
                                step = 1;
                            }
                            return false;
                        }
                    case 1: // czekaj na menu
                        if (UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.MainMenu.MainMenuManager>() != null) { step = 2; until = now + 1.5f; note("main menu loaded"); }
                        return false;
                    case 2:
                        UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.MainMenu.MainMenuManager>().OpenPlaySection(true);
                        note("Singleplayer opened");
                        step = 3; until = now + 0.7f;
                        return false;
                    case 3:
                        {
                            var ps = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.MainMenu.Sections.PlaySection>();
                            if (ps == null) { job.Fail("Singleplayer section not found."); return true; }
                            var buttons = ps.buttons;
                            int idx = slot;
                            if (!string.IsNullOrEmpty(name))
                            {
                                idx = -1;
                                var names = new List<string>();
                                for (int i = 0; i < buttons.Length; i++)
                                {
                                    string t = ButtonLabel(buttons[i]);
                                    names.Add(t);
                                    if (idx < 0 && t != null && t.Trim().Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)) idx = i;
                                }
                                if (idx < 0) { job.Fail($"Profile '{name}' not found. Menu labels: {string.Join(", ", names)}. Use slot=N."); return true; }
                            }
                            if (idx >= buttons.Length) { job.Fail($"slot={idx} out of range ({buttons.Length} buttons)."); return true; }
                            picked = ButtonLabel(buttons[idx]);
                            ps.ContinueButtonAction(buttons[idx], (byte)idx);
                            note($"profile slot {idx} selected" + (picked != null ? $" ({picked})" : ""));
                            step = 4; until = now + 0.7f;
                            return false;
                        }
                    case 4:
                        UnityEngine.Object.FindObjectOfType<Il2CppCMS.Scenes.MainMenu.Sections.PlaySection>().ContinueGame();
                        note("continue");
                        step = 5;
                        return false;
                    case 5: // czekaj na gotową scenę gry
                        if (!IsReady()) return false;
                        job.Field("loaded", "true");
                        job.Field("slot", (slot >= 0 ? slot : -1).ToString());
                        if (picked != null) job.Field("profile", AgentBridge.JsonStr(picked));
                        job.Field("scene", AgentBridge.JsonStr(SceneManager.GetActiveScene().name));
                        return true;
                }
                return true;
            };
        }

        /// <summary>Napis na przycisku profilu (TMP przez refleksję; bez referencji do TextMeshPro).</summary>
        private static string ButtonLabel(Component button)
        {
            try
            {
                foreach (var c in button.GetComponentsInChildren<Component>(true))
                {
                    if (c == null) continue;
                    string tn = c.GetIl2CppType().Name;
                    if (tn != "TextMeshProUGUI" && tn != "TMP_Text" && tn != "Text") continue;
                    var go = c.gameObject;
                    if (!go.activeInHierarchy) continue;
                    string text = ReadTmpText(c, tn == "Text" ? "UnityEngine.UI.Text" : "Il2CppTMPro.TMP_Text");
                    if (!string.IsNullOrWhiteSpace(text) && text.IndexOf("TYPE YOUR NAME", StringComparison.OrdinalIgnoreCase) < 0) return text.Replace("\u200B", "").Replace("\u200b", "").Trim();
                }
            }
            catch { }
            return null;
        }

        private static string ReadTmpText(Component c, string typeName)
        {
            try
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName)).FirstOrDefault(x => x != null);
                if (t == null) return null;
                var ctor = t.GetConstructor(new[] { typeof(IntPtr) });
                var obj = ctor.Invoke(new object[] { c.Pointer });
                return t.GetProperty("text")?.GetValue(obj) as string;
            }
            catch { return null; }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /cam: zapis i przywrócenie ujęcia gracza (pozycja + pochylenie i obrót kamery)
        //  Plik Mods/CMS2026SimpleConsole/agent_cams.txt: name|scene|x|y|z|pitch|yaw
        //  Przywrócenie przez PlayerMovement.QueueTeleport(pos, Euler(pitch, yaw, 0)): ustawia też
        //  pochylenie (SimpleKCC.SetLookRotation poza symulacją Fusion jest nadpisywane; sprawdzone).
        // ═════════════════════════════════════════════════════════════════════════
        private static string CamFile => Path.Combine(ConsolePlugin.ModDir ?? ".", "CMS2026SimpleConsole", "agent_cams.txt");

        private struct CamShot { public string Scene; public Vector3 Pos; public float Pitch, Yaw; }

        private static Dictionary<string, CamShot> LoadCams()
        {
            var d = new Dictionary<string, CamShot>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(CamFile)) return d;
                foreach (var line in File.ReadAllLines(CamFile))
                {
                    var p = line.Split('|');
                    if (p.Length != 7) continue;
                    float f(int i) => float.Parse(p[i], Inv);
                    d[p[0]] = new CamShot { Scene = p[1], Pos = new Vector3(f(2), f(3), f(4)), Pitch = f(5), Yaw = f(6) };
                }
            }
            catch { }
            return d;
        }

        private static void SaveCams(Dictionary<string, CamShot> d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CamFile));
            File.WriteAllLines(CamFile, d.Select(kv => string.Join("|", kv.Key, kv.Value.Scene,
                kv.Value.Pos.x.ToString("R", Inv), kv.Value.Pos.y.ToString("R", Inv), kv.Value.Pos.z.ToString("R", Inv),
                kv.Value.Pitch.ToString("R", Inv), kv.Value.Yaw.ToString("R", Inv))));
        }

        private static string CamJson(string name, CamShot c) =>
            $"{{\"name\":{AgentBridge.JsonStr(name)},\"scene\":{AgentBridge.JsonStr(c.Scene)},\"pos\":{AgentRepl.ToJson(c.Pos, 0)},\"pitch\":{AgentRepl.ToJson(c.Pitch, 0)},\"yaw\":{AgentRepl.ToJson(c.Yaw, 0)}}}";

        private static void Cam(AgentBridge.Job job)
        {
            string action = (job.Q("action") ?? "list").ToLowerInvariant();
            string name = job.Q("name");
            var cams = LoadCams();

            if (action == "list")
            {
                job.Field("cams", "[" + string.Join(",", cams.Select(kv => CamJson(kv.Key, kv.Value))) + "]");
                return;
            }
            if (string.IsNullOrWhiteSpace(name)) { job.Fail("Missing name=."); return; }
            name = name.Trim().Replace('|', '_');

            if (action == "delete")
            {
                if (!cams.Remove(name)) { job.Fail($"Camera shot '{name}' not found."); return; }
                SaveCams(cams);
                return;
            }

            var pm = UnityEngine.Object.FindObjectOfType<Il2CppCMS.Player.Controller.PlayerMovement>();
            if (pm == null) { job.Fail("Player not found (not in game?)."); return; }
            var kcc = pm.CharacterController;
            string scene = SceneManager.GetActiveScene().name;

            if (action == "save")
            {
                var look = kcc.GetLookRotation(true, true);
                var shot = new CamShot { Scene = scene, Pos = kcc.Position, Pitch = look.x, Yaw = look.y };
                cams[name] = shot;
                SaveCams(cams);
                job.Field("cam", CamJson(name, shot));
                return;
            }

            if (action == "restore")
            {
                if (!cams.TryGetValue(name, out var c)) { job.Fail($"Camera shot '{name}' not found. Saved: {string.Join(", ", cams.Keys)}"); return; }
                if (!string.Equals(c.Scene, scene, StringComparison.OrdinalIgnoreCase)) job.Field("warning", AgentBridge.JsonStr($"Saved in scene '{c.Scene}', now in '{scene}'."));
                pm.QueueTeleport(c.Pos, Quaternion.Euler(c.Pitch, c.Yaw, 0f));
                int frames = 0, settle = Math.Clamp(job.QInt("frames", 3), 0, 120);
                job.Poll = () =>
                {
                    frames++;
                    if (pm == null) { job.Fail("Player disappeared."); return true; }
                    if (pm.AwaitingTeleport && frames < 120) return false;
                    if (settle-- > 0) return false;   // kilka klatek na kamerę (Cinemachine)
                    var look = kcc.GetLookRotation(true, true);
                    job.Field("cam", CamJson(name, c));
                    job.Field("now", $"{{\"pos\":{AgentRepl.ToJson(kcc.Position, 0)},\"pitch\":{AgentRepl.ToJson(look.x, 0)},\"yaw\":{AgentRepl.ToJson(look.y, 0)}}}");
                    return true;
                };
                return;
            }
            job.Fail("action must be save, restore, list or delete.");
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  UGUI (menu gry, HUD, okna gry): teksty i klik przez EventSystem jak gracz
        // ═════════════════════════════════════════════════════════════════════════
        private sealed class UguiText { public GameObject Go; public string Text; public Rect Screen; public string Path; }

        private static List<UguiText> UguiTexts()
        {
            var list = new List<UguiText>();
            void Add(Component c, string text, Canvas canvas)
            {
                if (c == null || string.IsNullOrWhiteSpace(text) || canvas == null || !canvas.isActiveAndEnabled) return;
                var rt = c.transform.TryCast<RectTransform>();
                if (rt == null) return;
                var r = ScreenRect(rt, canvas);
                if (r.width <= 0 || r.height <= 0) return;
                list.Add(new UguiText { Go = c.gameObject, Text = text.Replace("​", "").Trim(), Screen = r, Path = HierPath(c.transform) });
            }
            foreach (var t in UnityEngine.Object.FindObjectsOfType<Il2CppTMPro.TMP_Text>())
                if (t != null && t.isActiveAndEnabled) Add(t, t.text, t.canvas);
            foreach (var t in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Text>())
                if (t != null && t.isActiveAndEnabled) Add(t, t.text, t.canvas);
            return list;
        }

        /// <summary>Prostokąt w pikselach ekranu, początek w lewym górnym rogu (jak /screenshot).</summary>
        private static Rect ScreenRect(RectTransform rt, Canvas canvas)
        {
            var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            rt.GetWorldCorners(corners);
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            float x0 = Math.Min(a.x, b.x), x1 = Math.Max(a.x, b.x), y0 = Math.Min(a.y, b.y), y1 = Math.Max(a.y, b.y);
            return new Rect(x0, Screen.height - y1, x1 - x0, y1 - y0);
        }

        private static string HierPath(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 6; i++, t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static bool UguiMatches(UguiText u, AgentBridge.Job job)
        {
            string text = job.Q("text"), name = job.Q("name");
            if (text != null && (job.QBool("contains", false) ? u.Text.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 : !u.Text.Equals(text, StringComparison.OrdinalIgnoreCase))) return false;
            if (name != null && u.Path.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private static string UguiJson(UguiText u) =>
            $"{{\"text\":{AgentBridge.JsonStr(u.Text.Length > 200 ? u.Text.Substring(0, 200) + "..." : u.Text)},\"path\":{AgentBridge.JsonStr(u.Path)},\"rect\":{RectJson(u.Screen)}}}";

        private static void UguiFind(AgentBridge.Job job)
        {
            var all = UguiTexts().Where(u => UguiMatches(u, job)).ToList();
            int max = Math.Clamp(job.QInt("max", 100), 1, 1000);
            job.Field("matches", "[" + string.Join(",", all.Take(max).Select(UguiJson)) + "]");
            job.Field("count", all.Count.ToString());
        }

        private static void UguiClick(AgentBridge.Job job)
        {
            Vector2 screenTopLeft;
            UguiText target = null;
            if (job.Query.ContainsKey("x") && job.Query.ContainsKey("y"))
                screenTopLeft = new Vector2(job.QFloat("x", 0), job.QFloat("y", 0));
            else
            {
                if (job.Q("text") == null && job.Q("name") == null) { job.Fail("Give text=, name= (part of the object path) or x= y= (screen pixels from the top left)."); return; }
                var matches = UguiTexts().Where(u => UguiMatches(u, job)).ToList();
                int nth = job.QInt("nth", 0);
                if (matches.Count == 0) { job.Fail("No visible UGUI text matches. Try /ugui/find with contains=1."); return; }
                if (nth >= matches.Count) { job.Fail($"nth={nth} out of range ({matches.Count} matches)."); return; }
                target = matches[nth];
                screenTopLeft = target.Screen.center;
                job.Field("element", UguiJson(target));
            }

            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) { job.Fail("No EventSystem in the scene."); return; }
            var pos = new Vector2(screenTopLeft.x, Screen.height - screenTopLeft.y);   // UGUI liczy od dołu
            string btn = (job.Q("button") ?? "left").ToLowerInvariant();
            var ped = new UnityEngine.EventSystems.PointerEventData(es)
            {
                position = pos,
                button = btn == "right" ? UnityEngine.EventSystems.PointerEventData.InputButton.Right : btn == "middle" ? UnityEngine.EventSystems.PointerEventData.InputButton.Middle : UnityEngine.EventSystems.PointerEventData.InputButton.Left,
                clickCount = job.QBool("double", false) ? 2 : 1
            };
            var results = new Il2CppSystem.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(ped, results);
            var hits = new List<string>();
            for (int i = 0; i < results.Count && i < 6; i++) hits.Add(HierPath(results[i].gameObject.transform));
            job.Field("at", $"[{Math.Round(screenTopLeft.x, 1).ToString(Inv)},{Math.Round(screenTopLeft.y, 1).ToString(Inv)}]");
            job.Field("hits", ArrayJson(hits));
            if (results.Count == 0) { job.Fail("Nothing under that point (no UGUI raycast hit)."); return; }

            var hit = results[0];
            var go = hit.gameObject;
            if (target != null && !target.Go.transform.IsChildOf(go.transform) && !go.transform.IsChildOf(target.Go.transform) && !SameClickable(go, target.Go))
                job.Field("warning", AgentBridge.JsonStr("The top object under the text is " + HierPath(go.transform) + " (the text may be covered)."));

            ped.pointerPressRaycast = hit;
            ped.pointerCurrentRaycast = hit;
            var down = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(go, ped, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            ped.pointerPress = down ?? go;
            ped.rawPointerPress = go;
            var up = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(go, ped, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            var click = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(go, ped, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            job.Field("clicked", AgentBridge.JsonStr(click != null ? HierPath(click.transform) : null));
            if (click == null && down == null) job.Fail("The object under the point does not react to clicks: " + HierPath(go.transform));
            WaitFramesThenDone(job, job.QInt("frames", 2));
        }

        /// <summary>Tekst i trafiony obiekt należą do tego samego przycisku (wspólny przodek z handlerem kliku).</summary>
        private static bool SameClickable(GameObject a, GameObject b)
        {
            var ha = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(a);
            var hb = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(b);
            return ha != null && hb != null && ha.GetInstanceID() == hb.GetInstanceID();
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  /status: dodatkowe pola (sesja, mody z datami DLL, grafika)
        // ═════════════════════════════════════════════════════════════════════════
        public static void AppendStatusExtras(StringBuilder sb)
        {
            bool ready = IsReady();
            sb.Append(",\"ready\":").Append(ready ? "true" : "false");
            sb.Append(",\"loading\":").Append(IsLoading() ? "true" : "false");
            if (ready) sb.Append(",\"readyForS\":").Append(((int)ReadyForS()).ToString(Inv));
            sb.Append(",\"bridge\":").Append(AgentBridge.ProtocolVersion);
            sb.Append(",\"endpoints\":"); AgentBridge.AppendArray(sb, AgentBridge.Endpoints);
            sb.Append(",\"sessionId\":").Append(AgentBridge.JsonStr(SessionId));
            sb.Append(",\"gameStartedUtc\":").Append(AgentBridge.JsonStr(ProcessStartUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv)));
            sb.Append(",\"uptimeS\":").Append(((int)Time.realtimeSinceStartup).ToString(Inv));

            sb.Append(",\"melons\":[");
            bool first = true;
            try
            {
                foreach (var m in MelonLoader.MelonBase.RegisteredMelons)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"name\":").Append(AgentBridge.JsonStr(m.Info?.Name));
                    sb.Append(",\"version\":").Append(AgentBridge.JsonStr(m.Info?.Version));
                    string loc = null;
                    try { loc = m.MelonAssembly?.Location; } catch { }
                    if (!string.IsNullOrEmpty(loc) && File.Exists(loc))
                    {
                        var mt = File.GetLastWriteTimeUtc(loc);
                        sb.Append(",\"dll\":").Append(AgentBridge.JsonStr(Path.GetFileName(loc)));
                        sb.Append(",\"dllModifiedUtc\":").Append(AgentBridge.JsonStr(mt.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv)));
                        sb.Append(",\"rebuiltSinceStart\":").Append(mt > ProcessStartUtc ? "true" : "false");
                    }
                    sb.Append('}');
                }
            }
            catch { }
            sb.Append(']');

            sb.Append(",\"graphics\":{");
            try
            {
                int q = QualitySettings.GetQualityLevel();
                var names = QualitySettings.names;
                sb.Append("\"quality\":").Append(AgentBridge.JsonStr(q >= 0 && q < names.Length ? names[q] : q.ToString(Inv)));
                sb.Append(",\"resolution\":").Append($"[{Screen.width},{Screen.height}]");
                sb.Append(",\"fullScreenMode\":").Append(AgentBridge.JsonStr(Screen.fullScreenMode.ToString()));
                sb.Append(",\"vSync\":").Append(QualitySettings.vSyncCount);
                sb.Append(",\"targetFps\":").Append(Application.targetFrameRate);
                sb.Append(",\"msaa\":").Append(QualitySettings.antiAliasing);
                var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                sb.Append(",\"pipeline\":").Append(AgentBridge.JsonStr(rp != null ? rp.name : "built-in"));
                sb.Append(",\"fps\":").Append(Time.unscaledDeltaTime > 0 ? Math.Round(1f / Time.unscaledDeltaTime).ToString(Inv) : "0");
            }
            catch { }
            sb.Append('}');
        }

        private static string ArrayJson(IEnumerable<string> items)
        {
            var sb = new StringBuilder();
            AgentBridge.AppendArray(sb, items);
            return sb.ToString();
        }
    }
}
