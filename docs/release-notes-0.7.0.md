## Slate Companion 0.7.0 (draft)

**Tears of the Kingdom joins Breath of the Wild.** A switch at the top of the window moves between the two games; each has its own look, map, checklists, saves and settings.

### 🎮 Two games, one app
- **First start asks which games you play**: one or both, each with the game files it needs. Add the other later in **Settings → Games**.
- **The game switch** at the top is remembered. Breath of the Wild keeps its Sheikah Slate look; Tears of the Kingdom gets a Purah Pad look of mossy stone, Zonai teal and gold.

### 🗺️ Tears of the Kingdom
- Built from the romfs of your own TOTK PC install in about a minute: the **map in three layers (Sky, Surface, Depths)**, icons, compendium pictures and in-game text.
- **Ticked from your save**: 152 shrines, 120 lightroots, 15 Skyview towers, 1000 Korok seeds, caves, wells, quests (with the step you're on) and the Hyrule Compendium.
- **Inventory**, **Armor & upgrades**, **Cooking** recipes, **Compendium**, **Tips**, search and the Zelda Dungeon TOTK guide.
- **Play** (with Clear Skies if you use it) and **Save files**: slot pictures and places, back up and restore.

### 🌐 Zelda Dungeon tab, built in everywhere
- Pages now show in **Chromium that ships inside Slate Companion**, the same on Windows and Linux: no Edge WebView2 or WebKitGTK to install, and the tab can't come up blank on a system that lacks them.
- The app's search and other overlays now draw over the page.
- Each game's tab opens on Zelda Dungeon's walkthrough for that game. **Back** and **Forward** (and the mouse's side buttons) skip the addresses the site's "are you human" check leaves in the history.
- The first visit may show the site's "Verify you are human" box: tick it once and it's remembered.
- The download is bigger for it (the Linux AppImage is about 195 MB).

### ⚠️ Not there for TOTK
- No live Link position (the TOTK PC port has no companion socket): the map shows your last save spot.
- Changing equipment, Link in 3D, the cooking simulator and save conversion are Breath of the Wild only.
- Play time only for saves in the install's own profile folder. Bubbul gems and schematics aren't tracked; about 19 quests can't be read from the save.
