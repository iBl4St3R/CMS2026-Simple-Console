using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Agent Bridge: /ui/scroll (WheelEvent przez panel, jak kółko myszy gracza; to=1 przewija, aż element będzie widoczny)
    /// i pole "clipped" w /ui/find. Opis: Docs/Design/agentBridge.md.
    /// </summary>
    internal static partial class AgentTools
    {
        private const int ScrollSettleFrames = 3;     // klatki na przeliczenie układu po zdarzeniu
        private const float ScrollEps = 0.75f;        // px: mniejszy ruch to brak ruchu

        private static void UiScroll(AgentBridge.Job job)
        {
            bool byElement = HasElementQuery(job);
            bool byPoint = job.Query.ContainsKey("x") && job.Query.ContainsKey("y");
            if (!byElement && !byPoint) { job.Fail("Give an element (name= text= class= path=) or a point (x= y= in panel units, optional panel=)."); return; }

            UiRef r = null;
            if (byElement)
            {
                r = ResolveOne(job, out string why);
                if (r == null) { job.Fail(why); return; }
                if (!IsShown(r.Element)) { job.Field("element", NodeJson(r, 0, 0, false)); job.Fail("Element is not visible (hidden, not just out of view)."); return; }
            }
            if (job.QBool("to", false))
            {
                if (r == null) { job.Fail("scroll to needs an element (name= text= class= path=)."); return; }
                ScrollTo(job, r);
                return;
            }

            Vector2 pos;
            IPanel panel;
            if (byPoint)
            {
                pos = new Vector2(job.QFloat("x", 0), job.QFloat("y", 0));
                panel = r != null ? r.Element.panel : PanelAt(job.Q("panel"), pos);
                if (panel == null) { job.Fail("No UI Toolkit panel under this point."); return; }
            }
            else
            {
                panel = r.Element.panel;
                var view = Intersect(r.Element.worldBound, ViewRect(r.Element));
                if (view.width <= 0 || view.height <= 0) ScrollGap(r.Element, out view);   // poza widokiem: kółko nad obszarem, w którym leży
                pos = view.center;
            }

            int steps = Math.Clamp(job.QInt("steps", 1), 1, 300);
            var delta = new Vector2(job.QFloat("dx", 0f), job.QFloat("dy", job.Query.ContainsKey("dx") ? 0f : 3f));
            var hit = PickAt(panel, pos);
            job.Field("at", PointJson(pos));
            job.Field("hit", HitJson(hit));
            var track = new ScrollTrack(hit ?? r?.Element);
            int sent = 0, settle = ScrollSettleFrames;
            job.Poll = () =>
            {
                if (sent < steps) { SendWheel(panel, pos, delta); sent++; return false; }
                if (settle-- > 0) return false;
                var m = track.Moved();
                job.Field("moved", Num(m.y));
                if (Mathf.Abs(m.x) > ScrollEps) job.Field("movedX", Num(m.x));
                if (r != null) job.Field("element", NodeJson(r, 0, 0, IsShown(r.Element), true));
                if (Mathf.Abs(m.x) <= ScrollEps && Mathf.Abs(m.y) <= ScrollEps) job.Field("note", AgentBridge.JsonStr("Nothing moved: end of the content, or nothing here listens to the wheel."));
                return true;
            };
        }

        /// <summary>Kręci kółkiem nad widokiem, w którym leży element; krok dobiera ze zmierzonych pikseli na jednostkę kółka.</summary>
        private static void ScrollTo(AgentBridge.Job job, UiRef r)
        {
            var el = r.Element;
            var panel = el.panel;
            int maxSteps = Math.Clamp(job.QInt("steps", 80), 1, 300);
            int sent = 0, still = 0, settle = 0;
            float total = 0f, pxPerUnit = 0f, lastDelta = 0f, lastY = 0f;
            bool hitReported = false;
            var limit = Stopwatch.StartNew();

            Func<string, bool> finish = error =>
            {
                bool visible = ScrollGap(el, out _) == 0f;
                job.Field("visible", visible ? "true" : "false");
                job.Field("moved", Num(total));
                job.Field("steps", sent.ToString());
                job.Field("element", NodeJson(r, 0, 0, IsShown(el), true));
                if (!visible && error != null) job.Fail(error);
                return true;
            };

            job.Poll = () =>
            {
                if (settle > 0 && --settle > 0) return false;
                if (el.panel == null) { job.Field("moved", Num(total)); job.Fail("The element was removed while scrolling (the window rebuilds its content). Find it again."); return true; }

                float y = el.worldBound.y;
                if (sent > 0)
                {
                    float moved = lastY - y;   // dodatnie = treść zjechała w dół strony
                    total += moved;
                    if (Mathf.Abs(moved) <= ScrollEps) still++;
                    else { still = 0; if (moved * lastDelta > 0f) pxPerUnit = moved / lastDelta; }
                }
                float gap = ScrollGap(el, out var view);
                if (gap == 0f) return finish(null);
                if (still >= 2) return finish(Mathf.Abs(total) <= ScrollEps ? "Nothing moved: nothing here listens to the wheel." : "End of the content reached, the element is still not fully in view.");
                if (sent >= maxSteps || limit.Elapsed.TotalSeconds > 25) return finish("Step limit reached, the element is still not in view.");

                // Pierwszy krok mały (pomiar), potem tyle, ile brakuje; bez zmierzonego ruchu jak zwykły obrót kółka
                float d = pxPerUnit > 0f ? gap / pxPerUnit : Mathf.Sign(gap);
                d = Mathf.Sign(d) * Mathf.Clamp(Mathf.Abs(d), 0.05f, 200f);
                if (still > 0) d = Mathf.Sign(d) * Mathf.Max(Mathf.Abs(d), 3f);   // lista o skoku całego wiersza może zignorować ułamek
                if (!hitReported) { hitReported = true; job.Field("at", PointJson(view.center)); job.Field("hit", HitJson(PickAt(panel, view.center))); }
                SendWheel(panel, view.center, new Vector2(0f, d));
                sent++; lastDelta = d; lastY = y; settle = ScrollSettleFrames;
                return false;
            };
        }

        /// <summary>Ile pikseli treść ma się przesunąć, żeby element był w widoku (dodatnie = przewiń w dół, 0 = widoczny w pionie); view = widoczna część obszaru przewijania.</summary>
        private static float ScrollGap(VisualElement el, out Rect view)
        {
            view = ViewRect(el);
            var wb = el.worldBound;
            if (wb.height <= view.height + 1f && wb.yMin >= view.yMin - 1f && wb.yMax <= view.yMax + 1f) return 0f;

            // Widok = najbliższy przycinający przodek, z którego element wystaje (karta z overflow:hidden w środku strony nim nie jest)
            for (var p = el.hierarchy.parent; p != null; p = p.hierarchy.parent)
            {
                if (!p.ShouldClip()) continue;
                var pb = p.worldBound;
                if (wb.yMin >= pb.yMin - 1f && wb.yMax <= pb.yMax + 1f) continue;
                view = Intersect(pb, ViewRect(p));
                break;
            }
            float gap;
            if (wb.height > view.height + 1f) gap = wb.yMin - view.yMin;   // wyższy niż widok: górna krawędź do góry
            else if (wb.yMin < view.yMin) gap = wb.yMin - view.yMin;
            else gap = wb.yMax - view.yMax;
            return Mathf.Abs(gap) <= 1.5f ? 0f : gap;
        }

        /// <summary>Widoczny obszar dla elementu: część wspólna wszystkich przycinających przodków i panelu.</summary>
        private static Rect ViewRect(VisualElement el)
        {
            var view = el.panel.visualTree.worldBound;
            for (var p = el.hierarchy.parent; p != null; p = p.hierarchy.parent)
                if (p.ShouldClip()) view = Intersect(view, p.worldBound);
            return view;
        }

        private static Rect Intersect(Rect a, Rect b)
        {
            float x0 = Mathf.Max(a.xMin, b.xMin), y0 = Mathf.Max(a.yMin, b.yMin);
            return new Rect(x0, y0, Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - x0), Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - y0));
        }

        /// <summary>"full" = cały poza widokiem, "partial" = częściowo, null = cały widoczny.</summary>
        private static string Clipped(VisualElement el)
        {
            try
            {
                var wb = el.worldBound;
                var v = Intersect(wb, ViewRect(el));
                if (v.width <= 0.5f || v.height <= 0.5f) return "full";
                return v.width < wb.width - 1.5f || v.height < wb.height - 1.5f ? "partial" : null;
            }
            catch { return null; }
        }

        private static void SendWheel(IPanel panel, Vector2 pos, Vector2 delta)
        {
            var e = WheelEvent.GetPooled(new Vector3(delta.x, delta.y, 0f), new Vector3(pos.x, pos.y, 0f), EventModifiers.None);
            panel.visualTree.SendEvent(e);
            e.Dispose();
        }

        private static VisualElement PickAt(IPanel panel, Vector2 pos)
        {
            try { return panel.TryCast<BaseVisualElementPanel>()?.Pick(pos); } catch { return null; }
        }

        /// <summary>Panel pod punktem: najwyższy sortingOrder, w którym coś jest pod tym punktem.</summary>
        private static IPanel PanelAt(string name, Vector2 pos)
        {
            foreach (var (id, doc) in Panels().OrderByDescending(p => p.doc.panelSettings != null ? p.doc.panelSettings.sortingOrder : 0f))
            {
                if (name != null && !id.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                var panel = doc.rootVisualElement?.panel;
                if (panel != null && PickAt(panel, pos) != null) return panel;
            }
            return null;
        }

        private static string HitJson(VisualElement hit)
        {
            if (hit == null) return "null";
            string path = PathOf(hit);
            return "{\"type\":" + AgentBridge.JsonStr(TypeName(hit)) + (string.IsNullOrEmpty(hit.name) ? "" : ",\"name\":" + AgentBridge.JsonStr(hit.name)) + (path != null ? ",\"path\":" + AgentBridge.JsonStr(path) : "") + "}";
        }

        /// <summary>Ścieżka jak w /ui/find; null, gdy element leży poza drzewem treści (np. suwak w ScrollView).</summary>
        private static string PathOf(VisualElement el)
        {
            try
            {
                var roots = Panels();
                var idx = new List<string>();
                for (var e = el; e != null; e = e.parent)
                {
                    foreach (var (id, doc) in roots)
                        if (doc.rootVisualElement != null && doc.rootVisualElement.Pointer == e.Pointer) { idx.Add(id); idx.Reverse(); return string.Join("/", idx); }
                    int i = e.parent != null ? e.parent.IndexOf(e) : -1;
                    if (i < 0) return null;
                    idx.Add(i.ToString());
                }
            }
            catch { }
            return null;
        }

        private static string Num(float v) => Math.Round(v, 1).ToString(Inv);

        private static string PointJson(Vector2 p) => "[" + Num(p.x) + "," + Num(p.y) + "]";

        /// <summary>
        /// Pomiar przesunięcia treści: pozycje trafionego elementu, jego przodków i ich najbliższych dzieci przed i po.
        /// Treść rusza się przeciwnie do suwaka i więcej niż on, dlatego liczy się największe przesunięcie.
        /// </summary>
        private sealed class ScrollTrack
        {
            private readonly List<(VisualElement el, Vector2 pos)> _before = new List<(VisualElement, Vector2)>();

            public ScrollTrack(VisualElement hit)
            {
                if (hit == null) return;
                Add(hit, 3);
                for (var p = hit.hierarchy.parent; p != null; p = p.hierarchy.parent) Add(p, 1);
            }

            private void Add(VisualElement el, int depth)
            {
                if (_before.Count >= 600) return;
                var wb = el.worldBound;
                if (!float.IsNaN(wb.x) && !float.IsNaN(wb.y)) _before.Add((el, wb.position));
                if (depth <= 0) return;
                for (int i = 0; i < el.hierarchy.childCount; i++) Add(el.hierarchy.ElementAt(i), depth - 1);
            }

            /// <summary>Przewinięcie w pikselach panelu; dodatnie = w dół (w prawo).</summary>
            public Vector2 Moved()
            {
                var best = Vector2.zero;
                foreach (var (el, pos) in _before)
                {
                    if (el.panel == null) continue;
                    var d = pos - el.worldBound.position;
                    if (!float.IsNaN(d.x) && Mathf.Abs(d.x) > Mathf.Abs(best.x)) best.x = d.x;
                    if (!float.IsNaN(d.y) && Mathf.Abs(d.y) > Mathf.Abs(best.y)) best.y = d.y;
                }
                return best;
            }
        }
    }
}
