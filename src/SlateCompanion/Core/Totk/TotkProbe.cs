namespace SlateCompanion.Totk;

/// <summary>
/// --totk-probe &lt;game folder&gt; &lt;out folder&gt; [what...]: developer checks of the readers against the player's own game
/// files (writes a few decoded textures and text dumps to the out folder; nothing is changed in the game folder).
/// </summary>
public static class TotkProbe
{
    /// <summary>--totk-build &lt;game folder&gt; &lt;totk data folder&gt; [lang] [data-only]: the builder, without the window.</summary>
    public static int Build(string[] args)
    {
        var b = new TotkBuilder(args[2]);
        if (args.Length > 4 && args[4] == "data-only")
        {
            using var f = TotkFiles.Open(args[1])!;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var d = TotkBuilder.BuildData(f, args.Length > 3 ? args[3] : "USen");
            Directory.CreateDirectory(args[2]);
            File.WriteAllText(Path.Combine(args[2], "data.json"), System.Text.Json.JsonSerializer.Serialize(d, TotkData.Json));
            Console.WriteLine($"data in {sw.ElapsedMilliseconds} ms: {d.Shrines.Count} shrines, {d.Lightroots.Count} lightroots, {d.Towers.Count} towers, {d.Places.Count} places, {d.Koroks.Count} koroks, {d.Quests.Count} quests, {d.Items.Count} items, {d.Compendium.Count} compendium, {d.Armor.Count} armor, {d.Recipes.Count} recipes, {d.Tips.Count} tips");
            return 0;
        }
        var t = new Thread(() => { while (b.State is "building" or "none") { Console.WriteLine($"{b.Progress:P0} {b.Message}"); Thread.Sleep(5000); } }) { IsBackground = true };
        t.Start();
        b.RunNow(args[1], args.Length > 3 ? args[3] : "USen");
        Console.WriteLine($"{b.State}: {b.Message}");
        return b.State == "ready" ? 0 : 1;
    }

    public static int Run(string[] args)
    {
        using var f = TotkFiles.Open(args[1]) ?? throw new DirectoryNotFoundException("No TOTK game files there.");
        var outDir = args[2];
        Directory.CreateDirectory(outDir);
        foreach (var what in args.Skip(3))
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (what.StartsWith("tex:"))
            {
                var p = what[4..];
                var t = TotkTex.Load(f, p, true);
                if (t == null) { Console.WriteLine("missing " + p); continue; }
                var name = Path.GetFileName(p).Replace(".bntx.zs", "") + ".png";
                TotkTex.Save(t.Value.rgba, t.Value.w, t.Value.h, Path.Combine(outDir, name), 1024);
                Console.WriteLine($"{p}: {t.Value.w}x{t.Value.h} in {sw.ElapsedMilliseconds} ms -> {name}");
            }
            else if (what.StartsWith("msbt:"))
            {
                var parts = what[5..].Split(':');  // lang:file
                var sarc = GameAssets.Sarc(f.Read($"Mals/{parts[0]}.Product.142.sarc.zs"));
                var text = GameText.Read(sarc[parts[1]]);
                File.WriteAllLines(Path.Combine(outDir, Path.GetFileName(parts[1]) + ".txt"), text.OrderBy(k => k.Key).Select(kv => kv.Key + "\t" + kv.Value.Replace("\n", "\\n")));
                Console.WriteLine($"{parts[1]}: {text.Count} labels");
            }
            else if (what.StartsWith("save:"))
            {
                var s = TotkSave.Load(what[5..]);
                Console.WriteLine($"save v{s.Version:X}: rupees {s.Int("PlayerStatus.CurrentRupee")} life {s.Int("PlayerStatus.MaxLife")} stamina {s.Float("PlayerStatus.MaxStamina")} pos {string.Join(",", s.Vector3("PlayerStatus.SavePos") ?? [])} keys {s.KeyCount}");
                Console.WriteLine("weapons: " + string.Join(", ", s.Strings("Pouch.Weapon.Content.Name").Where(n => n != "")));
                uint clear = Mm3.Hash("Clear");
                Console.WriteLine("shrines clear: " + Enumerable.Range(0, 160).Count(i => s.Enum($"DungeonState.Dungeon{i:000}") == clear));
            }
            else if (what.StartsWith("byml:"))
            {
                var o = Byml.Parse(f.Read(what[5..]));
                var json = System.Text.Json.JsonSerializer.Serialize(o, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(Path.Combine(outDir, Path.GetFileName(what[5..]) + ".json"), json);
                Console.WriteLine($"{what[5..]}: {json.Length} chars");
            }
        }
        return 0;
    }
}
