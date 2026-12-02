// Spinner mode v3 (pauza przy odtwarzaniu flyrec.cs): F9 w aucie włącza/wyłącza lot. W/S przód/tył, A/D skręt, Space w górę, LeftCtrl w dół, LeftShift boost.
// Fizyka w kroku FixedUpdate, obrót przez angularVelocity (interpolacja Rigidbody zostaje gładka).
// Zatrzymanie: usuń obiekt "__FlyCarFlag" albo zmień scenę. Stan lotu dla innych skryptów: obiekt "__FlyCarFlying" istnieje = lot.
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
try {
    var pt = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).First(x => x.FullName == "CMS2026SimpleConsole.ConsolePlugin");
    var pm = pt.GetProperty("ConsoleComponent", BF); var pf = pt.GetField("ConsoleComponent", BF);
    object comp = pm != null ? pm.GetValue(null) : pf.GetValue(null);
    var r = comp.GetType().GetField("_renderer", BF).GetValue(comp);
    r.GetType().GetMethod("SetVisible").Invoke(r, new object[] { false });
} catch (Exception ex) { Print("[flycar] hide console: " + ex.Message); }

var old = GameObject.Find("__FlyCarFlag");
if (old != null) UnityEngine.Object.Destroy(old);
var flag = new GameObject("__FlyCarFlag");

Rigidbody FindCarRb() {
    var phys = GameObject.Find("SceneCarPhysicsManager");
    if (phys == null) return null;
    var car = phys.transform.Find("Car (Owner 1)");
    if (car == null) return null;
    var rb = car.GetComponent<Rigidbody>();
    return (rb != null && !rb.isKinematic) ? rb : null;
}

// wejście czytane co klatkę, fizyka co krok
float fwdIn = 0, turnIn = 0, upIn = 0; bool boost = false; bool togglePressed = false;
bool flying = false;
Rigidbody rb = null;
float yaw = 0, roll = 0, pitch = 0;
Vector3 vel = Vector3.zero;
GameObject flyingMarker = null;
bool replayWas = false;

void StartFlying(bool fromAir) {
    flying = true;
    rb.useGravity = false;
    rb.interpolation = RigidbodyInterpolation.Interpolate;
    yaw = rb.rotation.eulerAngles.y; roll = 0; pitch = 0;
    vel = rb.linearVelocity + (fromAir ? Vector3.zero : Vector3.up * 6f);
    if (flyingMarker == null) flyingMarker = new GameObject("__FlyCarFlying");
}
void StopFlying(string why) {
    flying = false;
    if (rb != null) rb.useGravity = true;
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    Print("[flycar] " + why);
}

// przejęcie lotu z poprzedniej wersji skryptu (auto w powietrzu bez grawitacji)
rb = FindCarRb();
if (rb != null && !rb.useGravity) { StartFlying(true); Print("[flycar] v2 took over the flight"); }
else Print("[flycar] v2 armed: get in the car and press F9");

MelonLoader.MelonCoroutines.Start(InputLoop());
MelonLoader.MelonCoroutines.Start(PhysicsLoop());

System.Collections.IEnumerator InputLoop() {
    while (flag != null) {
        fwdIn = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        turnIn = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        upIn = (Input.GetKey(KeyCode.Space) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f);
        boost = Input.GetKey(KeyCode.LeftShift);
        if (Input.GetKeyDown(KeyCode.F9)) togglePressed = true;
        yield return null;
    }
}

System.Collections.IEnumerator PhysicsLoop() {
    yield return new WaitForFixedUpdate();
    while (flag != null) {
        if (togglePressed) {
            togglePressed = false;
            if (!flying) {
                rb = FindCarRb();
                if (rb == null) Print("[flycar] not in a car (no active car physics)");
                else { StartFlying(false); Print("[flycar] LIFT OFF"); }
            } else StopFlying("flight off, gravity back");
        }
        // odtwarzanie nagranego lotu (flyrec.cs) przejmuje auto: tu tylko pauza i płynny powrót sterowania po końcu
        bool replay = GameObject.Find("__FlyReplay") != null;
        if (replay) { replayWas = true; }
        else if (replayWas) { replayWas = false; if (rb != null) { yaw = rb.rotation.eulerAngles.y; vel = rb.linearVelocity; pitch = 0; roll = 0; } }
        if (flying && !replay) {
            if (rb == null || rb.isKinematic) StopFlying("left the car, flight off");
            else {
                float dt = Time.fixedDeltaTime;
                float maxSpeed = boost ? 95f : 38f;
                yaw += turnIn * 70f * dt;
                var heading = Quaternion.Euler(0, yaw, 0);
                Vector3 target = heading * Vector3.forward * (fwdIn * maxSpeed) + Vector3.up * (upIn * (boost ? 20f : 12f));
                if (upIn == 0) target.y += Mathf.Sin(Time.time * 1.7f) * 0.4f;
                vel = Vector3.Lerp(vel, target, 1f - Mathf.Exp(-1.8f * dt));
                float fwdSpeed = Vector3.Dot(vel, heading * Vector3.forward);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(fwdSpeed / maxSpeed, -1f, 1f) * 6f - vel.y * 0.5f, 1f - Mathf.Exp(-2.5f * dt));
                roll = Mathf.Lerp(roll, -turnIn * 20f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 15f + 0.3f), 1f - Mathf.Exp(-2.5f * dt));
                rb.useGravity = false;
                rb.linearVelocity = vel;
                // obrót w stronę celu przez prędkość kątową (bez teleportu rotacji)
                var targetRot = Quaternion.Euler(pitch, yaw, roll);
                var delta = targetRot * Quaternion.Inverse(rb.rotation);
                float ang; Vector3 axis;
                delta.ToAngleAxis(out ang, out axis);
                if (ang > 180f) ang -= 360f;
                if (float.IsNaN(axis.x) || Mathf.Abs(ang) < 0.01f) rb.angularVelocity = Vector3.zero;
                else rb.angularVelocity = axis.normalized * (ang * Mathf.Deg2Rad / dt * 0.35f);
            }
        }
        yield return new WaitForFixedUpdate();
    }
    if (flying && rb != null && !rb.isKinematic) rb.useGravity = true;
    if (flyingMarker != null) UnityEngine.Object.Destroy(flyingMarker);
    Print("[flycar] stopped");
}
