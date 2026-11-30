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

        public void Enter()
        {
            try
            {
                _failed = false;
                _child = null;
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

        private void BuildRows()
        {
            _rows.Clear();
            string game = MelonUtils.GameDirectory;
            _mods = ModLibrary.Scan(game);
            _state = ModState.Load(game);
            // Pages other mods put here (ModsMenu.Register), first, like the Settings root's sub-page rows.
            foreach (ModsMenu.Page p in ModsMenu.Snapshot()) _rows.Add(new Row { Name = p.Label, Value = ">", Page = p });
            foreach (ModInfo m in _mods) _rows.Add(new Row { Name = m.Name, Mod = m });
            _rows.Add(new Row { Name = "Masterpiece Reborn", Value = ToolkitUi.Loc("Required") });
            _rows.Add(new Row { Name = "MelonLoader", Value = "v" + BuildInfo.Version });
            _loaderPresent = false;
            foreach (MelonPlugin p in MelonPlugin.RegisteredMelons)
            {
                if (p.Info != null && p.Info.Name == "Mod Haacks Loader") _loaderPresent = true;
                if (!Managed(p) && !HasPage(p)) AddMelon(p);
            }
            foreach (MelonMod m in MelonMod.RegisteredMelons)
            {
                if (!Managed(m) && !HasPage(m)) AddMelon(m);
            }
            _rows.Add(new Row { Name = ToolkitUi.Loc("Done"), Done = true });
        }

        private void AddMelon(MelonBase melon)
        {
            string name = melon.Info != null ? melon.Info.Name : melon.GetType().Name;
            string version = melon.Info != null ? melon.Info.Version : "";
            _rows.Add(new Row { Name = name, Value = string.IsNullOrEmpty(version) ? "" : "v" + version });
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
                if (m.Status == ModStatus.Ready && _state.Wants(m.Id) != _state.IsApplied(m)) return true;
            }
            return false;
        }

        // Left/right or Confirm on a mod row.
        private void Toggle(ModInfo m)
        {
            if (m.Status != ModStatus.Ready)
            {
                _notice = m.Status == ModStatus.NeedsSetup ? "Some of this mod's files aren't in game folders yet. Setup comes in a later version."
                    : m.Status == ModStatus.Blocked ? "This mod changes files Mod Haacks must not touch." : "This mod's folder has no files.";
                MelonLogger.Msg("not switching " + m.Id + ": " + m.Status + (m.Problem != null ? " (" + m.Problem + ")" : ""));
                return;
            }
            bool on = !_state.Wants(m.Id);
            if (on)
            {
                string other = _state.ConflictFor(m, _mods);
                if (other != null)
                {
                    _notice = "Uses the same file as " + other + ". Switch that one off first.";
                    MelonLogger.Msg("not switching on " + m.Id + ": conflicts with " + other);
                    return;
                }
            }
            _state.Want[m.Id] = on;
            _state.Save();
            _notice = null;
            MelonLogger.Msg("switched " + m.Id + (on ? " on" : " off") + " (applies at the next start)");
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
                if (click >= 0 && click < n)
                {
                    _cursor = click;
                    return Activate();
                }
                if (cancel)
                {
                    MelonLogger.Msg("Mods screen closed (Back)");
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
                    ToolkitUi.AddClick(_clicks, r, i);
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
                GUI.Label(new Rect(RowX, py + RowTop + shown * RowStep + 4f, RowW, 26f), ToolkitUi.Loc(_notice ?? (_mods.Count == 0 ? HintNone : Pending() ? HintPending : HintIdle)), _hint);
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
