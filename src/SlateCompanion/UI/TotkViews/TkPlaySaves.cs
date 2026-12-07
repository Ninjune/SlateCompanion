using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SlateCompanion.Totk;
using SlateCompanion.UI.Views;

namespace SlateCompanion.UI.TotkViews;

/// <summary>Starting the TOTK PC port, and its saves: back up, restore. Saves are never touched while the game runs.</summary>
public static class TotkGame
{
    public static string? Program => TotkProgress.Program(Tk.P.Settings.InstallFolder);

    /// <summary>The install's own record: the port's release and the game version it was made from.</summary>
    public static (string? release, string? game) Versions(string? install)
    {
        try
        {
            if (install == null) return (null, null);
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(install, "totk-install.json")));
            var r = doc.RootElement;
            string? rel = r.TryGetProperty("release", out var v) ? v.GetString()?.Split('+')[0] : null;
            string? game = null;
            if (r.TryGetProperty("inputs", out var inp) && inp.TryGetProperty("update", out var up) && up.TryGetProperty("name", out var n))
                game = System.Text.RegularExpressions.Regex.Match(n.GetString() ?? "", @"\[(\d+\.\d+\.\d+)\]") is { Success: true } m ? m.Groups[1].Value : null;
            return (rel, game);
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException) { return (null, null); }
    }

    public static ClearSkies? Cs => ClearSkies.At(Tk.P.Settings.ClearSkiesProgram) ?? ClearSkies.Find(App.Progress.Settings);

    /// <summary>Starts the game (directly, or through Clear Skies 0.3+ with its look). Null, or why it didn't start.</summary>
    public static string? Play()
    {
        var s = Tk.P.Settings;
        var exe = Program;
        if (exe == null) return "The totk program wasn't found in the game folder.";
        try
        {
            ProcessStartInfo psi;
            if (s.UseClearSkies && Cs is { } cs)
            {
                // Clear Skies takes the TOTK program like Savage Wind's: it knows the game from the name
                psi = new ProcessStartInfo(cs.Program) { WorkingDirectory = cs.Folder, UseShellExecute = false };
                psi.ArgumentList.Add("--game"); psi.ArgumentList.Add(exe);
                if (!string.IsNullOrEmpty(s.ClearSkiesPreset)) { psi.ArgumentList.Add("--preset"); psi.ArgumentList.Add(s.ClearSkiesPreset); }
                if (OperatingSystem.IsWindows()) psi.ArgumentList.Add("--no-update-check");
                psi.ArgumentList.Add("--play");
            }
            else psi = new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = false };
            using var p = Process.Start(psi);
            return p == null ? "It didn't start." : null;
        }
        catch (Exception e) { return e.Message; }
    }

    public static string BackupRoot => Path.Combine(Tk.P.Folder, "backups");

    /// <summary>A slot copied to the app's own backups (totk/backups/&lt;time&gt;/&lt;profile&gt;/&lt;slot&gt;).</summary>
    public static string Backup(string slotFolder, string why) => Backup(BackupRoot, slotFolder, why);

    public static string Backup(string root, string slotFolder, string why)
    {
        var profile = Path.GetFileName(Path.GetDirectoryName(slotFolder)!);
        var dest = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + why, profile, Path.GetFileName(slotFolder));
        Directory.CreateDirectory(dest);
        foreach (var f in Directory.GetFiles(slotFolder)) File.Copy(f, Path.Combine(dest, Path.GetFileName(f)), true);
        Log.Info($"TOTK save backed up: {Path.GetFileName(slotFolder)} ({why})");
        return dest;
    }

    /// <summary>Why a save can't be written now (the game is running or writing one), or null.</summary>
    public static string? Busy()
    {
        if (TotkProgress.GameRunning()) return "Tears of the Kingdom is running: close it first (it keeps the save open and would write over the change).";
        if (TotkProgress.Writing(Tk.P.Settings.InstallFolder)) return "The game is in the middle of writing a save (profile/save-tx): try again in a moment.";
        return null;
    }

    /// <summary>A backed-up slot put into a slot of the profile: the slot as it is now is backed up first.</summary>
    public static void Restore(string from, string slotFolder)
    {
        if (Busy() is { } why) throw new IOException(why);
        Restore(BackupRoot, from, slotFolder);
    }

    /// <summary>Restore without the "is the game running" check (the self-test, on scratch copies).</summary>
    public static void Restore(string root, string from, string slotFolder)
    {
        if (!File.Exists(Path.Combine(from, "progress.sav"))) throw new InvalidDataException("That backup has no progress.sav.");
        _ = new TotkSave(File.ReadAllBytes(Path.Combine(from, "progress.sav")));  // (a damaged file is refused here)
        if (Directory.Exists(slotFolder) && File.Exists(Path.Combine(slotFolder, "progress.sav"))) Backup(root, slotFolder, "before-restore");
        var tmp = slotFolder + ".restoring";
        if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
        Directory.CreateDirectory(tmp);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(tmp, Path.GetFileName(f)), true);
        var old = slotFolder + ".old";
        if (Directory.Exists(old)) Directory.Delete(old, true);
        if (Directory.Exists(slotFolder)) Directory.Move(slotFolder, old);
        Directory.Move(tmp, slotFolder);
        if (Directory.Exists(old)) Directory.Delete(old, true);
        Log.Info($"TOTK save restored into {Path.GetFileName(slotFolder)}");
    }

    public sealed record BackupSlot(string Folder, string Label, DateTime Time, string Slot, bool Game);

    /// <summary>The app's backups and the game's own (profile/save-backup), newest first.</summary>
    public static List<BackupSlot> Backups()
    {
        var r = new List<BackupSlot>();
        void Scan(string root, bool game)
        {
            if (!Directory.Exists(root)) return;
            try
            {
                foreach (var stamp in Directory.EnumerateDirectories(root))
                    foreach (var p in Directory.EnumerateFiles(stamp, "progress.sav", SearchOption.AllDirectories))
                    {
                        var slot = Path.GetDirectoryName(p)!;
                        var name = Path.GetFileName(stamp);
                        r.Add(new BackupSlot(slot, game ? "The game's own backup" : name.Length > 16 ? name[16..].Replace('-', ' ') : "Backup", File.GetLastWriteTime(p), Path.GetFileName(slot), game));
                    }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        Scan(BackupRoot, false);
        if (Tk.P.Settings.InstallFolder is { } inst) Scan(Path.Combine(inst, "profile", "save-backup"), true);
        return r.OrderByDescending(b => b.Time).ToList();
    }
}

// ---------------------------------------------------------------------------------------------- play

public sealed class TkPlay : ViewBase
{
    readonly ContentControl body = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    bool running;
    protected override Control Build()
    {
        timer.Tick += (_, _) => { var r = TotkProgress.GameRunning(); if (r != running) { running = r; Draw(); } };
        return new ScrollViewer { Content = new Border { Padding = new Thickness(24, 20), Child = body } };
    }
    protected override void OnShown(object? arg) { running = TotkProgress.GameRunning(); timer.Start(); Draw(); }
    public override void OnHidden() => timer.Stop();

    void Draw()
    {
        var s = Tk.P.Settings;
        var page = Ui.Stack(16, Ui.Header("Play Tears of the Kingdom"));
        var exe = TotkGame.Program;
        if (exe == null) { page.Children.Add(Tk.NotReady()); body.Content = page; return; }
        var (rel, game) = TotkGame.Versions(s.InstallFolder);
        var play = new Button { Content = running ? "Running" : "Play", IsEnabled = !running, HorizontalAlignment = HorizontalAlignment.Left, Classes = { "play" } };
        var status = Ui.Text("", "muted small");
        play.Click += (_, _) =>
        {
            var err = TotkGame.Play();
            if (err != null) { status.Text = "Couldn't start: " + err; return; }
            App.Main.Toast(s.UseClearSkies && TotkGame.Cs != null ? "Starting Tears of the Kingdom with Clear Skies" : "Starting Tears of the Kingdom");
            if (s.MinimizeOnPlay) App.Main.WindowState = WindowState.Minimized;
        };
        var info = Ui.Stack(4, Ui.Text("TOTK PC" + (rel != null ? " " + rel : ""), "h3"),
            Ui.Text((game != null ? $"Game version {game} · " : "") + Ui.ShortPath(s.InstallFolder ?? ""), "faint mono"),
            Ui.Text(running ? "The game is running. Saves are read as it writes them; nothing is changed while it runs." : "Not running.", "small"));
        page.Children.Add(Ui.Panel(Ui.Stack(14, info, play, status), "panel glow"));

        // Clear Skies
        var cs = TotkGame.Cs;
        var useCs = new ToggleSwitch { IsChecked = s.UseClearSkies, OnContent = "", OffContent = "" };
        useCs.IsCheckedChanged += (_, _) => { Tk.P.SaveSettings(x => x.UseClearSkies = useCs.IsChecked == true); Draw(); };
        var csPanel = Ui.Stack(8, Ui.Row(12, Ui.Text("Play with Clear Skies", "h3"), useCs));
        if (cs == null)
            csPanel.Children.Add(Ui.Stack(6, Ui.Text("Clear Skies (0.3.0 or newer for Tears of the Kingdom) wasn't found.", "muted small"),
                Ui.Button("Choose Clear Skies…", PickCs, "small")));
        else
        {
            var v = cs.Version;
            csPanel.Children.Add(Ui.Text($"Clear Skies {v ?? ""} · {Ui.ShortPath(cs.Folder)}", "faint mono"));
            if (v != null && Launcher.CompareVersions(v, "0.3.0") < 0)
                csPanel.Children.Add(new Border { Classes = { "note" }, Child = Ui.Text("This Clear Skies is older than 0.3.0, which first supports Tears of the Kingdom.", "small") });
            var combo = new ComboBox { Width = 320, ItemsSource = new[] { "(the one saved in Clear Skies)" }.Concat(ClearSkies.Presets.Select(p => p.name)).ToList() };
            int idx = Array.FindIndex(ClearSkies.Presets, p => p.id == s.ClearSkiesPreset);
            combo.SelectedIndex = idx + 1;
            combo.SelectionChanged += (_, _) => Tk.P.SaveSettings(x => x.ClearSkiesPreset = combo.SelectedIndex <= 0 ? null : ClearSkies.Presets[combo.SelectedIndex - 1].id);
            csPanel.Children.Add(Ui.Row(8, Ui.Text("Look", "small"), combo));
            csPanel.Children.Add(Ui.Row(8, Ui.Button("Open Clear Skies", () => cs.Open(false), "small"), Ui.Button("Choose another…", PickCs, "small ghost")));
        }
        page.Children.Add(Ui.Panel(csPanel, "panel"));

        var min = new CheckBox { Content = Ui.Text("Minimize Slate Companion when the game starts (it sleeps until you're back)", "small"), IsChecked = s.MinimizeOnPlay };
        min.IsCheckedChanged += (_, _) => Tk.P.SaveSettings(x => x.MinimizeOnPlay = min.IsChecked == true);
        page.Children.Add(min);
        page.Children.Add(new Border { Classes = { "note" }, Child = Ui.Text("No live map for Tears of the Kingdom: the TOTK PC port has no connection a companion app can follow Link through (Savage Wind has one). Your progress still updates every time the game saves.", "small") });
        body.Content = page;
    }

    async void PickCs()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;
        var f = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Choose Clear Skies" });
        var path = f.FirstOrDefault()?.TryGetLocalPath();
        if (path == null) return;
        if (ClearSkies.At(path) == null) { App.Main.Toast("That isn't Clear Skies."); return; }
        Tk.P.SaveSettings(x => x.ClearSkiesProgram = path);
        Draw();
    }
}

