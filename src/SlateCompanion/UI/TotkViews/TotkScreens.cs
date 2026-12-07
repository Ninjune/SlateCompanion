using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SlateCompanion.Totk;
using SlateCompanion.UI.Views;

namespace SlateCompanion.UI.TotkViews;

/// <summary>The Tears of the Kingdom screens, one per rune of the rail (the same runes as Breath of the Wild).</summary>
public static class TotkScreens
{
    public static ViewBase Make(string id) => id switch
    {
        "map" => new TkMap(),
        "launch" => new TkPlay(),
        "quests" => new TkQuests(),
        "shrines" => new TkShrines(),
        "koroks" => new TkKoroks(),
        "inventory" => new TkInventory(),
        "cooking" => new TkCooking(),
        "compendium" => new TkCompendium(),
        "armor" => new TkArmor(),
        "saves" => new TkSaves(),
        "guides" => new TkGuides(),
        "zeldadungeon" => new ZeldaDungeonView(ZeldaDungeonView.TotkUrl),
        "settings" => new TkSettingsView(),
        _ => new TkHome(),
    };

    /// <summary>What --screenshots opens each screen with.</summary>
    public static Dictionary<string, object?> Samples()
    {
        var d = App.Totk.Data;
        return new()
        {
            ["map"] = d?.Shrines.FirstOrDefault()?.Id, ["quests"] = d?.Quests.FirstOrDefault(q => q.Category == "main")?.Id,
            ["shrines"] = d?.Shrines.FirstOrDefault()?.Id, ["compendium"] = d?.Compendium.FirstOrDefault(c => c.Id == "Animal_Bear_A")?.Id,
            ["armor"] = d?.Armor.FirstOrDefault(a => a.Id == "Armor_001_Head")?.Id, ["cooking"] = "pot:Item_PlantGet_M,Item_PlantGet_M,Item_Meat_01,Item_Mushroom_E,Item_Ore_H",
        };
    }

    public static List<SearchHit> SearchIndex()
    {
        var list = new List<SearchHit>();
        var d = App.Totk.Data;
        if (d == null) return list;
        void Add(string kind, string name, string sub, string view, object? arg) => list.Add(new SearchHit(kind, name, sub, view, arg, Ui.Norm(name)));
        foreach (var s in d.Shrines) Add("Shrine", s.Name, Tk.LayerName(s.Layer), "shrines", s.Id);
        foreach (var s in d.Lightroots) Add("Lightroot", s.Name, "Depths", "shrines", s.Id);
        foreach (var s in d.Towers) Add("Skyview tower", s.Name, "", "shrines", s.Id);
        foreach (var p in d.Places) Add(Tk.KindName(p.Kind), p.Name, Tk.LayerName(p.Layer), "map", p.Id);
        foreach (var q in d.Quests) Add(Tk.QuestCat(q.Category), q.Name, q.Location ?? q.Giver ?? "", "quests", q.Id);
        foreach (var c in d.Compendium) Add("Compendium", c.Name, c.Category, "compendium", c.Id);
        foreach (var a in d.Armor) Add("Armor", a.Name, a.Set ?? "", "armor", a.Id);
        foreach (var r in d.Recipes.GroupBy(r => r.Result).Select(g => g.First())) Add("Recipe", r.Name, "", "cooking", r.Result);
        foreach (var i in d.Items.Where(i => i.Category is "Material")) Add("Material", i.Name, "", "cooking", "ing:" + i.Id);
        foreach (var t in d.Tips) Add("Tip", t.Name, "", "guides", t.Id);
        return list;
    }
}

/// <summary>Shared bits of the Tears of the Kingdom screens.</summary>
public static class Tk
{
    public static TotkProgress P => App.Totk;
    public static TotkData D => App.Totk.Data ?? new TotkData();

    static readonly Dictionary<string, Bitmap?> images = [];
    /// <summary>An item or compendium icon (128 px) built from the player's game files, or null.</summary>
    public static Bitmap? Icon(string id) => Load(Path.Combine(P.Builder.Folder, "icons", id + ".png"));
    public static Bitmap? Picture(string id) => Load(Path.Combine(P.Builder.Folder, "pictures", id + ".jpg"));
    static Bitmap? Load(string file)
    {
        if (images.TryGetValue(file, out var b)) return b;
        try { b = File.Exists(file) ? new Bitmap(file) : null; }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException) { b = null; }
        if (images.Count > 600) images.Clear();
        return images[file] = b;
    }

    public static Control IconBox(string id, double size = 40)
    {
        var img = Icon(id);
        var box = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(8), Background = Ui.Brush("PanelHi"), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1) };
        if (img != null) box.Child = new Image { Source = img, Width = size - 6, Height = size - 6, Stretch = Stretch.Uniform };
        return box;
    }

    public static string LayerName(string l) => l switch { "sky" => "Sky", "depths" => "Depths", _ => "Surface" };
    public static string KindName(string k) => k switch
    {
        "cave" => "Cave", "well" => "Well", "stable" => "Stable", "town" => "Town", "tear" => "Dragon's Tear geoglyph", "sky" => "Sky archipelago",
        "temple" => "Temple", "shop" => "Shop", "landmark" => "Landmark", "shrine" => "Shrine", "lightroot" => "Lightroot", "tower" => "Skyview tower", _ => k,
    };
    public static string QuestCat(string c) => c switch { "main" => "Main quest", "adventure" => "Side adventure", "shrine" => "Shrine quest", "minigame" => "Mini-game", _ => "Side quest" };

    /// <summary>The closest named place to a spot (for Koroks, which have no names of their own).</summary>
    public static string Near(double x, double z, string layer)
    {
        TotkPlace? best = null; double bd = double.MaxValue;
        foreach (var p in D.Places.Concat(D.Shrines).Concat(D.Towers))
        {
            if ((p.Layer == "depths") != (layer == "depths")) continue;
            double dd = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z);
            if (dd < bd) { bd = dd; best = p; }
        }
        return best == null ? "" : $"{Math.Sqrt(bd):0} m from {best.Name}";
    }

    public static string Coords(double x, double y, double z) => $"{x:0}, {z:0} · height {y:0}";

    /// <summary>The page shown while the game files aren't built (or the data couldn't be read).</summary>
    public static Control NotReady() => Ui.Empty("Tears of the Kingdom's game files aren't built yet. Open Settings to choose the TOTK PC folder.",
        Ui.Button("Open Settings", () => App.Main.Go("settings"), "primary"));

    public static Button MapButton(string id) => Ui.Button("Show on map", () => App.Main.Go("map", id), "small");
    public static Button WikiButton(string name) => Ui.Button("Zelda Dungeon", () => ZeldaDungeonView.Open("https://www.zeldadungeon.net/wiki/index.php?search=" + Uri.EscapeDataString(name + " Tears of the Kingdom")), "small ghost");

    public static Control Desc(string? text, string label = "IN-GAME") => Ui.GameDesc(text, label) ?? new Panel();

    /// <summary>A check list page: chips, search, done filter, a summary line and a master/detail list.</summary>
    public static Grid ListPage(Control filters, TextBlock summary, Control md)
    {
        var body = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*") };
        body.Children.Add(filters);
        summary.Margin = new Thickness(0, 10);
        Grid.SetRow(summary, 1); body.Children.Add(summary);
        Grid.SetRow(md, 2); body.Children.Add(md);
        return body;
    }
}

// ---------------------------------------------------------------------------------------------- adventure log

public sealed class TkHome : ViewBase
{
    readonly ContentControl body = new();
    protected override Control Build() => new ScrollViewer { Content = new Border { Padding = new Thickness(24, 20), Child = body } };
    protected override void OnShown(object? arg) { App.Totk.Changed += Draw; Draw(); }
    public override void OnHidden() => App.Totk.Changed -= Draw;

