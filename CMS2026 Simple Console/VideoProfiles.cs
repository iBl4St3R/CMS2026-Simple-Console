using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Il2CppCMS.Scenes.MainMenu.Settings;
using Il2CppCMS.Scenes.MainMenu.Controls;

namespace CMS2026SimpleConsole
{
    /// <summary>
    /// Profile ustawień Video (Settings > Video). Działa tylko z UITK Framework (wołany wyłącznie refleksją,
    /// konsola nie ma do niego referencji). Bez frameworka: brak panelu i brak skrótu.
    /// W zakładce Video na pasku skrótów frameworka pokazuje się [1] Video Profiles; Alpha1 otwiera/zamyka panel.
    /// Apply zmienia tylko wartości w menu; zapis ustawień robi gracz przyciskiem Save w grze.
    /// Profile: Mods/CMS2026SimpleConsole/VideoProfiles/&lt;nazwa&gt;.txt (linia: SettingType|btn/sw|indeks|tekst).
    /// </summary>
    internal static class VideoProfiles
    {
        private const string Title = "Video Profiles";
        private const string BarKey = "1";
        private const KeyCode ToggleKey = KeyCode.Alpha1;
        private const float TabCheckInterval = 0.25f;

        private static bool _checkedFramework;
        private static Type _apiType, _barType, _panelType;

        private static float _nextTabCheck;
        private static VideoSettingsTab _tab;
        private static bool _inVideo;
        private static bool _barWasVisible;
        private static bool _rebuildPending;

        private static string _selected;
        private static string _lastStatus;
        private static object _statusLabel;
        private static List<object> _profileButtons = new List<object>();
        private static List<string> _profileNames = new List<string>();

        private static readonly Color NormalBg = new Color(0.22f, 0.24f, 0.28f, 1f);
        private static readonly Color PickedBg = new Color(0.15f, 0.45f, 0.75f, 1f);

        private static string Dir => Path.Combine(ConsolePlugin.Config?.ConfigFolderPath ?? Path.Combine(ConsolePlugin.ModDir ?? "", "CMS2026SimpleConsole"), "VideoProfiles");

        public static bool FrameworkAvailable
        {
            get
            {
                if (!_checkedFramework)
                {
                    _checkedFramework = true;
                    var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "_CMS2026_UITK_Framework");
                    _apiType = asm?.GetType("CMS2026UITKFramework.FrameworkAPI");
                    _barType = asm?.GetType("CMS2026UITKFramework.UIShortcutBar");
                    _panelType = asm?.GetType("CMS2026UITKFramework.UIPanel");
                    if (_apiType != null && _barType != null && _panelType != null)
                        ConsoleAPI.RegisterCommand("videoprofiles", "Open or close the Video Profiles panel (Settings > Video, needs UITK Framework)", _ => CommandToggle());
                }
                return _apiType != null && _barType != null && _panelType != null;
            }
        }

        // ── Co klatkę z DevConsoleComponent.Update ─────────────────────────────
        public static void Tick(bool consoleVisible)
        {
            if (!FrameworkAvailable) return;
            try
            {
                if (Time.unscaledTime >= _nextTabCheck)
                {
                    _nextTabCheck = Time.unscaledTime + TabCheckInterval;
                    _tab = FindTab();
                    bool now = _tab != null;
                    if (now != _inVideo) { _inVideo = now; OnVideoChanged(now); }
                }

                if (_rebuildPending) { _rebuildPending = false; if (_inVideo) BuildPanel(); }

                if (_inVideo && !consoleVisible && Input.GetKeyDown(ToggleKey) && !IsTyping())
                    TogglePanel();
            }
            catch (Exception ex) { MelonLoader.MelonLogger.Warning("[VideoProfiles] " + ex.Message); }
        }

        private static void CommandToggle()
        {
            _tab = FindTab();
            if (_tab == null) { ConsoleAPI.Print("[VideoProfiles] Open Settings > Video first."); return; }
            TogglePanel();
        }

        private static void OnVideoChanged(bool inVideo)
        {
            if (inVideo)
            {
                _barWasVisible = (bool)(Prop(_barType, null, "IsVisible") ?? false);
                Call(_barType, null, "Add", BarKey, Title);
                Call(_barType, null, "Show");
            }
            else
            {
                Call(_barType, null, "Remove", BarKey);
                if (!_barWasVisible) Call(_barType, null, "Hide");
                DestroyPanel();
            }
        }

        private static VideoSettingsTab FindTab()
        {
            var tabs = UnityEngine.Object.FindObjectsOfType<VideoSettingsTab>(false);
            for (int i = 0; i < tabs.Length; i++)
                if (tabs[i] != null && tabs[i].isActive && tabs[i].settingsButtons != null) return tabs[i];
            return null;
        }