// ---------------------------------------------------------------------------------------------- saves

public sealed class TkSaves : ViewBase
{
    readonly ContentControl body = new();
    protected override Control Build() => new ScrollViewer { Content = new Border { Padding = new Thickness(24, 20), Child = body } };
    protected override void OnShown(object? arg) { App.Totk.Changed += Draw; Draw(); }
    public override void OnHidden() => App.Totk.Changed -= Draw;

    void Draw()
    {
        var p = Tk.P;
        var page = Ui.Stack(16, Ui.Header("Save files", Ui.Button("Add a save folder…", AddFolder, "small")));
        var profiles = p.Profiles();
        if (profiles.Count == 0)
        {
            page.Children.Add(Ui.Empty("No Tears of the Kingdom saves found yet. They're in the game folder's profile/save once you've played; you can also add another save folder."));
            body.Content = page;
            return;
        }
        foreach (var prof in profiles)
        {
            page.Children.Add(Ui.Text(profiles.Count > 1 ? "PROFILE " + Path.GetFileName(prof)[..Math.Min(8, Path.GetFileName(prof).Length)] : "YOUR SAVES", "h2"));
            var grid = new WrapPanel();
            foreach (var slot in TotkProgress.SlotsOf(prof))
            {
                bool inUse = p.Slot?.Folder == slot.Folder;
                var card = Ui.Stack(8);
                if (Thumb(slot.Folder) is { } bmp) card.Children.Add(new Image { Source = bmp, Width = 300, Height = 169, Stretch = Stretch.UniformToFill });
                card.Children.Add(Ui.Row(8, Ui.Text(slot.Name.Replace("slot_", "Slot "), "h3"), inUse ? Ui.Tag("Reading this one", "blue") : new Panel()));
                { var ago = Ui.Ago(slot.Modified); card.Children.Add(Ui.Text(ago.EndsWith(" ago") || ago == "just now" ? $"Saved {slot.Modified.ToLocalTime():g} · {ago}" : $"Saved {slot.Modified.ToLocalTime():g}", "faint")); }
                if (slot.Place is { Length: > 0 } pl) card.Children.Add(Ui.Text(Tk.D.Locations.GetValueOrDefault(pl) ?? System.Text.RegularExpressions.Regex.Replace(pl, "(?<=[a-z])(?=[A-Z])", " "), "faint"));
                var folder = slot.Folder; var name = slot.Name; var pr = prof;
                card.Children.Add(Ui.Row(6,
                    Ui.Button("Read this one", () => { p.SaveSettings(x => { x.SelectedProfile = pr; x.SelectedSlot = name; }); _ = p.RefreshAsync(); }, inUse ? "small ghost" : "small primary"),
                    Ui.Button("Back up", () => Try(() => { TotkGame.Backup(folder, "by-hand"); App.Main.Toast("Backed up"); Draw(); }), "small"),
                    Ui.Button("Open folder", () => ErrorWindow.OpenPath(folder), "small ghost")));
                grid.Children.Add(Ui.Panel(card, inUse ? "panel glow" : "panel", new Thickness(0, 0, 12, 12)));
            }
            page.Children.Add(grid);
        }

        // backups
        var slots = p.Slot != null ? TotkProgress.SlotsOf(Path.GetDirectoryName(p.Slot.Folder)!) : [];
        var list = Ui.Stack(6, Ui.Text("BACKUPS", "h2"),
            Ui.Text("Restoring puts a backup into the slot of the same name (your current save there is backed up first). It's refused while the game runs or is writing a save.", "faint"));
        var backups = TotkGame.Backups();
        if (backups.Count == 0) list.Children.Add(Ui.Text("No backups yet.", "muted"));
        foreach (var b in backups.Take(40))
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            g.Children.Add(Ui.Stack(1, Ui.Text($"{b.Slot.Replace("slot_", "Slot ")} · {b.Time:g}", "small"), Ui.Text(b.Label, "faint")));
            var target = slots.FirstOrDefault(s => s.Name == b.Slot)?.Folder ?? (p.Slot != null ? Path.Combine(Path.GetDirectoryName(p.Slot.Folder)!, b.Slot) : null);
            var restore = Ui.Button("Restore", () =>
            {
                if (target == null) return;
                Try(() => { TotkGame.Restore(b.Folder, target); App.Main.Toast("Restored — your previous save was backed up first"); _ = p.RefreshAsync(); });
            }, "small");
            restore.IsEnabled = target != null;
            Grid.SetColumn(restore, 1); g.Children.Add(restore);
            list.Children.Add(g);
        }
        page.Children.Add(Ui.Panel(list, "panel"));
        body.Content = page;
    }

    static readonly Dictionary<string, (DateTime, Bitmap?)> thumbs = [];
    static Bitmap? Thumb(string slot)
    {
        var cap = Path.Combine(slot, "caption.sav");
        try
        {
            if (!File.Exists(cap)) return null;
            var t = File.GetLastWriteTimeUtc(cap);
            if (thumbs.TryGetValue(slot, out var have) && have.Item1 == t) return have.Item2;
            var jpg = TotkSave.Load(cap).Jpeg();
            var b = jpg == null ? null : new Bitmap(new MemoryStream(jpg));
            thumbs[slot] = (t, b);
            return b;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException) { return null; }
    }

    void Try(Action a)
    {
        try { a(); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { App.Main.Toast(e.Message); }
    }

    async void AddFolder()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;
        var picked = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose a folder with Tears of the Kingdom saves (slot_00…)" });
        var path = picked.FirstOrDefault()?.TryGetLocalPath();
        if (path == null) return;
        Tk.P.SaveSettings(x => { if (!x.SaveFolders.Contains(path)) x.SaveFolders.Add(path); });
        await Tk.P.RefreshAsync();
        if (Tk.P.Profiles().Count == 0) App.Main.Toast("No Tears of the Kingdom saves (slot_00 with progress.sav) there.");
    }
}