    void Draw()
    {
        var p = Tk.P; var d = p.Data;
        var page = Ui.Stack(16, Ui.Header("Adventure log"));
        if (d == null) { page.Children.Add(Tk.NotReady()); body.Content = page; return; }
        if (!p.Linked)
            page.Children.Add(Ui.Panel(Ui.Stack(8, Ui.Text("LINK YOUR SAVE", "h2"),
                Ui.Text("Slate Companion reads the saves of your TOTK PC install (never writes to them while you play) and ticks off shrines, lightroots, Koroks, quests and the compendium as you play.", "muted"),
                Ui.Button("Save files…", () => App.Main.Go("saves"), "primary")), "panel glow"));
        int Done(string kind, IEnumerable<string> ids) => ids.Count(i => p.IsDone($"{kind}:{i}"));
        int shrines = Done("shrine", d.Shrines.Select(s => s.Id)), roots = Done("lightroot", d.Lightroots.Select(s => s.Id)), towers = Done("tower", d.Towers.Select(t => t.Id));
        int hidden = d.Koroks.Count(k => k.Kind == "hidden" && p.IsDone("korok:" + k.Id)), carry = d.Koroks.Count(k => k.Kind == "carry" && p.IsDone("korok:" + k.Id));
        int seeds = hidden + carry * 2, seedsAll = d.Koroks.Count(k => k.Kind == "hidden") + d.Koroks.Count(k => k.Kind == "carry") * 2;
        int book = Done("book", d.Compendium.Select(c => c.Id));
        (int, int) Q(string c) { var l = d.Quests.Where(q => q.Category == c).ToList(); return (l.Count(q => p.IsDone("quest:" + q.Id)), l.Count); }
        var caves = d.Places.Where(x => x.Kind == "cave").ToList(); var wells = d.Places.Where(x => x.Kind == "well").ToList();
        var rows = new (string label, int n, int total, string go)[]
        {
            ("Shrines", shrines, d.Shrines.Count, "shrines"), ("Lightroots", roots, d.Lightroots.Count, "shrines"), ("Skyview towers", towers, d.Towers.Count, "shrines"),
            ("Korok seeds", seeds, seedsAll, "koroks"), ("Caves found", Done("place", caves.Select(c => c.Id)), caves.Count, "map"), ("Wells found", Done("place", wells.Select(c => c.Id)), wells.Count, "map"),
            ("Main quests", Q("main").Item1, Q("main").Item2, "quests"), ("Side adventures", Q("adventure").Item1, Q("adventure").Item2, "quests"),
            ("Side quests", Q("side").Item1, Q("side").Item2, "quests"), ("Shrine quests", Q("shrine").Item1, Q("shrine").Item2, "quests"),
            ("Hyrule Compendium", book, d.Compendium.Count, "compendium"),
        };
        int sum = rows.Sum(r => r.n), all = rows.Sum(r => r.total);

        var tiles = new UniformGrid { Columns = 4 };
        Control Tile(string label, string value, string sub, Control? extra = null)
        {
            var s = Ui.Stack(6, Ui.Text(label.ToUpperInvariant(), "label"), Ui.Text(value, "value"));
            if (extra != null) s.Children.Add(extra);
            if (sub != "") s.Children.Add(Ui.Text(sub, "faint"));
            return Ui.Panel(s, "panel", new Thickness(0, 0, 12, 0));
        }
        tiles.Children.Add(Tile("Completion", $"{(all > 0 ? 100.0 * sum / all : 0):0.#}%", $"{sum} of {all} tracked"));
        tiles.Children.Add(Tile("Shrines", $"{shrines} / {d.Shrines.Count}", "", Ui.Meter(shrines, d.Shrines.Count, true)));
        tiles.Children.Add(Tile("Korok seeds", $"{seeds} / {seedsAll}", $"{hidden} found · {carry} reunited", Ui.Meter(seeds, seedsAll)));
        tiles.Children.Add(Tile("Play time", PlayTime() is double t ? Ui.Duration(t) : "—",
            p.Linked ? $"whole profile · {p.Slot?.Name.Replace("slot_", "slot ")} · {Ui.Ago(p.Modified)}" : "No save linked"));
        page.Children.Add(tiles);

        var bars = Ui.Stack(8, Ui.Text("PROGRESS", "h2"));
        foreach (var r in rows.Where(r => r.total > 0))
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("190,*,74"), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand), Background = Brushes.Transparent };
            g.Children.Add(Ui.Text(r.label, "small"));
            var m = Ui.Meter(r.n, r.total); m.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(m, 1); g.Children.Add(m);
            var n = Ui.Text($"{r.n}/{r.total}", "mono small"); n.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(n, 2); g.Children.Add(n);
            var go = r.go;
            g.PointerPressed += (_, _) => App.Main.Go(go);
            bars.Children.Add(g);
        }

        var near = Ui.Stack(6, Ui.Text("CLOSEST TO YOUR LAST SAVE", "h2"));
        if (p.Position is { } pos)
        {
            string layer = pos[1] < -100 ? "depths" : TotkData.LayerOf(pos[1]);
            var cand = d.Shrines.Where(s => !p.IsDone("shrine:" + s.Id)).Select(s => (kind: "Shrine", name: s.Name, id: s.Id, s.X, s.Z, s.Layer))
                .Concat(d.Lightroots.Where(s => !p.IsDone("lightroot:" + s.Id)).Select(s => (kind: "Lightroot", name: s.Name, id: s.Id, s.X, s.Z, s.Layer)))
                .Concat(d.Koroks.Where(k => !p.IsDone("korok:" + k.Id)).Select(k => (kind: "Korok", name: k.Kind == "carry" ? "Korok who needs a lift" : "Hidden Korok", id: k.Id, k.X, k.Z, k.Layer)))
                .Where(m => (m.Layer == "depths") == (layer == "depths"))
                .Select(m => (m, dist: Math.Sqrt((m.X - pos[0]) * (m.X - pos[0]) + (m.Z - pos[2]) * (m.Z - pos[2])))).OrderBy(m => m.dist).Take(7);
            if (!cand.Any()) near.Children.Add(Ui.Text("Nothing left to do near there: every shrine, lightroot and Korok on this layer is done.", "muted"));
            foreach (var (m, dist) in cand)
            {
                var b = new Button { Content = Rows.Item(Ui.Tag(m.kind, m.kind == "Korok" ? "done" : "orange"), m.name, Tk.LayerName(m.Layer), Ui.Text($"{dist:0} m", "mono faint")), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Classes = { "ghost" } };
                var id = m.id;
                b.Click += (_, _) => App.Main.Go("map", id);
                near.Children.Add(b);
            }
        }
        else near.Children.Add(Ui.Text("Once a save is linked, the closest unfinished shrines, lightroots and Koroks to where you last saved show here.", "muted"));

        var two = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        two.Children.Add(Ui.Panel(bars, "panel", new Thickness(0, 0, 12, 0)));
        var nb = Ui.Panel(near, "panel glow"); Grid.SetColumn(nb, 1); two.Children.Add(nb);
        page.Children.Add(two);

        // the save's numbers
        if (p.Save != null)
        {
            var stats = new UniformGrid { Columns = 4 };
            void Stat(string label, string value) => stats.Children.Add(Ui.Panel(Ui.Stack(4, Ui.Text(label.ToUpperInvariant(), "label"), Ui.Text(value, "h3")), "panel", new Thickness(0, 0, 12, 12)));
            Stat("Hearts", p.Hearts.ToString());
            Stat("Stamina wheels", $"{p.Stamina:0.#}");
            Stat("Rupees", p.Rupees.ToString("N0"));
            if (p.Energy is double e) Stat("Zonai battery", $"{e / 1000:0.#}");
            Stat("Skyview towers", $"{towers} / {d.Towers.Count}");
            Stat("Lightroots", $"{roots} / {d.Lightroots.Count}");
            Stat("Compendium", $"{book} / {d.Compendium.Count}");
            if (p.Position is { } at) Stat("Last save spot", $"{at[0]:0}, {at[2]:0} ({(at[1] < -100 ? "Depths" : Tk.LayerName(TotkData.LayerOf(at[1])))})");
            page.Children.Add(Ui.Stack(8, Ui.Text("FROM YOUR SAVE", "h2"), stats));
        }
        body.Content = page;
    }

    /// <summary>The profile's play time (profile/playtime.txt: all slots together; the save keeps none per slot that's known).</summary>
    static double? PlayTime()
    {
        var inst = Tk.P.Settings.InstallFolder;
        if (inst == null || Tk.P.Slot is not { } slot) return null;
        // (only for saves of the install's own profile: a save folder added from elsewhere has no play time here)
        if (!Path.GetFullPath(slot.Folder).StartsWith(Path.GetFullPath(Path.Combine(inst, "profile")), StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            var f = Path.Combine(inst, "profile", "playtime.txt");
            if (!File.Exists(f)) return null;
            foreach (var line in File.ReadAllLines(f))
                if (line.StartsWith("total_seconds") && double.TryParse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Last(), System.Globalization.CultureInfo.InvariantCulture, out var s)) return s;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return null;
    }
}

// ---------------------------------------------------------------------------------------------- shrines, lightroots, towers

public sealed record TkPlaceRow(string Key, TotkPlace Place);

