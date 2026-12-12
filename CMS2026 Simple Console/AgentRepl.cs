using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Pomocniki REPL dostępne w każdym skrypcie bez prefiksu (szablon ma `using static CMS2026SimpleConsole.AgentRepl;`).
    /// Od 1.5.0. Głównie dla agentów przez Agent Bridge, ale działają też w runfile/eval gracza.
    /// Tylko główny wątek (skrypty REPL i tak tam działają).
    /// </summary>
    public static class AgentRepl
    {
        // ── Argumenty skryptu (/eval?k=v, game.sh eval plik.cs k=v) ─────────────
        private static Dictionary<string, string> _args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Argumenty bieżącego skryptu (klucz bez rozróżniania wielkości liter). Puste poza Bridge.</summary>
        public static Dictionary<string, string> Args => _args;

        public static string Arg(string key, string def = null) => key != null && _args.TryGetValue(key, out var v) ? v : def;
        public static int ArgInt(string key, int def = 0) => int.TryParse(Arg(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : def;
        public static float ArgFloat(string key, float def = 0f) => float.TryParse(Arg(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : def;
        public static bool ArgBool(string key, bool def = false)
        {
            var v = Arg(key);
            if (v == null) return def;
            v = v.Trim().ToLowerInvariant();
            return v == "" || v == "1" || v == "true" || v == "yes" || v == "on";
        }

        // ── Stan między skryptami ───────────────────────────────────────────────
        /// <summary>Słownik żywy przez całą sesję gry (do restartu). Obiekty Unity mogą w nim zostać zniszczone (sprawdzaj `== null`).</summary>
        public static Dictionary<string, object> Vars { get; } = new Dictionary<string, object>();

        // ── Folder wyjścia ──────────────────────────────────────────────────────
        private static string _outDir;

        /// <summary>Folder na pliki skryptu (zrzuty, PNG). Agent podaje go w /eval?_out=…; domyślnie Mods/CMS2026SimpleConsole/AgentShots.</summary>
        public static string OutDir => _outDir ?? DefaultOutDir;

        internal static string DefaultOutDir => Path.Combine(ConsolePlugin.ModDir ?? ".", "CMS2026SimpleConsole", "AgentShots");

        /// <summary>Pełna ścieżka pliku w OutDir (ścieżka absolutna zostaje bez zmian); tworzy folder.</summary>
        public static string OutPath(string file)
        {
            if (string.IsNullOrWhiteSpace(file)) file = "out_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
            string p = Path.IsPathRooted(file) ? file : Path.Combine(OutDir, file);
            string dir = Path.GetDirectoryName(p);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            return p;
        }

        // ── Wynik jako dane (pole "result" w odpowiedzi /eval) ──────────────────
        internal static string ResultJson;

        /// <summary>Ustawia pole "result" odpowiedzi /eval (liczby, tekst, bool, listy, słowniki, Vector2/3, Rect; reszta jako ToString). Ostatnie wywołanie wygrywa.</summary>
        public static void Result(object value) { ResultJson = ToJson(value, 0); }

        // ── Skrypty wieloklatkowe ───────────────────────────────────────────────
        internal static int Pending;
        internal static Action<string> LogFn;

        /// <summary>
        /// Uruchamia korutynę (np. lokalną funkcję `System.Collections.IEnumerator Go() { yield return null; ... }`).
        /// Przez Bridge odpowiedź /eval czeka, aż wszystkie korutyny Async się skończą (limit _timeout, domyślnie 30 s).
        /// Wyjątek w korutynie trafia do errors jak "[REPL] Runtime exception".
        /// </summary>
        public static void Async(IEnumerator routine)
        {
            if (routine == null) return;
            Pending++;
            MelonLoader.MelonCoroutines.Start(RunGuarded(routine));
        }

        private static IEnumerator RunGuarded(IEnumerator r)
        {
            try
            {
                while (true)
                {
                    object cur;
                    try
                    {
                        if (!r.MoveNext()) break;
                        cur = r.Current;
                    }
                    catch (Exception ex)
                    {
                        LogFn?.Invoke("[REPL] Runtime exception (Async): " + ex.Message);
                        LogFn?.Invoke("[REPL] " + ex.StackTrace?.Split('\n')[0]);
                        break;
                    }
                    yield return cur;
                }
            }
            finally { Pending = Math.Max(0, Pending - 1); }
        }

        /// <summary>Do użycia w korutynie Async: `yield return Frames(3);`.</summary>
        public static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // ── Stan gry ────────────────────────────────────────────────────────────
        /// <summary>True, gdy gracz jest w grze (istnieje TimeManager), jak "inGame" w /status.</summary>
        public static bool InGame => UnityEngine.Object.FindObjectOfType<Il2CppCMS.Core.TimeManagement.TimeManager>() != null;

        // ── Predykat dla /wait?expr (wewnętrzne) ────────────────────────────────
        internal static Func<bool> WaitPredicate;

        /// <summary>Wewnętrzne: używane przez /wait z wyrażeniem C#. Nie wołaj ze skryptów.</summary>
        public static void __SetWaitPredicate(Func<bool> predicate) { WaitPredicate = predicate; }

        // ── Kontekst żądania (ustawia Bridge) ───────────────────────────────────
        internal static void BeginRequest(Dictionary<string, string> args, string outDir)
        {
            _args = args ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _outDir = string.IsNullOrWhiteSpace(outDir) ? null : outDir;
            ResultJson = null;
        }

        internal static void EndRequest()
        {
            _args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _outDir = null;
        }

        // ── Render z kamery ─────────────────────────────────────────────────────
        /// <summary>
        /// Render z tymczasowej kamery do PNG: pozycja, punkt, na który patrzy, plik (względny = w OutDir).
        /// `frames` renderów pod TAA/historię po przeskoku kamery. Zwraca pełną ścieżkę pliku.
        /// </summary>
        public static string RenderView(Vector3 pos, Vector3 lookAt, string file, float fov = 40f, int w = 1280, int h = 800, int frames = 8)
        {
            string path = OutPath(file);
            var go = new GameObject("agent_render_cam");
            RenderTexture rt = null;
            Texture2D tex = null;
            var prev = RenderTexture.active;
            try
            {
                var cam = go.AddComponent<Camera>();
                var main = Camera.main;
                if (main != null) { cam.CopyFrom(main); }
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.05f;
                go.transform.position = pos;
                go.transform.LookAt(lookAt);
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.enabled = false;
                for (int i = 0; i < Math.Max(1, frames); i++) cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
                cam.targetTexture = null;
                return path;
            }
            finally
            {
                RenderTexture.active = prev;
                if (tex != null) UnityEngine.Object.Destroy(tex);
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
                UnityEngine.Object.Destroy(go);
            }
        }

        /// <summary>Zapis dowolnej tekstury (też nieczytelnej i RenderTexture) do PNG przez blit. Zwraca pełną ścieżkę.</summary>
        public static string SaveTex(Texture texture, string file, int maxSize = 0)
        {
            if (texture == null) throw new ArgumentNullException(nameof(texture));
            string path = OutPath(file);
            int w = texture.width, h = texture.height;
            if (maxSize > 0 && Math.Max(w, h) > maxSize)
            {
                float s = maxSize / (float)Math.Max(w, h);
                w = Math.Max(1, (int)(w * s)); h = Math.Max(1, (int)(h * s));
            }
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Texture2D t2 = null;
            try
            {
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                t2 = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                t2.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                t2.Apply();
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(t2));
                return path;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (t2 != null) UnityEngine.Object.Destroy(t2);
            }
        }

        // ── Auta i materiały ────────────────────────────────────────────────────
        /// <summary>Pierwszy CarLoader z modelem o danym CarID (np. "car_ferrari458"); null, gdy brak.</summary>
        public static Il2CppCMS.Core.Car.CarLoader FindCar(string carId)
        {
            foreach (var cl in UnityEngine.Object.FindObjectsOfType<Il2CppCMS.Core.Car.CarLoader>())
            {
                if (cl == null) continue;
                if (!string.Equals(cl.CarID, carId, StringComparison.OrdinalIgnoreCase)) continue;
                if (cl.GetModel() != null) return cl;
            }
            return null;
        }

        /// <summary>Opis materiału w kilku liniach: shader, kolejka, słowa kluczowe, tekstury ze skalą i rozmiarem.</summary>
        public static string MatInfo(Material m)
        {
            if (m == null) return "null material";
            var sb = new StringBuilder();
            sb.Append("material ").Append(m.name).Append(" | shader ").Append(m.shader != null ? m.shader.name : "null").Append(" | queue ").Append(m.renderQueue);
            try
            {
                string[] kw = m.shaderKeywords;
                sb.Append("\n  keywords: ").Append(kw == null || kw.Length == 0 ? "-" : string.Join(" ", kw));
            }
            catch { }
            try
            {
                string[] props = m.GetTexturePropertyNames();
                foreach (var p in props)
                {
                    var t = m.GetTexture(p);
                    if (t == null) continue;
                    var sc = m.GetTextureScale(p);
                    var of = m.GetTextureOffset(p);
                    sb.Append("\n  ").Append(p).Append(" = ").Append(t.name).Append(' ').Append(t.width).Append('x').Append(t.height);
                    if (sc != Vector2.one || of != Vector2.zero) sb.Append(" scale ").Append(sc.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(',').Append(sc.y.ToString("0.###", CultureInfo.InvariantCulture)).Append(" offset ").Append(of.x.ToString("0.###", CultureInfo.InvariantCulture)).Append(',').Append(of.y.ToString("0.###", CultureInfo.InvariantCulture));
                }
            }
            catch { }
            return sb.ToString();
        }

        // ── JSON ────────────────────────────────────────────────────────────────
        internal static string ToJson(object v, int depth)
        {
            if (v == null) return "null";
            if (depth > 8) return AgentBridge.JsonStr(v.ToString());
            switch (v)
            {
                case string s: return AgentBridge.JsonStr(s);
                case bool b: return b ? "true" : "false";
                case int or long or short or byte or uint or ulong or ushort or sbyte: return Convert.ToString(v, CultureInfo.InvariantCulture);
                case float f: return float.IsFinite(f) ? f.ToString("R", CultureInfo.InvariantCulture) : AgentBridge.JsonStr(f.ToString(CultureInfo.InvariantCulture));
                case double d: return double.IsFinite(d) ? d.ToString("R", CultureInfo.InvariantCulture) : AgentBridge.JsonStr(d.ToString(CultureInfo.InvariantCulture));
                case decimal m: return m.ToString(CultureInfo.InvariantCulture);
                case Vector2 v2: return "[" + ToJson(v2.x, 0) + "," + ToJson(v2.y, 0) + "]";
                case Vector3 v3: return "[" + ToJson(v3.x, 0) + "," + ToJson(v3.y, 0) + "," + ToJson(v3.z, 0) + "]";
                case Rect r: return "{\"x\":" + ToJson(r.x, 0) + ",\"y\":" + ToJson(r.y, 0) + ",\"w\":" + ToJson(r.width, 0) + ",\"h\":" + ToJson(r.height, 0) + "}";
                case IDictionary dict:
                    {
                        var sb = new StringBuilder("{");
                        bool first = true;
                        foreach (DictionaryEntry e in dict)
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            sb.Append(AgentBridge.JsonStr(Convert.ToString(e.Key, CultureInfo.InvariantCulture))).Append(':').Append(ToJson(e.Value, depth + 1));
                        }
                        return sb.Append('}').ToString();
                    }
                case IEnumerable seq:
                    {
                        var sb = new StringBuilder("[");
                        bool first = true;
                        foreach (var e in seq)
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            sb.Append(ToJson(e, depth + 1));
                        }
                        return sb.Append(']').ToString();
                    }
                default:
                    var t = v.GetType();
                    if (t.IsGenericType && t.FullName != null && t.FullName.StartsWith("System.ValueTuple"))
                    {
                        var sb = new StringBuilder("[");
                        var fields = t.GetFields();
                        for (int i = 0; i < fields.Length; i++) { if (i > 0) sb.Append(','); sb.Append(ToJson(fields[i].GetValue(v), depth + 1)); }
                        return sb.Append(']').ToString();
                    }
                    if (t.FullName != null && t.FullName.Contains("AnonymousType") || (t.Name.StartsWith("<>f__AnonymousType")))
                    {
                        var sb = new StringBuilder("{");
                        bool first = true;
                        foreach (var p in t.GetProperties())
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            sb.Append(AgentBridge.JsonStr(p.Name)).Append(':').Append(ToJson(p.GetValue(v), depth + 1));
                        }
                        return sb.Append('}').ToString();
                    }
                    return AgentBridge.JsonStr(v.ToString());
            }
        }
    }
}
