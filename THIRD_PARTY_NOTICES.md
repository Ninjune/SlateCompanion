# Third-party notices

Slate Companion's own code is under the [MIT license](LICENSE). It uses the libraries and data below.

## Libraries (in the app)

| Library | License | Use |
| --- | --- | --- |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | MIT | the window and every screen |
| [SkiaSharp](https://github.com/mono/SkiaSharp) and HarfBuzzSharp | MIT | drawing, image decoding and encoding |
| [Velopack](https://github.com/velopack/velopack) | MIT | the installer and updates |
| [CefGlue](https://github.com/Deon-Berlin/CefGlue) (the CefGlue.Next packages; based on OutSystems/CefGlue) | MIT, © Xilium CefGlue Authors | the Zelda Dungeon tab's browser; `src/Xilium.CefGlue.Avalonia` is its Avalonia control, adapted to Avalonia 12 (see the README there) |
| [Chromium Embedded Framework](https://bitbucket.org/chromiumembedded/cef) and [Chromium](https://www.chromium.org/) | BSD-3-Clause (CEF), Chromium's own licenses for its parts | the browser engine shipped next to the program (`libcef`, `.pak` files, `locales`); CEF's license is shipped as `CEF-LICENSE.txt`; Chromium's: [chromium.googlesource.com/chromium/src/+/main/LICENSE](https://chromium.googlesource.com/chromium/src/+/main/LICENSE) |
| [ZstdSharp](https://github.com/oleg-st/ZstdSharp) | MIT | reading Tears of the Kingdom's compressed game files |
| .NET runtime | MIT | everything |

## Data (shipped in `src/SlateCompanion/Data`)

Only facts are taken: names, coordinates, flag names and numbers. All guide and quest notes were written for Slate Companion. Each data folder's `SOURCES` file lists exactly what came from where.

| Source | License | Taken |
| --- | --- | --- |
| [zeldamods/objmap](https://github.com/zeldamods/objmap) and radar.zeldamods.org | GPL-3.0 (code; only facts are used) | positions of shrines, towers, Korok seeds and places; Korok puzzle types |
| [marcrobledo/savegame-editors](https://github.com/marcrobledo/savegame-editors) | MIT | save flag names and types, used to cross-check |
| [lud99/botw-unexplored](https://github.com/lud99/botw-unexplored) | no license file | Korok flag names, cross-check only |
| [Pistonite/botw-recipe](https://github.com/Pistonite/botw-recipe) | MIT (its cook package BSD-2-Clause) | ingredient values, the recipe table and cooking constants |
| [savage13/cooking.rs](https://github.com/savage13/cooking.rs) | BSD-2-Clause | Monster Extract values and 617 recorded in-game results for testing |
| [gadhagod/Hyrule-Compendium-API](https://github.com/gadhagod/Hyrule-Compendium-API) | MIT | compendium names, categories, locations, drops and stats (no descriptions, no images) |
| zeldamods.org wiki | CC BY-SA 4.0 | save file format facts |
| [devall96/ClearSkies](https://github.com/devall96/ClearSkies) | MIT | its icon (`Assets/clearskies.png`) and preset names |
| [Revivedx/SavageWindRecomp](https://github.com/Revivedx/SavageWindRecomp) | MIT, © Revivedx and the Savage Wind Recomp contributors | `Core/SaveConvert.cs`: a port of `tools/botw_save_convert.py` |


## Game content

None is included. The in-game map, icons, item pictures, compendium photos, album photos and in-game text are built on the player's own PC from their own, legally obtained copy of the game. *The Legend of Zelda: Breath of the Wild*, *The Legend of Zelda: Tears of the Kingdom* and all of their content are © Nintendo. The Tears of the Kingdom textures are decoded by the app's own ASTC decoder (`Core/Totk/Astc.cs`), written for it.