public sealed class TkShrines : ViewBase
{
    string group = "shrine", q = "", show = "all";
    MasterDetail<TkPlaceRow> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Shrines & lightroots"), Tk.NotReady());
        md = new MasterDetail<TkPlaceRow>(
            r => Rows.Item(Ui.Check(r.Key, Refresh), r.Place.Name, Meta(r), null, Tk.P.IsDone(r.Key)), Detail, 420, () => Ui.Text("Pick one to see where it is.", "muted"));
        var filters = Ui.Row(10,
            Rows.Chips([("shrine", "Shrines"), ("lightroot", "Lightroots"), ("tower", "Skyview towers"), ("cave", "Caves"), ("well", "Wells")], group, g => { group = g; Refresh(); }),
            Rows.SearchBox("Find…", s => { q = s; Refresh(); }, 200),
            Rows.Chips([("all", "All"), ("todo", "To do"), ("done", "Done")], show, s => { show = s; Refresh(); }));
        return Rows.Page(Ui.Header("Shrines & lightroots"), Tk.ListPage(filters, summary, md));
    }

    static string Meta(TkPlaceRow r) => r.Place.Kind == "shrine" ? $"{Tk.LayerName(r.Place.Layer)} · {r.Place.Id.Replace("Dungeon", "No. ")}" : Tk.LayerName(r.Place.Layer);

    static Control Detail(TkPlaceRow r)
    {
        var p = r.Place;
        var s = Ui.Stack(10, Ui.Text(p.Name, "h3"), Ui.Text($"{Tk.KindName(p.Kind)} · {Tk.LayerName(p.Layer)} · {Tk.Coords(p.X, p.Y, p.Z)}", "muted small"));
        s.Children.Add(Ui.Row(8, Tk.MapButton(p.Id), Tk.WikiButton(p.Name)));
        var save = Tk.P.Save;
        if (p.Kind == "shrine")
        {
            var state = save?.Enum("DungeonState." + p.Id);
            var name = state == null ? null : new[] { "Hidden", "Appear", "Open", "Enter", "Clear" }.FirstOrDefault(n => Mm3.Hash(n) == state);
            s.Children.Add(Ui.Text("In your save: " + (name switch { "Clear" => "cleared", "Enter" => "entered, not cleared", "Open" or "Appear" => "found, not entered", null => "—", _ => "not found yet" }), "small"));
            // each shrine has a lightroot right below it in the Depths
            var root = Tk.D.Lightroots.OrderBy(l => (l.X - p.X) * (l.X - p.X) + (l.Z - p.Z) * (l.Z - p.Z)).FirstOrDefault();
            if (root != null && Math.Abs(root.X - p.X) + Math.Abs(root.Z - p.Z) < 40)
                s.Children.Add(Ui.Row(8, Ui.Text("Below it in the Depths:", "muted small"), Ui.Check("lightroot:" + root.Id), Ui.Text(root.Name, "small")));
        }
        else if (p.Kind == "lightroot")
        {
            var shrine = Tk.D.Shrines.OrderBy(l => (l.X - p.X) * (l.X - p.X) + (l.Z - p.Z) * (l.Z - p.Z)).FirstOrDefault();
            if (shrine != null && Math.Abs(shrine.X - p.X) + Math.Abs(shrine.Z - p.Z) < 40)
                s.Children.Add(Ui.Row(8, Ui.Text("Above it on the surface:", "muted small"), Ui.Check("shrine:" + shrine.Id), Ui.Text(shrine.Name, "small")));
        }
        s.Children.Add(Ui.Text(Tk.P.FromSave(r.Key) ? "Done in your save." : Tk.P.IsDone(r.Key) ? "Ticked by hand." : "Not done yet.", "faint"));
        return s;
    }

    protected override void OnShown(object? arg)
    {
        if (md == null) return;
        App.Totk.Changed += Refresh;
        if (arg is string id)
            group = id.StartsWith("CheckPoint") ? "lightroot" : id.StartsWith("Tower") ? "tower" : Tk.D.Places.FirstOrDefault(x => x.Id == id)?.Kind is string k && k is "cave" or "well" ? k : "shrine";
        Refresh(arg as string);
    }
    public override void OnHidden() { if (md != null) App.Totk.Changed -= Refresh; }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        var d = Tk.D; var p = Tk.P;
        var list = group switch { "lightroot" => d.Lightroots, "tower" => d.Towers, "shrine" => d.Shrines, _ => d.Places.Where(x => x.Kind == group).ToList() };
        string kind = group is "cave" or "well" ? "place" : group;
        var rows = list.Select(x => new TkPlaceRow($"{kind}:{x.Id}", x)).ToList();
        int done = rows.Count(r => p.IsDone(r.Key));
        summary.Text = $"{done} of {rows.Count} done · {(group is "cave" or "well" ? "found" : "done")} in your save ticks itself, ticks by hand stay";
        var shown = rows.Where(r => (q == "" || Ui.Norm(r.Place.Name).Contains(q)) && (show == "all" || (show == "done") == p.IsDone(r.Key))).ToList();
        md.SetItems(shown, pick == null ? null : r => r.Place.Id == pick);
    }
}

// ---------------------------------------------------------------------------------------------- koroks

public sealed record TkKorokRow(string Key, TotkKorok K, string Near);

public sealed class TkKoroks : ViewBase
{
    string group = "all", q = "", show = "todo";
    MasterDetail<TkKorokRow> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");
    List<TkKorokRow>? all;

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Korok seeds"), Tk.NotReady());
        md = new MasterDetail<TkKorokRow>(
            r => Rows.Item(Ui.Check(r.Key, Refresh), r.K.Kind == "carry" ? "Korok who needs a lift" : "Hidden Korok", r.Near, Ui.Tag(Tk.LayerName(r.K.Layer)), Tk.P.IsDone(r.Key)),
            Detail, 420, () => Ui.Text("Pick a Korok to see where it is.", "muted"));
        var filters = Ui.Row(10,
            Rows.Chips([("all", "All"), ("hidden", "Hidden (1 seed)"), ("carry", "Needs a lift (2 seeds)"), ("sky", "Sky")], group, g => { group = g; Refresh(); }),
            Rows.SearchBox("Near a place…", s => { q = s; Refresh(); }, 200),
            Rows.Chips([("all", "All"), ("todo", "To do"), ("done", "Done")], show, s => { show = s; Refresh(); }));
        return Rows.Page(Ui.Header("Korok seeds"), Tk.ListPage(filters, summary, md));
    }

    static Control Detail(TkKorokRow r)
    {
        var k = r.K;
        var s = Ui.Stack(10, Ui.Text(k.Kind == "carry" ? "Korok who needs a lift" : "Hidden Korok", "h3"), Ui.Text($"{Tk.LayerName(k.Layer)} · {Tk.Coords(k.X, k.Y, k.Z)}", "muted small"), Ui.Text(r.Near, "small"));
        s.Children.Add(Tk.MapButton("korok:" + k.Id));
        s.Children.Add(Ui.Text(k.Kind == "carry"
            ? "A Korok with a heavy backpack waiting to be taken to its friend nearby: reuniting them gives two Korok seeds."
            : "A Korok hidden by a puzzle here (a rock, a flower trail, a ring, a target…): finding it gives a Korok seed.", "muted"));
        s.Children.Add(Ui.Text(Tk.P.FromSave(r.Key) ? "Done in your save." : Tk.P.IsDone(r.Key) ? "Ticked by hand." : "Not done yet.", "faint"));
        return s;
    }

    protected override void OnShown(object? arg)
    {
        if (md == null) return;
        App.Totk.Changed += Refresh;
        Refresh(arg as string);
    }
    public override void OnHidden() { if (md != null) App.Totk.Changed -= Refresh; }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        var p = Tk.P;
        all ??= Tk.D.Koroks.Select(k => new TkKorokRow("korok:" + k.Id, k, Tk.Near(k.X, k.Z, k.Layer))).ToList();
        int hidden = all.Count(r => r.K.Kind == "hidden" && p.IsDone(r.Key)), carry = all.Count(r => r.K.Kind == "carry" && p.IsDone(r.Key));
        summary.Text = $"{hidden + carry * 2} Korok seeds · {hidden} of {all.Count(r => r.K.Kind == "hidden")} hidden Koroks found · {carry} of {all.Count(r => r.K.Kind == "carry")} reunited";
        var shown = all.Where(r => (group == "all" || r.K.Kind == group || r.K.Layer == group) && (q == "" || Ui.Norm(r.Near).Contains(q)) && (show == "all" || (show == "done") == p.IsDone(r.Key)));
        if (p.Position is { } pos) shown = shown.OrderBy(r => (r.K.X - pos[0]) * (r.K.X - pos[0]) + (r.K.Z - pos[2]) * (r.K.Z - pos[2]));
        md.SetItems(shown.ToList(), pick == null ? null : r => r.K.Id == pick || r.Key == pick);
    }
}

// ---------------------------------------------------------------------------------------------- quests

