using System.Buffers.Binary;
using SlateCompanion.UI;
using SlateCompanion.UI.TotkViews;

namespace SlateCompanion.Totk;

/// <summary>
/// --totk-selftest [totk data folder] [profile folder]: checks of the TOTK readers. With no arguments only what needs
/// no game files runs (made-up saves, hashing, texture blocks, backup and restore in a temporary folder), so CI can run
/// it. With a built data folder (store/totk/game) and a profile folder (a copy of profile/save/&lt;uid&gt;), the real
/// data and saves are checked too. Nothing outside the temporary folder is written.
/// </summary>
public static class TotkSelfTest
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}");
    }

    public static int Run(string[] args)
    {
        failed = passed = 0;
        Hashing();
        Saves();
        Textures();
        Looks();
        BackupRestore();
        if (args.Length > 1) RealData(args[1], args.Length > 2 ? args[2] : null);
        Console.WriteLine($"{passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    static void Hashing()
    {
        Check(Mm3.Hash("") == 0, "murmur3 of nothing is 0");
        Check(Mm3.Hash("hello") == 0x248bfa47, "murmur3(\"hello\") matches the reference");
        Check(Mm3.Hash("Clear") != Mm3.Hash("clear"), "murmur3 is case sensitive");
    }

    /// <summary>A save with the given entries, laid out as the game does (sections in type order, 0 hash between).</summary>
    static byte[] MakeSave(IEnumerable<(TotkSave.T type, string name, uint value)> entries, ulong[]? keys = null)
    {
        var byType = entries.GroupBy(e => e.type).ToDictionary(g => g.Key, g => g.ToList());
        var table = new List<(uint, uint)>();
        int keyCount = keys?.Length ?? 0;
        for (int t = 0; t <= (int)TotkSave.T.Bool64bitKey; t++)
        {
            table.Add((0, 0));
            if ((TotkSave.T)t == TotkSave.T.Bool64bitKey && keyCount > 0) table.Add((0xdead, 0)); // offset patched below
            else if (byType.TryGetValue((TotkSave.T)t, out var list))
                foreach (var e in list) table.Add((Mm3.Hash(e.name), e.value));
        }
        int end = 0x20 + table.Count * 8;
        var d = new byte[end + keyCount * 8];
        BinaryPrimitives.WriteUInt32LittleEndian(d, 0x01020304);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(4), 0x472);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(8), (uint)end);
        for (int i = 0; i < table.Count; i++)
        {
            var (h, v) = table[i];
            if (h == 0xdead) v = (uint)end;
            BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(0x20 + i * 8), h);
            BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(0x24 + i * 8), v);
        }
        for (int i = 0; i < keyCount; i++) BinaryPrimitives.WriteUInt64LittleEndian(d.AsSpan(end + i * 8), keys![i]);
        return d;
    }

    static void Saves()
    {
        uint clear = Mm3.Hash("Clear");
        var bytes = MakeSave([
            (TotkSave.T.Bool, "IsVisitLocation.Lightroot_A", 1),
            (TotkSave.T.Bool, "IsVisitLocation.Lightroot_B", 0),
            (TotkSave.T.Bool, "IsActivateCannon.Tower_A", 1),
            (TotkSave.T.Bool, "IsAppearKorok.111", 1),
            (TotkSave.T.Int, "PlayerStatus.MaxLife", 40),
            (TotkSave.T.Enum, "DungeonState.Dungeon001", clear),
            (TotkSave.T.Enum, "DungeonState.Dungeon002", Mm3.Hash("Open")),
            (TotkSave.T.Enum, "KorokCarryProgress.222", clear),
            (TotkSave.T.Enum, "PictureBookData.Animal_Horse_A.State", Mm3.Hash("TakePhoto")),
            (TotkSave.T.Enum, "PictureBookData.Animal_Bear_A.State", Mm3.Hash("Unopened")),
            (TotkSave.T.Enum, "Quest_A_State", Mm3.Hash("Step2")),
            (TotkSave.T.Enum, "Quest_B_State", Mm3.Hash("Done")),
        ], [0x1234_5678_9abc_def0]);
        var s = new TotkSave(bytes);
        Check(s.Version == 0x472, "save version read");
        Check(s.Bool("IsVisitLocation.Lightroot_A") && !s.Bool("IsVisitLocation.Lightroot_B"), "bools read");
        Check(!s.Bool("PlayerStatus.MaxLife"), "an int is not read as a bool");
        Check(s.Int("PlayerStatus.MaxLife") == 40, "ints read");
        Check(s.Enum("DungeonState.Dungeon001") == clear, "enums read");
        Check(s.Key(0x1234_5678_9abc_def0) && !s.Key(1), "64-bit keys read");

        bool refused(byte[] b) { try { _ = new TotkSave(b); return false; } catch (InvalidDataException) { return true; } }
        Check(refused(new byte[0x40]), "a file that isn't a save is refused");
        var cut = (byte[])bytes.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(cut.AsSpan(8), (uint)bytes.Length + 100);
        Check(refused(cut), "a damaged header is refused");

        var data = new TotkData
        {
            Shrines = [new("Dungeon001", "A", "shrine", "surface", 0, 0, 0), new("Dungeon002", "B", "shrine", "surface", 0, 0, 0)],
            Lightroots = [new("Lightroot_A", "A", "lightroot", "depths", 0, 0, 0), new("Lightroot_B", "B", "lightroot", "depths", 0, 0, 0)],
            Towers = [new("Tower_A", "A", "tower", "surface", 0, 0, 0)],
            Koroks = [new("111", "hidden", "surface", 0, 0, 0), new("222", "carry", "surface", 0, 0, 0), new("333", "hidden", "surface", 0, 0, 0)],
            Compendium = [new("Animal_Horse_A", "Horse", null, "Creatures"), new("Animal_Bear_A", "Bear", null, "Creatures")],
            Quests = [
                new("QA", "Quest A", "side", 0, Mm3.Hash("Quest_A_State"), Mm3.Hash("Step3"), ["Step1", "Step2", "Step3"], null, [], null, null, null),
                new("QB", "Quest B", "side", 0, Mm3.Hash("Quest_B_State"), Mm3.Hash("Done"), ["Step1", "Done"], null, [], null, null, null),
            ],
        };
        var (done, steps) = TotkProgress.Evaluate(s, data);
        Check(done.SetEquals(["shrine:Dungeon001", "lightroot:Lightroot_A", "tower:Tower_A", "korok:111", "korok:222", "book:Animal_Horse_A", "quest:QB"]),
            "what's done: " + string.Join(", ", done.Order()));
        Check(steps.GetValueOrDefault("QA") == "Step2", "a quest's current step");
    }

    static void Textures()
    {
        // an ASTC "void extent" block: one colour for the whole block (LDR, 16-bit channels)
        var block = new byte[16];
        BinaryPrimitives.WriteUInt64LittleEndian(block, 0xFFFF_FFFF_FFFF_FDFC);
        BinaryPrimitives.WriteUInt16LittleEndian(block.AsSpan(8), 0xFFFF);   // red
        BinaryPrimitives.WriteUInt16LittleEndian(block.AsSpan(10), 0x8080);  // green
        BinaryPrimitives.WriteUInt16LittleEndian(block.AsSpan(12), 0x0000);  // blue
        BinaryPrimitives.WriteUInt16LittleEndian(block.AsSpan(14), 0xFFFF);  // alpha
        var px = Astc.Decode(block, 12, 12, 12, 12, false);
        bool all = true;
        for (int i = 0; i < 144; i++)
            all &= px[i * 4] == 255 && Math.Abs(px[i * 4 + 1] - 128) <= 1 && px[i * 4 + 2] == 0 && px[i * 4 + 3] == 255;
        Check(px.Length == 12 * 12 * 4 && all, "ASTC single-colour block decodes");
    }

    static void Looks()
    {
        var botw = Avalonia.Media.Color.Parse("#4fd1ff");
        Look.Apply("botw");
        Check(Look.Parse("#4fd1ff") == botw, "the Savage Wind look keeps its colours");
        Look.Apply("totk");
        var t = Look.Parse("#4fd1ff");
        Check(t != botw && t.G > t.R, "the TOTK look recolours the Sheikah blue (to teal)");
        Look.Apply("botw");
    }

    static void BackupRestore()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "slatecompanion-selftest-" + Environment.ProcessId);
        try
        {
            var slot = Path.Combine(tmp, "profile", "0123", "slot_00");
            Directory.CreateDirectory(slot);
            var a = MakeSave([(TotkSave.T.Int, "PlayerStatus.MaxLife", 12)]);
            var b = MakeSave([(TotkSave.T.Int, "PlayerStatus.MaxLife", 80)]);
            File.WriteAllBytes(Path.Combine(slot, "progress.sav"), a);
            var root = Path.Combine(tmp, "backups");
            var saved = TotkGame.Backup(root, slot, "test");
            Check(File.ReadAllBytes(Path.Combine(saved, "progress.sav")).SequenceEqual(a), "a slot is backed up");

            File.WriteAllBytes(Path.Combine(slot, "progress.sav"), b);
            TotkGame.Restore(root, saved, slot);
            Check(TotkSave.Load(Path.Combine(slot, "progress.sav")).Int("PlayerStatus.MaxLife") == 12, "a backup is restored");
            var before = Directory.GetDirectories(root).FirstOrDefault(d => d.EndsWith("before-restore"));
            Check(before != null && TotkSave.Load(Path.Combine(before, "0123", "slot_00", "progress.sav")).Int("PlayerStatus.MaxLife") == 80,
                "the slot as it was is backed up before a restore");
            Check(!Directory.Exists(slot + ".old") && !Directory.Exists(slot + ".restoring"), "no leftovers after a restore");

            var zip = Path.Combine(tmp, "export.zip");
            TotkGame.Export([slot], zip);
            var work = Path.Combine(tmp, "import");
            var found = TotkGame.Inspect(zip, work);
            Check(found.Count == 1 && Path.GetFileName(found[0]) == "slot_00" && File.ReadAllBytes(Path.Combine(found[0], "progress.sav")).SequenceEqual(a), "a slot exported to a .zip reads back");
            Check(TotkGame.Inspect(Path.Combine(slot, "progress.sav"), work).Count == 1, "a progress.sav is taken as its slot");
            var other = Path.Combine(tmp, "profile", "0123", "slot_03");
            TotkGame.Restore(root, found[0], other);
            Check(File.ReadAllBytes(Path.Combine(other, "progress.sav")).SequenceEqual(a), "a slot is imported into another slot");
            TotkGame.Delete(root, other);
            Check(!Directory.Exists(other) && Directory.GetDirectories(root).Any(d => d.EndsWith("before-delete") && File.Exists(Path.Combine(d, "0123", "slot_03", "progress.sav"))),
                "a deleted slot is backed up first");
            bool notSave = false;
            try { TotkGame.Inspect(tmp + "-none", work); } catch (Exception e) when (e is IOException or InvalidDataException) { notSave = true; }
            Check(notSave, "a folder without a save is refused");

            var bad = Path.Combine(tmp, "bad");
            Directory.CreateDirectory(bad);
            File.WriteAllBytes(Path.Combine(bad, "progress.sav"), new byte[64]);
            bool refused = false;
            try { TotkGame.Restore(root, bad, slot); } catch (InvalidDataException) { refused = true; }
            Check(refused && TotkSave.Load(Path.Combine(slot, "progress.sav")).Int("PlayerStatus.MaxLife") == 12, "a damaged backup is refused and the slot kept");
        }
        finally { try { Directory.Delete(tmp, true); } catch (IOException) { } }
    }

    static void RealData(string gameData, string? profile)
    {
        var d = TotkData.Load(Path.Combine(gameData, "data.json"));
        Check(d != null, "data.json loads");
        if (d == null) return;
        Check(d.Shrines.Count == 152, $"152 shrines ({d.Shrines.Count})");
        Check(d.Lightroots.Count == 120, $"120 lightroots ({d.Lightroots.Count})");
        Check(d.Towers.Count == 15, $"15 skyview towers ({d.Towers.Count})");
        Check(d.Koroks.Count(k => k.Kind == "hidden") + 2 * d.Koroks.Count(k => k.Kind == "carry") == 1000, "1000 Korok seeds");
        Check(d.Compendium.Count == 509, $"509 compendium entries ({d.Compendium.Count})");
        Check(d.Quests.Count(q => q.State != 0) > 200, "most quests have a save state");
        Check(d.Armor.All(a => a.Ranks.Length >= 1 && a.Ranks.All(r => r.Actor.Length > 0)), "every armor rank names an actor");
        foreach (var layer in new[] { "sky", "surface", "depths" })
            Check(File.Exists(Path.Combine(gameData, "tiles", layer, "0", "0", "0.webp")), $"{layer} map tiles built");
        if (profile == null) return;
        var slots = TotkProgress.SlotsOf(profile);
        Check(slots.Count > 0, $"slots found in the profile ({slots.Count})");
        foreach (var sl in slots)
        {
            var s = TotkSave.Load(Path.Combine(sl.Folder, "progress.sav"));
            var (done, _) = TotkProgress.Evaluate(s, d);
            Console.WriteLine($"     {Path.GetFileName(sl.Folder)}: {done.Count} done, {s.Int("PlayerStatus.MaxLife") / 4} hearts");
            Check(done.Count >= 0 && s.Int("PlayerStatus.MaxLife") is > 0, $"{Path.GetFileName(sl.Folder)} reads");
        }
        if (slots.Count > 0) Equip(slots.OrderByDescending(x => new FileInfo(Path.Combine(x.Folder, "progress.sav")).Length).First().Folder);
    }

    /// <summary>Equipment changes, on a copy of a real slot (the slot itself is only read).</summary>
    static void Equip(string realSlot)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "slatecompanion-equiptest-" + Environment.ProcessId);
        try
        {
            var slot = Path.Combine(tmp, "profile", "0123", Path.GetFileName(realSlot));
            Directory.CreateDirectory(slot);
            File.Copy(Path.Combine(realSlot, "progress.sav"), Path.Combine(slot, "progress.sav"));
            var file = Path.Combine(slot, "progress.sav");
            var before = File.ReadAllBytes(file);
            var s0 = new TotkSave((byte[])before.Clone());
            var names = s0.Strings("Pouch.Weapon.Content.Name");
            int now = TotkEquip.Equipped(s0, "Weapon");
            int other = Array.FindIndex(names, n => n.Length > 0 && Equipment.SlotOf(n) == "Weapon");
            for (int i = 0; i < names.Length; i++) if (i != now && names[i].Length > 0) { other = i; break; }
            Console.WriteLine($"     equip test on {Path.GetFileName(realSlot)}: weapon {now} → {other}");
            var backups = new List<string>();
            var what = TotkEquip.Edit(slot, s => TotkEquip.Apply(s, new Dictionary<string, int?> { ["Weapon"] = other }, new Dictionary<string, string> { ["Weapon"] = names[other] }),
                f => backups.Add(TotkGame.Backup(Path.Combine(tmp, "backups"), f, "before-equip")));
            var after = File.ReadAllBytes(file);
            var s1 = new TotkSave(after);
            Check(other == now ? what == "nothing to change" : TotkEquip.Equipped(s1, "Weapon") == other, $"a weapon is equipped ({what})");
            int diff = 0; for (int i = 0; i < after.Length; i++) if (after[i] != before[i]) diff++;
            Check(after.Length == before.Length && diff <= 4, $"only the equip number changed ({diff} bytes)");
            Check(other == now || (backups.Count == 1 && File.ReadAllBytes(Path.Combine(backups[0], "progress.sav")).SequenceEqual(before)), "the slot was backed up first");
            Check(s1.Ints("Pouch.Weapon.EquipIndex").Skip(1).SequenceEqual(s0.Ints("Pouch.Weapon.EquipIndex").Skip(1)), "the rest of the equip list is kept");
            var others = Equipment.Slots.Where(x => x != "Weapon").Select(x => TotkEquip.Equipped(s1, x)).SequenceEqual(Equipment.Slots.Where(x => x != "Weapon").Select(x => TotkEquip.Equipped(s0, x)));
            Check(others, "the other slots are untouched");

            TotkEquip.Edit(slot, s => TotkEquip.Apply(s, new Dictionary<string, int?> { ["Weapon"] = null, ["Head"] = null }), _ => { });
            var s2 = TotkSave.Load(file);
            Check(TotkEquip.Equipped(s2, "Weapon") == -1 && TotkEquip.Equipped(s2, "Head") == -1, "taking off sets nothing (-1)");

            var kept = File.ReadAllBytes(file);
            bool refused = false;
            try { TotkEquip.Edit(slot, s => TotkEquip.Apply(s, new Dictionary<string, int?> { ["Weapon"] = other }, new Dictionary<string, string> { ["Weapon"] = "Weapon_Sword_999" }), _ => { }); }
            catch (SaveManager.SaveException) { refused = true; }
            Check(refused && File.ReadAllBytes(file).SequenceEqual(kept), "an item that moved since is refused, the save kept");
            refused = false;
            int upper = Array.FindIndex(s2.Strings("Pouch.Armor.Content.Name"), n => Equipment.SlotOf(n) == "Upper");
            try { TotkEquip.Edit(slot, s => TotkEquip.Apply(s, new Dictionary<string, int?> { ["Head"] = upper }), _ => { }); }
            catch (SaveManager.SaveException) { refused = true; }
            Check(upper < 0 || (refused && File.ReadAllBytes(file).SequenceEqual(kept)), "body armor can't go on the head");
            Check(!File.Exists(file + ".slatecompanion"), "no leftovers after an edit");
        }
        finally { try { Directory.Delete(tmp, true); } catch (IOException) { } }
    }
}