        // ── Panel ──────────────────────────────────────────────────────────────
        private static object GetPanel() => Call(_apiType, null, "GetPanel", Title);
        private static void DestroyPanel() { Call(_apiType, null, "DestroyPanel", Title); _statusLabel = null; _profileButtons.Clear(); }
        private static bool IsTyping() { var p = GetPanel(); return p != null && (bool)(Prop(_panelType, p, "IsTextInputFocused") ?? false); }

        private static void TogglePanel()
        {
            if (GetPanel() != null) DestroyPanel();
            else BuildPanel();
        }

        private static void BuildPanel()
        {
            DestroyPanel();
            var panel = Call(_apiType, null, "CreatePanel", Title, 40f, 60f, 380f, 820f, 9999);
            if (panel == null) { ConsoleAPI.Print("[VideoProfiles] UITK Framework panel could not be created."); return; }

            Call(_panelType, panel, "AddHeader", "Save current Video settings");
            var nameInput = Call(_panelType, panel, "AddTextInput", "profile name...");
            Call(_panelType, panel, "AddButton", "Save profile", (Action)(() =>
            {
                string n = SafeName(nameInput != null ? Call(nameInput.GetType(), nameInput, "GetValue") as string : "");
                string r = SaveProfile(n);
                Status(r);
                if (r.StartsWith("Saved")) { _selected = n; _rebuildPending = true; }
            }));
            Call(_panelType, panel, "AddSpace", 6f);
            Call(_panelType, panel, "AddHeader", "Profiles");

            _profileNames = Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.txt").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToList() : new List<string>();
            if (_selected != null && !_profileNames.Contains(_selected)) _selected = null;
            _profileButtons.Clear();
            if (_profileNames.Count == 0) Call(_panelType, panel, "AddLabel", "(no profiles yet)", Color.gray);
            for (int i = 0; i < _profileNames.Count; i++)
            {
                string n = _profileNames[i];
                int idx = i;
                var b = Call(_panelType, panel, "AddButton", n, (Action)(() => SelectProfile(idx)), n == _selected ? PickedBg : NormalBg);
                _profileButtons.Add(b);
            }

            Call(_panelType, panel, "AddSpace", 6f);
            var row = Call(_panelType, panel, "AddRow");
            if (row != null)
            {
                Call(row.GetType(), row, "AddButton", "Apply to menu", 160f, (Action)(() => { if (_selected == null) { Status("Select a profile first."); return; } Status(ApplyProfile(_selected)); }));
                Call(row.GetType(), row, "AddButton", "Delete", 90f, (Action)DeleteSelected);
                Call(row.GetType(), row, "AddButton", "Close", 80f, (Action)DestroyPanel);
            }
            Call(_panelType, panel, "AddSpace", 4f);
            _statusLabel = Call(_panelType, panel, "AddLabel", _lastStatus ?? "Ready. Press Save in the game menu after applying a profile.", Color.white, 80f);
        }

        private static void SelectProfile(int idx)
        {
            if (idx < 0 || idx >= _profileNames.Count) return;
            _selected = _profileNames[idx];
            for (int k = 0; k < _profileButtons.Count; k++)
                if (_profileButtons[k] != null) Call(_profileButtons[k].GetType(), _profileButtons[k], "SetBgColor", k == idx ? PickedBg : NormalBg);
            Status("Selected '" + _selected + "'.");
        }

        private static void DeleteSelected()
        {
            if (_selected == null) { Status("Select a profile first."); return; }
            string f = Path.Combine(Dir, _selected + ".txt");
            if (File.Exists(f)) File.Delete(f);
            Status("Deleted '" + _selected + "'.");
            _selected = null;
            _rebuildPending = true;
        }

        private static void Status(string m)
        {
            _lastStatus = m;
            if (_statusLabel != null) Call(_statusLabel.GetType(), _statusLabel, "SetText", m);
            ConsoleAPI.Print("[VideoProfiles] " + m);
        }

        // ── Zapis / wczytanie wartości z zakładki Video ────────────────────────
        private static string SafeName(string n)
        {
            n = (n ?? "").Trim();
            foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
            return n;
        }

        private static string SaveProfile(string name)
        {
            var tab = FindTab();
            if (tab == null) return "Open Settings > Video first.";
            if (name.Length == 0) return "Enter a profile name.";
            var lines = new List<string>();
            for (int i = 0; i < tab.settingsButtons.Length; i++)
            {
                var it = tab.settingsButtons[i];
                var b = it.TryCast<SettingsButton>();
                var s = it.TryCast<SettingsSwitch>();
                if (b != null && b.selector != null && b.selector.selectorLogic != null)
                {
                    var lg = b.selector.selectorLogic;
                    lines.Add($"{b.settingType}|btn|{lg.GetValueForEvent()}|{lg.GetDisplayValue()}");
                }
                else if (s != null) lines.Add($"{s.settingType}|sw|{(s.currentValue ? 1 : 0)}|{(s.currentValue ? "On" : "Off")}");
            }
            Directory.CreateDirectory(Dir);
            File.WriteAllLines(Path.Combine(Dir, name + ".txt"), lines);
            return $"Saved '{name}' ({lines.Count} values).";
        }