public sealed class TkQuests : ViewBase
{
    string group = "main", q = "", show = "all";
    MasterDetail<TotkQuest> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Quests & adventure log"), Tk.NotReady());
        md = new MasterDetail<TotkQuest>(
            x => Rows.Item(Ui.Check("quest:" + x.Id, Refresh), x.Name, Meta(x), Tk.P.QuestStep.TryGetValue(x.Id, out var st) && !Tk.P.IsDone("quest:" + x.Id) && st != x.Steps.FirstOrDefault() ? Ui.Tag("In progress", "orange") : null, Tk.P.IsDone("quest:" + x.Id)),
            Detail, 460, () => Ui.Text("Pick a quest to see its log.", "muted"));
        var filters = Ui.Row(10,
            Rows.Chips([("main", "Main quests"), ("adventure", "Side adventures"), ("side", "Side quests"), ("shrine", "Shrine quests"), ("minigame", "Mini-games")], group, g => { group = g; Refresh(); }),
            Rows.SearchBox("Find a quest…", s => { q = s; Refresh(); }, 200),
            Rows.Chips([("all", "All"), ("todo", "To do"), ("done", "Done")], show, s => { show = s; Refresh(); }));
        return Rows.Page(Ui.Header("Quests & adventure log"), Tk.ListPage(filters, summary, md));
    }

    static string Meta(TotkQuest x) => string.Join(" · ", new[] { x.Giver, x.Location }.Where(v => !string.IsNullOrEmpty(v)));

    static Control Detail(TotkQuest x)
    {
        var p = Tk.P;
        var s = Ui.Stack(10, Ui.Text(x.Name, "h3"));
        if (Meta(x) is { Length: > 0 } m) s.Children.Add(Ui.Text(m, "muted small"));
        s.Children.Add(Ui.Row(8, Ui.Tag(Tk.QuestCat(x.Category)), Tk.WikiButton(x.Name)));
        bool done = p.IsDone("quest:" + x.Id);
        p.QuestStep.TryGetValue(x.Id, out var step);
        if (x.State == 0) s.Children.Add(Ui.Text("This quest's progress isn't kept where Slate Companion can read it: tick it by hand.", "faint"));
        else s.Children.Add(Ui.Text("In your save: " + (done ? "complete" : step == null ? "not started" : $"step {Array.IndexOf(x.Steps, step) + 1} of {x.Steps.Length} ({Pretty(step)})"), "small"));
        s.Children.Add(Tk.Desc(x.Intro, "QUEST LOG"));
        // the log's entries as the game writes them, up to where the save is
        int reached = step == null ? 0 : Array.IndexOf(x.Steps, step);
        for (int i = 0; i < x.StepTexts.Length; i++)
            if (done || i < Math.Max(1, reached) || p.Save == null) s.Children.Add(Tk.Desc(x.StepTexts[i], $"STEP {i + 1}"));
        if (!done && x.StepTexts.Length > Math.Max(1, reached) && p.Save != null) s.Children.Add(Ui.Text($"{x.StepTexts.Length - Math.Max(1, reached)} later step(s) hidden until you get there.", "faint"));
        if (done) s.Children.Add(Tk.Desc(x.Done, "COMPLETED"));
        return s;
    }

    /// <summary>A step's internal name made readable ("GoToLightSpotOfPurahPad" → "go to light spot of purah pad").</summary>
    static string Pretty(string step) => System.Text.RegularExpressions.Regex.Replace(step, "(?<=[a-z])(?=[A-Z0-9])", " ").ToLowerInvariant();

    protected override void OnShown(object? arg)
    {
        if (md == null) return;
        App.Totk.Changed += Refresh;
        if (arg is string id && Tk.D.Quests.FirstOrDefault(x => x.Id == id) is { } qq) group = qq.Category;
        Refresh(arg as string);
    }
    public override void OnHidden() { if (md != null) App.Totk.Changed -= Refresh; }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        var p = Tk.P;
        var rows = Tk.D.Quests.Where(x => x.Category == group).ToList();
        summary.Text = $"{rows.Count(x => p.IsDone("quest:" + x.Id))} of {rows.Count} done · ticks itself from your save where the quest's progress is known";
        var shown = rows.Where(x => (q == "" || Ui.Norm(x.Name).Contains(q) || Ui.Norm(Meta(x)).Contains(q)) && (show == "all" || (show == "done") == p.IsDone("quest:" + x.Id))).ToList();
        md.SetItems(shown, pick == null ? null : x => x.Id == pick);
    }
}

// ---------------------------------------------------------------------------------------------- inventory

/// <summary>
/// Inventory: every pouch of the linked save, what's equipped (a paper doll), rupees, hearts, stamina, battery and
/// pouch sizes, and loadouts, like Savage Wind's. Reading is read only; equipping and loadouts (opt-in, "Change
/// equipment") edit progress.sav through TotkEquip: only while the game is closed, the slot backed up first.
/// </summary>
public sealed class TkInventory : ViewBase
{
    static readonly (string id, string label)[] Cats = [("Weapon", "Weapons"), ("Bow", "Bows"), ("Shield", "Shields"), ("Arrow", "Arrows"), ("Armor", "Armor"), ("Material", "Materials"),
        ("Food", "Meals"), ("SpecialParts", "Zonai devices"), ("KeyItem", "Key items")];
    string cat = "Weapon";
    readonly StackPanel stats = new() { Orientation = Orientation.Horizontal, Spacing = 10 };
    readonly ContentControl equipped = new(), loadoutsBox = new(), body = new();
    readonly TextBlock status = Ui.Text("", "muted small");
    readonly Dictionary<string, List<TotkProgress.PouchItem>> pouches = [];
    Loadout? preview;
    bool busy;
    static bool EquipEdits => Tk.P.Settings.EquipEdits;

    protected override Control Build()
    {
        var chips = Rows.Chips(Cats, cat, c => { cat = c; Draw(); });
        var edits = new ToggleSwitch { IsChecked = Tk.P.Settings.EquipEdits, OnContent = "Change equipment", OffContent = "Change equipment" };
        ToolTip.SetTip(edits, "Lets you equip, take off and apply loadouts. That changes your save: only while Tears of the Kingdom is closed, and the save is backed up first.");
        edits.IsCheckedChanged += (_, _) => { Tk.P.SaveSettings(x => x.EquipEdits = edits.IsChecked == true); Draw(); };
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        head.Children.Add(Ui.Text("EQUIPPED", "h2")); Grid.SetColumn(edits, 1); head.Children.Add(edits);
        var page = Ui.Stack(14, Ui.Header("Inventory", status), stats, Ui.Panel(Ui.Stack(8, head, equipped), "panel glow"), loadoutsBox, chips, body);
        return new ScrollViewer { Content = new Border { Padding = new Thickness(24, 20), Child = page } };
    }
    protected override void OnShown(object? arg) { App.Totk.Changed += Draw; Draw(); }
    public override void OnHidden() => App.Totk.Changed -= Draw;

    List<TotkProgress.PouchItem> Of(string pouch) => pouches.TryGetValue(pouch, out var l) ? l : pouches[pouch] = Tk.P.Pouch(pouch);
    TotkProgress.PouchItem? Worn(string slot) => Of(TotkEquip.Pouch(slot)).FirstOrDefault(i => i.Equipped && Equipment.SlotOf(i.Id) == slot);
    static string NameOf(string id) => Tk.D.Name(id);
    static int Stars(string id) => Tk.D.Armor.FirstOrDefault(a => a.Ranks.Any(r => r.Actor == id)) is { } a ? Array.FindIndex(a.Ranks, r => r.Actor == id) : 0;

    static string ValueText(TotkProgress.PouchItem p, string cat) => cat switch
    {
        "Weapon" or "Bow" or "Shield" when Durability(p.Life) is > 0 and var d => $"durability {d}",
        "Material" or "Arrow" or "Food" or "SpecialParts" when p.Count > 1 => $"×{p.Count}",
        _ => "",
    };

    /// <summary>
    /// Durability as the game shows it. Some items' Life has 2,100,000,000 added (seen on a Hylian Shield, 2100000800
    /// for its 800), so that's taken off; anything else that large isn't shown.
    /// </summary>
    static int Durability(int life) => life >= 2_100_000_000 ? life - 2_100_000_000 : life >= 1_000_000_000 ? 0 : life;

