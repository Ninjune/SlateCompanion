using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SlateCompanion.Cooking;

namespace SlateCompanion.UI.Views;

/// <summary>Where the pot gets its ingredients, pictures and words: one per game.</summary>
public sealed class PotSource
{
    public required CookingData Data { get; init; }
    public required Func<string, int, Bitmap?> Icon { get; init; }
    public required Func<string, string?> Desc { get; init; }
    /// <summary>The actor whose picture and description a dish shows (Breath of the Wild has one per effect).</summary>
    public Func<string, string?, string> DishActor { get; init; } = (recipe, _) => recipe;
    /// <summary>The game's pot, drawn from the player's game files (null: a pot drawn by the app).</summary>
    public Func<Bitmap?> Pot { get; init; } = () => null;
    public Func<Task<bool>>? EnsurePot { get; init; }
    /// <summary>How an effect is named on the result ("Hasty (speed)").</summary>
    public required Func<string, string> EffectLabel { get; init; }
    /// <summary>How many of an ingredient the player carries (null: not known).</summary>
    public Func<string, int?> Carried { get; init; } = _ => null;
    /// <summary>A line under the result about where the rules come from.</summary>
    public string? Note { get; init; }
}

/// <summary>
/// The cooking pot, the same for both games: drag ingredients in (or click them), up to five, take one out with a
/// click, and see what the game's cooking rules make of them.
/// </summary>
public sealed class CookingPot
{
    readonly PotSource src;
    readonly Action redraw;
    public readonly List<string> Pot = [];
    public bool BloodMoon;
    public string Category = "", Query = "";
    public bool OnlyCarried;
    readonly List<Ingredient> ings;

    public CookingPot(PotSource src, Action redraw)
    {
        this.src = src; this.redraw = redraw;
        ings = src.Data.Ingredients.Where(i => i.VariantOf == null || i.VariantOf.Count == 0).OrderBy(i => i.Name).ToList();
    }

    public IReadOnlyList<Ingredient> Ingredients => ings;
    static string Pretty(string category) => GameData.TitleCase(category.Replace('_', ' '));

    public ComboBox CategoryBox()
    {
        var raw = ings.Select(i => i.Category).Distinct().OrderBy(c => c).ToList();
        var box = new ComboBox { ItemsSource = new[] { "All" }.Concat(raw.Select(Pretty)).ToList(), SelectedIndex = Category == "" ? 0 : raw.IndexOf(Category) + 1, MinWidth = 150 };
        box.SelectionChanged += (_, _) => { Category = box.SelectedIndex <= 0 ? "" : raw[box.SelectedIndex - 1]; redraw(); };
        return box;
    }

    public void Add(string id)
    {
        if (Pot.Count >= 5) { App.Main.Toast("The pot holds five ingredients"); return; }
        Pot.Add(id);
        redraw();
    }

    public Control View()
    {
        var bm = new CheckBox { Content = "Blood Moon", IsChecked = BloodMoon };
        bm.IsCheckedChanged += (_, _) => { BloodMoon = bm.IsChecked == true; redraw(); };
        var left = Ui.Stack(12, Ui.Text("POT", "h2"), PotView(), Ui.Row(10, Ui.Button("Empty the pot", () => { Pot.Clear(); redraw(); }, "small"), bm), Result());

        var search = Rows.SearchBox("Find an ingredient…", s => { Query = s; redraw(); }, 220, Query);
        var tools = Ui.Row(10, search, CategoryBox());
        if (src.Carried("") != null)
        {
            var mine = new CheckBox { Content = "Only what I carry", IsChecked = OnlyCarried };
            mine.IsCheckedChanged += (_, _) => { OnlyCarried = mine.IsChecked == true; redraw(); };
            tools.Children.Add(mine);
        }
        var grid = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (var i in ings.Where(i => (Category == "" || i.Category == Category) && (Query == "" || Ui.Norm(i.Name).Contains(Query))))
        {
            var have = src.Carried(i.Id);
            if (OnlyCarried && have is not > 0) continue;
            var sub = string.Join(" · ", new[] { i.Effect is { } e ? src.EffectLabel(e).Split(' ')[0] : null, i.Hearts > 0 ? $"{i.Hearts / 4.0:0.##}♥" : null, have > 0 ? $"×{have}" : null }.Where(x => x != null));
            var label = Ui.Stack(0, Ui.Text(i.Name, "small"), Ui.Text(sub.Length > 0 ? sub : Pretty(i.Category), "faint"));
            var pic = Ui.Img(src.Icon(i.Id, 32), 32);
            var b = new Button
            {
                Width = 176, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(7, 5), HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = pic != null ? Ui.Row(8, pic, label) : label,
            };
            if (src.Desc(i.Id) is string tip) ToolTip.SetTip(b, tip);
            var id = i.Id;
            // drag it into the pot, or click it
            Drag.Source(b, "ing:" + id, () => Add(id), src.Icon(id, 64));
            grid.Children.Add(b);
        }
        var right = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        right.Children.Add(tools);
        var gridScroll = new ScrollViewer { Content = grid, Margin = new Thickness(0, 10, 0, 0) };
        Grid.SetRow(gridScroll, 1); right.Children.Add(gridScroll);
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        g.Children.Add(Ui.Panel(left, "panel glow", new Thickness(0, 0, 14, 0)));
        var r = Ui.Panel(right); Grid.SetColumn(r, 1); g.Children.Add(r);
        return g;
    }

