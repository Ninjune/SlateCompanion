## Slate Companion 1.0.0: full Tears of the Kingdom support 🎉

> [!TIP]
> ### ⬇️ Downloads: these are the only files you need
> Easiest: **[devall96.github.io/SlateCompanion](https://devall96.github.io/SlateCompanion/)** picks the right one for your PC.
>
> - **Windows:** [**SlateCompanion-win-Setup.exe**](https://github.com/devall96/SlateCompanion/releases/download/v1.0.0/SlateCompanion-win-Setup.exe) (installer, no admin needed)
> - **Linux:** [**SlateCompanion.AppImage**](https://github.com/devall96/SlateCompanion/releases/download/v1.0.0/SlateCompanion.AppImage) (make it executable, then run it)
>
> Already on 0.6.x or older? Slate Companion offers this update when it opens.
>
> Everything else under *Assets* (`.nupkg`, `.json`, `RELEASES`) is read by the built-in updater: you can ignore it.

**Tears of the Kingdom is fully supported, alongside Breath of the Wild.** Slate Companion now works with the **TOTK PC recomp** as well as Savage Wind: a switch at the top of the window moves between the two games, and each has its own look, map, checklists, cooking pot, Play screen, saves and settings. **Live Link for TOTK is coming soon.**

### ⚔️ Tears of the Kingdom
- **First start asks which games you play**: one or both. Slate Companion finds the TOTK PC recomp by itself (also when it was installed with Recomp Launcher or Quiver Launcher), or you choose its folder. Add the other game later in **Settings → Games**.
- **Its own look**: a Purah Pad of mossy stone, Zonai teal and gold. Breath of the Wild keeps its Sheikah Slate look.
- **Built from your own game files** in about a minute: the **map in three layers (Sky, Surface, Depths)**, icons, compendium pictures and the in-game text.
- **Ticked from your save** as you play: 152 shrines, 120 lightroots, 15 Skyview towers, 1000 Korok seeds, caves, wells, quests (with the step you're on) and the Hyrule Compendium.
- **Cooking pot**, the same as Breath of the Wild's: the game's own pot, drawn from your game files. Drag ingredients in (or click them) and see the dish, hearts, effect, time, price and critical-cook chance, from the cooking values in your own game files. Plus **Recipes** and **Ingredients**.
- **Armor & upgrades**, **Compendium**, **Tips**, search (Ctrl+K) and the Zelda Dungeon TOTK guide.
- **Play**, the same as Savage Wind's: a big Play button, **your copies of TOTK** (pick which one Play starts, rename, open its folder or log, remove from the list, add one), and **Clear Skies** with its look, mod manager, GameBanana and one-button update.
- **Save files**: slot pictures and places, back up, restore, **import** (a .zip or a progress.sav), **export** to .zip, **copy** a slot to another and **delete** (backed up first). Nothing is written while the game runs.

### 📍 Live Link for TOTK: coming soon
Link's live position on the map needs a small, read-only companion connection in the game, like the one Savage Wind has. We're writing it for the TOTK PC recomp now. Until it's in, the TOTK map shows the spot of your last save.

### ☀️ Clear Skies 0.3: full HDR, and TOTK
[**Clear Skies**](https://devall96.github.io/ClearSkies/) (Cemu's Clarity look as a Vulkan layer) has a big update, and Slate Companion's Play screens offer it with one button:
- **Full HDR with every preset**: Clarity now replaces each game's HDR tone mapping with a real HDR version. The midtones keep the preset's look, highlights go past white the way the game's own HDR takes them (sunlit walls, sky, fire, lamps), and intense light keeps its detail and colour instead of clipping.
- **Tears of the Kingdom**: all 20 presets work in the TOTK PC recomp, in SDR and HDR. Its launcher has a Savage Wind / TOTK switch, and Slate Companion's TOTK Play screen starts TOTK through it.
- **A brightness setting** for presets that darken shade, night and caves more than the game does.
- **[Clear Skies Lab](https://devall96.github.io/ClearSkies/lab/)**: every preset in Savage Wind and TOTK next to each game's own look, captured in SDR and HDR at four places. Wipe between any two and see exactly what HDR adds.

### 🎒 Inventory removed
- The **Inventory** screen is gone from both games, with what lived on it: Link in 3D, Change equipment and loadouts. Your saved loadouts stay in the app's data folder but aren't used.

### 🍲 Dragging
- Dragging an ingredient into the pot no longer shows a "not allowed" sign: the item's picture follows the pointer and the pot lights up.

### 🌐 Zelda Dungeon tab, built in everywhere
- Pages now show in **Chromium that ships inside Slate Companion**, the same on Windows and Linux: no Edge WebView2 or WebKitGTK to install.
- The app's search and other overlays now draw over the page.
- Each game's tab opens on Zelda Dungeon's walkthrough for that game. **Back** and **Forward** (and the mouse's side buttons) skip the addresses the site's "are you human" check leaves in the history.
- The download is bigger for it (the Linux AppImage is about 195 MB).

### ⚠️ Not there for TOTK (yet)
- **Live Link** (coming soon, see above): the map shows your last save spot.
- Save conversion is Breath of the Wild only.
- The TOTK cooking pot uses Breath of the Wild's cooking steps on TOTK's own values; its results haven't been checked against meals cooked in the game yet.
- Play time only for saves in the install's own profile folder. Bubbul gems and schematics aren't tracked; about 19 quests can't be read from the save.

> [!NOTE]
> Tested on Linux (KDE Plasma 6) with the TOTK PC recomp and Savage Wind and real saves: every screen of both games, the save reader against a full save (40 checks), the cooking rules (24 checks), and both Play screens worked through their own buttons (21 checks each). **Windows hasn't been tried with TOTK yet**: GitHub's Windows machine builds it, runs the self-test and draws both looks. If you try it, please [tell us how it went](https://github.com/devall96/SlateCompanion/issues). Written by Claude through Claude Code and directed by devall96.