        private static bool SetButton(SettingsButton b, int idx, string disp)
        {
            var lg = b.selector.selectorLogic;
            int orig = lg.GetValueForEvent();
            int found = -1;
            // najpierw zapisany indeks, potem szukanie po tekście (np. inna lista rozdzielczości)
            lg.SetValue(idx);
            if (lg.GetDisplayValue() == disp) found = idx;
            for (int k = 0; found < 0 && k < 200; k++)
            {
                lg.SetValue(k);
                if (lg.GetDisplayValue() == disp) found = k;
                else if (!lg.HasNextItem()) break;
            }
            lg.SetValue(orig);
            if (found < 0) { b.SetOption(orig, false); return false; }
            b.SetOption(found, true);
            return b.selector.selectorLogic.GetDisplayValue() == disp;
        }

        private static string ApplyProfile(string name)
        {
            var tab = FindTab();
            if (tab == null) return "Open Settings > Video first.";
            string path = Path.Combine(Dir, name + ".txt");
            if (!File.Exists(path)) return "Profile not found.";
            var entries = File.ReadAllLines(path).Select(l => l.Split(new[] { '|' }, 4)).Where(p => p.Length == 4).ToList();
            // najpierw preset Quality, żeby nie nadpisał pojedynczych wartości
            entries = entries.OrderBy(p => p[0] == "Quality" ? 0 : 1).ToList();
            int changed = 0, same = 0;
            var missing = new List<string>();
            foreach (var p in entries)
            {
                try
                {
                    bool done = false;
                    for (int i = 0; i < tab.settingsButtons.Length && !done; i++)
                    {
                        var it = tab.settingsButtons[i];
                        if (it.GetSettingType().ToString() != p[0]) continue;
                        done = true;
                        if (p[1] == "sw")
                        {
                            var s = it.TryCast<SettingsSwitch>();
                            bool want = p[2] == "1";
                            if (s.currentValue == want) { same++; continue; }
                            s.OnButtonClick(want ? 1 : 0); // 1 = Yes, 0 = No (sprawdzone w grze)
                            if (s.currentValue == want) changed++; else missing.Add(p[0]);
                        }
                        else
                        {
                            var b = it.TryCast<SettingsButton>();
                            if (b.selector.selectorLogic.GetDisplayValue() == p[3]) { same++; continue; }
                            if (SetButton(b, int.Parse(p[2]), p[3])) changed++; else missing.Add(p[0] + "=" + p[3]);
                        }
                    }
                    if (!done) missing.Add(p[0] + " (not in menu)");
                }
                catch (Exception ex) { missing.Add(p[0] + " ERR " + ex.Message); }
            }
            string msg = $"Applied '{name}': {changed} changed, {same} already set. Press Save in the game menu.";
            if (missing.Count > 0) msg += " Not set: " + string.Join(", ", missing);
            return msg;
        }

        // ── Refleksja na framework ─────────────────────────────────────────────
        private static object Prop(Type t, object target, string name)
        {
            var p = t?.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            return p?.GetValue(target);
        }

        // Wybiera publiczną metodę po nazwie i typach podanych argumentów; brakujące parametry opcjonalne dostają wartości domyślne.
        private static object Call(Type t, object target, string name, params object[] args)
        {
            if (t == null) return null;
            var flags = BindingFlags.Public | (target == null ? BindingFlags.Static : BindingFlags.Instance);
            foreach (var m in t.GetMethods(flags))
            {
                if (m.Name != name) continue;
                var ps = m.GetParameters();
                if (ps.Length < args.Length) continue;
                bool ok = true;
                for (int i = 0; i < ps.Length && ok; i++)
                {
                    if (i >= args.Length) { ok = ps[i].IsOptional; continue; }
                    var pt = ps[i].ParameterType;
                    var a = args[i];
                    if (a == null) ok = !pt.IsValueType || Nullable.GetUnderlyingType(pt) != null;
                    else ok = pt.IsInstanceOfType(a) || Nullable.GetUnderlyingType(pt) == a.GetType();
                }
                if (!ok) continue;
                var full = new object[ps.Length];
                for (int i = 0; i < ps.Length; i++) full[i] = i < args.Length ? args[i] : (ps[i].HasDefaultValue ? ps[i].DefaultValue : null);
                return m.Invoke(target, full);
            }
            MelonLoader.MelonLogger.Warning($"[VideoProfiles] Framework method not found: {t.Name}.{name}");
            return null;
        }
    }
}
