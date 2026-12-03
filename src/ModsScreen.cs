using System;
using System.Collections.Generic;
using MelonLoader;
using ModHaacks.Engine;
using UnityEngine;

namespace ModHaacks
{
    // The Mod Haacks screen, opened from the "Mods" row in the in-game Misc menu.
    //
    // It copies the toolkit's Settings pages (SettingsScreen.Draw, toolkit build 2026-11-20): a 720-wide panel centred on
    // the 1280x720 canvas, title 14 px from the top, rows 640x56 starting 60 px down and 66 px apart, at most 8 rows
    // shown with the Settings scroll arrows, a hint line under the rows in the Heading style. Focused rows use the
    // CellFocus frame and the "Dark" text styles, exactly as the Settings rows do.
    //
    // Rows (0.2.0): one per mod folder in ModHaacks (name, and "<  ON  >" / "<  OFF  >"; or "Needs setup" / "Can't use"),
    // then information rows for Masterpiece Reborn, MelonLoader and every loaded plugin or mod Mod Haacks doesn't manage,
    // then Done. Left/right or Confirm switches a mod; the choice is saved to ModHaacks/state.txt at once and the Mod
    // Haacks Loader plugin applies it at the next start (and when the game closes). Switching on a mod that changes a
    // file another switched-on mod changes is refused, and the hint line names that mod. Up/down moves (wrapping like
    // Settings), Done or Cancel closes, a click on a row selects it (and switches a mod).
    //
    // It plugs into the toolkit as an ISubScreen: the Misc menu calls Enter once, then Tick every frame until Tick
    // returns false (closed), and Draw from OnGUI. Every call is wrapped so a problem closes the screen and logs once
    // instead of disturbing the game's menu.
    internal class ModsScreen : DQ8MR.Mods.Toolkit.ISubScreen
    {
        private const float CanvasH = 720f;
        private const float PanelX = 280f, PanelW = 720f;
        private const float RowX = PanelX + 40f, RowW = 640f, RowH = 56f, RowStep = 66f, RowTop = 60f;
        private const int MaxVisible = 8;
        private const string HintIdle = "Left and right switch a mod on or off.";
        private const string HintPending = "Changes apply next time you start the game.";
        private const string HintLive = "Costume changes apply when you leave this screen.";
        private const string HintNone = "Put mods in the ModHaacks folder next to the game to manage them here.";

        // 0.1.0 drew the second A smaller and raised. After seeing it in game (2026-11-29) John chose the plain title
        // "MOD HAACKS": the double A is the play on his name, and a small letter looked like a glitch at menu size.
        // The three-piece drawing is kept behind this switch in case it is wanted again.
        private static readonly bool RaisedA = false;

        private class Row
        {
            public string Name;
            public string Value;
            public bool Done;
            public ModInfo Mod; // a managed mod; null for information rows
            public ModsMenu.Page Page; // another mod's own page (ModsMenu.Register); opens with Confirm
            public Action Act;         // folder-picker rows: what Confirm does
        }

        private readonly List<Row> _rows = new List<Row>();
        private object _nav;
        private object _clicks;
        private int _cursor;
        private int _scroll;
        private bool _failed;
        private GUIStyle _titleBig, _titleSmall, _hint;
        private bool _loggedTitle;
        private List<ModInfo> _mods = new List<ModInfo>();
        private ModState _state;
        private string _notice; // a refusal message shown in the hint line until the cursor moves
        private bool _loaderPresent;
        private ModsMenu.Page _child; // another mod's page while it is open

        // The pop-up (John, 2026-11-29: a line at the bottom is easy to miss, and players could blame Mod Haacks
        // instead of the two mods). Drawn like the DQ8MR Save Manager's pop-ups: dimmed game behind, the game's panel,
        // the message, big buttons. Back closes it (same as the last button).
        private const float PopW = 560f, PopItemH = 60f, PopItemStep = 68f;
        private const int PopupClickBase = 1000;
        private string _popText;
        private string[] _popItems;
        private Action[] _popActions;
        private int _popCursor;
        private GUIStyle _popTextStyle, _popItem, _popItemDark;

        // Setup of a "Needs setup" mod: its loose files, one at a time, are moved into folders like the game's,
        // inside the mod's own folder (ModLibrary.PlaceLoose); the game folder itself is only touched when the mod is
        // switched on. The folder picker reuses the screen's rows: folders with ">", "Put it here", "Back".
        private ModInfo _setupMod;
        private List<string> _setupQueue;
        private bool _picking;
        private string _pickDir;   // relative to the game folder; "" = the game folder itself
        private string _pickFile;  // the loose file being placed (relative to the mod's content folder)