// ---------------------------------------------------------------------------------------------- settings

public sealed class TkSettingsView : ViewBase
{
    readonly ContentControl body = new();
    DispatcherTimer? poll;
    protected override Control Build() => new ScrollViewer { Content = new Border { Padding = new Thickness(24, 20), Child = body } };
    protected override void OnShown(object? arg) => Draw();
    public override void OnHidden() => poll?.Stop();

    static readonly string[] Languages = ["USen", "EUen", "USfr", "USes", "EUde", "EUes", "EUfr", "EUit", "EUnl", "EUru", "JPja", "KRko", "CNzh", "TWzh"];

    void Draw()
    {
        var p = Tk.P; var s = p.Settings; var b = p.Builder;
        var page = Ui.Stack(16, Ui.Header("Saves & settings"));

        // games
        var games = Ui.Stack(8, Ui.Text("GAMES", "h2"), Ui.Text("The switch at the top of the window moves between the games set up here. Each keeps its own settings, saves and look.", "faint"));
        foreach (var g in new[] { "botw", "totk" })
        {
            bool on = App.Games.Contains(g);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            row.Children.Add(Ui.Stack(1, Ui.Text(Look.GameName(g), "h3"), Ui.Text(g == "totk" ? "TOTK PC" : "Savage Wind", "faint")));
            var game = g;
            Control right = g == Look.Game ? Ui.Tag("On screen", "blue")
                : on ? Ui.Row(6, Ui.Button("Switch to it", () => App.SwitchGame(game), "small"), Ui.Button("Remove from the switch", () => { App.Progress.SaveSettings(x => x.Games = [.. App.Games.Where(y => y != game)]); Draw(); }, "small ghost"))
                : Ui.Button("Set it up", () => { App.Progress.SaveSettings(x => x.Games = [.. App.Games.Append(game).Distinct()]); App.SwitchGame(game); }, "small primary");
            Grid.SetColumn(right, 1); row.Children.Add(right);
            games.Children.Add(row);
        }
        page.Children.Add(Ui.Panel(games, "panel"));

        // game files
        var files = Ui.Stack(8, Ui.Text("GAME FILES", "h2"));
        files.Children.Add(Ui.Text(s.InstallFolder != null ? Ui.ShortPath(s.InstallFolder) : "Not chosen", "mono small"));
        var (rel, gameV) = TotkGame.Versions(s.InstallFolder);
        if (rel != null) files.Children.Add(Ui.Text($"TOTK PC {rel}" + (gameV != null ? $" · game {gameV}" : ""), "faint"));
        if (b.State == "building")
        {
            files.Children.Add(Ui.Meter(b.Progress, 1));
            files.Children.Add(Ui.Text(b.Message, "faint"));
            poll ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            poll.Tick -= Tick; poll.Tick += Tick; poll.Start();
        }
        else files.Children.Add(Ui.Text(b.State == "ready" ? "Built: map, icons, pictures and the game's text are ready." : b.State == "error" ? "The last build failed: " + b.Message : "Not built yet.", "faint"));
        var lang = new ComboBox { ItemsSource = Languages, SelectedItem = s.GameLanguage, Width = 120 };
        lang.SelectionChanged += (_, _) => { if (lang.SelectedItem is string l && l != s.GameLanguage) p.SaveSettings(x => x.GameLanguage = l); };
        files.Children.Add(Ui.Row(8, Ui.Button("Choose the TOTK PC folder…", PickInstall, "small"),
            Ui.Button("Build again", () => { if (s.InstallFolder != null) { b.Start(s.InstallFolder, s.GameLanguage); Draw(); } }, "small"),
            Ui.Text("Text language", "small"), lang));
        page.Children.Add(Ui.Panel(files, "panel"));

        // saves
        var saves = Ui.Stack(6, Ui.Text("SAVES", "h2"));
        saves.Children.Add(Ui.Text(p.Linked ? $"Reading {p.Slot?.Name} in {Ui.ShortPath(Path.GetDirectoryName(p.Slot!.Folder)!)}" : "No save found yet.", "small"));
        foreach (var f in s.SaveFolders)
        {
            var folder = f;
            saves.Children.Add(Ui.Row(8, Ui.Text(Ui.ShortPath(f), "mono small"), Ui.Button("Remove", () => { p.SaveSettings(x => x.SaveFolders.Remove(folder)); _ = p.RefreshAsync(); Draw(); }, "small ghost")));
        }
        saves.Children.Add(Ui.Button("Save files…", () => App.Main.Go("saves"), "small"));
        page.Children.Add(Ui.Panel(saves, "panel"));

        // honest list
        var lim = Ui.Stack(4, Ui.Text("WHAT ISN'T THERE FOR TEARS OF THE KINGDOM", "h2"));
        foreach (var t in new[]
        {
            "Live Link on the map: the TOTK PC port has no connection for companion apps, so the map shows your last save spot instead.",
            "Play time per slot: the save keeps none that's known, so the Adventure log shows the profile's total (all slots).",
            "Link in 3D and changing equipment in the save: Breath of the Wild only for now. The TOTK inventory is read only.",
            "A cooking pot simulator: the TOTK Cooking screen shows the game's recipe table and ingredient values.",
            "Bubbul gems, Schema stones and Yiga schematics: not tracked yet.",
            "Some quests (about 20) keep their progress in ways not read yet: tick those by hand.",
        })
            lim.Children.Add(Ui.Row(8, Ui.Text("◆", "small"), new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, MaxWidth = 760, FontSize = 13 }));
        page.Children.Add(Ui.Panel(lim, "panel"));
        page.Children.Add(Ui.Text($"Slate Companion keeps its Tears of the Kingdom data in {Ui.ShortPath(p.Folder)}. Game files are only read.", "faint"));
        body.Content = page;
    }

    void Tick(object? sender, EventArgs e)
    {
        if (Tk.P.Builder.State != "building") { poll?.Stop(); Tk.P.ReloadData(); }
        Draw();
    }

    async void PickInstall()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;
        var picked = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose your TOTK PC folder" });
        var path = picked.FirstOrDefault()?.TryGetLocalPath();
        if (path == null) return;
        var install = TotkProgress.InstallFor(path);
        if (install == null) { App.Main.Toast("No TOTK PC install there (it has totk-install.json and a romfs folder)."); return; }
        Tk.P.SaveSettings(x => x.InstallFolder = install);
        Tk.P.Builder.Start(install, Tk.P.Settings.GameLanguage);
        _ = Tk.P.RefreshAsync();
        Draw();
    }
}
