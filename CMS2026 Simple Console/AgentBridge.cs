using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Agent Bridge: lokalny port HTTP (tylko 127.0.0.1) dla agenta AI. Domyślnie wyłączony.
    /// Wątek nasłuchu tylko parsuje żądania i czeka; komendy, REPL, UI i zrzuty wykonuje główny wątek
    /// w DevConsoleComponent.Update przez Pump(). Zadanie może trwać kilka klatek (Job.Poll).
    /// Opis: Docs/Design/agentBridge.md.
    /// </summary>
    internal sealed class AgentBridge
    {
        public enum BridgeState { Off, PendingConfirm, On }

        /// <summary>Stan dla rendererów (znacznik w tytule, przycisk w panelu Config).</summary>
        public static BridgeState CurrentState { get; internal set; } = BridgeState.Off;

        /// <summary>Wersja protokołu Bridge (1 = 1.4.0; 2 = 1.5.0: zrzuty, UI, wait, melonlog, testy, quit).</summary>
        public const int ProtocolVersion = 2;

        public static readonly string[] Endpoints =
        {
            "GET /status", "GET /log", "GET /melonlog", "POST /command", "POST /eval",
            "GET /screenshot", "GET /ui/panels", "GET /ui/tree", "GET /ui/find", "POST /ui/click", "POST /ui/scroll", "POST /ui/type", "POST /ui/key",
            "POST /wait", "GET /tests", "POST /test", "POST /quit", "POST /load", "GET /cam", "POST /cam", "GET /ugui/find", "POST /ugui/click"
        };

        public const string WarningText =
            "Agent Bridge opens a local control port. While it is on, any program on this computer that has the access token can run commands and C# code in your game. Turn it off when you are done.";
        public const string TokenFileName = "agent_token.txt";
        public const string TokenHeader = "X-Agent-Token";

        private const int MaxBodyBytes = 256 * 1024;
        private const int MaxHeaderBytes = 16 * 1024;
        internal const int JobTimeoutMs = 30000;
        internal const int MaxJobTimeoutMs = 120000;
        private const int SocketTimeoutMs = 10000;
        private const int LogBufferMax = 5000;
        private const int LogPageMax = 2000;
        private const int MelonInResponseMax = 300;

        // ── Zadania dla głównego wątku ───────────────────────────────────────────
        internal sealed class Job
        {
            public string Kind;      // "command" | "eval" | "screenshot" | "ui/click" | ...
            public string Body;
            public Dictionary<string, string> Query;
            public int State;        // 0 queued, 1 running, 2 abandoned
            public string ResponseJson;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public int TimeoutMs = JobTimeoutMs;

            // Ustawiane na głównym wątku przez wykonawcę
            public Func<bool> Poll;              // zadanie wieloklatkowe: true = koniec (wołane co klatkę)
            public Action OnAbort;               // sprzątanie po przekroczeniu limitu
            public readonly StringBuilder Extra = new StringBuilder();   // dodatkowe pola JSON: ,"x":...
            public readonly List<string> ExtraErrors = new List<string>();
            public Action AfterFinish;           // po wysłaniu odpowiedzi (np. Application.Quit)

            internal Stopwatch Sw;
            internal List<string> Capture;
            internal long MelonFrom;

            public string Q(string key, string def = null) => Query != null && Query.TryGetValue(key, out var v) ? v : def;
            public int QInt(string key, int def) => int.TryParse(Q(key), out int v) ? v : def;
            public float QFloat(string key, float def) => float.TryParse(Q(key), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : def;
            public bool QBool(string key, bool def) { var v = Q(key); if (v == null) return def; v = v.ToLowerInvariant(); return v == "1" || v == "true" || v == "yes" || v == "on"; }
            public void Fail(string reason) { ExtraErrors.Add(reason); }
            public void Field(string name, string rawJson) { Extra.Append(',').Append(JsonStr(name)).Append(':').Append(rawJson); }
        }

        private readonly ConcurrentQueue<Job> _jobs = new ConcurrentQueue<Job>();
        private Job _active;   // zadanie wieloklatkowe w toku (tylko główny wątek)
        private readonly Action<string> _log;
        private readonly string _tokenPath;
        private readonly int _port;
        private byte[] _token;
        private TcpListener _listener;
        private Thread _thread;
        private volatile bool _running;

        // ── Bufor logu konsoli z kursorem ────────────────────────────────────────
        private readonly object _logLock = new object();
        private readonly Queue<string> _logBuffer = new Queue<string>();
        private long _logFirst = 0;     // numer najstarszej linii w buforze
        private long _logNext = 0;      // numer następnej linii

        // ── Lustro logów MelonLoadera (wszystkie mody) ───────────────────────────
        private readonly object _melonLock = new object();
        private readonly Queue<MelonLine> _melonBuffer = new Queue<MelonLine>();
        private long _melonFirst = 0;
        private long _melonNext = 0;
        private Action<MelonLoader.Logging.ColorARGB, MelonLoader.Logging.ColorARGB, string, string> _melonMsg;
        private Action<string, string> _melonWarn;
        private Action<string, string> _melonErr;
        private string _ownSection;

        internal struct MelonLine { public string Time; public string Level; public string Section; public string Text; }

        // ── Przechwytywanie wyjścia żądania (tylko główny wątek) ─────────────────
        private List<string> _capture;

        // ── Status (budowany na głównym wątku, czytany z wątku nasłuchu) ────────
        private volatile string _statusJson = "{}";
        private long _statusTicks = 0;

        private static readonly Regex RichTextTag = new Regex(@"</?(color|b|i|size|u|s|mark|sup|sub|material|quad)(=[^>]*)?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public AgentBridge(int port, string tokenPath, Action<string> log)
        {
            _port = port;
            _tokenPath = tokenPath;
            _log = log;
        }

        public bool IsRunning => _running;
        public int Port => _port;
        public string TokenPath => _tokenPath;

        // ── Start / Stop ─────────────────────────────────────────────────────────
        public bool Start()
        {
            if (_running) return true;
            try
            {
                _token = new byte[32];
                RandomNumberGenerator.Fill(_token);
                File.WriteAllText(_tokenPath, ToHex(_token));

                _listener = new TcpListener(IPAddress.Loopback, _port);
                _listener.Start(4);
                _running = true;

                _thread = new Thread(ListenLoop) { IsBackground = true, Name = "AgentBridge" };
                _thread.Start();
                HookMelonLog();
                return true;
            }
            catch (Exception ex)
            {
                _log($"[AGENT] Failed to start on 127.0.0.1:{_port}: {ex.Message}");
                _running = false;
                try { _listener?.Stop(); } catch { }
                _listener = null;
                DeleteTokenFile();
                return false;
            }
        }

        public void Stop()
        {
            _running = false;
            try { _listener?.Stop(); } catch { }
            _listener = null;
            DeleteTokenFile();
            UnhookMelonLog();

            if (_active != null)
            {
                try { _active.OnAbort?.Invoke(); } catch { }
                _capture = null;
                _active.ResponseJson = ErrorJson("Agent Bridge was turned off.");
                _active.Done.Set();
                _active = null;
            }

            // Zwolnij czekające żądania
            while (_jobs.TryDequeue(out var job))
            {
                job.ResponseJson = ErrorJson("Agent Bridge was turned off.");
                job.Done.Set();
            }
        }

        public void DeleteTokenFile()
        {
            try { if (File.Exists(_tokenPath)) File.Delete(_tokenPath); } catch { }
        }

        // ── Log konsoli: wywoływane z AddLog ─────────────────────────────────────
        public void OnLogLine(string line)
        {
            string plain = StripRichText(line ?? "");
            lock (_logLock)
            {
                _logBuffer.Enqueue($"[{DateTime.Now:HH:mm:ss}] {plain}");
                _logNext++;
                while (_logBuffer.Count > LogBufferMax) { _logBuffer.Dequeue(); _logFirst++; }
            }
            _capture?.Add(plain);
        }

        public long LogCursor { get { lock (_logLock) return _logNext; } }

        public static string StripRichText(string s) => RichTextTag.Replace(s, "");

        /// <summary>Pierwsza linia logu konsoli od kursora pasująca do wzorca (bez znacznika czasu).</summary>
        internal string FindLog(long since, Regex re, out long next)
        {
            lock (_logLock)
            {
                next = _logNext;
                long idx = _logFirst;
                foreach (var l in _logBuffer)
                {
                    if (idx >= since)
                    {
                        string plain = l.Length > 11 && l[0] == '[' && l[9] == ']' ? l.Substring(11) : l;
                        if (re.IsMatch(plain)) return plain;
                    }
                    idx++;
                }
            }
            return null;
        }

        // ── Lustro MelonLoadera ──────────────────────────────────────────────────
        private void HookMelonLog()
        {
            try
            {
                _ownSection = (MelonLoader.Melon<ConsolePlugin>.Instance?.Info?.Name ?? "CMS2027 Simple  Console").Replace(' ', '_');
                _melonMsg = (c1, c2, sec, msg) => AddMelon("I", sec, msg);
                _melonWarn = (sec, msg) => AddMelon("W", sec, msg);
                _melonErr = (sec, msg) => AddMelon("E", sec, msg);
                MelonLoader.MelonLogger.MsgDrawingCallbackHandler += _melonMsg;
                MelonLoader.MelonLogger.WarningCallbackHandler += _melonWarn;
                MelonLoader.MelonLogger.ErrorCallbackHandler += _melonErr;
            }
            catch (Exception ex) { _log("[AGENT] MelonLoader log mirror unavailable: " + ex.Message); }
        }

        private void UnhookMelonLog()
        {
            try
            {
                if (_melonMsg != null) MelonLoader.MelonLogger.MsgDrawingCallbackHandler -= _melonMsg;
                if (_melonWarn != null) MelonLoader.MelonLogger.WarningCallbackHandler -= _melonWarn;
                if (_melonErr != null) MelonLoader.MelonLogger.ErrorCallbackHandler -= _melonErr;
            }
            catch { }
            _melonMsg = null; _melonWarn = null; _melonErr = null;
        }

        private void AddMelon(string level, string section, string text)
        {
            var ml = new MelonLine { Time = DateTime.Now.ToString("HH:mm:ss.fff"), Level = level, Section = section ?? "", Text = text ?? "" };
            lock (_melonLock)
            {
                _melonBuffer.Enqueue(ml);
                _melonNext++;
                while (_melonBuffer.Count > LogBufferMax) { _melonBuffer.Dequeue(); _melonFirst++; }
            }
        }

        public long MelonCursor { get { lock (_melonLock) return _melonNext; } }

        internal static string FormatMelon(MelonLine l)
        {
            string lvl = l.Level == "W" ? "[WARN] " : l.Level == "E" ? "[ERROR] " : "";
            return string.IsNullOrEmpty(l.Section) ? $"[{l.Time}] {lvl}{l.Text}" : $"[{l.Time}] [{l.Section}] {lvl}{l.Text}";
        }

        private bool IsOwn(MelonLine l) => _ownSection != null && l.Section == _ownSection;

        /// <summary>Linie MelonLoadera od kursora (bez linii samej konsoli, gdy skipOwn).</summary>
        internal List<MelonLine> MelonSince(long since, int max, bool skipOwn, out long next)
        {
            var res = new List<MelonLine>();
            lock (_melonLock)
            {
                next = _melonNext;
                long idx = _melonFirst;
                foreach (var l in _melonBuffer)
                {
                    if (idx >= since && res.Count < max && !(skipOwn && IsOwn(l))) res.Add(l);
                    idx++;
                }
            }
            return res;
        }

        internal string FindMelon(long since, Regex re)
        {
            lock (_melonLock)
            {
                long idx = _melonFirst;
                foreach (var l in _melonBuffer)
                {
                    if (idx >= since && !IsOwn(l))
                    {
                        string f = FormatMelon(l);
                        if (re.IsMatch(f)) return f;
                    }
                    idx++;
                }
            }
            return null;
        }

        // ── Status: ustawiany z głównego wątku ───────────────────────────────────
        public void SetStatus(string json)
        {
            _statusJson = json;
            Interlocked.Exchange(ref _statusTicks, Stopwatch.GetTimestamp());
        }

        // ── Pump: główny wątek; zadanie wieloklatkowe albo jedno nowe na klatkę ──
        public void Pump(Action<Job> execute)
        {
            if (_active != null)
            {
                var a = _active;
                bool done;
                try { done = a.Poll == null || a.Poll(); }
                catch (Exception ex) { a.Fail(ex.GetType().Name + ": " + ex.Message); done = true; }
                if (!done && a.Sw.ElapsedMilliseconds > a.TimeoutMs)
                {
                    try { a.OnAbort?.Invoke(); } catch { }
                    a.Fail($"Timed out after {a.TimeoutMs / 1000} s in the game; the rest of its output goes to /log.");
                    done = true;
                }
                if (done) { _active = null; Finish(a); }
                return;
            }

            if (!_jobs.TryDequeue(out var job)) return;
            if (Interlocked.CompareExchange(ref job.State, 1, 0) != 0) return; // porzucone (timeout)

            job.Sw = Stopwatch.StartNew();
            job.Capture = new List<string>();
            job.MelonFrom = MelonCursor;
            _capture = job.Capture;
            try { execute(job); }
            catch (Exception ex) { job.Fail(ex.GetType().Name + ": " + ex.Message); job.Poll = null; }

            if (job.Poll != null) _active = job;   // dalej w następnych klatkach
            else Finish(job);
        }

        /// <summary>Zadanie od samej konsoli (np. autoload zapisu), bez czekającego klienta HTTP.</summary>
        internal void EnqueueInternal(string kind, Dictionary<string, string> query)
        {
            var job = new Job { Kind = kind, Body = "", Query = query ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) };
            job.TimeoutMs = MaxJobTimeoutMs;
            _jobs.Enqueue(job);
        }

        private void Finish(Job job)
        {
            var lines = job.Capture;
            _capture = null;
            job.Sw.Stop();

            var output = new List<string>();
            var errors = new List<string>();
            var exceptions = new List<string>();
            bool afterRuntimeEx = false;
            foreach (var l in lines)
            {
                if (l.StartsWith("[AGENT]")) continue;
                output.Add(l);
                bool isErr = l.StartsWith("[ERR]") || l.StartsWith("[?] Unknown command")
                          || l.StartsWith("[REPL] Compile error") || l.StartsWith("[REPL] Runtime exception")
                          || l.StartsWith("[REPL] REPL is not active") || l.StartsWith("[runfile] File not found");
                if (isErr || afterRuntimeEx) errors.Add(l);
                afterRuntimeEx = l.StartsWith("[REPL] Runtime exception");
                if (l.StartsWith("[Unity:EXC]") || l.StartsWith("[Unity:ERR]")) exceptions.Add(l);
            }
            errors.AddRange(job.ExtraErrors);

            var melon = MelonSince(job.MelonFrom, MelonInResponseMax, true, out long melonNext);
            var melonLines = new List<string>();
            foreach (var m in melon)
            {
                melonLines.Add(FormatMelon(m));
                if (m.Level == "E") exceptions.Add(FormatMelon(m));
            }

            var sb = new StringBuilder();
            sb.Append("{\"ok\":").Append(errors.Count == 0 ? "true" : "false");
            sb.Append(",\"output\":"); AppendArray(sb, output);
            sb.Append(",\"errors\":"); AppendArray(sb, errors);
            sb.Append(",\"ms\":").Append(job.Sw.ElapsedMilliseconds);
            sb.Append(",\"logCursor\":").Append(LogCursor);
            sb.Append(",\"melon\":"); AppendArray(sb, melonLines);
            sb.Append(",\"melonCursor\":").Append(melonNext);
            sb.Append(",\"exceptions\":"); AppendArray(sb, exceptions);
            sb.Append(job.Extra);
            sb.Append('}');
            job.ResponseJson = sb.ToString();
            job.Done.Set();

            try { job.AfterFinish?.Invoke(); } catch { }
        }

        // ── Wątek nasłuchu ───────────────────────────────────────────────────────
        private void ListenLoop()
        {
            while (_running)
            {
                TcpClient client;
                try { client = _listener.AcceptTcpClient(); }
                catch { break; } // Stop() zamyka listener

                try { HandleClient(client); }
                catch { }
                finally { try { client.Close(); } catch { } }
            }
        }

        private void HandleClient(TcpClient client)
        {
            client.ReceiveTimeout = SocketTimeoutMs;
            client.SendTimeout = SocketTimeoutMs;
            var stream = client.GetStream();

            // ── Nagłówki ──
            var head = new List<byte>(1024);
            while (true)
            {
                int b = stream.ReadByte();
                if (b < 0) return;
                head.Add((byte)b);
                int n = head.Count;
                if (n >= 4 && head[n - 4] == '\r' && head[n - 3] == '\n' && head[n - 2] == '\r' && head[n - 1] == '\n') break;
                if (n > MaxHeaderBytes) { Respond(stream, 431, ErrorJson("Headers too large.")); return; }
            }

            string[] headLines = Encoding.ASCII.GetString(head.ToArray(), 0, head.Count - 4).Split(new[] { "\r\n" }, StringSplitOptions.None);
            string[] reqLine = headLines[0].Split(' ');
            if (reqLine.Length < 2) { Respond(stream, 400, ErrorJson("Bad request line.")); return; }
            string method = reqLine[0].ToUpperInvariant();
            string target = reqLine[1];

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < headLines.Length; i++)
            {
                int c = headLines[i].IndexOf(':');
                if (c > 0) headers[headLines[i].Substring(0, c).Trim()] = headLines[i].Substring(c + 1).Trim();
            }

            // ── Bezpieczeństwo: brak żądań z przeglądarki, Host lokalny, token ──
            if (headers.ContainsKey("Origin")) { Respond(stream, 403, ErrorJson("Browser requests are not allowed.")); return; }
            if (headers.TryGetValue("Host", out string host) && !IsLocalHost(host)) { Respond(stream, 403, ErrorJson("Bad Host header.")); return; }
            if (!headers.TryGetValue(TokenHeader, out string tok) || !TokenMatches(tok)) { Respond(stream, 401, ErrorJson($"Missing or wrong {TokenHeader}. Read it from {TokenFileName} in the mod folder.")); return; }

            // ── Treść ──
            int len = 0;
            if (headers.TryGetValue("Transfer-Encoding", out _)) { Respond(stream, 411, ErrorJson("Chunked body not supported; send Content-Length.")); return; }
            if (headers.TryGetValue("Content-Length", out string cl) && (!int.TryParse(cl, out len) || len < 0)) { Respond(stream, 400, ErrorJson("Bad Content-Length.")); return; }
            if (len > MaxBodyBytes) { Respond(stream, 413, ErrorJson($"Body too large (max {MaxBodyBytes / 1024} KB).")); return; }

            if (len > 0 && headers.TryGetValue("Expect", out string expect) && expect.Equals("100-continue", StringComparison.OrdinalIgnoreCase))
            {
                byte[] cont = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                stream.Write(cont, 0, cont.Length);
            }

            byte[] body = new byte[len];
            int read = 0;
            while (read < len)
            {
                int n = stream.Read(body, read, len - read);
                if (n <= 0) return;
                read += n;
            }
            string bodyText = Encoding.UTF8.GetString(body);

            // ── Routing ──
            string path = target;
            string query = "";
            int q = target.IndexOf('?');
            if (q >= 0) { path = target.Substring(0, q); query = target.Substring(q + 1); }
            path = path.TrimEnd('/').ToLowerInvariant();
            var qd = ParseQuery(query);

            switch (path)
            {
                case "/status":
                    Respond(stream, 200, StatusJson());
                    return;

                case "/log":
                    Respond(stream, 200, LogJson(qd));
                    return;

                case "/melonlog":
                    Respond(stream, 200, MelonLogJson(qd));
                    return;

                case "/command":
                case "/eval":
                case "/ui/click":
                case "/ui/scroll":
                case "/ui/type":
                case "/ui/key":
                case "/wait":
                case "/test":
                case "/quit":
                case "/load":
                case "/ugui/click":
                    if (method != "POST") { Respond(stream, 405, ErrorJson("Use POST.")); return; }
                    if ((path == "/command" || path == "/eval") && string.IsNullOrWhiteSpace(bodyText)) { Respond(stream, 400, ErrorJson("Empty body.")); return; }
                    RunJob(stream, path, bodyText, qd);
                    return;

                case "/screenshot":
                case "/ui/panels":
                case "/ui/tree":
                case "/ui/find":
                case "/tests":
                case "/cam":
                case "/ugui/find":
                    RunJob(stream, path, bodyText, qd);
                    return;

                default:
                    Respond(stream, 404, ErrorJson("Unknown endpoint. Available: " + string.Join(", ", Endpoints) + "."));
                    return;
            }
        }

        private void RunJob(NetworkStream stream, string path, string bodyText, Dictionary<string, string> qd)
        {
            var job = new Job { Kind = path.Substring(1), Body = bodyText, Query = qd };
            job.TimeoutMs = JobTimeoutFor(job);
            _jobs.Enqueue(job);
            // Oczekiwanie: limit zadania + zapas na odebranie (gra może być w trakcie innego zadania)
            if (job.Done.Wait(job.TimeoutMs + 5000))
            {
                Respond(stream, 200, job.ResponseJson);
                return;
            }
            bool neverStarted = Interlocked.CompareExchange(ref job.State, 2, 0) == 0;
            Respond(stream, 504, ErrorJson(neverStarted
                ? $"Timeout: the game did not pick up the request in {job.TimeoutMs / 1000 + 5} s (loading, frozen or busy with another request?). Nothing was run."
                : "Timeout: the request is still running in the game. Check /log for its output."));
        }

        private static int JobTimeoutFor(Job job)
        {
            // /wait i /test: timeout w sekundach z zapytania; /eval: _timeout (skrypty z Async)
            string key = job.Kind == "eval" ? "_timeout" : "timeout";
            if (job.Kind == "load") return MaxJobTimeoutMs;
            if (job.Kind == "wait" || job.Kind == "test" || job.Kind == "eval")
            {
                float s = job.QFloat(key, job.Kind == "wait" ? 30f : JobTimeoutMs / 1000f);
                int ms = (int)(s * 1000f) + (job.Kind == "wait" ? 1000 : 0);   // /wait sam kończy się po limicie; zapas na odpowiedź
                return Math.Clamp(ms, 1000, MaxJobTimeoutMs + 1000);
            }
            return JobTimeoutMs;
        }

        internal static Dictionary<string, string> ParseQuery(string query)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return d;
            foreach (var part in query.Split('&'))
            {
                if (part.Length == 0) continue;
                int eq = part.IndexOf('=');
                string k = eq < 0 ? part : part.Substring(0, eq);
                string v = eq < 0 ? "" : part.Substring(eq + 1);
                try { k = Uri.UnescapeDataString(k.Replace('+', ' ')); v = Uri.UnescapeDataString(v.Replace('+', ' ')); } catch { }
                d[k] = v;
            }
            return d;
        }

        // ── Odpowiedzi ───────────────────────────────────────────────────────────
        private string StatusJson()
        {
            long ticks = Interlocked.Read(ref _statusTicks);
            long agoMs = ticks == 0 ? -1 : (long)((Stopwatch.GetTimestamp() - ticks) * 1000.0 / Stopwatch.Frequency);
            string s = _statusJson;
            // status z głównego wątku + świeżość (duże ms = gra nie odświeża klatek, np. ładowanie)
            string inner = s.Length > 2 ? s.Substring(1, s.Length - 2) + "," : "";
            return "{\"ok\":true," + inner + "\"melonCursor\":" + MelonCursor + ",\"busy\":" + (_active != null ? "true" : "false") + ",\"statusAgeMs\":" + agoMs + "}";
        }

        private string LogJson(Dictionary<string, string> qd)
        {
            long since = 0;
            int max = 500;
            if (qd.TryGetValue("since", out var sv)) long.TryParse(sv, out since);
            if (qd.TryGetValue("max", out var mv) && int.TryParse(mv, out int m)) max = Math.Clamp(m, 1, LogPageMax);

            var lines = new List<string>();
            long first, next, from;
            lock (_logLock)
            {
                first = _logFirst;
                next = _logNext;
                from = since < 0 ? Math.Max(first, next + since) : Math.Max(since, first); // since<0 = ostatnie N linii
                long idx = first;
                foreach (var l in _logBuffer)
                {
                    if (idx >= from && lines.Count < max) lines.Add(l);
                    idx++;
                }
            }

            var sb = new StringBuilder();
            sb.Append("{\"ok\":true,\"from\":").Append(from);
            sb.Append(",\"next\":").Append(from + lines.Count);
            sb.Append(",\"end\":").Append(next);
            sb.Append(",\"truncated\":").Append(since >= 0 && since < first ? "true" : "false");
            sb.Append(",\"lines\":"); AppendArray(sb, lines);
            sb.Append('}');
            return sb.ToString();
        }

        private string MelonLogJson(Dictionary<string, string> qd)
        {
            long since = -50;
            int max = 500;
            if (qd.TryGetValue("since", out var sv)) long.TryParse(sv, out since);
            if (qd.TryGetValue("max", out var mv) && int.TryParse(mv, out int m)) max = Math.Clamp(m, 1, LogPageMax);
            Regex grep = null;
            if (qd.TryGetValue("grep", out var g) && g.Length > 0)
            {
                try { grep = new Regex(g, RegexOptions.IgnoreCase); }
                catch (Exception ex) { return ErrorJson("Bad grep regex: " + ex.Message); }
            }
            string mod = qd.TryGetValue("mod", out var md) && md.Length > 0 ? md : null;
            bool skipOwn = qd.TryGetValue("own", out var ow) && ow == "0";

            var lines = new List<string>();
            long first, next, from, scannedTo;
            lock (_melonLock)
            {
                first = _melonFirst;
                next = _melonNext;
                from = since < 0 ? Math.Max(first, next + since) : Math.Max(since, first);
                long idx = first;
                scannedTo = from;
                foreach (var l in _melonBuffer)
                {
                    if (idx >= from)
                    {
                        if (lines.Count >= max) break;
                        scannedTo = idx + 1;
                        if (skipOwn && IsOwn(l)) { idx++; continue; }
                        if (mod != null && l.Section.IndexOf(mod, StringComparison.OrdinalIgnoreCase) < 0) { idx++; continue; }
                        string f = FormatMelon(l);
                        if (grep == null || grep.IsMatch(f)) lines.Add(f);
                    }
                    idx++;
                }
                if (lines.Count < max) scannedTo = next;
            }

            var sb = new StringBuilder();
            sb.Append("{\"ok\":true,\"from\":").Append(from);
            sb.Append(",\"next\":").Append(scannedTo);
            sb.Append(",\"end\":").Append(next);
            sb.Append(",\"truncated\":").Append(since >= 0 && since < first ? "true" : "false");
            sb.Append(",\"lines\":"); AppendArray(sb, lines);
            sb.Append('}');
            return sb.ToString();
        }

        private static void Respond(NetworkStream stream, int code, string json)
        {
            string reason = code switch
            {
                200 => "OK", 400 => "Bad Request", 401 => "Unauthorized", 403 => "Forbidden", 404 => "Not Found",
                405 => "Method Not Allowed", 411 => "Length Required", 413 => "Payload Too Large",
                431 => "Request Header Fields Too Large", 504 => "Gateway Timeout", _ => "Error"
            };
            byte[] body = Encoding.UTF8.GetBytes(json + "\n");
            string head = $"HTTP/1.1 {code} {reason}\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
            byte[] h = Encoding.ASCII.GetBytes(head);
            stream.Write(h, 0, h.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        internal static string ErrorJson(string message) => "{\"ok\":false,\"error\":" + JsonStr(message) + "}";

        // ── Pomocnicze ───────────────────────────────────────────────────────────
        private bool TokenMatches(string candidate)
        {
            var t = _token;
            if (t == null || candidate == null) return false;
            byte[] given = Encoding.ASCII.GetBytes(candidate.Trim().ToLowerInvariant());
            byte[] expected = Encoding.ASCII.GetBytes(ToHex(t));
            return given.Length == expected.Length && CryptographicOperations.FixedTimeEquals(given, expected);
        }

        private bool IsLocalHost(string host)
        {
            string h = host.Trim().ToLowerInvariant();
            return h == $"127.0.0.1:{_port}" || h == $"localhost:{_port}" || h == "127.0.0.1" || h == "localhost";
        }

        private static string ToHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        internal static void AppendArray(StringBuilder sb, IEnumerable<string> items)
        {
            sb.Append('[');
            bool first = true;
            foreach (var i in items)
            {
                if (!first) sb.Append(',');
                sb.Append(JsonStr(i));
                first = false;
            }
            sb.Append(']');
        }

        internal static string JsonStr(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