        public void Enter()
        {
            try
            {
                _failed = false;
                _child = null;
                _popItems = null;
                _picking = false;
                _setupMod = null;
                if (_nav == null)
                {
                    _nav = ToolkitUi.NewNav();
                    _clicks = ToolkitUi.NewClicks();
                }
                ToolkitUi.ResetNav(_nav);
                BuildRows();
                _cursor = 0;
                _scroll = 0;
                _notice = null;
                MelonLogger.Msg("Mods screen opened: " + (_rows.Count - 1) + " entries");
                foreach (Row r in _rows)
                {
                    if (!r.Done) MelonLogger.Msg("  " + r.Name + " | " + ValueOf(r) + (r.Mod != null ? " | " + r.Mod.Status + ", " + r.Mod.Files.Count + " files, folder " + r.Mod.Folder : ""));
                }
                if (!_loaderPresent && _mods.Count > 0) MelonLogger.Warning("Mod Haacks Loader is not in the Plugins folder: switches are saved but nothing will apply them");
            }
            catch (Exception e)
            {
                Fail("Enter", e);
            }
        }

        // Order (John, 2026-12-01): pages other mods put here, then the ModHaacks mods, both A-Z by the name shown;
        // then information rows: Masterpiece Reborn, MelonLoader, Mod Haacks (one row for the menu DLL and its Loader
        // plugin), then any other loaded mod or plugin A-Z; then Done.
        private void BuildRows()
        {
            _rows.Clear();
            string game = MelonUtils.GameDirectory;
            _mods = ModLibrary.Scan(game);
            _mods.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            _state = ModState.Load(game);
            List<ModsMenu.Page> pages = ModsMenu.Snapshot();
            pages.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
            foreach (ModsMenu.Page p in pages) _rows.Add(new Row { Name = p.Label, Value = ">", Page = p });
            foreach (ModInfo m in _mods) _rows.Add(new Row { Name = m.Name, Mod = m });
            // For troubleshooting and before removing Mod Haacks: everything off in one go (asks first).
            int on = 0;
            foreach (ModInfo m in _mods)
            {
                if (_state.Wants(m.Id)) on++;
            }
            // Something switched but not yet applied: offer to restart (Windows) or quit (Wine) right here.
            if (Pending()) _rows.Add(new Row { Name = ToolkitUi.Loc(Restarter.UnderWine() ? "Quit now to apply" : "Restart now to apply"), Done = true, Act = AskRestart });
            if (on > 0) _rows.Add(new Row { Name = ToolkitUi.Loc("Switch all mods off"), Done = true, Act = AskAllOff });
            _rows.Add(new Row { Name = "Masterpiece Reborn", Value = ToolkitUi.Loc("Required") });
            _rows.Add(new Row { Name = "MelonLoader", Value = "v" + BuildInfo.Version });
            _loaderPresent = false;
            List<Row> others = new List<Row>();
            foreach (MelonPlugin p in MelonPlugin.RegisteredMelons)
            {
                if (p.Info != null && p.Info.Name == LoaderName) { _loaderPresent = true; continue; }
                if (!Managed(p) && !HasPage(p)) others.Add(MelonRow(p));
            }
            foreach (MelonMod m in MelonMod.RegisteredMelons)
            {
                if (m.Info != null && m.Info.Name == "Mod Haacks") continue;
                if (!Managed(m) && !HasPage(m)) others.Add(MelonRow(m));
            }
            // Without the Loader nothing a switch asks for ever happens, so the Mod Haacks row says so.
            _rows.Add(new Row { Name = "Mod Haacks", Value = _loaderPresent ? "v" + ModHaacksMod.Version : ToolkitUi.Loc("Loader missing") });
            others.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            _rows.AddRange(others);
            _rows.Add(new Row { Name = ToolkitUi.Loc("Done"), Done = true });
        }

        private const string LoaderName = "Mod Haacks Loader";

        private static Row MelonRow(MelonBase melon)
        {
            string name = melon.Info != null ? melon.Info.Name : melon.GetType().Name;
            string version = melon.Info != null ? melon.Info.Version : "";
            return new Row { Name = name, Value = string.IsNullOrEmpty(version) ? "" : "v" + version };
        }

