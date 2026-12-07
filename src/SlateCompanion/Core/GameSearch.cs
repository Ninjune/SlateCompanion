using System.Text.Json;

namespace SlateCompanion;

/// <summary>
/// Where games installed by launchers live: Recomp Launcher (its library.json lists each game's folder, and its
/// library folders) and Quiver Launcher (its apps folder, apps-folder.json, and the folders its records name). Only
/// read; nothing is changed. Plus the usual places people keep games, for the searches that walk folders.
/// </summary>
public static class GameSearch
{
    static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static string AppData => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>The data folders a Tauri app with this identifier can have on this system.</summary>
    static IEnumerable<string> DataFolders(string id, string? flatpak = null)
    {
        if (OperatingSystem.IsWindows()) { yield return Path.Combine(AppData, id); yield return Path.Combine(LocalAppData, id); }
        else if (OperatingSystem.IsMacOS()) yield return Path.Combine(Home, "Library", "Application Support", id);
        else
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            yield return Path.Combine(!string.IsNullOrEmpty(xdg) && Path.IsPathRooted(xdg) ? xdg : Path.Combine(Home, ".local", "share"), id);
            if (flatpak != null) yield return Path.Combine(Home, ".var", "app", flatpak, "data", id);
        }
    }

    /// <summary>
    /// Folders of games installed by Recomp Launcher or Quiver Launcher, and their library/apps folders (whose
    /// subfolders are the games), that exist. Each game's own folder comes first.
    /// </summary>
    public static List<string> LauncherFolders()
    {
        lock (gate)
        {
            if (cached != null && DateTime.UtcNow - cachedAt < TimeSpan.FromSeconds(20)) return [.. cached];
            cached = ReadLaunchers();
            cachedAt = DateTime.UtcNow;
            return [.. cached];
        }
    }

    static readonly object gate = new();
    static List<string>? cached;
    static DateTime cachedAt;

    static List<string> ReadLaunchers()
    {
        var games = new List<string>();
        var libraries = new List<string>();
        try
        {
            foreach (var data in DataFolders("com.recomplauncher.app").Where(Directory.Exists))
            {
                var lib = Path.Combine(data, "library.json");
                if (!File.Exists(lib)) continue;
                using var doc = JsonDocument.Parse(File.ReadAllBytes(lib));
                var root = doc.RootElement;
                if (root.TryGetProperty("installed", out var inst) && inst.ValueKind == JsonValueKind.Object)
                    foreach (var g in inst.EnumerateObject())
                        if (g.Value.ValueKind == JsonValueKind.Object && g.Value.TryGetProperty("path", out var p) && p.ValueKind == JsonValueKind.String)
                            games.Add(p.GetString()!);
                if (root.TryGetProperty("settings", out var st) && st.ValueKind == JsonValueKind.Object)
                {
                    if (st.TryGetProperty("library_dir", out var ld) && ld.ValueKind == JsonValueKind.String) libraries.Add(ld.GetString()!);
                    if (st.TryGetProperty("library_dirs", out var lds) && lds.ValueKind == JsonValueKind.Array)
                        foreach (var x in lds.EnumerateArray())
                            if (x.ValueKind == JsonValueKind.String) libraries.Add(x.GetString()!);
                            else if (x.ValueKind == JsonValueKind.Object && x.TryGetProperty("path", out var xp) && xp.ValueKind == JsonValueKind.String) libraries.Add(xp.GetString()!);
                }
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException) { Log.Warn("Recomp Launcher library: " + e.Message); }

        foreach (var data in DataFolders("com.quiverlauncher.app", "com.quiverlauncher.QuiverLauncher").Where(Directory.Exists))
        {
            // its apps folder: the one the player picked (apps-folder.json), else "apps" in its data folder
            string apps = Path.Combine(data, "apps");
            try
            {
                var f = Path.Combine(data, "apps-folder.json");
                if (File.Exists(f))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllBytes(f));
                    if (doc.RootElement.TryGetProperty("path", out var p) && p.GetString() is { } s && Path.IsPathRooted(s)) apps = s;
                }
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or InvalidOperationException) { }
            libraries.Add(apps);
            // apps kept elsewhere (Quiver 3 kept some outside the apps folder): any folder its own records name
            try
            {
                foreach (var f in Directory.EnumerateFiles(data, "*.json").Where(f => new FileInfo(f).Length < 8_000_000))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllBytes(f));
                    Collect(doc.RootElement, games, 0);
                }
            }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        }

        return games.Concat(libraries)
            .Where(d => !string.IsNullOrWhiteSpace(d) && Path.IsPathRooted(d) && Directory.Exists(d))
            .Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // the values of "dir"/"path"/"folder"/"install*" fields that are absolute paths
        static void Collect(JsonElement e, List<string> into, int depth)
        {
            if (depth > 6) return;
            if (e.ValueKind == JsonValueKind.Object)
                foreach (var p in e.EnumerateObject())
                {
                    if (p.Value.ValueKind == JsonValueKind.String && p.Name is "dir" or "path" or "folder" or "installDir" or "install_dir" or "installPath" or "install_path"
                        && p.Value.GetString() is { } s && s.Length > 3 && Path.IsPathRooted(s)) into.Add(s);
                    else Collect(p.Value, into, depth + 1);
                }
            else if (e.ValueKind == JsonValueKind.Array)
                foreach (var x in e.EnumerateArray()) Collect(x, into, depth + 1);
        }
    }

    /// <summary>The usual places people keep games and downloads (that exist), launcher folders first.</summary>
    public static List<string> CommonFolders()
    {
        var r = new List<string>(LauncherFolders());
        r.AddRange(new[]
        {
            Path.Combine(Home, "Games"), Path.Combine(Home, "Desktop"), Path.Combine(Home, "Downloads"), Path.Combine(Home, "Documents"),
            Path.Combine(Home, "OneDrive", "Desktop"), Path.Combine(Home, "OneDrive", "Documents"), Path.Combine(Home, "Applications"),
            LocalAppData, Path.Combine(LocalAppData, "Programs"),
        });
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS())
        {
            r.Add(Path.Combine(Home, ".local", "share", "games"));
            r.Add(Path.Combine(Home, ".local", "opt"));
            r.Add("/opt");
            foreach (var media in new[] { "/run/media/" + Environment.UserName, "/media/" + Environment.UserName, "/mnt" })
                try { if (Directory.Exists(media)) r.AddRange(Directory.EnumerateDirectories(media)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        if (OperatingSystem.IsWindows())
            foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            {
                r.Add(Path.Combine(d.RootDirectory.FullName, "Games"));
                r.Add(d.RootDirectory.FullName);
            }
        return r.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Folders under the given starts (depth-first, at most <paramref name="maxDepth"/> down, until the deadline) that
    /// <paramref name="match"/> accepts; a match isn't looked inside. Hidden, system and package folders are skipped.
    /// </summary>
    public static List<string> Walk(IEnumerable<string> starts, Func<string, bool> match, TimeSpan budget, int maxDepth = 4)
    {
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deadline = DateTime.UtcNow + budget;
        foreach (var s in starts) Visit(s, 0);
        return results;

        void Visit(string dir, int depth)
        {
            if (DateTime.UtcNow > deadline || depth > maxDepth || !seen.Add(dir)) return;
            try
            {
                if (match(dir)) { results.Add(dir); return; }
                var name = Path.GetFileName(dir);
                if (depth > 0 && (name.StartsWith('.') || name is "node_modules" or "Windows" or "Program Files" or "Program Files (x86)" or "$Recycle.Bin"
                    or "ProgramData" or "romfs" or "exefs" or "proc" or "sys" or "usr" or "cache" or "Cache" or "CacheStorage" or "WebKitCache"))
                    return;
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    if (new DirectoryInfo(sub).Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                    Visit(sub, depth + 1);
                }
            }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException) { }
        }
    }
}
