// land.cs: DeLorean podlatuje i ląduje w punkcie (x, z), przodem w stronę yaw (stopnie). Smugi z tylnych świateł w locie. Zmienia stan: przesuwa auto na stałe.
// game.sh eval land.cs x=-5.4 z=17 yaw=180 secs=9 [car=car_delorean-deadbob777]
var car = FindCar(Arg("car", "car_delorean-deadbob777")); if (car == null) { Print("no car"); return; }
var root = car.GetModel().transform.parent;
Behaviour net = null;
foreach (var cp in root.GetComponents<Component>()) if (cp != null && cp.GetIl2CppType().Name == "NetworkTransform") net = cp.TryCast<Behaviour>();
bool netWas = net != null && net.enabled; if (net != null) net.enabled = false;
Vector3 p0 = root.position; Quaternion r0 = root.rotation;
Vector3 fa = root.forward; fa.y = 0; fa.Normalize();
Quaternion fix = Quaternion.Inverse(Quaternion.LookRotation(fa)) * r0;   // korzeń względem kierunku jazdy
RaycastHit h; var target = new Vector3(ArgFloat("x", -5.4f), 0f, ArgFloat("z", 17f));
float groundY = Physics.Raycast(target + Vector3.up * 30f, Vector3.down, out h, 60f) ? h.point.y : 0f;
target.y = groundY + (p0.y - (Physics.Raycast(p0 + Vector3.up * 3f, Vector3.down, out h, 10f, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(root) ? h.point.y : p0.y));
Quaternion qEnd = Quaternion.Euler(0f, ArgFloat("yaw", 180f), 0f) * fix;
float secs = ArgFloat("secs", 9f), alt = ArgFloat("alt", 14f);
Vector3 hoverA = p0 + Vector3.up * 2.5f, hoverB = target + Vector3.up * 3f;
Vector3 c1 = hoverA + Vector3.up * alt + (target - p0).normalized * 6f, c2 = hoverB + Vector3.up * alt - (target - p0).normalized * 6f;
Vector3 Bez(float u) { float v = 1f - u; return v * v * v * hoverA + 3f * v * v * u * c1 + 3f * v * u * u * c2 + u * u * u * hoverB; }
if (Vars.ContainsKey("cmd_trails")) ((Action<string[]>)Vars["cmd_trails"])(new[] { "claude_trails", (secs + 1f).ToString(System.Globalization.CultureInfo.InvariantCulture), "red", root.name });
System.Collections.IEnumerator Go()
{
    float t0 = Time.time, tUp = 1.5f, tDown = 2.5f, tFly = secs - tUp - tDown;
    Quaternion q = r0;
    while (true)
    {
        float t = Time.time - t0; if (t > secs) break;
        Vector3 pos; Quaternion want;
        if (t < tUp) { float u = Mathf.SmoothStep(0f, 1f, t / tUp); pos = Vector3.Lerp(p0, hoverA, u); want = r0; }
        else if (t < tUp + tFly)
        {
            float u = Mathf.SmoothStep(0f, 1f, (t - tUp) / tFly); pos = Bez(u);
            Vector3 d = Bez(Mathf.Min(1f, u + 0.02f)) - Bez(Mathf.Max(0f, u - 0.02f)); Vector3 flat = new Vector3(d.x, 0f, d.z);
            want = flat.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(flat.normalized) * fix : q;
            if (u > 0.8f) want = Quaternion.Slerp(want, qEnd, (u - 0.8f) / 0.2f);
        }
        else { float u = Mathf.SmoothStep(0f, 1f, (t - tUp - tFly) / tDown); pos = Vector3.Lerp(hoverB, target, u); want = qEnd; }
        q = Quaternion.Slerp(q, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
        root.SetPositionAndRotation(pos, q);
        yield return null;
    }
    root.SetPositionAndRotation(target, qEnd);
    yield return Frames(2);
    if (net != null) net.enabled = netWas;
    yield return new WaitForSeconds(1f);
    Result(new { landed = target, now = root.position, moved = (root.position - target).magnitude, groundY });
}
Async(Go());