    void Draw()
    {
        var p = Tk.P;
        pouches.Clear();
        stats.Children.Clear();
        if (p.Data == null) { status.Text = ""; equipped.Content = Tk.NotReady(); loadoutsBox.Content = null; body.Content = null; return; }
        if (p.Save == null) { status.Text = "No save linked: choose one in Save files."; equipped.Content = Ui.Text("No save linked yet.", "muted small"); loadoutsBox.Content = Loadouts(); body.Content = null; return; }
        status.Text = $"{p.Slot?.Name.Replace("slot_", "Slot ")} · saved {Ui.Ago(p.Modified ?? DateTime.Now)}";
        void Stat(string label, string value) => stats.Children.Add(Ui.Panel(Ui.Stack(2, Ui.Text(label, "faint small"), Ui.Text(value, "h1")), "panel"));
        Stat("RUPEES", $"{p.Rupees:N0}");
        if (p.Save.Int("PlayerStatus.CurrentPoe") is int poe) Stat("POES", $"{poe:N0}");
        Stat("HEARTS", $"{p.Hearts}");
        Stat("STAMINA WHEELS", $"{p.Stamina:0.#}");
        if (p.Energy is double en && en > 0) Stat("BATTERY", $"{en / 1000:0.#} cells");
        int Slots(string pouch) => p.Save.Ints($"Pouch.{pouch}.ValidNum") is { Length: > 0 } a ? a[0] : 0;
        if (Slots("Weapon") > 0) Stat("POUCH", $"{Slots("Weapon")} weapons · {Slots("Bow")} bows · {Slots("Shield")} shields");

        equipped.Content = Doll();
        loadoutsBox.Content = Loadouts();

        var these = Of(cat);
        if (these.Count == 0) { body.Content = Ui.Empty("Nothing here in this save."); return; }
        var grid = new WrapPanel();
        foreach (var it in these)
        {
            var info = p.Data.Item(it.Id);
            var lines = Ui.Stack(2, Ui.Text(info?.Name ?? it.Id, "h3"));
            var extra = new List<string> { ValueText(it, cat) };
            if (cat == "Armor" && Stars(it.Id) is > 0 and var st) extra.Add(new string('★', st));
            if (cat == "Material" && info?.Cure is { } c) extra.Add(Tk.D.Effects.GetValueOrDefault(c) ?? c);
            if (it.Equipped) extra.Add("equipped");
            var meta = string.Join(" · ", extra.Where(x => x != ""));
            if (meta != "") lines.Children.Add(Ui.Text(meta, it.Equipped ? "small" : "muted small"));
            if (info?.Desc is { } desc) { var d = Ui.Text(desc, "faint small"); d.TextWrapping = TextWrapping.Wrap; d.MaxHeight = 52; lines.Children.Add(d); }
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Width = 360 };
            var img = Tk.IconBox(it.Id, 56);
            img.Margin = new Thickness(0, 0, 12, 0); img.VerticalAlignment = VerticalAlignment.Top;
            g.Children.Add(img); Grid.SetColumn(lines, 1); g.Children.Add(lines);
            var card = Ui.Panel(g, it.Equipped ? "panel glow" : "panel");
            card.Margin = new Thickness(0, 0, 10, 10);
            var buttons = new WrapPanel();
            if (EquipEdits && Equipment.SlotOf(it.Id) is { } slot)
            {
                var item = it;
                var btn = Ui.Button(it.Equipped ? "Take off" : "Equip", () => Equip(new() { [slot] = item.Equipped ? null : item.Index }, new() { [slot] = item.Id }), "small ghost");
                btn.IsEnabled = !busy; btn.Margin = new Thickness(0, 4, 6, 0);
                buttons.Children.Add(btn);
                Drag.Source(card, $"tkpouch:{cat}:{it.Index}", null, Tk.Icon(it.Id));
            }
            if (cat == "Armor" && Tk.D.Armor.FirstOrDefault(a => a.Ranks.Any(r => r.Actor == it.Id)) is { } ar)
            { var b = Ui.Button("Upgrades", () => App.Main.Go("armor", ar.Id), "small ghost"); b.Margin = new Thickness(0, 4, 6, 0); buttons.Children.Add(b); }
            if (buttons.Children.Count > 0) lines.Children.Add(buttons);
            ToolTip.SetTip(card, it.Id);
            grid.Children.Add(card);
        }
        body.Content = Ui.Stack(8, Ui.Text($"{these.Count} {Cats.First(c => c.id == cat).label.ToLowerInvariant()}", "faint small"), grid);
    }

    TotkProgress.PouchItem? PouchOf(string payload)
    {
        var parts = payload.Split(':');
        return parts.Length == 3 && parts[0] == "tkpouch" && int.TryParse(parts[2], out var i) ? Of(parts[1]).FirstOrDefault(x => x.Index == i) : null;
    }

    /// <summary>The paper doll: weapon, shield, bow and arrows on the left, head, body and legs on the right, Link's outline between.</summary>
    Control Doll()
    {
        string? Shown(string slot) => preview != null && preview.Slots.TryGetValue(slot, out var li) ? li?.Actor : Worn(slot)?.Id;
        Control Slot(string slotId, bool right)
        {
            var actor = Shown(slotId);
            var worn = preview == null ? Worn(slotId) : null;
            var lines = Ui.Stack(1, Ui.Text(Equipment.SlotNames[slotId].ToUpperInvariant(), "faint small"));
            if (actor == null) lines.Children.Add(Ui.Text("Nothing", "muted small"));
            else
            {
                var n = Ui.Text(NameOf(actor), "h3"); n.TextWrapping = TextWrapping.Wrap; lines.Children.Add(n);
                var stars = Stars(actor);
                var meta = string.Join(" · ", new[] { stars > 0 ? new string('★', stars) : "", worn != null ? ValueText(worn, TotkEquip.Pouch(slotId)) : "" }.Where(x => x != ""));
                if (meta != "") lines.Children.Add(Ui.Text(meta, "muted small"));
            }
            Control icon = actor != null ? Tk.IconBox(actor, 56)
                : new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(10), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1) };
            var g = new Grid { ColumnDefinitions = right ? new ColumnDefinitions("Auto,*") : new ColumnDefinitions("*,Auto"), Width = 270 };
            icon.VerticalAlignment = VerticalAlignment.Center; lines.VerticalAlignment = VerticalAlignment.Center;
            if (right) { icon.Margin = new Thickness(0, 0, 12, 0); g.Children.Add(icon); Grid.SetColumn(lines, 1); g.Children.Add(lines); }
            else
            {
                foreach (var c in lines.Children.OfType<TextBlock>()) c.TextAlignment = TextAlignment.Right;
                lines.HorizontalAlignment = HorizontalAlignment.Right;
                g.Children.Add(lines); icon.Margin = new Thickness(12, 0, 0, 0); Grid.SetColumn(icon, 1); g.Children.Add(icon);
            }
            if (EquipEdits && worn != null)
            {
                var off = Ui.Button("Take off", () => Equip(new() { [slotId] = null }), "small ghost");
                off.HorizontalAlignment = right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                off.IsEnabled = !busy;
                lines.Children.Add(off);
            }
            var card = Ui.Panel(g, "panel");
            card.Margin = new Thickness(0, 0, 0, 10);
            card.Opacity = actor != null ? 1 : 0.6;
            // drop an item from the pouch here to equip it
            if (EquipEdits) Drag.Target(card, d => PouchOf(d) is { } it && Equipment.SlotOf(it.Id) == slotId, d => { var it = PouchOf(d)!; Equip(new() { [slotId] = it.Index }, new() { [slotId] = it.Id }); });
            return card;
        }
        // an original line drawing of Link's outline (not game artwork)
        var figure = new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse("M50 8a13 13 0 1 0 0.01 0z M38 20l-6 -6 M62 20l6 -6 M35 40h30l8 52H27z M35 44l-16 44 M65 44l16 44 M19 88l-3 8 M81 88l3 8 M40 92l-4 86 M60 92l4 86 M36 178h-8 M64 178h8 M50 92v30"),
            Stroke = Ui.Brush("Glow"), StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            Stretch = Stretch.Uniform, Width = 150, Height = 290, Opacity = 0.85,
        };
        var mid = new Border { Padding = new Thickness(24, 0), VerticalAlignment = VerticalAlignment.Center, Child = figure };
        var left = Ui.Stack(0, Slot("Weapon", false), Slot("Shield", false), Slot("Bow", false), Slot("Arrow", false));
        var right = Ui.Stack(0, Slot("Head", true), Slot("Upper", true), Slot("Lower", true));
        right.VerticalAlignment = VerticalAlignment.Center;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Center };
        grid.Children.Add(left); Grid.SetColumn(mid, 1); grid.Children.Add(mid); Grid.SetColumn(right, 2); grid.Children.Add(right);
        var s = Ui.Stack(10, grid);
        if (preview != null)
            s.Children.Add(Ui.Row(8, Ui.Tag("Preview", "orange"), Ui.Text($"Showing the loadout “{preview.Name}” (not equipped).", "small"),
                Ui.Button("Back to what's equipped", () => { preview = null; Draw(); }, "small ghost")));

        // the set: all three pieces of one set; its bonus needs every piece at ★★
        var parts = new[] { "Head", "Upper", "Lower" }.Select(Shown).ToList();
        var sets = parts.Select(a => a == null ? null : Tk.D.Armor.FirstOrDefault(x => x.Ranks.Any(r => r.Actor == a))).ToList();
        if (sets.All(x => x?.Set != null) && sets.Select(x => x!.Set).Distinct().Count() == 1)
        {
            int min = parts.Min(a => Stars(a!));
            var set = sets[0]!;
            var text = min >= 2 ? $"{set.Set}: set bonus is on" : $"{set.Set}: set bonus once every piece is at ★★ (lowest now: {(min > 0 ? new string('★', min) : "no stars")})";
            s.Children.Add(Ui.Row(8, Ui.Tag("Set", min >= 2 ? "done" : "orange"), Ui.Text(text, "small")));
        }
        else if (parts.Any(a => a != null))
            s.Children.Add(Ui.Text("Wear all three pieces of one set (upgraded to ★★) for its set bonus.", "faint small"));
        return s;
    }

    /// <summary>Equips / takes off (slot → index in its pouch, null = nothing): an edit of the linked save.</summary>
    async void Equip(Dictionary<string, int?> choice, Dictionary<string, string>? expect = null, string? what = null)
    {
        var slot = Tk.P.Slot?.Folder;
        if (slot == null) { ErrorWindow.Show("No save linked", "Choose a save in Save files first."); return; }
        if (busy) return;
        if (TotkGame.Busy() is { } why) { ErrorWindow.Show("Equipment not changed", why); return; }
        busy = true; Draw();
        try
        {
            var done = await Task.Run(() => TotkEquip.Edit(slot, s => TotkEquip.Apply(s, choice, expect), f => TotkGame.Backup(f, "before-equip")));
            App.Main.Toast(what ?? (done == "nothing to change" ? "Nothing to change" : "Done. Your save was backed up first."));
            preview = null;
            await Tk.P.RefreshAsync();
        }
        catch (SaveManager.SaveException e) { ErrorWindow.Show(e.Title, e.Message); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { ErrorWindow.Show("Equipment not changed", e.Message, e); }
        catch (Exception e) { ErrorWindow.Show("Equipment not changed", e.Message + " Your save was backed up before anything changed.", e); }
        finally { busy = false; }
        Draw();
    }

    // ---------------------------------------------------------------- loadouts

    Control Loadouts()
    {
        var list = TotkEquip.LoadLoadouts();
        var s = Ui.Stack(8);
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(Ui.Text("LOADOUTS", "h2"));
        var add = Ui.Row(8, Ui.Button("Save what's equipped", () => Edit(null, true), "small"), Ui.Button("New loadout", () => Edit(null, false), "small ghost"));
        Grid.SetColumn(add, 1); top.Children.Add(add);
        s.Children.Add(top);
        if (list.Count == 0) s.Children.Add(Ui.Text("Save sets of gear here (weapon, shield, bow, arrows, head, body, legs) and put one on with one click.", "muted small"));
        var wrap = new WrapPanel();
        foreach (var l in list)
        {
            var (choice, _, missing) = TotkEquip.Resolve(l, Of, NameOf);
            var icons = new WrapPanel();
            foreach (var sl in Equipment.Slots)
            {
                if (!l.Slots.TryGetValue(sl, out var it)) continue;
                Control c = it == null ? new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(6), BorderBrush = Ui.Brush("Line"), BorderThickness = new Thickness(1) } : Tk.IconBox(it.Actor, 32);
                if (it != null && !choice.ContainsKey(sl)) c.Opacity = 0.35;
                ToolTip.SetTip(c, $"{Equipment.SlotNames[sl]}: {(it == null ? "nothing" : NameOf(it.Actor))}{(it != null && !choice.ContainsKey(sl) ? " (not in your pouch)" : "")}");
                c.Margin = new Thickness(0, 0, 4, 4);
                icons.Children.Add(c);
            }
            var lo = l;
            var buttons = new WrapPanel();
            void B(string text, Action a, string cls = "small ghost") { var b = Ui.Button(text, a, cls); b.Margin = new Thickness(0, 4, 6, 0); b.IsEnabled = !busy; buttons.Children.Add(b); }
            if (EquipEdits) B("Put on", () => Apply(lo), "small primary");
            B("Preview", () => { preview = lo; Draw(); });
            B("Edit", () => Edit(lo, false));
            B("Delete", () => { var all = TotkEquip.LoadLoadouts(); all.RemoveAll(x => x.Name == lo.Name); TotkEquip.SaveLoadouts(all); Draw(); });
            var card = Ui.Panel(Ui.Stack(4, Ui.Text(l.Name, "h3"), icons,
                Ui.Text(missing.Count > 0 ? "Missing: " + string.Join(", ", missing) : "Everything's in your pouch", missing.Count > 0 ? "small" : "faint small"), buttons), "panel");
            card.Width = 330; card.Margin = new Thickness(0, 0, 10, 10);
            wrap.Children.Add(card);
        }
        s.Children.Add(wrap);
        if (!EquipEdits && list.Count > 0) s.Children.Add(Ui.Text("Turn on Change equipment (above) to put a loadout on.", "faint small"));
        return Ui.Panel(s);
    }

    void Apply(Loadout l)
    {
        var (choice, expect, missing) = TotkEquip.Resolve(l, Of, NameOf);
        if (choice.Count == 0) { ErrorWindow.Show("Nothing to put on", "None of this loadout's items are in your pouch."); return; }
        Equip(choice, expect, $"“{l.Name}” is on" + (missing.Count > 0 ? $" (skipped: {string.Join(", ", missing)})" : "") + ". Your save was backed up first.");
    }

    /// <summary>Make or change a loadout: a name and, per slot, an item from the pouch, nothing, or leave as it is.</summary>
    async void Edit(Loadout? existing, bool fromEquipped)
    {
        var slots = new Dictionary<string, LoadoutItem?>(existing?.Slots ?? []);
        if (fromEquipped)
            foreach (var sl in Equipment.Slots)
                slots[sl] = Worn(sl) is { } e ? new LoadoutItem(e.Id, TotkEquip.Value(e)) : null;
        var name = new TextBox { Text = existing?.Name ?? (fromEquipped ? "My gear" : "New loadout"), Width = 420 };
        var rows = Ui.Stack(6);
        const string Keep = "(leave as it is)", None = "(nothing)";
        foreach (var sl in Equipment.Slots)
        {
            var choices = Of(TotkEquip.Pouch(sl)).Where(i => Equipment.SlotOf(i.Id) == sl).ToList();
            var labels = new List<string> { Keep, None };
            labels.AddRange(choices.Select(c => $"{NameOf(c.Id)}{(sl is "Weapon" or "Bow" or "Shield" && Durability(c.Life) > 0 ? $" ({Durability(c.Life)})" : "")}"));
            LoadoutItem? have = slots.TryGetValue(sl, out var h) ? h : null;
            bool missingItem = have != null && !choices.Any(c => c.Id == have.Actor);
            if (missingItem) labels.Add($"{NameOf(have!.Actor)} (not in your pouch)");
            int sel = !slots.ContainsKey(sl) ? 0 : have == null ? 1 : missingItem ? labels.Count - 1
                : 2 + Math.Max(0, choices.FindIndex(c => c.Id == have.Actor && TotkEquip.Value(c) == have.Value) is var i && i >= 0 ? i : choices.FindIndex(c => c.Id == have.Actor));
            var combo = new ComboBox { ItemsSource = labels, SelectedIndex = sel, Width = 300 };
            var slotId = sl;
            combo.SelectionChanged += (_, _) =>
            {
                int k = combo.SelectedIndex;
                if (k == 0) slots.Remove(slotId);
                else if (k == 1) slots[slotId] = null;
                else if (k - 2 < choices.Count) slots[slotId] = new LoadoutItem(choices[k - 2].Id, TotkEquip.Value(choices[k - 2]));
            };
            var row = new Border { Child = Ui.Row(10, new TextBlock { Text = Equipment.SlotNames[sl], Width = 70, VerticalAlignment = VerticalAlignment.Center }, combo), Padding = new Thickness(6, 3), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent };
            rows.Children.Add(row);
        }
        var w = new Window { Title = existing == null ? "New loadout" : "Edit loadout", SizeToContent = SizeToContent.WidthAndHeight, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Ui.Brush("Bg") };
        var ok = Ui.Button("Save", () => w.Close(true), "primary"); ok.IsDefault = true;
        var cancel = Ui.Button("Cancel", () => w.Close(false), "ghost"); cancel.IsCancel = true;
        w.Content = new Border { Padding = new Thickness(22), Child = Ui.Stack(12, Ui.Text(existing == null ? "New loadout" : "Edit loadout", "h1"), Ui.Row(10, Ui.Text("Name", "muted small"), name), rows,
            Ui.Text("(leave as it is) keeps whatever is equipped in that slot when the loadout is put on.", "faint small"), Ui.Row(8, ok, cancel)) };
        if (!await w.ShowDialog<bool>(App.Main)) return;
        var nm = string.IsNullOrWhiteSpace(name.Text) ? "Loadout" : name.Text.Trim();
        var all = TotkEquip.LoadLoadouts();
        all.RemoveAll(x => x.Name == (existing?.Name ?? nm) || x.Name == nm);
        all.Add(new Loadout(nm, slots));
        TotkEquip.SaveLoadouts(all.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList());
        Draw();
    }
}

