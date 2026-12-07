namespace SlateCompanion.Totk;

/// <summary>
/// What Link has equipped in Tears of the Kingdom: per pouch, an index into its item list (Pouch.Weapon.EquipIndex;
/// armor has one per part, Pouch.Armor.EquipIndexes.Head/Upper/Bottom), -1 for nothing. The save keeps each as an int
/// array whose first number is the one in use. Changing it (opt-in, "Change equipment") rewrites those numbers in
/// progress.sav and nothing else: only while the game is closed and not writing a save, the slot backed up first.
/// Loadouts are shared in shape with Savage Wind's (Equipment.Slots), kept apart as "totk-loadouts".
/// </summary>
public static class TotkEquip
{
    public static string[] Slots => Equipment.Slots;

    /// <summary>The save's name for a slot's equip index.</summary>
    public static string Key(string slot) => slot switch
    {
        "Head" => "Pouch.Armor.EquipIndexes.Head",
        "Upper" => "Pouch.Armor.EquipIndexes.Upper",
        "Lower" => "Pouch.Armor.EquipIndexes.Bottom",
        _ => $"Pouch.{slot}.EquipIndex",
    };

    /// <summary>The pouch a slot's items are in.</summary>
    public static string Pouch(string slot) => slot is "Head" or "Upper" or "Lower" ? "Armor" : slot;

    /// <summary>The index equipped in a slot (-1: nothing).</summary>
    public static int Equipped(TotkSave s, string slot) =>
        s.Ints(Key(slot)) is { Length: > 0 } a ? a[0] : s.Int(Key(slot)) ?? -1;

    /// <summary>
    /// Sets what's equipped: for each slot given, the item at that index of its pouch (null: nothing). Slots not given
    /// stay as they are. <paramref name="expect"/> (slot → the item the screen showed) refuses the edit if the pouch
    /// changed since. Returns what changed, in words, or "nothing to change".
    /// </summary>
    public static string Apply(TotkSave s, IReadOnlyDictionary<string, int?> choice, IReadOnlyDictionary<string, string>? expect = null)
    {
        var changes = new List<string>();
        foreach (var (slot, idx) in choice)
        {
            if (!Slots.Contains(slot)) throw new SaveManager.SaveException("Not a slot", $"“{slot}” isn't an equipment slot. Nothing was changed.");
            int want = idx ?? -1;
            if (want >= 0)
            {
                var names = s.Strings($"Pouch.{Pouch(slot)}.Content.Name");
                if (want >= names.Length || names[want] is not { Length: > 0 } actor || Equipment.SlotOf(actor) != slot
                    || (expect != null && expect.TryGetValue(slot, out var shown) && shown != actor))
                    throw new SaveManager.SaveException("That item isn't there", $"The item for {Equipment.SlotNames[slot]} isn't in this save's pouch any more (the game may have saved since). Nothing was changed.");
            }
            int now = Equipped(s, slot);
            if (now == want) continue;
            if (!s.SetInt(Key(slot), want)) throw new SaveManager.SaveException("The save is missing its equipment list", $"{Key(slot)} isn't in this save. Nothing was changed.");
            changes.Add(want < 0 ? $"took off {Equipment.SlotNames[slot].ToLowerInvariant()}" : $"equipped {s.Strings($"Pouch.{Pouch(slot)}.Content.Name")[want]}");
        }
        return changes.Count == 0 ? "nothing to change" : string.Join(", ", changes);
    }

    /// <summary>
    /// Changes the slot's progress.sav: reads it, makes the change in memory, and only if something changed backs the
    /// slot up (<paramref name="backup"/>), writes the new file next to it, checks it reads back, and puts it in place.
    /// </summary>
    public static string Edit(string slotFolder, Func<TotkSave, string> change, Action<string> backup)
    {
        var file = Path.Combine(slotFolder, "progress.sav");
        var before = File.ReadAllBytes(file);
        var s = new TotkSave((byte[])before.Clone());
        var what = change(s);
        if (what == "nothing to change") return what;
        backup(slotFolder);
        var tmp = file + ".slatecompanion";
        File.WriteAllBytes(tmp, s.Data);
        try
        {
            var back = File.ReadAllBytes(tmp);
            if (back.Length != before.Length) throw new InvalidDataException("The changed save came out a different size.");
            _ = new TotkSave(back);
            File.Move(tmp, file, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
        Log.Info($"TOTK save changed ({Path.GetFileName(slotFolder)}): {what}");
        return what;
    }

    /// <summary>A loadout matched to the pouch now: the index for each slot, and what's missing (in words).</summary>
    public static (Dictionary<string, int?> choice, Dictionary<string, string> expect, List<string> missing) Resolve(Loadout l, Func<string, List<TotkProgress.PouchItem>> pouch, Func<string, string> name)
    {
        var choice = new Dictionary<string, int?>();
        var expect = new Dictionary<string, string>();
        var missing = new List<string>();
        foreach (var (slot, item) in l.Slots)
        {
            if (item == null) { choice[slot] = null; continue; }
            var candidates = pouch(Pouch(slot)).Where(p => p.Id == item.Actor && Equipment.SlotOf(p.Id) == slot).ToList();
            if (candidates.Count == 0) { missing.Add($"{Equipment.SlotNames.GetValueOrDefault(slot, slot)}: {name(item.Actor)}"); continue; }
            // the same copy if it's still there (same durability), else the one most like it
            var best = candidates.OrderBy(p => item.Value is int v ? Math.Abs(Value(p) - v) : 0).First();
            choice[slot] = best.Index;
            expect[slot] = best.Id;
        }
        return (choice, expect, missing);
    }

    /// <summary>What tells copies apart: durability for gear, the count for arrows.</summary>
    public static int Value(TotkProgress.PouchItem p) => Equipment.SlotOf(p.Id) == "Arrow" ? p.Count : p.Life;

    public static List<Loadout> LoadLoadouts() => App.Store.Get<List<Loadout>>("totk-loadouts") ?? [];
    public static void SaveLoadouts(List<Loadout> list) => App.Store.Put("totk-loadouts", list);
}