        private static bool HasPage(MelonBase melon)
        {
            return melon.Info != null && ModsMenu.HasPage(melon.Info.Name);
        }

        // A loaded mod whose DLL came from a managed mod already has its own row.
        private bool Managed(MelonBase melon)
        {
            string file = null;
            try { file = System.IO.Path.GetFileName(melon.MelonAssembly.Location); } catch (Exception) { }
            if (string.IsNullOrEmpty(file)) return false;
            foreach (ModInfo m in _mods)
            {
                foreach (ModFile f in m.Files)
                {
                    if (GamePaths.Compare.Equals(System.IO.Path.GetFileName(f.Target), file)) return true;
                }
            }
            return false;
        }

        private string ValueOf(Row r)
        {
            if (r.Mod == null) return r.Value;
            switch (r.Mod.Status)
            {
                case ModStatus.NeedsSetup: return ToolkitUi.Loc("Needs setup");
                case ModStatus.Blocked: return ToolkitUi.Loc("Can't use");
                case ModStatus.Empty: return ToolkitUi.Loc("Empty folder");
            }
            return "<  " + ToolkitUi.Loc(_state.Wants(r.Mod.Id) ? "ON" : "OFF") + "  >";
        }

        // True if something the player switched differs from what is in the game folder right now.
        private bool Pending()
        {
            foreach (ModInfo m in _mods)
            {
                if (m.Status == ModStatus.Ready && !LiveSwitch.Live(m) && _state.Wants(m.Id) != _state.IsApplied(m)) return true;
            }
            return false;
        }

        // Live mods (character files) waiting: they switch when this screen closes.
        private bool LivePending()
        {
            foreach (ModInfo m in _mods)
            {
                if (m.Status == ModStatus.Ready && LiveSwitch.Live(m) && _state.Wants(m.Id) != _state.IsApplied(m)) return true;
            }
            return false;
        }

        // Left/right or Confirm on a mod row.
        private void Toggle(ModInfo m)
        {
            if (m.Status != ModStatus.Ready)
            {
                MelonLogger.Msg("not switching " + m.Id + ": " + m.Status + (m.Problem != null ? " (" + m.Problem + ")" : ""));
                if (m.Status == ModStatus.NeedsSetup)
                    StartSetup(m);
                else if (m.Status == ModStatus.Blocked)
                    Message(m.Name + " would change files that Mod Haacks never touches, to keep your game safe:\n" + m.Problem + "\n\nIt stays off.");
                else
                    Message(m.Name + "'s folder has no files yet.");
                return;
            }
            bool on = !_state.Wants(m.Id);
            if (on)
            {
                List<ModInfo> others = _state.ConflictsFor(m, _mods);
                if (others.Count > 0)
                {
                    string names = Names(others);
                    MelonLogger.Msg("conflict: " + m.Id + " changes the same game files as " + names + "; asking the player");
                    OpenPopup(m.Name + " and " + names + " change the same game " + (m.Files.Count == 1 ? "file" : "files") + ", so only one of them can be on.",
                        new[] { "Switch to " + m.Name, "Keep " + names },
                        new Action[] { delegate { SwitchTo(m, others); }, delegate { MelonLogger.Msg("conflict: kept " + names); } },
                        0);
                    return;
                }
            }
            _state.Want[m.Id] = on;
            _state.Save();
            _notice = null;
            MelonLogger.Msg("switched " + m.Id + (on ? " on" : " off") + " (applies at the next start)");
            RefreshRows();
        }

