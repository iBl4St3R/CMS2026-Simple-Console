using System.Collections.Generic;
using UnityEngine;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Składanie kół do lotu (jak w Powrocie do przyszłości 2), 2026-12-12, prośby użytkownika: felga i tarcza z zaciskiem obracają się o 90° wokół osi przód-tył,
    /// zewnętrzną stroną w dół, 0,08 m w górę i 0,15 m do środka. Jedna instancja na auto (rejestr po transformie), więc przylot (summondelorian),
    /// autopilot wylotu i tryb lotu (FlyCar) dzielą stan i się nie kłócą.
    /// Dwa układy hierarchii (sprawdzone w grze):
    /// fizyczne auto w jeździe: Car (Owner 1)/Model/Wheels/FL/&lt;felga&gt; (gra kręci i skręca FL) + Model/Body/FLCaliper (tarcza, zacisk);
    /// auto na parkingu (korzeń car_&lt;id&gt;): FLSusp/rim_* + w tym samym FLSusp tarczaWentylowana_*, zaciskHamulcowy_*, jarzmoZacisku*, klockiHamulcowe_*, pokrywaBeben_*, szczeki_*.
    /// Na czas składania części przechodzą pod własny punkt obrotu "__Fold&lt;FL..RR&gt;" (dziecko auta, bez kręcenia), po rozłożeniu wracają na swoje miejsca.
    /// </summary>
    internal sealed class WheelFold
    {
        private const float Tuck = 0.15f, Lift = 0.08f;
        private static readonly string[] Names = { "FL", "FR", "RL", "RR" };
        private static readonly string[] BrakePrefixes = { "tarcza", "zacisk", "jarzmo", "klocki", "pokrywaBeben", "szczeki" };
        private static readonly Dictionary<int, WheelFold> Registry = new Dictionary<int, WheelFold>();

        private sealed class Part { public Transform T, Parent; public Vector3 Pos; public Quaternion Rot; }
        private sealed class Wheel { public Transform Pivot, Anchor; public Vector3 LocalBase; public float Side; public readonly List<Part> Parts = new List<Part>(); }

        private readonly Transform _car;
        private readonly List<Wheel> _wheels = new List<Wheel>();

        /// <summary>Aktualne złożenie 0..1 (0 = koła do jazdy, części na swoich miejscach).</summary>
        public float K { get; private set; }

        private WheelFold(Transform car) { _car = car; }

        /// <summary>Składanie dla auta (fizyczne auto albo korzeń car_&lt;id&gt;); ta sama instancja dla tego samego transformu.</summary>
        public static WheelFold For(Transform car)
        {
            if (car == null) return null;
            int id = car.GetInstanceID();
            if (!Registry.TryGetValue(id, out var wf) || wf._car == null) { wf = new WheelFold(car); Registry[id] = wf; }
            return wf;
        }

        /// <summary>Ustawia złożenie 0..1 (SmoothStep wewnątrz). 0 oddaje części na miejsca.</summary>
        public void Set(float k)
        {
            K = Mathf.Clamp01(k);
            if (_car == null) return;
            if (K <= 0f) { Detach(); return; }
            if (_wheels.Count == 0 && !Attach()) return;
            float s = Mathf.SmoothStep(0f, 1f, K);
            foreach (var w in _wheels)
            {
                if (w.Pivot == null) continue;
                Vector3 b = w.Anchor != null ? _car.InverseTransformPoint(w.Anchor.position) : w.LocalBase;   // fizyczne auto: koło idzie za zawieszeniem
                w.Pivot.localPosition = b + new Vector3(Tuck * w.Side, Lift, 0f) * s;                         // w górę i do środka (lewe +x, prawe −x)
                w.Pivot.localRotation = Quaternion.Euler(0f, 0f, 90f * s * w.Side);                            // lewe: zewnętrzna strona (−x) w dół, prawe (+x) w dół
            }
        }

        /// <summary>Zwraca części na miejsca od razu (koniec trybu, błąd).</summary>
        public void Detach()
        {
            foreach (var w in _wheels)
            {
                foreach (var p in w.Parts)
                    if (p.T != null && p.Parent != null) { p.T.SetParent(p.Parent, false); p.T.localPosition = p.Pos; p.T.localRotation = p.Rot; }
                if (w.Pivot != null) Object.Destroy(w.Pivot.gameObject);
            }
            _wheels.Clear();
            K = 0f;
        }

        private bool Attach()
        {
            var ws = _car.Find("Model/Wheels");
            var body = _car.Find("Model/Body");
            foreach (var name in Names)
            {
                var w = new Wheel { Side = name.EndsWith("L") ? 1f : -1f };
                Transform rim = null; Transform anchor = null; var brakes = new List<Transform>();
                if (ws != null)
                {
                    var wt = ws.Find(name); if (wt == null || wt.childCount == 0) continue;
                    rim = wt.GetChild(0); anchor = wt;
                    var cal = body != null ? body.Find(name + "Caliper") : null; if (cal != null) brakes.Add(cal);
                }
                else
                {
                    var susp = FindDeep(_car, name + "Susp"); if (susp == null) continue;
                    for (int i = 0; i < susp.childCount; i++)
                    {
                        var c = susp.GetChild(i);
                        if (rim == null && c.name.StartsWith("rim_") && !c.name.EndsWith("_mounts")) { rim = c; continue; }
                        foreach (var bp in BrakePrefixes) if (c.name.StartsWith(bp)) { brakes.Add(c); break; }
                    }
                    if (rim == null) continue;
                }
                w.Anchor = anchor;
                w.LocalBase = _car.InverseTransformPoint(rim.position);
                w.Pivot = new GameObject("__Fold" + name).transform;
                w.Pivot.SetParent(_car, false); w.Pivot.localPosition = w.LocalBase; w.Pivot.localRotation = Quaternion.identity;
                brakes.Insert(0, rim);
                foreach (var t in brakes)
                {
                    w.Parts.Add(new Part { T = t, Parent = t.parent, Pos = t.localPosition, Rot = t.localRotation });
                    t.SetParent(w.Pivot, true);
                }
                _wheels.Add(w);
            }
            return _wheels.Count > 0;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }
    }

}