    /// <summary>
    /// The cooking pot (the game's own when it could be drawn from the player's game files), with what's in it sitting
    /// in its opening. Ingredients are dragged in (or clicked in the list); click one here to take it out.
    /// </summary>
    Control PotView()
    {
        const double W = 380, H = 300;
        var canvas = new Canvas { Width = W, Height = H };
        if (src.Pot() is { } pic)
            canvas.Children.Add(new Image { Source = pic, Width = W, Height = H, Stretch = Stretch.Uniform });
        else
        {
            canvas.Children.Add(DrawnPot(W));
            // the game's pot, once drawn (a moment, the first time); redrawn only if the picture can now be shown
            if (src.EnsurePot is { } ensure)
                _ = ensure().ContinueWith(t => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (t.IsCompletedSuccessfully && t.Result && src.Pot() != null) redraw(); }));
        }
        // what's in the pot: in an arc over its opening, each one taken out by a click
        for (int i = 0; i < Pot.Count; i++)
        {
            int idx = i;
            double a = Math.PI * (0.18 + 0.64 * (Pot.Count == 1 ? 0.5 : (double)i / (Pot.Count - 1)));
            double cx = W / 2 - Math.Cos(a) * 120, cy = 92 - Math.Sin(a) * 48;
            var ing = src.Data.IngredientById[Pot[i]];
            Control face = src.Icon(Pot[i], 64) is { } icon ? new Image { Source = icon, Width = 58, Height = 58, Clip = new EllipseGeometry(new Rect(0, 0, 58, 58)) }
                : new TextBlock { Text = ing.Name, FontSize = 11, TextWrapping = TextWrapping.Wrap, Width = 58, TextAlignment = TextAlignment.Center };
            var b = new Button { Content = face, Padding = new Thickness(2), Background = new SolidColorBrush(Look.Parse("#B0071116")), BorderBrush = Ui.Brush("Glow"), CornerRadius = new CornerRadius(30), Width = 66, Height = 66 };
            ToolTip.SetTip(b, ing.Name + " (click to take it out)");
            b.Click += (_, _) => { Pot.RemoveAt(idx); redraw(); };
            Canvas.SetLeft(b, cx - 33); Canvas.SetTop(b, cy - 33);
            canvas.Children.Add(b);
        }
        var hint = Ui.Text(Pot.Count == 0 ? "Drag ingredients into the pot, or click them" : $"{Pot.Count} of 5 · click one to take it out", "faint small");
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        var target = new Border { Child = Ui.Stack(4, canvas, hint), Padding = new Thickness(8), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1.5), BorderBrush = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, Background = Brushes.Transparent };
        Drag.Target(target, d => d.StartsWith("ing:", StringComparison.Ordinal) && Pot.Count < 5, d => Add(d[4..]));
        return target;
    }

    /// <summary>A cooking pot drawn by the app, in the look's colours: a round iron pot over a fire, for when the game's own can't be shown.</summary>
    static Control DrawnPot(double w)
    {
        var g = new Canvas { Width = w, Height = 300 };
        var glow = Ui.Brush("Glow");
        var iron = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Look.Parse("#3A4447"), 0), new GradientStop(Look.Parse("#1A2022"), 0.6), new GradientStop(Look.Parse("#0C1011"), 1) },
        };
        void Add(string data, IBrush? fill, IBrush? stroke, double thick = 0)
            => g.Children.Add(new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(data), Fill = fill, Stroke = stroke, StrokeThickness = thick, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round });
        // legs, logs and fire
        Add("M130 228 L108 286 M250 228 L272 286", null, new SolidColorBrush(Look.Parse("#2A3133")), 9);
        Add("M136 292 L244 270 M136 270 L244 292", null, new SolidColorBrush(Look.Parse("#5A3A22")), 10);
        IBrush Flame() => new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative), EndPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Look.Parse("#FFD86B"), 0), new GradientStop(Look.Parse("#FF8A2B"), 0.45), new GradientStop(Look.Parse("#D8361C"), 1) },
        };
        Add("M162 284 C150 284 146 272 152 262 C156 256 160 254 162 244 C166 254 170 258 172 264 C176 274 172 284 162 284 Z", Flame(), null);
        Add("M218 284 C208 284 204 272 210 262 C214 256 216 254 218 244 C222 254 226 258 228 264 C232 274 228 284 218 284 Z", Flame(), null);
        Add("M190 286 C174 286 166 270 174 256 C180 246 186 242 190 228 C194 242 202 248 206 256 C214 270 206 286 190 286 Z", Flame(), null);
        // the bowl
        Add("M70 112 C70 210 120 246 190 246 C260 246 310 210 310 112 Z", iron, new SolidColorBrush(Look.Parse("#050708")), 2);
        // the soup and the rim
        Add("M78 112 C78 98 302 98 302 112 C302 126 78 126 78 112 Z", new SolidColorBrush(Look.Parse("#C9873A")), null);
        Add("M62 112 C62 92 318 92 318 112 C318 132 62 132 62 112 Z", null, new SolidColorBrush(Look.Parse("#4B5558")), 7);
        // handles and a glint in the look's colour
        Add("M62 118 C40 118 40 146 66 144 M318 118 C340 118 340 146 314 144", null, new SolidColorBrush(Look.Parse("#4B5558")), 6);
        Add("M100 150 C108 190 130 214 162 226", null, glow, 2.5);
        g.Children[^1].Opacity = 0.55;
        // steam
        Add("M150 86 C140 70 160 60 150 44 M190 80 C180 62 200 52 190 34 M230 86 C220 70 240 60 230 44", null, new SolidColorBrush(Look.Parse("#9FB7BD")), 3);
        g.Children[^1].Opacity = 0.45;
        return g;
    }

    Control Result()
    {
        if (Pot.Count == 0) return Ui.Text("Add up to five ingredients. The result uses the game's own cooking rules.", "muted");
        CookResult r;
        try { r = CookingSimulator.Cook(Pot, src.Data, BloodMoon); }
        catch (ArgumentException e) { return Ui.Text(e.Message, "muted"); }
        var dish = Ui.Text(r.Name); dish.FontSize = 22; dish.FontWeight = FontWeight.SemiBold; dish.Foreground = Ui.Brush("Glow2");
        var actor = src.DishActor(r.RecipeId, r.Effect);
        var pic = Ui.Img(src.Icon(actor, 72), 72);
        var s = Ui.Stack(8, Ui.Text("RESULT", "eyebrow"), pic != null ? Ui.Row(12, pic, dish) : dish);
        if (Ui.GameDesc(src.Desc(actor) ?? src.Desc(r.RecipeId)) is { } gd) s.Children.Add(gd);
        if (r.FullRestore) s.Children.Add(Ui.Row(8, Ui.Tag("Full recovery", "done"), Ui.Text($"+{r.ExtraHearts} extra hearts")));
        else s.Children.Add(Ui.Row(8, Hearts(r.Hearts), Ui.Text(r.Hearts == 4 ? "1 heart" : $"{r.Hearts / 4.0:0.##} hearts", "muted")));
        if (r.Effect != null)
        {
            var parts = new List<string>();
            if (r.Effect == "sunny") parts.Add($"restores {r.Level / 4.0:0.##} gloom-damaged hearts");
            else if (r.Level is > 0 and <= 3 && r.Effect is not ("hearty" or "energizing" or "enduring")) parts.Add($"level {r.Level}");
            if (r.DurationSec > 0) parts.Add($"{r.DurationSec / 60}:{r.DurationSec % 60:00}");
            if (r.StaminaWheels is double w) parts.Add($"{w:0.#} wheel{(w == 1 ? "" : "s")}");
            if (r.ExtraStaminaWheels is double ew) parts.Add($"+{ew:0.#} wheels");
            s.Children.Add(Ui.Row(8, Ui.Tag(src.EffectLabel(r.Effect), "orange"), Ui.Text(string.Join(" · ", parts), "small")));
        }
        s.Children.Add(Ui.Text($"Sells for {r.SellPrice} rupees · critical cook: {r.Critical} ({r.CritChance}%)", "muted small"));
        foreach (var w in r.Warnings) s.Children.Add(new Border { Classes = { "note" }, Child = Ui.Text(w, "small") });
        if (src.Note != null) s.Children.Add(Ui.Text(src.Note, "faint"));
        return s;
    }

    static Control Hearts(int quarters)
    {
        int full = Math.Min(quarters / 4, 40);
        var t = Ui.Text(new string('♥', full) + (quarters % 4 > 0 ? "♥" : ""));
        t.Foreground = new SolidColorBrush(Look.Parse("#FF6B81")); t.FontSize = 18; t.TextWrapping = TextWrapping.Wrap; t.MaxWidth = 360;
        return t;
    }
}
