![PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/375465a09128948c20679066.png)

# PoV Gem Rows

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **For Path of Valheiman 7 (7.5.1).** PoV 7 is not on Hexium yet, so this package lists no PoV dependency: install **Path of Valheiman 7.5.1** yourself.
>
> **Replaces "PoV Gem Rows (PoV 7 temporary)"** (`PoV_Gem_Rows_PoV_7_temporary`, no longer listed). It is the same plugin (same ID `senfdeckel.povgemrows`, same config file, same character data), so your settings and your rows carry over. Remove the old package first; never install both.

Unofficial add-on for **Path of Valheiman 7.5.1**: replaces PoV's hex skill board with clear gem rows. PoV's own gem rules (what fits where, levels, costs) stay in charge; only the layout, the unlocking and the rules of the aura area change.

## Features

- **Eight gem rows**, each with one main socket and six support sockets. Rows 1 to 6 have their main socket open from the start.
- **Aura area:** six aura sockets and six support sockets. Auras go only there. Each additional active aura raises the Eitr reserve of all auras there by 10% (configurable). The heading shows how many auras are on; "Active · N eitr" counts only the auras that work, the same number as PoV's "Reserved eitr".
- **Aura targets:** by default every support in the aura area works on every aura there. Left-click a support to pick its auras: a click on an aura switches it on or off for that support, a click on the support ends the choice. The choice stays with the gem and is saved per character. Coloured marks under each aura show which supports work on it. Two supports, Following Wind and Battle Hymn (PoV Gem Extensions), support only one aura; a click moves their target.
- **Clicks as in PoV 7.5.1:** right-click switches auras, meta gems and effect inputs on or off; any other gem goes from its row into the gem inventory. Ctrl+click moves any gem into the gem inventory (into the bag if it is full). Left-click takes a gem on the cursor. **Newly placed auras start switched off:** right-click them to switch them on.
- **Unlocking per biome:** a bar above the rows shows six brand icons (one per biome; each opens a support column in all rows and an aura column) and ring cells 3 to 6 (with PoV Ring Cells); rows 7 and 8 open by clicking one of their locked sockets. Each opens a cost window: required character level and items (trophy, brand, material) with what you have, and an "Unlock" button that works once everything is there. Items are used up. With PoV's "From Nearby Chests" talent, chests in range count too. A partial payment never unlocks; anything taken is given back. PoV's chisels do not open these sockets (PoV 7.5 removes chisels altogether).
- **Gem inventory** with 48 slots for loose gems (four rows of twelve); gems granted by your gear keep their own cells.
- **Skill buttons of PoV 7.5.1:** PoV's three skill buttons (Attack, Alternative attack, Right mouse button) sit centred in their own line between the aura area and the gem inventory. A skill works only when it is on a button. Click a button and pick from the list, or drag a gem from a row onto it; the gem stays in its row. A gem in the gem inventory does not work and does not go on a button (a message says so). A bound gem that goes into the gem inventory keeps its button and works again once it is back in a row.
- **DPS display:** total DPS of all your hits, and per row for the hits that can be assigned to it.
- Works with PoV's own skill window and with the SeneaL PoV Bridge window. There the whole gem window stays above the Bridge's tab bar; on small screens (for example 1920 × 1080 with a large interface scale) rows and slots get smaller instead of being cut off.

## Screenshots

The gem window (taken with 2.1.1; 2.1.2 and 2.1.3 have the same layout, 2.1.3 only has a new help line): eight gem rows (the last two still locked), the aura area with coloured marks under the auras, the gem inventory in four rows of twelve and the DPS display.

![Gem window of PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/355a4061faf7d063f039f208.jpg)

