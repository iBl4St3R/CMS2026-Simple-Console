using System;
using System.Collections.Generic;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Public API for other mods to register custom console commands.
    /// 
    /// Option A – direct reference (add CMS2026SimpleConsole.dll to your project):
    ///     ConsoleAPI.RegisterCommand("mymod_hello", "Prints hello", args => { ... });
    ///
    /// Option B – reflection (no reference needed):
    ///     var api = AppDomain.CurrentDomain.GetAssemblies()
    ///         .SelectMany(a => { try { return a.GetTypes(); } catch { return Array.Empty&lt;Type&gt;(); } })
    ///         .FirstOrDefault(t => t.FullName == "CMS2026SimpleConsole.ConsoleAPI");
    ///     api?.GetMethod("RegisterCommand")
    ///         ?.Invoke(null, new object[] { "mymod_hello", "Prints hello", (Action&lt;string[]&gt;)(args => { ... }) });
    /// </summary>
    public static class ConsoleAPI
    {
        // name → (description, handler)
        // handler receives: args[0] = command name, args[1..] = parameters
        private static readonly Dictionary<string, (string Description, Action<string[]> Handler)>
            _commands = new();

        // Fired after a command is registered — ConsoleComponent subscribes to this
        internal static event Action<string, string> OnCommandRegistered;

        /// <summary>
        /// Fired when any mod calls Print() — ConsoleComponent subscribes to display it.
        /// </summary>
        internal static event Action<string, string> OnPrint;

        /// <summary>
        /// Write a message to the Simple Console output panel.
        /// source — optional tag shown in brackets, e.g. "OXL" or "UIKit".
        /// </summary>
        public static void Print(string message, string source = "") => OnPrint?.Invoke(message ?? "", source ?? "");

        /// <summary>Single-arg overload — source tag left empty.</summary>
        public static void Print(string message) => OnPrint?.Invoke(message ?? "", "");

        /// <summary>
        /// Register a new console command.
        /// </summary>
        /// <param name="name">Command name (lowercase, no spaces). Use a mod prefix, e.g. "moneycheat_add".</param>
        /// <param name="description">Short description shown in 'help'.</param>
        /// <param name="handler">
        ///     Called when the command is executed.
        ///     args[0] is the command name, args[1..] are space-split parameters.
        /// </param>
        /// <returns>True if registered, false if name was already taken.</returns>
        public static bool RegisterCommand(string name, string description, Action<string[]> handler)
        {
            if (string.IsNullOrWhiteSpace(name) || handler == null) return false;
            name = name.Trim().ToLowerInvariant();

            if (_commands.ContainsKey(name)) return false;

            _commands[name] = (description ?? "", handler);
            OnCommandRegistered?.Invoke(name, description ?? "");
            return true;
        }

        /// <summary>Unregister a previously registered command.</summary>
        public static bool UnregisterCommand(string name)
        {
            return _commands.Remove(name?.Trim().ToLowerInvariant() ?? "");
        }

        /// <summary>Returns true if a command with this name is registered.</summary>
        public static bool IsRegistered(string name)
            => _commands.ContainsKey(name?.Trim().ToLowerInvariant() ?? "");

        // ── Internal use by DevConsoleComponent ──────────────────────────────────

        internal static bool TryExecute(string name, string[] args, out string error)
        {
            error = null;
            if (!_commands.TryGetValue(name, out var entry))
                return false;

            try { entry.Handler(args); }
            catch (Exception ex) { error = ex.Message; }
            return true;
        }

        internal static IEnumerable<(string Name, string Description)> GetAll()
        {
            foreach (var kv in _commands)
                yield return (kv.Key, kv.Value.Description);
        }

        // ── Tests (Agent Bridge /test, since 1.5.0) ──────────────────────────────

        internal sealed class TestEntry
        {
            public string Mod;
            public string Name;
            public Func<string> Run;                                // null result = pass, text = failure reason
            public Func<System.Collections.IEnumerator> Routine;    // multi-frame; exception = failure
        }

        private static readonly List<TestEntry> _tests = new();

        internal static List<TestEntry> GetTests() { lock (_tests) return new List<TestEntry>(_tests); }

        /// <summary>
        /// Register a self-test that an AI agent can run through Agent Bridge (POST /test?mod=...).
        /// run returns null when the test passes, or a short failure reason. Called on the main thread.
        /// Registering the same mod + name again replaces the test.
        /// </summary>
        public static bool RegisterTest(string mod, string name, Func<string> run)
        {
            if (string.IsNullOrWhiteSpace(mod) || string.IsNullOrWhiteSpace(name) || run == null) return false;
            AddTest(new TestEntry { Mod = mod.Trim(), Name = name.Trim(), Run = run });
            return true;
        }

        /// <summary>
        /// Register a multi-frame self-test (coroutine, runs over several frames).
        /// The test passes when the coroutine finishes; throw an exception to fail it (the message is the reason).
        /// </summary>
        public static bool RegisterTestRoutine(string mod, string name, Func<System.Collections.IEnumerator> routine)
        {
            if (string.IsNullOrWhiteSpace(mod) || string.IsNullOrWhiteSpace(name) || routine == null) return false;
            AddTest(new TestEntry { Mod = mod.Trim(), Name = name.Trim(), Routine = routine });
            return true;
        }

        /// <summary>Remove a registered test. Returns true if it existed.</summary>
        public static bool UnregisterTest(string mod, string name)
        {
            lock (_tests) return _tests.RemoveAll(t => string.Equals(t.Mod, mod, StringComparison.OrdinalIgnoreCase) && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        private static void AddTest(TestEntry e)
        {
            lock (_tests)
            {
                _tests.RemoveAll(t => string.Equals(t.Mod, e.Mod, StringComparison.OrdinalIgnoreCase) && string.Equals(t.Name, e.Name, StringComparison.OrdinalIgnoreCase));
                _tests.Add(e);
            }
        }







        // ── Mod registry ──────────────────────────────────────────────────────────

        /// <summary>
        /// Register your mod in the Mods panel of CMS2026 Simple Console.
        /// Call this from OnSceneWasInitialized or OnInitializeMelon.
        /// </summary>
        public static bool RegisterMod(
            string assemblyName,
            string displayName,
            string author,
            string description = "",
            string gitHubUrl = null,
            string nexusUrl = null,
            string version = null)
        {
            return ModRegistry.RegisterMod(new ModInfo
            {
                AssemblyName = assemblyName,
                Name = displayName,
                Author = author,
                Description = description,
                GitHubUrl = gitHubUrl,
                NexusUrl = nexusUrl,
                VersionOverride = version
            });
        }
    }
}