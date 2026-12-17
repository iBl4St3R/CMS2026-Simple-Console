using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Komenda summondelorian (2026-12-12, prośby użytkownika): DeLorean "Time Machine" (ImportAnyCar, configVersion 3, w oknie IAC "Version 4") przylatuje do gracza, z fioletowymi światłami.
    /// Gracz w hali garażu: wlot prawą skrajną bramą, lądowanie bokiem przed środkową bramą od środka (lewe drzwi do hali); po wejściu gracza autopilot
    /// wyprowadza auto lewą bramą (gracz nie steruje) i oddaje lot flycar.cs. Gracz na zewnątrz: auto ląduje 9 m przed nim (albo przed bramą: "gate"),
    /// blisko garażu lot nisko (ok. 1,6 m nad ziemią i przeszkodami), daleko wysoko; auto stojące w garażu najpierw wylatuje najbliższą bramą.
    /// Trasa to łamana z krzywych Béziera przebiegana po długości łuku (bez zatrzymań), przód auta za styczną.
    /// Auto przestawiane przez korzeń car_&lt;id&gt; z wyłączonym NetworkTransform (CarLoader.transform stoi w 0,0,0), po lądowaniu NetworkTransform wraca.
    /// Opis eksperymentu: Docs/Experimental/AgentShow.md.
    /// </summary>
    internal static class SummonDelorean
    {
        private const string CarId = "car_delorean-deadbob777";
        private const string IacFolder = "2583260605";             // DeLorean DMC-12 (IAC) w Mods/ImportAnyCar/Cars
        private const int CarVersion = 3;                          // configVersion 3 = "Version 4" w oknie ImportAnyCar (Time Machine, config3.txt), prośba użytkownika 2026-12-17 (wcześniej 2)
        private static readonly Vector3 GarageGate = new Vector3(-5.4f, 0f, 17f);  // plac przed środkową bramą garażu (sprawdzone raycastem)
        private static readonly Vector3 GarageCenter = new Vector3(-6f, 0f, 10f);
        private static readonly float[] GateX = { -12f, -6f, 0f };  // bramy garażu: lewa, środkowa, prawa skrajna (ściana z ≈ 10, otwory 3 m), raycast 2026-12-12
        private const float HallParkX = -6f, HallParkZ = 5f;        // miejsce w hali przed środkową bramą (jak garage_show.cs)
        private const float LowAlt = 1.6f, FarDist = 50f;           // lot nisko nad ziemią; gracz dalej niż FarDist od garażu = lot wysoko
        private static readonly Color Purple = new Color(0.65f, 0.1f, 1f);
        private static bool _busy;
        private static int _token;                                  // nowe wezwanie anuluje czekający autopilot wyjazdu

        private enum Route { Hall, Low, High }

        public static void Run(string[] parts, Action<string> log, Action<string> exec)
        {
            if (_busy) { log("[summondelorian] DeLorean is already on its way."); return; }
            string mode = parts.Length > 1 ? parts[1].ToLowerInvariant() : "auto";
            if (mode == "help" || mode == "?") { log("Usage: summondelorian [gate]  (in the garage hall: it flies in through the right gate and parks inside; outside: lands 9 m in front of you, gate = at the middle gate)"); return; }
            if (PlayerDriving()) { log("[summondelorian] Leave the car first."); return; }
            var cam = Camera.main;
            if (cam == null) { log("[summondelorian] No camera."); return; }

            Vector3 player = cam.transform.position;
            var f = cam.transform.forward; f.y = 0f;
            f = f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized;
            Route route; Vector3 target;
            if (InGarage(player)) { route = Route.Hall; target = new Vector3(HallParkX, 0f, HallParkZ); }
            else
            {
                Vector3 off = player - GarageCenter; off.y = 0f;
                route = off.magnitude > FarDist ? Route.High : Route.Low;
                target = mode == "gate" || mode == "garage" ? GarageGate : player + f * 9f;
            }

            var car = FindCar();
            if (car == null)
            {
                log("[summondelorian] No DeLorean Time Machine in the garage, spawning it (ImportAnyCar)...");
                exec("iac_spawn " + IacFolder + ":" + CarVersion);
            }
            StartFlightMode(log, exec);   // przy wpisaniu komendy, nie przy lądowaniu (wcześniej kompilacja flycar.cs w chwili otwierania drzwi dawała lag)
            _busy = true; _token++;
            MelonLoader.MelonCoroutines.Start(Fly(target, route, log, exec, _token));
        }

        /// <summary>Hala garażu (raycasty 2026-12-12): x od −24 do 9, z od −8,3 do bram (z ≈ 10), sufit 6,1 do 7,2 m.</summary>
        private static bool InGarage(Vector3 p) => p.x > -24f && p.x < 8.8f && p.z > -8.3f && p.z < 9.8f && p.y < 5.5f;

        private static Il2CppCMS.Core.Car.CarLoader FindCar()
        {
            foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>())
                if (cl != null && cl.CarID == CarId && cl.configVersion == CarVersion && cl.GetModel() != null) return cl;
            return null;
        }

        private static Rigidbody DrivenRb()
        {
            var phys = GameObject.Find("SceneCarPhysicsManager");
            var car = phys != null ? phys.transform.Find("Car (Owner 1)") : null;
            var rb = car != null ? car.GetComponent<Rigidbody>() : null;
            return rb != null && !rb.isKinematic ? rb : null;
        }

        private static bool PlayerDriving() => DrivenRb() != null;

        /// <summary>Najwyższy grunt pod punktem z pominięciem samego auta (wcześniej promień trafiał w stojące już tam auto i każde wezwanie sadzało je wyżej).</summary>
        private static float GroundY(Vector3 p, float fromY, Transform skip, float fallback)
        {
            float best = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, fromY, p.z), Vector3.down, fromY + 60f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider != null && (skip == null || !h.collider.transform.IsChildOf(skip)) && h.point.y > best) best = h.point.y;
            return float.IsNegativeInfinity(best) ? fallback : best;
        }

        private static void AddBezier(List<Vector3> pts, Vector3 a, Vector3 c1, Vector3 c2, Vector3 b, int n = 40)
        {
            for (int i = pts.Count == 0 ? 0 : 1; i <= n; i++)
            {
                float u = i / (float)n, v = 1f - u;
                pts.Add(v * v * v * a + 3f * v * v * u * c1 + 3f * v * u * u * c2 + u * u * u * b);
            }
        }

        /// <summary>Lot nisko: punkty poza garażem na wysokości ziemi + LowAlt; ziemia z maksimum w oknie ±4 punkty (przelot nad autami, płotkami), bez koron drzew (promień z 6 m).</summary>
        private static void FollowGround(List<Vector3> pts, Transform skip, int keepStart, int keepEnd)
        {
            int n = pts.Count; var g = new float[n];
            for (int i = 0; i < n; i++) g[i] = InGarage(pts[i]) ? float.NaN : GroundY(pts[i], Mathf.Max(6f, pts[i].y + 1f), skip, 0f);
            var res = pts.ToArray();
            for (int i = keepStart; i < n - keepEnd; i++)
            {
                if (float.IsNaN(g[i])) continue;
                float m = float.NegativeInfinity;
                for (int k = Math.Max(0, i - 4); k <= Math.Min(n - 1, i + 4); k++) if (!float.IsNaN(g[k])) m = Mathf.Max(m, g[k]);
                res[i].y = m + LowAlt;
            }
            for (int i = 1; i < n - 1; i++) pts[i] = new Vector3(res[i].x, (res[i - 1].y + res[i].y + res[i + 1].y) / 3f, res[i].z);
        }

        /// <summary>Fioletowe światła (jak garage_show.cs): Light w aucie + emisja szkieł lamp, światła włączone.</summary>
        private static void PurpleLights(Il2CppCMS.Core.Car.CarLoader car, Transform root)
        {
            try
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var n = r.gameObject.name.ToLowerInvariant(); if (!n.Contains("headlight") && !n.Contains("taillight")) continue;
                    foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains("lights") && m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", Purple * 40f);
                }
                if (!car.AreLightsOn) car.ToggleLights(true, true);
                foreach (var l in root.GetComponentsInChildren<Light>(true)) l.color = Purple;
            }
            catch { }
        }

        private static IEnumerator Fly(Vector3 target, Route route, Action<string> log, Action<string> exec, int token)
        {
            Il2CppCMS.Core.Car.CarLoader car = null;
            float wait = 0f;
            while ((car = FindCar()) == null && wait < 15f) { wait += Time.deltaTime; yield return null; }
            if (car == null) { log("[summondelorian] DeLorean not found (is ImportAnyCar installed with the DeLorean?)."); _busy = false; yield break; }
            yield return null;

            Transform root = null; Behaviour net = null; bool netWas = false; Il2CppCMS.Core.Car.Model.CarModel model = null;
            Vector3 p0 = Vector3.zero, hoverA = Vector3.zero, hoverB = Vector3.zero;
            Quaternion r0 = Quaternion.identity, fix = Quaternion.identity, qLand = Quaternion.identity, qEnd = Quaternion.identity;
            var path = new List<Vector3>(); var cum = new List<float>();
            float tFly = 4f, tDown = 3.6f;
            try
            {
                root = car.GetModel().transform.parent;
                model = car.GetModel().GetComponentInParent<Il2CppCMS.Core.Car.Model.CarModel>();
                foreach (var cp in root.GetComponents<Component>())
                    if (cp != null && cp.GetIl2CppType().Name == "NetworkTransform") net = cp.TryCast<Behaviour>();
                netWas = net != null && net.enabled;
                if (net != null) net.enabled = false;
                try { model?.CloseAll(true, true); } catch { }
                PurpleLights(car, root);

                p0 = root.position; r0 = root.rotation;
                Vector3 fa = root.forward; fa.y = 0f; fa = fa.sqrMagnitude > 1e-4f ? fa.normalized : Vector3.forward;
                fix = Quaternion.Inverse(Quaternion.LookRotation(fa)) * r0;   // korzeń względem kierunku przodu auta
                bool carIn = InGarage(p0);
                bool hall = route == Route.Hall;

                // prześwit korzenia nad ziemią (DeLorean ok. 0,12 m); 0,1 do 0,2, żeby auto posadzone krzywo nie przenosiło błędu
                float g0 = GroundY(p0, p0.y + (carIn ? 3f : 30f), root, p0.y - 0.12f);
                float clear = Mathf.Clamp(p0.y - g0, 0.1f, 0.2f);
                target.y = GroundY(target, hall ? 4f : 30f, root, p0.y - clear) + clear;   // w garażu promień spod sufitu

                Vector3 travel = target - p0; travel.y = 0f;
                Vector3 arrive = travel.sqrMagnitude > 1f ? travel.normalized : fa;
                float hov = route == Route.High ? 3f : LowAlt;
                hoverA = p0 + Vector3.up * (carIn || route != Route.High ? 1.3f : 2.5f);
                hoverB = target + Vector3.up * (hall ? 1.3f : hov);
                float alt = Mathf.Clamp(travel.magnitude * 0.3f, 8f, 25f);
                int keepEnd = 0;

                if (hall)
                {
                    // wlot prawą skrajną bramą (x 0), łuk w lewo, bokiem przed środkową bramą od środka, przód −x (lewe drzwi do hali)
                    qLand = qEnd = Quaternion.LookRotation(Vector3.left) * fix;
                    float gR = GateX[2];
                    if (carIn) AddBezier(path, hoverA, hoverA + fa * 2.5f, hoverB + Vector3.right * 3f, hoverB);
                    else
                    {
                        Vector3 gOut = new Vector3(gR, 1.4f, 17f);
                        Vector3 toGate = gOut - hoverA; toGate.y = 0f; toGate = toGate.sqrMagnitude > 1f ? toGate.normalized : Vector3.back;
                        AddBezier(path, hoverA, hoverA + toGate * 5f, gOut + Vector3.forward * 5f, gOut);
                        AddBezier(path, gOut, new Vector3(gR, 1.3f, 8f), new Vector3(HallParkX + 4.5f, 1.3f, HallParkZ), hoverB);
                        keepEnd = 44;   // wlot przez bramę i łuk w hali (druga krzywa, 40 punktów) bez podążania za ziemią
                    }
                    tDown = 1.8f;
                }
                else
                {
                    qLand = Quaternion.LookRotation(arrive) * fix;
                    qEnd = Quaternion.LookRotation(Quaternion.Euler(0f, -90f, 0f) * arrive) * fix;   // 90° w lewo przy lądowaniu
                    Vector3 start = hoverA, startDir = fa;
                    if (carIn)
                    {
                        // ładny wylot z garażu: w górę, skręt do najbliższej bramy, prosto przez otwór
                        float gx = GateX.OrderBy(x => Mathf.Abs(x - p0.x)).First();
                        Vector3 gIn = new Vector3(gx, 1.4f, 6.5f), gOut = new Vector3(gx, 1.5f, 14f);
                        AddBezier(path, hoverA, hoverA + fa * 2.5f, gIn + Vector3.back * 3f, gIn);
                        AddBezier(path, gIn, gIn + Vector3.forward * 2.5f, gOut + Vector3.back * 2.5f, gOut);
                        start = gOut; startDir = Vector3.forward;
                        Vector3 t2 = hoverB - start; t2.y = 0f; arrive = t2.sqrMagnitude > 1f ? t2.normalized : arrive;
                        qLand = Quaternion.LookRotation(arrive) * fix; qEnd = Quaternion.LookRotation(Quaternion.Euler(0f, -90f, 0f) * arrive) * fix;
                    }
                    float len = (hoverB - start).magnitude;
                    if (route == Route.High) AddBezier(path, start, start + Vector3.up * alt + startDir * 6f, hoverB + Vector3.up * alt - arrive * 6f, hoverB);
                    else AddBezier(path, start, start + startDir * Mathf.Min(8f, len / 3f), hoverB - arrive * Mathf.Min(8f, len / 3f), hoverB, Mathf.Clamp((int)(len / 1.5f), 20, 120));
                }
                if (route == Route.Low) FollowGround(path, root, carIn ? 81 : 3, 3);
                else if (hall && !carIn) FollowGround(path, root, 3, keepEnd);

                cum.Add(0f);
                for (int i = 1; i < path.Count; i++) cum.Add(cum[i - 1] + (path[i] - path[i - 1]).magnitude);
                tFly = Mathf.Clamp(cum[cum.Count - 1] / (route == Route.High ? 9f : 7f), 3.5f, 14f);
                MelonLoader.MelonCoroutines.Start(Trails(root, 1.5f + tFly + tDown));
                MelonLoader.MelonCoroutines.Start(Rainbow(car, 1.5f + tFly + tDown, token));
                log($"[summondelorian] DeLorean is coming: {travel.magnitude:F0} m{(hall ? ", into the garage" : route == Route.High ? ", high" : ", low")}.");
            }
            catch (Exception e) { log("[summondelorian] Start failed: " + e.Message); if (net != null) net.enabled = netWas; _busy = false; yield break; }

            float total = cum[cum.Count - 1];
            Vector3 At(float s)
            {
                s = Mathf.Clamp(s, 0f, total);
                int i = 1; while (i < cum.Count - 1 && cum[i] < s) i++;
                float seg = cum[i] - cum[i - 1];
                return Vector3.Lerp(path[i - 1], path[i], seg > 1e-5f ? (s - cum[i - 1]) / seg : 0f);
            }

            float tUp = 1.5f, all = tUp + tFly + tDown;
            float t0 = Time.time; Quaternion q = r0;
            while (root != null && Time.time - t0 < all)
            {
                float t = Time.time - t0; Vector3 pos; Quaternion want;
                if (t < tUp) { pos = Vector3.Lerp(p0, hoverA, Mathf.SmoothStep(0f, 1f, t / tUp)); want = r0; }
                else if (t < tUp + tFly)
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - tUp) / tFly), s = u * total;
                    pos = At(s);
                    Vector3 d = At(s + 0.6f) - At(s - 0.6f); d.y = 0f;
                    want = d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d.normalized) * fix : qLand;
                    if (u > 0.85f) want = Quaternion.Slerp(want, qLand, Mathf.SmoothStep(0f, 1f, (u - 0.85f) / 0.15f));
                }
                else
                {
                    float u = Mathf.SmoothStep(0f, 1f, (t - tUp - tFly) / tDown);
                    pos = Vector3.Lerp(hoverB, target, u);
                    want = Quaternion.Slerp(qLand, qEnd, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - tUp - tFly) / (tDown * 0.85f))));   // obrót rozłożony na całe opadanie
                }
                q = Quaternion.Slerp(q, want, 1f - Mathf.Exp(-4f * Time.deltaTime));
                root.SetPositionAndRotation(pos, q);
                // koła złożone w locie: składanie przy podnoszeniu, rozkładanie w czasie opadania (koniec na 80% opadania)
                float fk = t < tUp ? t / tUp : t < tUp + tFly ? 1f : 1f - Mathf.Clamp01((t - tUp - tFly) / (tDown * 0.8f));
                try { WheelFold.For(root)?.Set(fk); } catch { }
                yield return null;
            }
            if (root != null)
            {
                try { WheelFold.For(root)?.Set(0f); } catch { }
                root.SetPositionAndRotation(target, qEnd);
                yield return null; yield return null;
                if (net != null) net.enabled = netWas;
                try { model?.OpenPart("door_front_left", false, true); } catch (Exception e) { log("[summondelorian] Door: " + e.Message); }
                try { foreach (var l in root.GetComponentsInChildren<Light>(true)) l.color = Purple; } catch { }   // tylko kolor Light (tanio; pełne PurpleLights było przy starcie)
                log(route == Route.Hall ? "[summondelorian] Landed. Hop in: the autopilot takes you out through the left gate." : "[summondelorian] Landed. Hop in!");
                // flycar.cs kompiluje się przy wpisaniu komendy (Run), nie tutaj: kompilacja Roslyn w chwili otwierania drzwi dawała lag
                if (route == Route.Hall) MelonLoader.MelonCoroutines.Start(ExitAutopilot(car, root, log, token));
            }
            _busy = false;
        }

        /// <summary>Po wejściu gracza do auta w hali: autopilot w górę i lewą bramą na zewnątrz (gracz nie steruje, flycar.cs pauzuje przez "__FlyReplay"),
        /// potem auto bez grawitacji, z prędkością do przodu, przejmuje flycar.cs. Jak w garage_show.cs, ale jedną krzywą bez zatrzymań.</summary>
        private static IEnumerator ExitAutopilot(Il2CppCMS.Core.Car.CarLoader car, Transform root, Action<string> log, int token)
        {
            Rigidbody rb = null;
            while (token == _token && root != null && (rb = DrivenRb()) == null) yield return new WaitForSeconds(0.25f);
            if (token != _token || root == null || rb == null) yield break;
            yield return new WaitForSeconds(1.0f);
            rb = DrivenRb(); if (rb == null || token != _token) yield break;

            var replay = new GameObject("__FlyReplay");
            log("[summondelorian] Autopilot: out through the left gate...");
            try
            {
                rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            catch { }
            Vector3 s0 = rb.position, s1 = s0 + Vector3.up * 1.3f;
            float gL = GateX[0];
            var path = new List<Vector3>();
            AddBezier(path, s1, s1 + Vector3.left * 2.5f, new Vector3(gL, s1.y, 6.5f), new Vector3(gL, s1.y, 9f));
            AddBezier(path, new Vector3(gL, s1.y, 9f), new Vector3(gL, s1.y, 12f), new Vector3(gL, 3.0f, 18f), new Vector3(gL, 3.6f, 22f));
            var cum = new List<float> { 0f };
            for (int i = 1; i < path.Count; i++) cum.Add(cum[i - 1] + (path[i] - path[i - 1]).magnitude);
            float total = cum[cum.Count - 1], T = Mathf.Max(5f, total / 4.5f);
            MelonLoader.MelonCoroutines.Start(Rainbow(car, 1.2f + T, token));
            Vector3 At(float s)
            {
                s = Mathf.Clamp(s, 0f, total);
                int i = 1; while (i < cum.Count - 1 && cum[i] < s) i++;
                float seg = cum[i] - cum[i - 1];
                return Vector3.Lerp(path[i - 1], path[i], seg > 1e-5f ? (s - cum[i - 1]) / seg : 0f);
            }
            Quaternion q = rb.rotation; float t0 = Time.time;
            // podniesienie 1,2 s, potem krzywa: rozpędzanie przez 30% czasu, dalej stała prędkość (auto oddawane w ruchu)
            while (token == _token && Time.time - t0 < 1.2f + T)
            {
                if ((rb = DrivenRb()) == null) break;
                float t = Time.time - t0 + Time.fixedDeltaTime; Vector3 want; Vector3 dir;
                if (t < 1.2f) { want = Vector3.Lerp(s0, s1, Mathf.SmoothStep(0f, 1f, t / 1.2f)); dir = Vector3.left; }
                else
                {
                    float u = (t - 1.2f) / T, k = u < 0.3f ? 1.96f * u * u : 0.1765f + 1.176f * (u - 0.3f), s = k * total;
                    want = At(s); dir = At(s + 0.6f) - At(s - 0.6f); dir.y = 0f;
                }
                rb.useGravity = false;
                rb.linearVelocity = Vector3.ClampMagnitude((want - rb.position) / Time.fixedDeltaTime, 30f);
                if (dir.sqrMagnitude > 1e-4f) q = Quaternion.Slerp(q, Quaternion.LookRotation(dir.normalized), 1f - Mathf.Exp(-4f * Time.fixedDeltaTime));
                rb.MoveRotation(q); rb.angularVelocity = Vector3.zero;
                try { WheelFold.For(rb.transform)?.Set(Mathf.Clamp01((t - 0.3f) / 0.9f)); } catch { }   // wylot ze złożonymi kołami; FlyCar przejmuje je złożone
                yield return new WaitForFixedUpdate();
            }
            if (rb != null) rb.linearVelocity = rb.rotation * Vector3.forward * 5f;
            UnityEngine.Object.Destroy(replay);
            log("[summondelorian] You have control: W/S, A/D, Space up, Ctrl down, Shift turbo; fly down low to land, CapsLock = flight off.");
        }

        /// <summary>Karoseria w pełnym RGB w locie (przylot, wylot autopilotem). Time Machine to goła stal, nie lakier: SetColorAndPaintTypeOnAllParts nic nie zmienia.
        /// Barwi się _Color materiałów stali (CMS25/CarGeneralShader26: body_brushedaluminium = duże panele, body_steel, body_silvermat = listwy; mnożnik albeda,
        /// przy _Metal 1 kolorowy metal), sprawdzone zrzutem 2026-12-12. Instancje materiałów są tego auta. Na końcu biały (oryginał), też gdy nowe wezwanie przerwie tęczę.</summary>
        private static IEnumerator Rainbow(Il2CppCMS.Core.Car.CarLoader car, float secs, int token)
        {
            Material[] mats;
            try
            {
                mats = car.GetModel().transform.parent.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                    .Where(m => m != null && m.HasProperty("_Color") && (m.name.StartsWith("body_brushedaluminium") || m.name.StartsWith("body_silvermat") || m.name == "body_steel" || m.name == "body_steel (Instance)"))
                    .Distinct().ToArray();
            }
            catch { yield break; }
            float t0 = Time.time;
            while (car != null && token == _token && Time.time - t0 < secs)
            {
                var c = Color.HSVToRGB(Mathf.Repeat((Time.time - t0) * 0.35f, 1f), 0.85f, 1f);
                foreach (var m in mats) if (m != null) m.SetColor("_Color", c);
                yield return null;
            }
            foreach (var m in mats) if (m != null) m.SetColor("_Color", Color.white);
        }

        private static readonly Vector3 VentLeft =new Vector3(-0.365f, 0.855f, -2.26f), VentRight = new Vector3(0.365f, 0.855f, -2.26f);   // dysze Time Machine w układzie korzenia

        /// <summary>Tryb lotu z DLL (FlyCar, port flycar.cs; mod działa bez skryptów). Zastępuje działający tryb albo skrypt flycar.cs. Konsola chowana,
        /// żeby klawisze lotu nie szły do pola komendy.</summary>
        private static void StartFlightMode(Action<string> log, Action<string> exec)
        {
            FlyCar.Start(log);
            try { ConsolePlugin.ConsoleComponent?.Renderer?.SetVisible(false); } catch { }
        }

        /// <summary>Świecące smugi z dysz Time Machine albo z tylnych świateł (renderery "taillight*"), kostki HDRP/Unlit znikające po 0,7 s.</summary>
        private static IEnumerator Trails(Transform root, float secs)
        {
            var holder = new GameObject("__SummonDeloreanTrails");
            var mat = new Material(Shader.Find("HDRP/Unlit"));
            mat.SetColor("_UnlitColor", new Color(6f, 0.25f, 0.15f));
            // Time Machine: smugi z dysz (bloki wentylów nad tylnymi światłami, część meshu engine_cover_openable, środki tylnych ścian zmierzone z wierzchołków 2026-12-12)
            bool vents = root.GetComponentsInChildren<Renderer>(true).Any(r => r.gameObject.name == "engine_cover_openable");
            var lamps = vents ? new Renderer[0] : root.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.name.ToLowerInvariant().Contains("taillight")).Take(2).ToArray();
            Transform[] anchors; Vector3[] local;
            if (lamps.Length == 2)
            {
                anchors = lamps.Select(r => r.transform).ToArray();
                local = lamps.Select(r => r.transform.InverseTransformPoint(r.bounds.center - root.forward * 0.08f)).ToArray();
            }
            else if (vents) { anchors = new[] { root, root }; local = new[] { VentLeft, VentRight }; }
            else { anchors = new[] { root, root }; local = new[] { new Vector3(-0.55f, 0.6f, -2f), new Vector3(0.55f, 0.6f, -2f) }; }
            var prev = new Vector3[2]; for (int k = 0; k < 2; k++) prev[k] = anchors[k].TransformPoint(local[k]);
            var segs = new List<(Transform t, float born)>();
            float t0 = Time.time;
            while (holder != null && anchors[0] != null && (Time.time - t0 < secs || segs.Count > 0))
            {
                bool emit = Time.time - t0 < secs;
                for (int k = 0; k < 2 && emit; k++)
                {
                    var now = anchors[k].TransformPoint(local[k]); var d = now - prev[k];
                    if (d.magnitude > 0.05f && d.magnitude < 30f)
                    {
                        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        UnityEngine.Object.Destroy(c.GetComponent<Collider>());
                        var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        c.transform.SetParent(holder.transform, false);
                        c.transform.position = (now + prev[k]) * 0.5f; c.transform.rotation = Quaternion.LookRotation(d);
                        c.transform.localScale = new Vector3(0.16f, 0.16f, d.magnitude + 0.1f);
                        segs.Add((c.transform, Time.time));
                    }
                    prev[k] = now;
                }
                for (int i = segs.Count - 1; i >= 0; i--)
                {
                    float age = Time.time - segs[i].born;
                    if (segs[i].t == null || age > 0.7f) { if (segs[i].t != null) UnityEngine.Object.Destroy(segs[i].t.gameObject); segs.RemoveAt(i); continue; }
                    var s = segs[i].t.localScale; float w = 0.16f * (1f - age / 0.7f); segs[i].t.localScale = new Vector3(w, w, s.z);
                }
                yield return null;
            }
            if (holder != null) UnityEngine.Object.Destroy(holder);
        }
    }
}
