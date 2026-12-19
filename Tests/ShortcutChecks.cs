using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Input;
using OpenClipboard.Core;
using OpenClipboard.Platform;

namespace OpenClipboard.Tests;

internal static partial class Program
{
    private static void CheckShortcuts(string path)
    {
        CheckPasteKeys(path);
        Check(new Preferences().HotKey == "Ctrl + Shift + V" && HotKeys.Options[0] == HotKeys.Default &&
            HotKeys.Options.Contains("Win + V") && HotKeys.Options.Contains("Win + Shift + V") &&
            HotKeys.Fallbacks.All(k => !k.Contains("Ctrl + Alt") && !k.Contains("Win")), "history presets and automatic fallbacks");
        foreach (var value in HotKeys.Options.Concat(HotKeys.Fallbacks).Concat(new[] { "Ctrl + K", "Alt + V", "Ctrl + Shift + O",
            "Ctrl + Alt + V", "Win + Ctrl + Alt + Shift + NumPad4", "Win + 9", "F8", "Shift + F6", "Alt + PageUp", "Win + [" }))
            Check(HotKeys.TryParse(value, out var mods, out var key) && value == HotKeys.Format(mods, key), "round trip " + value);
        foreach (var bad in new string?[] { null, "", "V", "Shift + V", "Ctrl + V", "Alt + F4", "Ctrl + Shift + C",
            "Ctrl + Alt + F12", "Ctrl + Alt + Windows", "Ctrl + Ctrl + V", "Alt + Ctrl + V", "Win + Win + V", "Win + LWin",
            "Ctrl + Alt + 68", "Ctrl + Alt + D4", "Ctrl + Alt + Shift + none", "Ctrl + Alt + Delete" })
            Check(!HotKeys.TryParse(bad, out _, out _), "no malformed or protected binding " + bad);

        string file = Path.Combine(path, "history.sqlite");
        foreach (string previous in new[] { "Ctrl + Alt + V", "Ctrl + Alt + Space", "Alt + Shift + V" })
        {
            byte[] old = SealedFixture(Encoding.UTF8.GetBytes("{\"HotKey\":\"" + previous + "\",\"PauseKey\":\"Ctrl + Alt + P\"}"));
            using (var db = new Database(file)) db.Execute("UPDATE preferences SET data=? WHERE id=1", old);
            using (var store = new History(path))
                Check(store.Settings.HotKey == (previous == "Ctrl + Alt + V" ? HotKeys.Default : previous) &&
                    store.Settings.PauseKey == "Ctrl + Alt + P", "upgrade only the former history default");
            using (var db = new Database(file))
                Check(FirstBlob(db, "SELECT data FROM preferences WHERE id=1").SequenceEqual(old) == (previous != "Ctrl + Alt + V"),
                    "rewrite only migrated preferences");
            using (var store = new History(path))
            {
                var updated = store.Settings.Clone();
                updated.HotKey = "Ctrl + Alt + V";
                store.Save(updated);
            }
            using (var store = new History(path)) Check(store.Settings.HotKey == "Ctrl + Alt + V", "explicit old chord survives restart");
        }

        var p = new Preferences { PauseKey = "Ctrl + Alt + 0", QuickKey = "Ctrl + Alt + Shift + V",
            PointerKey = "Ctrl + Alt + Shift + NumPad2", QuickFromView = true };
        Check(HotKeys.Conflict(p, GlobalAction.History, p.QuickKey) != null, "reject duplicate key");
        Check(HotKeys.Conflict(p, GlobalAction.History, "Ctrl + 1") != null &&
            HotKeys.Conflict(p, GlobalAction.History, "Win + 1") == null, "layout keeps priority only on its actual chord");
        Check(HotKeys.Conflict(p, GlobalAction.Plain, "Alt + Shift + 9") != null, "reserve alternate digit");
        Check(HotKeys.Conflict(p, GlobalAction.Plain, "Alt + Shift + NumPad0") != null, "reserve alternate keypad zero");
        Check(HotKeys.Conflict(p, GlobalAction.Plain, "Ctrl + Alt + Shift + 7") == null, "other numbers available");
        Check(HotKeys.NumberIndex(Key.D1) == 0 && HotKeys.NumberIndex(Key.NumPad9) == 8 &&
            HotKeys.NumberIndex(Key.D0) == 9 && HotKeys.NumberIndex(Key.NumPad0) == 9 &&
            HotKeys.NumberIndex(Key.V) == -1, "top and keypad digits");
        using (var history = new History(path)) history.Save(p);
        using (var history = new History(path))
            Check(history.Settings.QuickFromView && HotKeys.Actions.All(a => HotKeys.Get(p, a) == HotKeys.Get(history.Settings, a)),
                "independent shortcut persistence");
        var legacy = new Preferences { QuickKey = null!, HotKey = "Ctrl + V", PauseKey = HotKeys.Default, Numbers = (NumberModifier)57 };
        legacy.Validate();
        Check(legacy.QuickKey == "" && legacy.PauseKey == "" && legacy.HotKey == HotKeys.Default &&
            legacy.Numbers == NumberModifier.Alt, "legacy and invalid keys repaired");

        var used = new Dictionary<int, uint>();
        uint blocked = ('V' << 16) | 6;
        using var bindings = new ShortcutBindings((id, mod, key) =>
        {
            if ((mod & 0x4000) == 0) throw new Exception("missing MOD_NOREPEAT");
            uint msg = (key << 16) | (mod & 15);
            if (msg == blocked || used.ContainsValue(msg)) return false;
            used.Add(id, msg);
            return true;
        }, id => used.Remove(id));
        Check(bindings.Apply(p) && bindings[GlobalAction.History] == "Alt + Shift + V" &&
            bindings.NeedsRetry(p) && used.Count == 4, "fallback without losing optional actions");
        var fallback = used.Single(pair => pair.Value == ('V' << 16 | 5));
        Check(bindings.Resolve(fallback.Key, fallback.Value) == GlobalAction.History &&
            bindings.Resolve(fallback.Key, blocked) == null, "ignore mismatched WM_HOTKEY");
        blocked = 0;
        Check(bindings.Apply(p) && !bindings.NeedsRetry(p) && used.Count == 4 &&
            bindings.Resolve(fallback.Key, fallback.Value) == null, "recover preferred and drop stale messages");
        foreach (var (chord, flags) in new[] { ("Win + V", 8u), ("Win + Shift + V", 12u) })
        {
            var win = p.Clone();
            win.HotKey = chord;
            blocked = ('V' << 16) | flags;
            Check(!bindings.Apply(win, p) && bindings[GlobalAction.History] == HotKeys.Default,
                "reserved Windows shortcut leaves the working shortcut intact");
            blocked = 0;
            Check(bindings.Apply(win, p) && bindings[GlobalAction.History] == chord && used.Count == 4, "bind " + chord);
            var registered = used.Single(pair => pair.Value == ('V' << 16 | flags));
            Check(bindings.Resolve(registered.Key, registered.Value) == GlobalAction.History &&
                bindings.Resolve(registered.Key, registered.Value & ~8u) == null, "Windows flag is part of WM_HOTKEY");
            using (var store = new History(path)) store.Save(win);
            using (var store = new History(path)) Check(store.Settings.HotKey == chord, "persist " + chord);
            Check(bindings.Apply(p, win) && bindings.Resolve(registered.Key, registered.Value) == null, "release " + chord);
        }
        var change = p.Clone();
        change.HotKey = "Ctrl + Alt + B";
        change.QuickKey = "Ctrl + Alt + Q";
        blocked = ('Q' << 16) | 3;
        Check(!bindings.Apply(change, p) && used.Count == 4 && bindings[GlobalAction.History] == p.HotKey &&
            bindings[GlobalAction.Plain] == p.QuickKey, "roll back partial registration");
        change = p.Clone();
        change.Numbers = NumberModifier.ControlAlt;
        Check(bindings.Apply(change, p) && used.Count == 2 && !bindings.NeedsRetry(change)
            && bindings[GlobalAction.Pause] == "" && bindings[GlobalAction.Pointer] == "", "numbers preempt all overlapping globals");
        Check(bindings.Apply(p, change) && used.Count == 4, "recover after digit setting changes");
        change = p.Clone();
        change.QuickKey = "";
        Check(bindings.Apply(change, p) && used.Count == 3 && bindings[GlobalAction.Plain] == "", "clear optional action");
        bindings.Dispose();
        Check(used.Count == 0, "release all shortcuts");
    }
}