// ---------------------------------------------------------------------------------------------- cooking

public sealed record TkCookRow(string Id, string Name, string Meta, TotkRecipe[]? Recipes, TotkItem? Item);

public sealed class TkCooking : ViewBase
{
    string group = "pot", q = "";
    MasterDetail<TkCookRow> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");
    readonly ContentControl body = new();
    Control listPage = null!;
    CookingPot? pot;
    bool potLoading;
    string? potProblem;
    List<string>? pending;  // (put in the pot once it's ready: "pot:a,b,c" from search or screenshots)

    static readonly Dictionary<string, string> Meaning = new()
    {
        ["hasty"] = "speed", ["mighty"] = "attack", ["tough"] = "defense", ["sneaky"] = "stealth", ["chilly"] = "heat resist", ["spicy"] = "cold resist",
        ["electro"] = "shock resist", ["fireproof"] = "flame guard", ["hearty"] = "extra hearts", ["energizing"] = "stamina", ["enduring"] = "extra stamina",
        ["bright"] = "glow", ["sticky"] = "slip resist", ["sunny"] = "gloom recovery", ["rapid"] = "swim speed", ["warding"] = "gloom resist",
        ["biting"] = "attack in the cold", ["scorching"] = "attack in the heat", ["stormy"] = "attack in storms",
    };

