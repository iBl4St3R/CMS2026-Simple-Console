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
    /// Wątek nasłuchu tylko parsuje żądania i czeka; komendy i REPL wykonuje główny wątek
    /// w DevConsoleComponent.Update przez Pump(). Opis: Docs/Design/agentBridge.md.
    /// </summary>
    internal sealed class AgentBridge
    {
        public enum BridgeState { Off, PendingConfirm, On }

        /// <summary>Stan dla rendererów (znacznik w tytule, przycisk w panelu Config).</summary>
        public static BridgeState CurrentState { get; internal set; } = BridgeState.Off;

        public const string WarningText =
            "Agent Bridge opens a local control port. While it is on, any program on this computer that has the access token can run commands and C# code in your game. Turn it off when you are done.";
        public const string TokenFileName = "agent_token.txt";
        public const string TokenHeader = "X-Agent-Token";

        private const int MaxBodyBytes = 256 * 1024;
        private const int MaxHeaderBytes = 16 * 1024;
        private const int JobTimeoutMs = 30000;
        private const int SocketTimeoutMs = 10000;
        private const int LogBufferMax = 5000;
        private const int LogPageMax = 2000;

        // ── Zadania dla głównego wątku ───────────────────────────────────────────
        internal sealed class Job
        {
            public string Kind;      // "command" | "eval"
            public string Body;
            public int State;        // 0 queued, 1 running, 2 abandoned
            public string ResponseJson;
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
        }

        private readonly ConcurrentQueue<Job> _jobs = new ConcurrentQueue<Job>();
        private readonly Action<string> _log;
        private readonly string _tokenPath;
        private readonly int _port;
        private byte[] _token;
        private TcpListener _listener;
        private Thread _thread;
        private volatile bool _running;

        // ── Bufor logu z kursorem ────────────────────────────────────────────────
        private readonly object _logLock = new object();
        private readonly Queue<string> _logBuffer = new Queue<string>();
        private long _logFirst = 0;     // numer najstarszej linii w buforze
        private long _logNext = 0;      // numer następnej linii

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

        // ── Log: wywoływane z AddLog ─────────────────────────────────────────────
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

        // ── Status: ustawiany z głównego wątku ───────────────────────────────────
        public void SetStatus(string json)
        {
            _statusJson = json;
            Interlocked.Exchange(ref _statusTicks, Stopwatch.GetTimestamp());
        }

        // ── Pump: główny wątek, jedno żądanie na klatkę ──────────────────────────
        public void Pump(Action<string, string> execute)
        {
            if (!_jobs.TryDequeue(out var job)) return;
            if (Interlocked.CompareExchange(ref job.State, 1, 0) != 0) return; // porzucone (timeout)

            var sw = Stopwatch.StartNew();
            _capture = new List<string>();
            string fatal = null;
            try { execute(job.Kind, job.Body); }
            catch (Exception ex) { fatal = ex.GetType().Name + ": " + ex.Message; }
            var lines = _capture;
            _capture = null;
            sw.Stop();

            var output = new List<string>();
            var errors = new List<string>();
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
            }
            if (fatal != null) errors.Add(fatal);

            var sb = new StringBuilder();
            sb.Append("{\"ok\":").Append(errors.Count == 0 ? "true" : "false");
            sb.Append(",\"output\":"); AppendArray(sb, output);
            sb.Append(",\"errors\":"); AppendArray(sb, errors);
            sb.Append(",\"ms\":").Append(sw.ElapsedMilliseconds);
            sb.Append(",\"logCursor\":").Append(LogCursor);
            sb.Append('}');
            job.ResponseJson = sb.ToString();
            job.Done.Set();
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

            switch (path)
            {
                case "/status":
                    Respond(stream, 200, StatusJson());
                    return;

                case "/log":
                    Respond(stream, 200, LogJson(query));
                    return;

                case "/command":
                case "/eval":
                    if (method != "POST") { Respond(stream, 405, ErrorJson("Use POST.")); return; }
                    if (string.IsNullOrWhiteSpace(bodyText)) { Respond(stream, 400, ErrorJson("Empty body.")); return; }
                    var job = new Job { Kind = path.Substring(1), Body = bodyText };
                    _jobs.Enqueue(job);
                    if (job.Done.Wait(JobTimeoutMs))
                    {
                        Respond(stream, 200, job.ResponseJson);
                        return;
                    }
                    bool neverStarted = Interlocked.CompareExchange(ref job.State, 2, 0) == 0;
                    Respond(stream, 504, ErrorJson(neverStarted
                        ? "Timeout: the game did not pick up the request in 30 s (loading or frozen?). Nothing was run."
                        : "Timeout: the request is still running in the game. Check /log for its output."));
                    return;

                default:
                    Respond(stream, 404, ErrorJson("Unknown endpoint. Use /status, /log, /command, /eval."));
                    return;
            }
        }

        // ── Odpowiedzi ───────────────────────────────────────────────────────────
        private string StatusJson()
        {
            long ticks = Interlocked.Read(ref _statusTicks);
            long agoMs = ticks == 0 ? -1 : (long)((Stopwatch.GetTimestamp() - ticks) * 1000.0 / Stopwatch.Frequency);
            string s = _statusJson;
            // status z głównego wątku + świeżość (duże ms = gra nie odświeża klatek, np. ładowanie)
            string inner = s.Length > 2 ? s.Substring(1, s.Length - 2) + "," : "";
            return "{\"ok\":true," + inner + "\"statusAgeMs\":" + agoMs + "}";
        }

        private string LogJson(string query)
        {
            long since = 0;
            int max = 500;
            foreach (var part in query.Split('&'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2) continue;
                if (kv[0] == "since") long.TryParse(kv[1], out since);
                else if (kv[0] == "max" && int.TryParse(kv[1], out int m)) max = Math.Clamp(m, 1, LogPageMax);
            }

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
