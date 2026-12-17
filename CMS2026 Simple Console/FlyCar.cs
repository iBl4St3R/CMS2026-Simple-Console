using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Tryb lotu auta (port skryptu REPL Docs/Experimental/flycar.cs v6 do DLL, 2026-12-12, prośba użytkownika: mod ma działać bez skryptów).
    /// W aucie CapsLock (albo F9) = lot włącz/wyłącz; w locie W/S, A/D, Space w górę, LeftCtrl w dół, LeftShift turbo; opadanie nisko = zwykła jazda.
    /// Efekty: dym odrzutu spod kół (start, zawis, okazjonalne kłęby), smugi z dysz Time Machine (albo z tylnych świateł), kołysanie w zawisie,
    /// składanie kół wysoko (felga i zacisk z tarczą o 90°, zewnętrzną stroną w dół, trochę do środka). Ściany mapy wyłączane przy starcie i każdym starcie lotu.
    /// Fizyka w kroku FixedUpdate, obrót przez angularVelocity. Obiekt "__FlyCarFlag" = działa (usunięcie zatrzymuje; skrypt flycar.cs i ta klasa nawzajem się zastępują),
    /// "__FlyCarFlying" = trwa lot, "__FlyReplay" (autopilot summondelorian, flyrec.cs, garage_show.cs) = pauza sterowania. Opis: Docs/Experimental/FlyingCar.md.
    /// </summary>
    internal sealed class FlyCar
    {
        private const float LandAbove = 0.5f;                       // lądowanie, gdy auto jest niżej niż tyle nad wysokością jazdy
        private const float FoldUp = 2.5f, FoldDown = 1.6f, FoldSecs = 0.9f;
        private const float Wobble = 1f;

        private readonly Action<string> _log;
        private GameObject _flag, _fxRoot, _flyingMarker;
        private Rigidbody _rb;
        private float _fwdIn, _turnIn, _upIn; private bool _boost, _togglePressed;
        private bool _flying, _replayWas, _armed;
        private float _yaw, _roll, _pitch; private Vector3 _vel;
        private float _h0 = 0.15f, _liftTime = -10f, _thrust, _groundY; private int _lowSteps;
        private Material _smokeMat, _trailMat; private Mesh _quad;
        private readonly List<Transform> _puffs = new List<Transform>(); private readonly List<float> _pBorn = new List<float>(), _pSize = new List<float>(), _pGround = new List<float>();
        private readonly List<Vector3> _pVel = new List<Vector3>(); private readonly List<Mesh> _pMesh = new List<Mesh>(); private readonly List<bool> _pSpread = new List<bool>();
        private readonly Color[] _pCols = new Color[4]; private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private const float PuffLife = 1.6f;
        private readonly Vector3[] _vents = new Vector3[2]; private readonly Vector3[] _trailPrev = new Vector3[2]; private bool _trailHas;
        private readonly List<(Transform t, float born, float w)> _trailSegs = new List<(Transform, float, float)>();
        private readonly List<Vector3> _wheels = new List<Vector3>(); private Transform _carT;
        private float _foldK, _lastAbove = 99f, _hoverNow, _burstUntil, _nextBurst; private bool _foldWant, _foldBroken, _foldSynced;


        /// <summary>Działa (obiekt "__FlyCarFlag" w scenie, z tej klasy albo ze skryptu flycar.cs).</summary>
        public static bool Running => GameObject.Find("__FlyCarFlag") != null;

        /// <summary>Uruchamia tryb lotu (zastępuje poprzednią instancję i skrypt flycar.cs). Przejmuje lot, gdy auto już wisi bez grawitacji.</summary>
        public static void Start(Action<string> log)
        {
            var fc = new FlyCar(log);
            fc.Init();
        }

        private FlyCar(Action<string> log) { _log = log ?? (s => { }); }

        private void Print(string s) => _log("[flycar] " + s);

        private void Init()
        {
            var old = GameObject.Find("__FlyCarFlag");
            if (old != null) UnityEngine.Object.Destroy(old);
            _flag = new GameObject("__FlyCarFlag");
            _fxRoot = new GameObject("fx"); _fxRoot.transform.SetParent(_flag.transform, false);
            DisableMapWalls();

            var unlit = Shader.Find("HDRP/Unlit");
            _trailMat = new Material(unlit); _trailMat.SetColor("_UnlitColor", new Color(0.5f, 2.2f, 6f));
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true)) { var m = r.sharedMaterial; if (m != null && m.name == "DustPuffParticle") { _smokeMat = new Material(m); break; } }
            // DustPuffParticle bywa w scenie tylko, gdy gra kurzy; zapasowo DustMote (Shader Graphs/ParticleUnlit, alpha z koloru wierzchołków)
            if (_smokeMat == null) { var dm = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x != null && x.name == "DustMote"); if (dm != null) _smokeMat = new Material(dm); }
            if (_smokeMat == null) Print("smoke material not found, smoke off");
            _quad = new Mesh();
            _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            _quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            _quad.RecalculateNormals(); _quad.RecalculateBounds();

            _rb = FindCarRb();
            if (_rb != null && !_rb.useGravity) { SetupWheels(); StartFlying(true); Print("took over the flight"); }
            else Print("armed: in a car press CapsLock to fly (Space up, Ctrl down, Shift turbo); fly down low to land, CapsLock = flight off");

            MelonLoader.MelonCoroutines.Start(InputLoop());
            MelonLoader.MelonCoroutines.Start(PhysicsLoop());
            MelonLoader.MelonCoroutines.Start(FxLoop());
        }

        private static Rigidbody FindCarRb()
        {
            var phys = GameObject.Find("SceneCarPhysicsManager");
            var car = phys != null ? phys.transform.Find("Car (Owner 1)") : null;
            var rb = car != null ? car.GetComponent<Rigidbody>() : null;
            return rb != null && !rb.isKinematic ? rb : null;
        }

        /// <summary>Wysokość nad ziemią (od pozycji auta, bez własnych colliderów); gy = y punktu trafienia.</summary>
        private float Height(out float gy)
        {
            var o = _rb.position + Vector3.up * 1.5f; float best = 999f;
            foreach (var hit in Physics.RaycastAll(o, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore))
            {
                var c = hit.collider; if (c == null || c.attachedRigidbody == _rb || c.transform.IsChildOf(_rb.transform)) continue;
                if (hit.distance < best) best = hit.distance;
            }
            gy = best < 999f ? o.y - best : _rb.position.y - 50f;
            return best - 1.5f;
        }

        /// <summary>Niewidzialne ściany mapy (FlyingCar.md): MeshCollider wokół mapy 584×64×534 m i blok nad portem; wracają po przeładowaniu sceny.</summary>
        private void DisableMapWalls()
        {
            foreach (var n in new[] { "Garage_Exterior_Border_Collider", "Garage_Dock_Collider_1" })
            {
                var g = GameObject.Find(n); if (g == null) continue;
                foreach (var c in g.GetComponents<Collider>()) if (c.enabled) { c.enabled = false; Print("map wall off: " + n); }
            }
        }

        private void StartFlying(bool fromAir)
        {
            DisableMapWalls();
            _flying = true; _armed = fromAir; _lowSteps = 0;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _yaw = _rb.rotation.eulerAngles.y; _roll = 0; _pitch = 0;
            _vel = _rb.linearVelocity + (fromAir ? Vector3.zero : Vector3.up * 5f);
            if (!fromAir) _liftTime = Time.time;
            if (_flyingMarker == null) _flyingMarker = new GameObject("__FlyCarFlying");
        }

        private void StopFlying(string why)
        {
            _flying = false;
            if (_rb != null) { _rb.useGravity = true; _rb.angularVelocity = Vector3.zero; }
            if (_flyingMarker != null) UnityEngine.Object.Destroy(_flyingMarker);
            Print(why);
        }

        private int GetPuff()
        {
            for (int i = 0; i < _puffs.Count; i++) if (!_puffs[i].gameObject.activeSelf) { _puffs[i].gameObject.SetActive(true); return i; }
            var g = new GameObject("thrustPuff"); g.transform.SetParent(_fxRoot.transform, false);
            var pm = UnityEngine.Object.Instantiate(_quad); g.AddComponent<MeshFilter>().sharedMesh = pm; _pMesh.Add(pm);   // własny mesh: alpha w kolorach wierzchołków
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = _smokeMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _puffs.Add(g.transform); _pBorn.Add(0); _pVel.Add(Vector3.zero); _pSize.Add(1); _pGround.Add(0); _pSpread.Add(false);
            return _puffs.Count - 1;
        }

        /// <summary>Smugi z dysz: Time Machine (DeLorean IAC, configVersion 2 do 4) ma bloki wentylów nad tylnymi światłami (część meshu engine_cover_openable),
        /// środki tylnych ścian w układzie korzenia auta (±0,365; 0,855; −2,26), zmierzone z wierzchołków 2026-12-12. Inne auta: tylne światła albo tył.</summary>
        private void SetupVents()
        {
            _vents[0] = new Vector3(-0.5f, 0.6f, -2.0f); _vents[1] = new Vector3(0.5f, 0.6f, -2.0f);
            Transform best = null; float bd = 3f;
            foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>())
            {
                if (cl == null || cl.GetModel() == null) continue; var r0 = cl.GetModel().transform.parent; if (r0 == null) continue;
                float d = (r0.position - _rb.position).magnitude; if (d < bd) { bd = d; best = r0; }
            }
            if (best == null) return;
            var rends = best.GetComponentsInChildren<Renderer>(true);
            if (rends.Any(x => x.gameObject.name == "engine_cover_openable" && x.sharedMaterials.Any(m => m != null && (m.name.StartsWith("plutonium") || m.name.StartsWith("underbody4")))))   // v2: plutonium*, v3 ("Version 4"): bez niego, dysze w podsiatce underbody4 (sprawdzone 2026-12-17)
            {
                _vents[0] = _rb.transform.InverseTransformPoint(best.TransformPoint(new Vector3(-0.365f, 0.855f, -2.26f)));
                _vents[1] = _rb.transform.InverseTransformPoint(best.TransformPoint(new Vector3(0.365f, 0.855f, -2.26f)));
                return;
            }
            var lamps = rends.Where(x => x.gameObject.name.ToLowerInvariant().Contains("taillight")).OrderBy(x => best.InverseTransformPoint(x.bounds.center).x).Take(2).ToArray();
            if (lamps.Length == 2) for (int k = 0; k < 2; k++) _vents[k] = _rb.transform.InverseTransformPoint(lamps[k].bounds.center - best.forward * 0.08f);
        }

        private void SetupWheels()
        {
            _wheels.Clear();
            var wc = _rb.transform.Find("WheelColliders");
            if (wc != null) for (int i = 0; i < wc.childCount; i++) _wheels.Add(_rb.transform.InverseTransformPoint(wc.GetChild(i).position));
            if (_wheels.Count == 0) { _wheels.Add(new Vector3(-0.8f, 0.2f, 1.25f)); _wheels.Add(new Vector3(0.8f, 0.2f, 1.25f)); _wheels.Add(new Vector3(-0.8f, 0.2f, -1.2f)); _wheels.Add(new Vector3(0.8f, 0.2f, -1.2f)); }
            SetupVents();
            foreach (var t in _rb.transform.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "__FlyCarThrustGlow") UnityEngine.Object.Destroy(t.gameObject);   // krążki ze starych wersji skryptu
            _carT = _rb.transform;
        }

        // ---- składanie kół w locie (WheelFold: felga + tarcza z zaciskiem): wysoko składa, nisko i po wyłączeniu lotu rozkłada ----
        // W czasie autopilota ("__FlyReplay") koła prowadzi autopilot; po przejęciu stan składania brany ze wspólnej instancji.
        private void FoldUpdate(float dt, bool replay)
        {
            var car = _carT != null ? _carT : (_rb != null ? _rb.transform : null);
            var wf = WheelFold.For(car); if (wf == null) return;
            if (replay || !_foldSynced) { _foldK = wf.K; _foldWant = _foldK > 0.5f; _foldSynced = true; if (replay) return; }   // przejęcie: stan ze wspólnej instancji
            if (_flying && _lastAbove > FoldUp) _foldWant = true;
            if (!_flying || _lastAbove < FoldDown) _foldWant = false;
            _foldK = Mathf.MoveTowards(_foldK, _foldWant ? 1f : 0f, dt / FoldSecs);
            if (_foldK != wf.K) wf.Set(_foldK);
        }

        private IEnumerator InputLoop()
        {
            while (_flag != null)
            {
                _fwdIn = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                _turnIn = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                _upIn = (Input.GetKey(KeyCode.Space) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f);
                _boost = Input.GetKey(KeyCode.LeftShift);   // Shift turbo, Space ręczny w jeździe (prośba użytkownika), start lotu tylko CapsLock / F9
                if (Input.GetKeyDown(KeyCode.F9) || Input.GetKeyDown(KeyCode.CapsLock)) _togglePressed = true;
                yield return null;
            }
        }

        private IEnumerator PhysicsLoop()
        {
            yield return new WaitForFixedUpdate();
            while (_flag != null)
            {
                try { PhysicsStep(Time.fixedDeltaTime); }
                catch (Exception e) { Print("physics step: " + e.Message); }
                yield return new WaitForFixedUpdate();
            }
            if (_flying && _rb != null && !_rb.isKinematic) _rb.useGravity = true;
            if (_flyingMarker != null) UnityEngine.Object.Destroy(_flyingMarker);
            try { WheelFold.For(_carT)?.Detach(); } catch { }   // felgi i tarcze wracają, gdy tryb jest zatrzymany w locie
            Print("stopped");
        }

        private void PhysicsStep(float dt)
        {
            if (_togglePressed)
            {
                _togglePressed = false;
                if (!_flying)
                {
                    _rb = FindCarRb();
                    if (_rb == null) Print("not in a car (no active car physics)");
                    else { SetupWheels(); StartFlying(false); Print("LIFT OFF"); }
                }
                else StopFlying("flight off, gravity back");
            }
            // autopilot / odtwarzanie przejmuje auto: tu tylko pauza i płynny powrót sterowania po końcu
            bool replay = GameObject.Find("__FlyReplay") != null;
            if (replay) _replayWas = true;
            else if (_replayWas)
            {
                _replayWas = false; _rb = FindCarRb();
                if (_rb != null) { SetupWheels(); _yaw = _rb.rotation.eulerAngles.y; _vel = _rb.linearVelocity; _pitch = 0; _roll = 0; if (!_rb.useGravity && !_flying) { StartFlying(true); Print("took over the flight"); } }
            }
            if (!_flying && !replay)
            {
                // na ziemi: wysokość jazdy (h0)
                _rb = FindCarRb();
                if (_rb != null)
                {
                    float h = Height(out _);
                    if (Mathf.Abs(_rb.linearVelocity.y) < 0.6f && h < 1.5f) _h0 = Mathf.Lerp(_h0, h, 0.1f);
                }
            }
            if (_flying && !replay)
            {
                if (_rb == null || _rb.isKinematic) StopFlying("left the car, flight off");
                else
                {
                    float h = Height(out _groundY);
                    if (h > _h0 + 1.2f) _armed = true;
                    float maxSpeed = _boost ? 95f : 38f;
                    _yaw += _turnIn * 70f * dt;
                    var heading = Quaternion.Euler(0, _yaw, 0);
                    Vector3 target = heading * Vector3.forward * (_fwdIn * maxSpeed) + Vector3.up * (_upIn * (_boost ? 20f : 12f));
                    // zawis: bez W/S i bez góra/dół auto kołysze się jak statek (okres ok. 5 s, ok. ±0,3 m); w ruchu zostaje lekkie falowanie
                    var hvel = _vel; hvel.y = 0f;
                    float hoverK = Mathf.Clamp01(1f - hvel.magnitude / 8f) * (_fwdIn == 0f ? 1f : 0.3f) * Mathf.Clamp01((h - _h0 - 0.8f) / 1.5f);
                    if (_upIn == 0) target.y += Mathf.Sin(Time.time * 1.2f) * (0.15f + 0.3f * hoverK * Wobble);
                    if (Time.time - _liftTime < 1.2f) target.y = Mathf.Max(target.y, 4f);              // start: najpierw w górę
                    float above = h - _h0; _lastAbove = above; _hoverNow = hoverK;
                    if (above < 3f && target.y < 0f) target.y = Mathf.Max(target.y, -(1.2f + above * 1.5f)); // miękkie podejście do ziemi
                    _vel = Vector3.Lerp(_vel, target, 1f - Mathf.Exp(-1.8f * dt));
                    float fwdSpeed = Vector3.Dot(_vel, heading * Vector3.forward);
                    // bez pochylania nosa od prędkości (użytkownik: "dziwnie przechyla się do przodu"), tylko lekko przy wznoszeniu/opadaniu
                    _pitch = Mathf.Lerp(_pitch, Mathf.Clamp(-_vel.y * 0.25f, -4f, 3f), 1f - Mathf.Exp(-2.5f * dt));
                    _roll = Mathf.Lerp(_roll, -_turnIn * 20f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 15f + 0.3f), 1f - Mathf.Exp(-2.5f * dt));
                    if (above < 1.5f) { _pitch *= Mathf.Clamp01(above / 1.5f); _roll *= Mathf.Clamp01(above / 1.5f); } // przy ziemi auto się poziomuje
                    _rb.useGravity = false;
                    _rb.linearVelocity = _vel;
                    // obrót w stronę celu przez prędkość kątową; w zawisie lekkie kołysanie na boki i przód/tył
                    float wob = hoverK * Wobble;
                    var targetRot = Quaternion.Euler(_pitch + wob * 1.5f * Mathf.Sin(Time.time * 0.7f + 1f), _yaw, _roll + wob * 2.5f * Mathf.Sin(Time.time * 0.9f));
                    var delta = targetRot * Quaternion.Inverse(_rb.rotation);
                    delta.ToAngleAxis(out float ang, out Vector3 axis);
                    if (ang > 180f) ang -= 360f;
                    if (float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.01f) _rb.angularVelocity = Vector3.zero;
                    else _rb.angularVelocity = axis.normalized * (ang * Mathf.Deg2Rad / dt * 0.35f);
                    // lądowanie: bardzo nisko, bez Space, nie w górę
                    if (_armed && above < LandAbove && _upIn <= 0f && _vel.y < 0.5f) _lowSteps++; else _lowSteps = 0;
                    if (_lowSteps >= 3) StopFlying("touchdown: normal driving (CapsLock to fly)");
                }
            }
            // siła odrzutu do efektów: start (2,5 s) + zawis nisko i wolno
            float target01 = 0f;
            if (_flying && _rb != null && !replay)
            {
                float burst = Mathf.Clamp01(1f - (Time.time - _liftTime) / 2.5f);
                var hv = _rb.linearVelocity; hv.y = 0f;
                float hover = Mathf.Clamp01(1f - hv.magnitude / 30f) * Mathf.Clamp01(1f - (_rb.position.y - _groundY) / 14f);
                target01 = Mathf.Max(burst, hover * 0.75f + (_upIn > 0f ? 0.25f : 0f));
            }
            _thrust = Mathf.Lerp(_thrust, target01, 1f - Mathf.Exp(-4f * dt));
            // okazjonalne kłęby w zawisie (też wysoko): co 1,5 do 4 s krótki wyrzut 0,35 s
            if (_flying && _hoverNow > 0.5f && Time.time > _nextBurst) { _burstUntil = Time.time + 0.35f; _nextBurst = Time.time + UnityEngine.Random.Range(1.5f, 4f); }
            if (_flying && Time.time < _burstUntil) _thrust = Mathf.Max(_thrust, 0.55f);
            // dym spod kół w dół
            if (_smokeMat != null && _rb != null && _thrust > 0.04f && _flying)
            {
                var t = _rb.transform;
                for (int w = 0; w < _wheels.Count; w++)
                {
                    if (UnityEngine.Random.value > _thrust * 0.4f) continue;
                    int pi = GetPuff();
                    _puffs[pi].position = t.TransformPoint(_wheels[w] + Vector3.down * 0.25f) + UnityEngine.Random.insideUnitSphere * 0.12f;
                    _pBorn[pi] = Time.time; _pSpread[pi] = false; _pGround[pi] = _groundY;
                    _pVel[pi] = -t.up * (6f + 7f * _thrust) + UnityEngine.Random.insideUnitSphere * 0.9f + _rb.linearVelocity * 0.25f;
                    _pSize[pi] = 0.45f + 0.5f * _thrust;
                }
            }
        }

        private IEnumerator FxLoop()
        {
            while (_flag != null)
            {
                if (!_foldBroken)
                {
                    try { FoldUpdate(Time.deltaTime, GameObject.Find("__FlyReplay") != null); }
                    catch (Exception e) { Print("wheel fold: " + e.Message); try { WheelFold.For(_carT)?.Detach(); } catch { } _foldK = 0f; _foldWant = false; _foldBroken = true; }
                }
                try { FxStep(); } catch (Exception e) { Print("fx: " + e.Message); }
                yield return null;
            }
        }

        private void FxStep()
        {
            float now = Time.time; var cam = Camera.main;
            // smugi z dysz w locie: grubsze przy turbo
            if (_flying && _rb != null && _carT == _rb.transform)
            {
                for (int k = 0; k < 2; k++)
                {
                    var p = _rb.transform.TransformPoint(_vents[k]);
                    var d = p - _trailPrev[k];
                    if (_trailHas && d.magnitude > 0.04f && d.magnitude < 30f)
                    {
                        var c = GameObject.CreatePrimitive(PrimitiveType.Cube); UnityEngine.Object.Destroy(c.GetComponent<Collider>());
                        var mr = c.GetComponent<MeshRenderer>(); mr.sharedMaterial = _trailMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        c.transform.SetParent(_fxRoot.transform, false);
                        float w = _boost ? 0.24f : 0.17f;
                        c.transform.position = (p + _trailPrev[k]) * 0.5f; c.transform.rotation = Quaternion.LookRotation(d);
                        c.transform.localScale = new Vector3(w, w, d.magnitude + 0.05f);
                        _trailSegs.Add((c.transform, now, w));
                    }
                    _trailPrev[k] = p;
                }
                _trailHas = true;
            }
            else _trailHas = false;
            for (int i = _trailSegs.Count - 1; i >= 0; i--)
            {
                float age = now - _trailSegs[i].born;
                if (_trailSegs[i].t == null || age > 0.6f) { if (_trailSegs[i].t != null) UnityEngine.Object.Destroy(_trailSegs[i].t.gameObject); _trailSegs.RemoveAt(i); continue; }
                var s = _trailSegs[i].t.localScale; float ww = _trailSegs[i].w * (1f - age / 0.6f); _trailSegs[i].t.localScale = new Vector3(ww, ww, s.z);
            }
            for (int i = 0; i < _puffs.Count; i++)
            {
                if (!_puffs[i].gameObject.activeSelf) continue;
                float a = (now - _pBorn[i]) / PuffLife;
                if (a >= 1f) { _puffs[i].gameObject.SetActive(false); continue; }
                var p = _puffs[i].position; var v = _pVel[i];
                // przy ziemi strumień rozchodzi się na boki
                if (!_pSpread[i] && p.y <= _pGround[i] + 0.3f && v.y < 0f)
                {
                    _pSpread[i] = true;
                    var c = _carT != null ? _carT.position : p; var out2 = p - c; out2.y = 0f;
                    if (out2.sqrMagnitude < 0.01f) { out2 = UnityEngine.Random.insideUnitSphere; out2.y = 0f; }
                    v = out2.normalized * (-v.y * 0.75f + 1.5f) + new Vector3(v.x, 0f, v.z) * 0.3f + Vector3.up * 0.4f;
                    p.y = _pGround[i] + 0.3f;
                }
                p += v * Time.deltaTime;
                v = v * (1f - 1.6f * Time.deltaTime) + Vector3.up * 0.5f * Time.deltaTime;
                _puffs[i].position = p; _pVel[i] = v;
                float sz = _pSize[i] * (1f + a * (_pSpread[i] ? 3.5f : 2.2f));
                _puffs[i].localScale = new Vector3(sz, sz, sz);
                if (cam != null) _puffs[i].rotation = Quaternion.LookRotation(p - cam.transform.position);
                var pc = new Color(0.78f, 0.81f, 0.86f, 0.32f * (1f - a) * Mathf.Clamp01(a * 8f));
                _mpb.SetColor("_Color", pc); for (int k = 0; k < 4; k++) _pCols[k] = pc; _pMesh[i].colors = _pCols;
                _puffs[i].GetComponent<MeshRenderer>().SetPropertyBlock(_mpb);
            }
        }
    }
}
