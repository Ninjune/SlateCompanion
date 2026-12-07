using Xilium.CefGlue;
using Xilium.CefGlue.Common;

namespace SlateCompanion;

/// <summary>
/// Chromium (CEF), built into the app for the Zelda Dungeon tab: the same engine on every system, nothing to install.
/// It starts the first time that tab opens (never otherwise) and draws offscreen into the app's own window, so the
/// app's overlays draw over it like over anything else. Its helper processes are this same program, started again
/// with --type=... (see Program.Main). Cookies and the cache are kept in the app's data folder (web/chromium), so a
/// website's "are you human" check is passed once, not every time.
/// </summary>
public static class Chromium
{
    static bool tried;
    static string? problem;

    /// <summary>The Chromium library's file name on this system.</summary>
    public static string Library => OperatingSystem.IsWindows() ? "libcef.dll" : OperatingSystem.IsMacOS() ? "Chromium Embedded Framework" : "libcef.so";

    /// <summary>Is Chromium next to the program (it ships with it; a build that left it out can't show web pages)?</summary>
    public static bool Present => File.Exists(Path.Combine(AppContext.BaseDirectory, Library));

    /// <summary>Gets Chromium ready (once). Null when it is; otherwise what's wrong, to show instead of the page.</summary>
    public static string? Start()
    {
        if (tried) return problem;
        tried = true;
        try
        {
            var dir = AppContext.BaseDirectory;
            if (!Present) return problem = $"Chromium ({Library}) is missing from Slate Companion's folder. Reinstalling Slate Companion puts it back.";
            if (Environment.ProcessPath is not { } self) return problem = "Slate Companion couldn't find its own program file to start Chromium with.";
            var cache = Path.Combine(App.Store.Folder, "web", "chromium");
            Directory.CreateDirectory(cache);
            Directory.CreateDirectory(Log.Folder);
            var settings = new CefSettings
            {
                RootCachePath = cache,
                CachePath = cache,               // (set: without it Chromium keeps nothing, cookies included)
                PersistSessionCookies = true,
                WindowlessRenderingEnabled = true,
                BrowserSubprocessPath = self,
                ResourcesDirPath = dir,
                LocalesDirPath = Path.Combine(dir, "locales"),
                Locale = "en-US",
                AcceptLanguageList = "en-US,en",
                NoSandbox = true,
                LogSeverity = CefLogSeverity.Warning,
                LogFile = Path.Combine(Log.Folder, "chromium.log"),
            };
            var flags = new List<KeyValuePair<string, string>>
            {
                new("autoplay-policy", "user-gesture-required"),  // (no sound from ads by themselves)
                new("disable-background-networking", ""),
                new("disable-component-update", ""),
                new("disable-features", "Translate,MediaRouter,OptimizationHints"),
            };
            // Drawing in software (Settings): Chromium leaves the graphics card alone too
            if (!Program.Gpu) { flags.Add(new("disable-gpu", "")); flags.Add(new("disable-gpu-compositing", "")); }
            CefRuntimeLoader.Initialize(settings, flags.ToArray(), null);
            Log.Info($"Chromium {CefRuntime.ChromeVersion} ready{(Program.Gpu ? "" : " (software)")}");
            return null;
        }
        catch (Exception e)
        {
            Log.Error("Chromium didn't start", e);
            return problem = "Chromium didn't start: " + e.Message;
        }
    }
}