*This picture shows version 2.1.1, before PoV 7.5.1. Version 2.2.1 looks different: the three skill buttons have their own line between the aura area and the gem inventory, and the aura heading shows how many auras are on. There is no picture of 2.2.1 yet.*

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Gem_Rows/`.

**Install on the server and on every player, in the same version.** Unlock costs and the aura reserve come from the server (Jötunn, admin only).

**Updating to PoV 7.5.1:** install this version together with PoV 7.5.1. Your rows, the gem inventory, your unlocks and your aura targets stay; the saved data has the same format as in 2.1.3. PoV 7.5.1 clears all hotbar binds on the first login: put your skills on the three skill buttons again; a skill without a button does nothing. Gem Rows 2.1.3 and older do not fit PoV 7.5.1 (see Compatibility).

**One-time move, no way back:** on the first load, every gem of your old board goes into the gem inventory (more go into extra rows), granted gems into their own cells, and the chisels of old rows come back to you (bag, backpack, otherwise PoV's delivery queue; never the ground). Going back to PoV's hex board or an older version is not supported. **Back up your characters before installing.**

## Configuration

`BepInEx/config/senfdeckel.povgemrows.cfg` (some descriptions in the file are still in German):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| General | Enabled | true | Gem rows instead of the hex board. **Never switch it off after the move:** PoV can no longer read the board and drops the gems in the rows on the next save |
| General | ShowDps | true | Show the DPS display (local) |
| 2 - Unlocks | `<Step> level`, `<Step> cost` | per step | Character level and items (`Prefab:Amount`, comma separated) for `Col1` to `Col6`, `Rows78` and `Ring3` to `Ring6` (server) |
| 3 - Auras | Reserve per extra aura (%) | 10 | Extra Eitr reserve per additional active aura (server) |

## Compatibility

- Requires Path of Valheiman 7 and Jötunn. This version is made for PoV **7.5.1** only. **Never use Gem Rows below 2.2.1 with PoV 7.5.1:** 2.1.3 loads there, but (read from the code) auras, meta gems and effect inputs cannot be switched in the gem window, and PoV's skill buttons cover the unlock bar; in 2.2.0 the tab bar of the SeneaL PoV Bridge covered part of the gem inventory. The offline tests of 2.2.1 pass against PoV 7.5.1 (569 cases, none failed); against PoV 7.5.0 three cases fail, as expected. Older PoV versions were not checked with 2.2.x. If PoV does not fit, the mod switches itself off with a warning in the log and PoV's hex board stays. Works with PoV Ring Cells 2.0.2 (ring cells 3 to 6). PoV Gem Extensions is optional; its auras go into the aura area. Under PoV 7.5.1 use PoV Gem Extensions 2.4.5 or newer.
- Version 2.2.1 is in regular play on our server since 2026-12-09 (our Version 3.0.0, PoV 7.5.1). Before that, on 2026-12-09, a run of the dedicated test server without players with 2.2.1: it loads with 60 patches in server mode, the log check found no errors. **2.2.1 has not been seen on screen:** its changes (window layout and Eitr count) are checked only offline.
- The free test of the same day ran with 2.2.0, which has the same rules and the same save format as 2.2.1: one player for about 17 minutes on the test server, the client loaded 101 plugins, none failed, and the log has no error lines of our mods. In that test the window layout fault of 2.2.0 showed up; 2.2.1 fixes it. A comparison of the character before and after the test (offline) found no gem, item, level or XP lost; the gem inventory was byte for byte the same. The server run without players before it loaded 77 plugins, none failed. Not part of these runs: the automated in-game check of the new clicks and buttons, buying an unlock, a second player, gamepad, a full first gem lesson.
- Earlier versions were in regular play on our server from 2026-12-05 until 2026-12-09: 2.0.4 under PoV 7.0.2, 2.1.2 under PoV 7.2.1 and 2.1.3 under PoV 7.3.0.

## Known issues

- **PoV's first gem lesson (new characters, PoV 7.5.1):** PoV 7.5.1 gives the first gems at character level 5, starting with Mighty Blow and Knockback. Before Eikthyr, the first support socket of the row with the lesson skill takes only the lesson's Knockback. Until the uncut skill gem is cut, the first support sockets look open but take nothing. That rule passes the offline tests; a full lesson was never seen in the game.
- **PoV's skill button lesson:** this version moves PoV's skill buttons into its own line. Whether the hint of PoV's button lesson points to them there, and whether that lesson ends, was not checked.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Source in this repository

- `src-2.2.1`, `test-2.2.1`: the current line (2.2.1) that this page describes, built for Path of Valheiman 7.5.1. Build it with `Build-PoVGemRows-2.2.1.ps1`.
- `src-2.1.3`, `test-2.1.3`: the earlier line (2.1.3) for Path of Valheiman 7.3.0.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Rows

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