        // Rebuilds the list after a switch (the Restart row comes and goes), keeping the cursor on the same row.
        private void RefreshRows()
        {
            string at = _cursor >= 0 && _cursor < _rows.Count ? _rows[_cursor].Name : null;
            BuildRows();
            _cursor = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Name == at) { _cursor = i; break; }
            }
        }

        private void AskRestart()
        {
            bool wine = Restarter.UnderWine();
            OpenPopup(wine
                    ? "Quit the game now to apply your changes?\n\nStart it again afterwards. Anything not saved will be lost."
                    : "Restart the game now to apply your changes?\n\nIt closes and starts again by itself. Anything not saved will be lost.",
                new[] { wine ? "Quit now" : "Restart now", "Not now" },
                new Action[] { Restarter.RestartNow, null }, 1);
        }

        // "Switch to ...": the conflicting mods go off and this one on, in one save.
        private void SwitchTo(ModInfo m, List<ModInfo> others)
        {
            foreach (ModInfo o in others)
            {
                _state.Want[o.Id] = false;
                MelonLogger.Msg("switched " + o.Id + " off (conflict with " + m.Id + ", the player chose " + m.Id + ")");
            }
            _state.Want[m.Id] = true;
            _state.Save();
            MelonLogger.Msg("switched " + m.Id + " on (applies at the next start)");
            RefreshRows();
        }

        private static string Names(List<ModInfo> mods)
        {
            if (mods.Count == 1) return mods[0].Name;
            string s = "";
            for (int i = 0; i < mods.Count; i++) s += (i == 0 ? "" : i == mods.Count - 1 ? " and " : ", ") + mods[i].Name;
            return s;
        }

        // ---- switch all off ----

        private void AskAllOff()
        {
            List<ModInfo> on = new List<ModInfo>();
            foreach (ModInfo m in _mods)
            {
                if (_state.Wants(m.Id)) on.Add(m);
            }
            if (on.Count == 0) return;
            OpenPopup("Switch all " + on.Count + " mods off?\n\nTheir original game files come back when you quit the game. Do this before removing Mod Haacks.",
                new[] { "Switch all off", "Cancel" },
                new Action[] { delegate { AllOff(on); }, null }, 1);
        }

        private void AllOff(List<ModInfo> on)
        {
            foreach (ModInfo m in on) _state.Want[m.Id] = false;
            _state.Save();
            MelonLogger.Msg("switched all mods off (" + on.Count + "): " + Names(on));
            BuildRows();
            _cursor = 0;
        }

        // ---- setup of a "Needs setup" mod ----

        private void StartSetup(ModInfo m)
        {
            _setupMod = m;
            _setupQueue = new List<string>(m.Loose);
            MelonLogger.Msg("setup of " + m.Id + ": " + _setupQueue.Count + " file(s) to place: " + string.Join(", ", _setupQueue.ToArray()));
            NextLoose();
        }

        private static string FileName(string loose)
        {
            int slash = loose.LastIndexOf('/');
            return slash < 0 ? loose : loose.Substring(slash + 1);
        }

        private static string Pretty(string dir)
        {
            return dir.Length == 0 ? "the game folder" : dir;
        }

        // Asks about the next loose file, or finishes.
        private void NextLoose()
        {
            if (_setupMod == null) return;
            if (_setupQueue.Count == 0)
            {
                string id = _setupMod.Id;
                string name = _setupMod.Name;
                _setupMod = null;
                Rescan(id);
                ModInfo now = FindMod(id);
                if (now != null && now.Status == ModStatus.Ready)
                {
                    MelonLogger.Msg("setup of " + id + " finished: Ready, " + now.Files.Count + " files");
                    Message(name + " is set up.\n\nSwitch it on with left or right.");
                }
                else
                {
                    MelonLogger.Msg("setup of " + id + " finished: " + (now != null ? now.Status.ToString() : "folder gone"));
                    Message(name + " still isn't ready" + (now != null && now.Problem != null ? ":\n" + now.Problem : "."));
                }
                return;
            }
            string file = _setupQueue[0];
            string fname = FileName(file);
            List<string> where = ModLibrary.Suggest(MelonUtils.GameDirectory, fname);
            MelonLogger.Msg("setup: " + file + ": the game has this file name in " + where.Count + " place(s)" + (where.Count > 0 ? ": " + string.Join(", ", where.ToArray()) : ""));
            if (where.Count == 1)
            {
                string dir = where[0];
                OpenPopup("Where does " + fname + " go?\n\nThe game has a file with this name in\n" + Pretty(dir) + "\nso it most likely goes there, replacing it while the mod is on.",
                    new[] { "Put it there", "Choose a folder", "Stop setup" },
                    new Action[] { delegate { Place(file, dir); }, delegate { OpenPicker(file, ""); }, StopSetup }, 0);
            }
            else if (where.Count > 1)
            {
                List<string> items = new List<string>();
                List<Action> acts = new List<Action>();
                for (int i = 0; i < where.Count && i < 3; i++)
                {
                    string dir = where[i];
                    items.Add(dir);
                    acts.Add(delegate { Place(file, dir); });
                }
                items.Add("Choose a folder");
                acts.Add(delegate { OpenPicker(file, ""); });
                items.Add("Stop setup");
                acts.Add(StopSetup);
                OpenPopup("Where does " + fname + " go?\n\nThe game has files with this name in " + where.Count + " places.", items.ToArray(), acts.ToArray(), 0);
            }
            else
            {
                OpenPopup("Where does " + fname + " go?\n\nThe game has no file with this name, so Mod Haacks can't guess. The mod's readme or Nexus page usually says.",
                    new[] { "Choose a folder", "Stop setup" },
                    new Action[] { delegate { OpenPicker(file, ""); }, StopSetup }, 0);
            }
        }

        private void Place(string file, string dir)
        {
            _picking = false;
            string err;
            try
            {
                err = ModLibrary.PlaceLoose(_setupMod, file, dir);
            }
            catch (Exception e)
            {
                err = e.Message;
            }
            if (err != null)
            {
                MelonLogger.Warning("setup: could not place " + file + " in " + Pretty(dir) + ": " + err);
                string id = _setupMod.Id;
                _setupMod = null;
                Rescan(id);
                Message("Couldn't put " + FileName(file) + " there:\n" + err + "\n\nNothing in the game folder was changed.");
                return;
            }
            _setupQueue.RemoveAt(0);
            Rescan(_setupMod.Id);
            NextLoose();
        }

        private void StopSetup()
        {
            if (_setupMod == null) return;
            MelonLogger.Msg("setup of " + _setupMod.Id + " stopped; " + _setupQueue.Count + " file(s) left");
            string id = _setupMod.Id;
            _setupMod = null;
            _picking = false;
            Rescan(id);
        }

        // ---- folder picker ----

        private void OpenPicker(string file, string dir)
        {
            _picking = true;
            _pickFile = file;
            _pickDir = dir;
            _rows.Clear();
            string game = MelonUtils.GameDirectory;
            string reason;
            if (dir.Length > 0 && GamePaths.Allowed(dir + "/" + FileName(file), out reason))
                _rows.Add(new Row { Name = ToolkitUi.Loc("Put it here"), Done = true, Act = delegate { Place(file, dir); } });
            List<string> subs = new List<string>();
            if (dir.Length == 0)
            {
                foreach (string top in new[] { "DQ8MR_Data", "Mods", "Plugins", "UserData", "UserLibs" })
                {
                    if (System.IO.Directory.Exists(System.IO.Path.Combine(game, top))) subs.Add(top);
                }
            }
            else
            {
                string[] dirs = System.IO.Directory.GetDirectories(GamePaths.Full(game, dir));
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                foreach (string d in dirs)
                {
                    string name = System.IO.Path.GetFileName(d);
                    if (GamePaths.Allowed(dir + "/" + name + "/x", out reason)) subs.Add(name);
                }
            }
            foreach (string name in subs)
            {
                string next = dir.Length == 0 ? name : dir + "/" + name;
                _rows.Add(new Row { Name = name, Value = ">", Act = delegate { OpenPicker(file, next); } });
            }
            _rows.Add(new Row { Name = ToolkitUi.Loc("Back"), Done = true, Act = PickUp });
            _cursor = 0;
            _scroll = 0;
            MelonLogger.Msg("setup: choosing a folder for " + file + ": " + Pretty(dir) + " (" + subs.Count + " folders)");
        }

        // Back in the picker: up one folder, or from the top back to the question about this file.
        private void PickUp()
        {
            if (_pickDir.Length == 0)
            {
                _picking = false;
                Rescan(_setupMod != null ? _setupMod.Id : null);
                NextLoose();
                return;
            }
            int slash = _pickDir.LastIndexOf('/');
            OpenPicker(_pickFile, slash < 0 ? "" : _pickDir.Substring(0, slash));
        }

        private ModInfo FindMod(string id)
        {
            foreach (ModInfo m in _mods)
            {
                if (GamePaths.Compare.Equals(m.Id, id)) return m;
            }
            return null;
        }

        // Re-reads the ModHaacks folder and puts the cursor back on this mod's row.
        private void Rescan(string id)
        {
            BuildRows();
            _cursor = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (id != null && _rows[i].Mod != null && GamePaths.Compare.Equals(_rows[i].Mod.Id, id)) _cursor = i;
            }
            if (_setupMod != null)
            {
                ModInfo fresh = FindMod(_setupMod.Id);
                if (fresh != null) _setupMod = fresh;
            }
        }

        private void Message(string text)
        {
            OpenPopup(text, new[] { "OK" }, new Action[] { null }, 0);
        }

        private void OpenPopup(string text, string[] items, Action[] actions, int cursor)
        {
            _popText = text;
            _popItems = items;
            _popActions = actions;
            _popCursor = cursor;
            _notice = null;
            MelonLogger.Msg("pop-up: " + text.Replace("\n", " ") + " [" + string.Join(" | ", items) + "]");
        }

        // Back = the last button (Keep / OK), which never changes anything.
        private void TickPopup(int dy, bool confirm, bool cancel, int click)
        {
            int n = _popItems.Length;
            if (click >= PopupClickBase && click < PopupClickBase + n)
            {
                _popCursor = click - PopupClickBase;
                confirm = true;
            }
            if (cancel)
            {
                _popCursor = n - 1;
                confirm = true;
            }
            if (dy != 0) _popCursor = (_popCursor + dy + n) % n;
            if (!confirm) return;
            Action act = _popActions[_popCursor];
            MelonLogger.Msg("pop-up: chose \"" + _popItems[_popCursor] + "\"");
            _popItems = null;
            if (act != null) act();
        }

        private void DrawPopup(object k)
        {
            if (_popTextStyle == null)
            {
                _popTextStyle = new GUIStyle(ToolkitUi.Style(k, "TextLeft"));
                _popTextStyle.fontSize = 19;
                _popTextStyle.alignment = TextAnchor.UpperCenter;
                _popTextStyle.wordWrap = true;
                _popItem = new GUIStyle(ToolkitUi.Style(k, "TextLeft"));
                _popItem.fontSize = 22;
                _popItem.alignment = TextAnchor.MiddleCenter;
                _popItemDark = new GUIStyle(ToolkitUi.Style(k, "TextLeftDark"));
                _popItemDark.fontSize = 22;
                _popItemDark.alignment = TextAnchor.MiddleCenter;
            }
            // Long messages wrap and push the buttons down, never under them.
            float textH = _popTextStyle.CalcHeight(new GUIContent(_popText), PopW - 60f) + 16f;
            float h = 40f + textH + _popItems.Length * PopItemStep + 16f;
            float x = (1280f - PopW) / 2f;
            float y = (CanvasH - h) / 2f;
            Texture2D dim = ToolkitUi.TextureOrNull(k, "Dim");
            if (dim != null) ToolkitUi.DrawTexture(k, new Rect(-200f, -200f, 1680f, 1120f), dim);
            ToolkitUi.DrawTexture(k, new Rect(x, y, PopW, h), ToolkitUi.Texture(k, "Panel"));
            GUI.Label(new Rect(x + 30f, y + 28f, PopW - 60f, textH), _popText, _popTextStyle);
            Texture2D cell = ToolkitUi.Texture(k, "Cell"), cellFocus = ToolkitUi.Texture(k, "CellFocus");
            float iy = y + 28f + textH;
            for (int i = 0; i < _popItems.Length; i++)
            {
                Rect r = new Rect(x + 40f, iy + i * PopItemStep, PopW - 80f, PopItemH);
                ToolkitUi.AddClick(_clicks, r, PopupClickBase + i);
                bool focus = i == _popCursor;
                ToolkitUi.DrawTexture(k, r, focus ? cellFocus : cell);
                GUI.Label(r, _popItems[i], focus ? _popItemDark : _popItem);
            }
        }

        public bool Tick()
        {
            if (_failed) return false;
            if (_child != null)
            {
                // Another mod's page is open: it gets the frames until its Tick says it is done.
                bool keep = false;
                try
                {
                    keep = (bool)_child.Tick.Invoke(_child.Screen, null);
                }
                catch (Exception e)
                {
                    Exception inner = e.InnerException ?? e;
                    MelonLogger.Warning("page \"" + _child.Label + "\" of " + _child.Owner + " failed in Tick, closing it: " + inner.GetType().Name + ": " + inner.Message);
                }
                if (!keep)
                {
                    MelonLogger.Msg("page \"" + _child.Label + "\" closed, back to the Mods screen");
                    _child = null;
                    try { ToolkitUi.ResetNav(_nav); } catch (Exception) { }
                }
                return true;
            }
            try
            {
                int n = _rows.Count;
                int click = ToolkitUi.TakeClick(_clicks);
                int dx, dy;
                bool confirm, cancel;
                ToolkitUi.ReadNav(_nav, out dx, out dy, out confirm, out cancel);
                if (_popItems != null)
                {
                    TickPopup(dy, confirm, cancel, click);
                    return true;
                }
                if (_picking)
                {
                    if (click >= 0 && click < n) { _cursor = click; confirm = true; }
                    if (cancel) { PickUp(); return true; }
                    if (dy != 0) { _cursor = (_cursor + dy + n) % n; return true; }
                    if (confirm && _rows[_cursor].Act != null) _rows[_cursor].Act();
                    return true;
                }
                if (click >= 0 && click < n)
                {
                    _cursor = click;
                    return Activate();
                }
                if (cancel)
                {
                    MelonLogger.Msg("Mods screen closed (Back)");
                    LiveSwitch.OnClosed(_mods, _state);
                    return false;
                }
                if (dy != 0)
                {
                    _cursor = (_cursor + dy + n) % n;
                    _notice = null;
                    return true;
                }
                if (dx != 0 && _rows[_cursor].Mod != null)
                {
                    Toggle(_rows[_cursor].Mod);
                    return true;
                }
                if (confirm) return Activate();
                return true;
            }
            catch (Exception e)
            {
                Fail("Tick", e);
                return false;
            }
        }

        // Confirm or a click on a row: Done closes, a mod row switches the mod.
        private bool Activate()
        {
            if (_rows[_cursor].Act != null)
            {
                _rows[_cursor].Act();
                return true;
            }
            if (_rows[_cursor].Page != null)
            {
                OpenPage(_rows[_cursor].Page);
                return true;
            }
            if (_rows[_cursor].Mod != null)
            {
                Toggle(_rows[_cursor].Mod);
                return true;
            }
            if (!_rows[_cursor].Done) return true;
            MelonLogger.Msg("Mods screen closed (Done)");
            LiveSwitch.OnClosed(_mods, _state);
            return false;
        }

        private void OpenPage(ModsMenu.Page p)
        {
            try
            {
                p.Enter.Invoke(p.Screen, null);
                _child = p;
                MelonLogger.Msg("opened page \"" + p.Label + "\" of " + p.Owner);
            }
            catch (Exception e)
            {
                Exception inner = e.InnerException ?? e;
                _notice = "That page could not open. Details are in the log.";
                MelonLogger.Warning("page \"" + p.Label + "\" of " + p.Owner + " failed to open: " + inner.GetType().Name + ": " + inner.Message);
            }
        }

        public void Draw(DQ8MR.Mods.Toolkit.OverlaySkin k)
        {
            DrawOn(k);
        }

        // The skin as a plain object, so the Settings hook can hand it over without naming the toolkit's type.
        public void DrawOn(object k)
        {
            if (_failed) return;
            if (_child != null)
            {
                try
                {
                    _child.Draw.Invoke(_child.Screen, new object[] { k });
                }
                catch (Exception e)
                {
                    Exception inner = e.InnerException ?? e;
                    MelonLogger.Warning("page \"" + _child.Label + "\" of " + _child.Owner + " failed in Draw, closing it: " + inner.GetType().Name + ": " + inner.Message);
                    _child = null;
                }
                return;
            }
            try
            {
                int n = _rows.Count;
                _scroll = ToolkitUi.Scroll(_scroll, _cursor, n);
                int shown = Mathf.Min(n, MaxVisible);
                float panelH = 64f + shown * RowStep + 40f + 30f; // Settings' height, plus room for the hint line
                float py = (CanvasH - panelH) * 0.5f;
                ToolkitUi.DrawTexture(k, new Rect(PanelX, py, PanelW, panelH), ToolkitUi.Texture(k, "Panel"));
                DrawTitle(k, new Rect(PanelX, py + 14f, PanelW, 32f));
                ToolkitUi.DrawScrollHints(k, PanelX, py, shown, _scroll, n);

                GUIStyle label = ToolkitUi.Style(k, "Label"), labelFocus = ToolkitUi.Style(k, "LabelFocus");
                GUIStyle left = ToolkitUi.Style(k, "TextLeft"), right = ToolkitUi.Style(k, "TextRight");
                GUIStyle leftDark = ToolkitUi.Style(k, "TextLeftDark"), rightDark = ToolkitUi.Style(k, "TextRightDark");
                Texture2D cell = ToolkitUi.Texture(k, "Cell"), cellFocus = ToolkitUi.Texture(k, "CellFocus");
                for (int i = _scroll; i < _scroll + shown && i < n; i++)
                {
                    Rect r = new Rect(RowX, py + RowTop + (i - _scroll) * RowStep, RowW, RowH);
                    // While a pop-up is open only its buttons are clickable: the toolkit highlights any registered
                    // area under the mouse, so rows behind it would light up (John, 2026-12-02, with a mouse).
                    if (_popItems == null) ToolkitUi.AddClick(_clicks, r, i);
                    bool focus = i == _cursor;
                    ToolkitUi.DrawTexture(k, r, focus ? cellFocus : cell);
                    Row row = _rows[i];
                    if (row.Done) GUI.Label(r, row.Name, focus ? labelFocus : label);
                    else ToolkitUi.DrawValues(r, row.Name, ValueOf(row), focus ? leftDark : left, focus ? rightDark : right);
                }
                // The Heading style is left-aligned with no padding, which put the 0.1.0 hint on the panel's gold border
                // (John's screenshot). A centred copy, kept within the rows' width, sits inside the panel.
                if (_hint == null)
                {
                    _hint = new GUIStyle(ToolkitUi.Style(k, "Heading"));
                    _hint.alignment = TextAnchor.MiddleCenter;
                    _hint.wordWrap = false;
                    _hint.clipping = TextClipping.Clip;
                }
                string hint = _picking ? FileName(_pickFile) + " goes in: " + Pretty(_pickDir)
                    : ToolkitUi.Loc(_notice ?? (_mods.Count == 0 ? HintNone : Pending() ? HintPending : LivePending() ? HintLive : HintIdle));
                GUI.Label(new Rect(RowX, py + RowTop + shown * RowStep + 4f, RowW, 26f), hint, _hint);
                if (_popItems != null) DrawPopup(k);
            }
            catch (Exception e)
            {
                Fail("Draw", e);
            }
        }

        // "MOD HAACKS" in the game's title style (the game writes top-level menu titles in capitals, like MISC. and
        // SETTINGS), with the second A smaller and raised.
        private void DrawTitle(object k, Rect area)
        {
            GUIStyle title = ToolkitUi.Style(k, "Title");
            if (!RaisedA)
            {
                GUI.Label(area, "MOD HAACKS", title);
                return;
            }
            if (_titleBig == null)
            {
                _titleBig = new GUIStyle(title);
                _titleBig.alignment = TextAnchor.UpperLeft;
                _titleBig.padding = new RectOffset(0, 0, 0, 0);
                _titleBig.margin = new RectOffset(0, 0, 0, 0);
                _titleBig.wordWrap = false;
                _titleBig.clipping = TextClipping.Overflow;
                _titleSmall = new GUIStyle(_titleBig);
                int size = title.fontSize > 0 ? title.fontSize : Mathf.RoundToInt(_titleBig.lineHeight);
                _titleSmall.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * 0.62f));
            }
            float w1 = _titleBig.CalcSize(new GUIContent("MOD HA")).x;
            float wa = _titleSmall.CalcSize(new GUIContent("A")).x;
            float w2 = _titleBig.CalcSize(new GUIContent("CKS")).x;
            float bigH = _titleBig.CalcSize(new GUIContent("MOD HA")).y;
            float x = area.x + (area.width - (w1 + wa + w2)) * 0.5f;
            // Where the original style would put the text inside the 32 px title area, so the title sits where the
            // game's own titles do.
            float top = area.y;
            switch (title.alignment)
            {
                case TextAnchor.MiddleLeft:
                case TextAnchor.MiddleCenter:
                case TextAnchor.MiddleRight:
                    top = area.y + (area.height - bigH) * 0.5f;
                    break;
                case TextAnchor.LowerLeft:
                case TextAnchor.LowerCenter:
                case TextAnchor.LowerRight:
                    top = area.yMax - bigH;
                    break;
                default:
                    top = area.y + title.padding.top;
                    break;
            }
            GUI.Label(new Rect(x, top, w1 + 2f, bigH), "MOD HA", _titleBig);
            GUI.Label(new Rect(x + w1, top + 1f, wa + 2f, bigH), "A", _titleSmall);
            GUI.Label(new Rect(x + w1 + wa, top, w2 + 2f, bigH), "CKS", _titleBig);
            if (!_loggedTitle)
            {
                _loggedTitle = true;
                MelonLogger.Msg("title: font size " + title.fontSize + ", small A " + _titleSmall.fontSize + ", alignment " + title.alignment + ", widths " + w1 + "+" + wa + "+" + w2);
            }
        }

        private void Fail(string where, Exception e)
        {
            Exception inner = e.InnerException ?? e;
            if (!_failed) MelonLogger.Warning("Mods screen " + where + " failed, closing it: " + inner.GetType().Name + ": " + inner.Message);
            _failed = true;
        }
    }
}
