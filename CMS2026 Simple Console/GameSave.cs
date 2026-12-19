using System;
using System.Collections;
using System.Diagnostics;
using Il2CppCMS.SaveSystem;
using Il2CppCMS.SaveSystem.Helpers;
using Il2CppInterop.Runtime;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Pełny zapis gry tą samą metodą, której używa autozapis gry (SaveLoadHelper.PerformFullSave): garaż, zegar, paczki,
    /// listy zakupów, statystyki, gracz. Samo GarageLoader.SaveState + SaveManager.SaveCurrentProfile zostawiało w pliku
    /// stary zegar i stare paczki. Wołane z komend save, resetscene, unstore i z Agent Bridge (/quit?save=1).
    /// </summary>
    internal static class GameSave
    {
        private const double WaitForOtherSaveS = 8, StartLimitS = 5, SaveLimitS = 18;   // razem poniżej limitu żądania Bridge (30 s)

        private static Il2CppSystem.Action _endedCallback;   // referencja trzymana, żeby GC nie zebrał delegata
        private static bool _ended, _running;

        /// <summary>Ile zapisów trwa albo czeka.</summary>
        public static int Pending { get; private set; }

        /// <summary>Ile zapisów się nie udało od startu gry.</summary>
        public static int Failed { get; private set; }

        public static void Start(Action<string> log, Action<bool> done = null) => MelonLoader.MelonCoroutines.Start(Run(log, done));

        /// <summary>Zapis do końca; done(true) dopiero, gdy gra potwierdzi zapis (OnSaveEnded).</summary>
        public static IEnumerator Run(Action<string> log, Action<bool> done = null)
        {
            Pending++;
            while (_running) yield return null;
            _running = true;

            string error = null;
            var sw = Stopwatch.StartNew();
            if (!AgentTools.IsInGame()) error = "Not in game (or still loading): nothing to save.";
            else
            {
                while (InProgress() && sw.Elapsed.TotalSeconds < WaitForOtherSaveS) yield return null;   // np. autozapis gry
                if (InProgress()) error = "The game is still busy with another save. Try again.";
            }

            if (error == null)
            {
                sw.Restart();
                error = Begin();
                bool started = false;
                while (error == null)
                {
                    bool busy = InProgress();
                    started |= busy;
                    if (!busy && (_ended || started)) break;
                    double s = sw.Elapsed.TotalSeconds;
                    if (!started && !_ended && s > StartLimitS) error = "The game did not start saving.";
                    else if (s > SaveLimitS) error = $"The game did not finish saving in {SaveLimitS:0} s.";
                    else yield return null;
                }
                Unhook();
            }

            if (error != null) Failed++;
            _running = false;
            Pending--;
            log(error == null ? $"[Save] Game saved ({sw.ElapsedMilliseconds} ms)." : "[Save] ERR: " + error);
            done?.Invoke(error == null);
        }

        private static bool InProgress()
        {
            try { var sm = SaveManager.Instance; return sm != null && sm.IsSaveInProgress; }
            catch { return false; }
        }

        private static string Begin()
        {
            try
            {
                var sm = SaveManager.Instance;
                if (sm == null) return "SaveManager not found.";
                _ended = false;
                _endedCallback = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>((Action)(() => _ended = true));
                sm.add_OnSaveEnded(_endedCallback);
                SaveLoadHelper.PerformFullSave(true, false);   // drugi argument true = autozapis, który gra blokuje np. przy otwartym komputerze
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        private static void Unhook()
        {
            try { if (_endedCallback != null) SaveManager.Instance?.remove_OnSaveEnded(_endedCallback); } catch { }
            _endedCallback = null;
        }
    }
}