    static readonly Dictionary<string, string> Tags = new()
    {
        ["CookOre"] = "any ore or gem", ["CookInsect"] = "any critter", ["CookEnemy"] = "any monster part", ["CookGolem"] = "any Construct part",
        ["CookForeign"] = "any dragon part", ["CookMushroom"] = "any mushroom", ["CookPlant"] = "any herb or flower", ["CookFruit"] = "any fruit",
        ["CookMeat"] = "any meat", ["CookFish"] = "any fish", ["CookSpice"] = "any spice", ["CookEgg"] = "an egg", ["CookMilk"] = "fresh milk",
        ["CookButter"] = "goat butter", ["CookSugar"] = "cane sugar", ["CookSalt"] = "rock salt", ["CookRice"] = "Hylian rice", ["CookWheat"] = "Tabantha wheat",
    };
    static string Mat(string m) => m.StartsWith('#') ? Tags.GetValueOrDefault(m[1..]) ?? System.Text.RegularExpressions.Regex.Replace(m[1..].Replace("Cook", ""), "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant() : Tk.D.Name(m);

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Cooking"), Tk.NotReady());
        md = new MasterDetail<TkCookRow>(r => Rows.Item(Tk.IconBox(r.Item?.Id ?? r.Id, 34), r.Name, r.Meta), Detail, 440, () => Ui.Text("Pick a dish or an ingredient.", "muted"));
        var filters = Ui.Row(10, Rows.SearchBox("Find…", s => { q = s; Refresh(); }, 220));
        summary.Text = "The game's own recipe table and ingredient values.";
        listPage = Tk.ListPage(filters, summary, md);
        var tabs = Rows.Chips([("pot", "Cooking pot"), ("recipes", "Recipes"), ("ingredients", "Ingredients")], group, g => { group = g; Draw(); });
        return Rows.Page(Ui.Header("Cooking", tabs), body);
    }

    void Draw()
    {
        if (group != "pot") { body.Content = listPage; Refresh(); return; }
        if (pot != null)
        {
            if (pending != null) { pot.Pot.Clear(); pot.Pot.AddRange(pending.Where(pot.Ingredients.Select(i => i.Id).Contains).Take(5)); pending = null; }
            body.Content = pot.View();
            return;
        }
        if (potProblem != null) { body.Content = Ui.Text(potProblem, "muted"); return; }
        body.Content = Ui.Text("Getting the cooking pot ready from your game files…", "muted");
        if (potLoading) return;
        potLoading = true;
        var folder = Tk.P.Builder.Folder;
        var install = Tk.P.Settings.InstallFolder;
        var d = Tk.D;
        _ = Task.Run(() => TotkCooking.Load(folder, install, d)).ContinueWith(t => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            potLoading = false;
            if (t.IsCompletedSuccessfully && t.Result is { } data)
                pot = new CookingPot(new PotSource
                {
                    Data = data, Icon = (id, _) => Tk.Icon(id), Desc = id => Tk.D.Item(id)?.Desc,
                    EffectLabel = e => char.ToUpperInvariant(e[0]) + e[1..] + (Meaning.TryGetValue(e, out var m) ? $" ({m})" : ""),
                    Carried = id => Tk.P.Save == null ? null : id == "" ? 0 : Tk.P.Pouch("Material").Where(m => m.Id == id).Sum(m => m.Count),
                    Note = "Tears of the Kingdom's own ingredient values, recipe table and cooking constants, with the cooking steps of Breath of the Wild's pot. Not yet checked against results cooked in the game.",
                }, Draw);
            else
            {
                potProblem = t.Exception?.InnerException is { } ex ? "The cooking pot couldn't be made from your game files: " + ex.Message : "The cooking pot needs your Tears of the Kingdom game files (Settings → Games).";
                if (t.Exception?.InnerException is { } e2) Log.Error("TOTK cooking pot", e2);
            }
            if (group == "pot") Draw();
        }));
    }

    static Control Detail(TkCookRow r)
    {
        var s = Ui.Stack(10, Ui.Row(12, Tk.IconBox(r.Item?.Id ?? r.Id, 72), Ui.Text(r.Name, "h3")));
        if (r.Recipes != null)
        {
            s.Children.Add(Tk.Desc(Tk.D.Item(r.Id)?.Desc));
            s.Children.Add(Ui.Text(r.Recipes.Length == 1 ? "RECIPE" : $"{r.Recipes.Length} WAYS TO MAKE IT", "h2"));
            foreach (var rec in r.Recipes)
            {
                var lines = Ui.Stack(2);
                foreach (var m in rec.Materials) lines.Children.Add(Ui.Text("• " + string.Join(" or ", m.Select(Mat)), "small"));
                if (rec.Hearts > 0) lines.Children.Add(Ui.Text($"+{rec.Hearts / 4.0:0.##} hearts bonus", "faint"));
                s.Children.Add(Ui.Panel(lines, "panel"));
            }
            s.Children.Add(Ui.Text("Add effect ingredients (critters, monster parts for elixirs; herbs, mushrooms, fruit and meat for meals) to give a dish its effect. Different effects cancel out.", "faint"));
        }
        else if (r.Item is { } i)
        {
            s.Children.Add(Tk.Desc(i.Desc));
            if (i.Hp > 0) s.Children.Add(Ui.Text($"Hearts: {i.Hp / 4.0:0.##} raw · cooked about {i.Hp * 2 / 4.0:0.##}", "small"));
            if (i.Cure is { } c) s.Children.Add(Ui.Text("Effect: " + (Tk.D.Effects.GetValueOrDefault(c) ?? c), "small"));
            if (i.Buy > 0 || i.Sell > 0) s.Children.Add(Ui.Text($"Buy {i.Buy} · sell {i.Sell} rupees", "faint"));
            var uses = Tk.D.Recipes.Where(x => x.Materials.Any(m => m.Contains(i.Id))).Select(x => x.Name).Distinct().Take(12).ToList();
            if (uses.Count > 0) s.Children.Add(Ui.Text("Named in: " + string.Join(", ", uses), "small"));
            var have = Tk.P.Pouch("Material").FirstOrDefault(m => m.Id == i.Id)?.Count ?? 0;
            if (Tk.P.Save != null) s.Children.Add(Ui.Text($"You carry {have}", "faint"));
        }
        return s;
    }

    protected override void OnShown(object? arg)
    {
        if (md == null) return;
        string? pick = arg as string;
        if (pick?.StartsWith("pot:") == true) { group = "pot"; pending = [.. pick[4..].Split(',', StringSplitOptions.RemoveEmptyEntries)]; pick = null; }
        else if (pick?.StartsWith("ing:") == true) { group = "ingredients"; pick = pick[4..]; }
        else if (pick != null) group = "recipes";
        Draw();
        if (group != "pot") Refresh(pick);
    }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        var d = Tk.D;
        List<TkCookRow> rows = group == "recipes"
            ? d.Recipes.GroupBy(r => r.Result).Select(g => new TkCookRow(g.Key, g.First().Name, $"{g.Count()} recipe{(g.Count() == 1 ? "" : "s")}", [.. g], null)).OrderBy(r => r.Name).ToList()
            : d.Items.Where(i => i.Category == "Material").OrderBy(i => i.Sort).Select(i => new TkCookRow(i.Id, i.Name, i.Cure is { } c ? d.Effects.GetValueOrDefault(c) ?? c : i.Hp > 0 ? $"{i.Hp / 4.0:0.##} hearts" : "", null, i)).ToList();
        var shown = rows.Where(r => q == "" || Ui.Norm(r.Name).Contains(q) || Ui.Norm(r.Meta).Contains(q)).ToList();
        md.SetItems(shown, pick == null ? null : r => r.Id == pick);
    }
}

// ---------------------------------------------------------------------------------------------- compendium

public sealed class TkCompendium : ViewBase
{
    string group = "all", q = "", show = "all";
    MasterDetail<TotkEntry> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Hyrule Compendium"), Tk.NotReady());
        md = new MasterDetail<TotkEntry>(c => Rows.Item(Ui.Check("book:" + c.Id, Refresh), c.Name, c.Category, Tk.IconBox(c.Id, 34), Tk.P.IsDone("book:" + c.Id)), Detail, 460, () => Ui.Text("Pick an entry.", "muted"));
        var filters = Ui.Row(10,
            Rows.Chips([("all", "All"), ("creatures", "Creatures"), ("monsters", "Monsters"), ("materials", "Materials"), ("equipment", "Equipment"), ("treasure", "Treasure")], group, g => { group = g; Refresh(); }),
            Rows.SearchBox("Find…", s => { q = s; Refresh(); }, 200),
            Rows.Chips([("all", "All"), ("todo", "Missing"), ("done", "Registered")], show, s => { show = s; Refresh(); }));
        return Rows.Page(Ui.Header("Hyrule Compendium"), Tk.ListPage(filters, summary, md));
    }

    static Control Detail(TotkEntry c)
    {
        var s = Ui.Stack(10);
        if (Ui.Picture(Tk.Picture(c.Id), 420) is { } pic) s.Children.Add(pic);
        s.Children.Add(Ui.Text(c.Name, "h3"));
        s.Children.Add(Ui.Row(8, Ui.Tag(c.Category), Tk.WikiButton(c.Name)));
        s.Children.Add(Tk.Desc(c.Desc));
        s.Children.Add(Ui.Text(Tk.P.FromSave("book:" + c.Id) ? "Registered in your save (photo taken or bought)." : "Not in your compendium yet: take its picture with the camera.", "faint"));
        return s;
    }

    protected override void OnShown(object? arg) { if (md == null) return; App.Totk.Changed += Refresh; Refresh(arg as string); }
    public override void OnHidden() { if (md != null) App.Totk.Changed -= Refresh; }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        var p = Tk.P;
        var rows = Tk.D.Compendium.Where(c => group == "all" || c.Category == group).ToList();
        summary.Text = $"{rows.Count(c => p.IsDone("book:" + c.Id))} of {rows.Count} registered";
        md.SetItems(rows.Where(c => (q == "" || Ui.Norm(c.Name).Contains(q)) && (show == "all" || (show == "done") == p.IsDone("book:" + c.Id))).ToList(), pick == null ? null : c => c.Id == pick);
    }
}

// ---------------------------------------------------------------------------------------------- armor

public sealed class TkArmor : ViewBase
{
    string slot = "all", q = "", show = "all";
    MasterDetail<TotkArmor> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");
    HashSet<string> owned = [];

    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Armor & upgrades"), Tk.NotReady());
        md = new MasterDetail<TotkArmor>(a => Rows.Item(Tk.IconBox(a.Id, 34), a.Name, Meta(a), Rank(a) is int r ? Ui.Tag(r == 0 ? "Owned" : $"★{r}", "blue") : null), Detail, 460, () => Ui.Text("Pick a piece of armor.", "muted"));
        var filters = Ui.Row(10,
            Rows.Chips([("all", "All"), ("head", "Head"), ("body", "Body"), ("legs", "Legs")], slot, g => { slot = g; Refresh(); }),
            Rows.SearchBox("Find armor or a set…", s => { q = s; Refresh(); }, 220),
            Rows.Chips([("all", "All"), ("owned", "Owned"), ("missing", "Missing")], show, s => { show = s; Refresh(); }));
        return Rows.Page(Ui.Header("Armor & upgrades"), Tk.ListPage(filters, summary, md));
    }

    static string Meta(TotkArmor a) => string.Join(" · ", new[] { a.Slot, a.Ranks.Length > 1 ? $"defense {a.Ranks[0].Defense}–{a.Ranks[^1].Defense}" : $"defense {a.Ranks[0].Defense}" });

    /// <summary>The rank owned in the save (0 = as found), or null.</summary>
    int? Rank(TotkArmor a)
    {
        for (int i = a.Ranks.Length - 1; i >= 0; i--) if (owned.Contains(a.Ranks[i].Actor)) return i;
        return null;
    }

    Control Detail(TotkArmor a)
    {
        var s = Ui.Stack(10, Ui.Row(12, Tk.IconBox(a.Id, 72), Ui.Stack(2, Ui.Text(a.Name, "h3"), Ui.Text(Meta(a), "muted small"))));
        s.Children.Add(Tk.Desc(a.Desc));
        int? have = Rank(a);
        s.Children.Add(Ui.Text(have == null ? "Not in your save's inventory." : have == 0 ? "You have it, not upgraded yet." : $"You have it at ★{have}.", "small"));
        var mats = Tk.P.Pouch("Material").GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.Sum(x => x.Count));
        if (a.Ranks.Length > 1)
        {
            s.Children.Add(Ui.Text("UPGRADES (A GREAT FAIRY)", "h2"));
            var need = new Dictionary<string, int>();
            for (int i = 0; i < a.Ranks.Length - 1; i++)
            {
                var r = a.Ranks[i];
                bool done = have != null && have > i;
                var lines = Ui.Stack(2, Ui.Text($"★{i} → ★{i + 1}: defense {r.Defense} → {a.Ranks[i + 1].Defense}" + (r.Price > 0 ? $" · {r.Price} rupees" : ""), done ? "small done" : "small"));
                foreach (var m in r.Next)
                {
                    int got = mats.GetValueOrDefault(m.Id);
                    lines.Children.Add(Ui.Row(6, Tk.IconBox(m.Id, 22), Ui.Text($"{Tk.D.Name(m.Id)} ×{m.Count}", "small"), Tk.P.Save != null && !done ? Ui.Text($"(you have {got})", got >= m.Count ? "faint done" : "faint") : new Panel()));
                    if (!done) need[m.Id] = need.GetValueOrDefault(m.Id) + m.Count;
                }
                s.Children.Add(Ui.Panel(lines, "panel"));
            }
            if (need.Count > 0)
            {
                s.Children.Add(Ui.Text("STILL NEEDED FOR ★" + (a.Ranks.Length - 1), "h2"));
                foreach (var (id, n) in need.OrderBy(k => Tk.D.Name(k.Key)))
                    s.Children.Add(Ui.Row(6, Tk.IconBox(id, 22), Ui.Text($"{Tk.D.Name(id)}: {n}" + (Tk.P.Save != null ? $" (have {mats.GetValueOrDefault(id)})" : ""), "small")));
            }
        }
        else s.Children.Add(Ui.Text("This piece can't be upgraded.", "faint"));
        s.Children.Add(Tk.WikiButton(a.Name));
        return s;
    }

    protected override void OnShown(object? arg) { if (md == null) return; App.Totk.Changed += Refresh; Refresh(arg as string); }
    public override void OnHidden() { if (md != null) App.Totk.Changed -= Refresh; }
    void Refresh() => Refresh(null);
    void Refresh(string? pick)
    {
        owned = Tk.P.Pouch("Armor").Select(i => i.Id).ToHashSet();
        var rows = Tk.D.Armor.Where(a => slot == "all" || a.Slot == slot).ToList();
        summary.Text = $"{rows.Count(a => Rank(a) != null)} of {rows.Count} owned · upgrade costs from the game's own table";
        md.SetItems(rows.Where(a => (q == "" || Ui.Norm(a.Name).Contains(q) || Ui.Norm(a.Set).Contains(q)) && (show == "all" || (show == "owned") == (Rank(a) != null))).ToList(), pick == null ? null : a => a.Id == pick);
    }
}

// ---------------------------------------------------------------------------------------------- guides

public sealed class TkGuides : ViewBase
{
    string q = "";
    MasterDetail<TotkTip> md = null!;
    readonly TextBlock summary = Ui.Text("", "muted small");
    protected override Control Build()
    {
        if (Tk.P.Data == null) return Rows.Page(Ui.Header("Guides & tips"), Tk.NotReady());
        md = new MasterDetail<TotkTip>(t => Rows.Item(null, t.Name, Group(t.Id)), t => Ui.Stack(10, Ui.Text(t.Name, "h3"), Ui.Text(Group(t.Id), "muted small"), Tk.Desc(t.Text, "THE GAME'S TIP")), 460,
            () => Ui.Stack(10, Ui.Text("The game's own tips, from your game files.", "muted"), Ui.Text("For walkthroughs and maps of everything, the Zelda Dungeon rune opens its Tears of the Kingdom guide.", "faint")));
        summary.Text = "The tips Tears of the Kingdom shows while loading, all in one place";
        return Rows.Page(Ui.Header("Guides & tips"), Tk.ListPage(Rows.SearchBox("Find a tip…", s => { q = s; Refresh(); }, 260), summary, md));
    }
    static string Group(string id) => System.Text.RegularExpressions.Regex.Replace(id.Split('_')[0], "(?<=[a-z])(?=[A-Z])", " ");
    protected override void OnShown(object? arg) { if (md != null) Refresh(arg as string); }
    void Refresh() => Refresh(null);
    void Refresh(string? pick) => md.SetItems(Tk.D.Tips.Where(t => q == "" || Ui.Norm(t.Name).Contains(q) || Ui.Norm(t.Text).Contains(q)).ToList(), pick == null ? null : t => t.Id == pick);
}
