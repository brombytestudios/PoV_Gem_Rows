![PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/375465a09128948c20679066.png)

# PoV Gem Rows (PoV 7 temporary)

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **Temporary package for Path of Valheiman 7 (beta).** PoV 7 is not on Hexium yet, so this package lists no PoV dependency: install **Path of Valheiman 7.3.0** yourself. This package exists until PoV 7 is released.

Unofficial add-on for **Path of Valheiman 7.3.0**: replaces PoV's hex skill board with clear gem rows. PoV's own gem rules (what fits where, levels, costs) stay in charge; only the layout, the unlocking and the rules of the aura area change.

## Features

- **Eight gem rows**, each with one main socket and six support sockets. Rows 1 to 6 have their main socket open from the start.
- **Aura area:** six aura sockets and six support sockets. Auras go only there. Each additional active aura raises the Eitr reserve of all auras there by 10% (configurable).
- **Aura targets:** by default every support in the aura area works on every aura there. Left-click a support to pick its auras: a click on an aura switches it on or off for that support, a click on the support ends the choice. The choice stays with the gem and is saved per character. Coloured marks under each aura show which supports work on it. Two supports, Following Wind and Battle Hymn (PoV Gem Extensions), support only one aura; a click moves their target.
- **Unlocking per biome:** a bar above the rows shows six brand icons (one per biome; each opens a support column in all rows and an aura column) and ring cells 3 to 6 (with PoV Ring Cells); rows 7 and 8 open by clicking one of their locked sockets. Each opens a cost window: required character level and items (trophy, brand, material) with what you have, and an "Unlock" button that works once everything is there. Items are used up. With PoV's "From Nearby Chests" talent, chests in range count too. A partial payment never unlocks; anything taken is given back. PoV's chisels do not open these sockets.
- **Gem inventory** with 48 slots for loose gems (four rows of twelve); gems granted by your gear keep their own cells.
- **Hotbar sockets of PoV 7.2 and later:** drag a gem from a row onto a hotbar socket to bind it; the gem stays in its row. PoV's sockets take only skills of the main attack. A skill on another key (for example Fan of Knives on the alternative attack) needs no socket and works from its row; released over a socket it stays where it is and a message says why. A gem in the gem inventory has to go into a row first.
- **DPS display:** total DPS of all your hits, and per row for the hits that can be assigned to it.
- Works with PoV's own skill window and with the SeneaL PoV Bridge window.

## Screenshots

The gem window (taken with 2.1.1; 2.1.2 and 2.1.3 have the same layout, 2.1.3 only has a new help line): eight gem rows (the last two still locked), the aura area with coloured marks under the auras, the gem inventory in four rows of twelve and the DPS display.

![Gem window of PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/355a4061faf7d063f039f208.jpg)

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Gem_Rows_PoV_7_temporary/`.

**Install on the server and on every player, in the same version.** Unlock costs and the aura reserve come from the server (Jötunn, admin only).

**Updating to PoV 7.3.0:** install this version together with PoV 7.3.0. PoV 7.3.0 turns the gem Carrion Feast into the aura Murder. If it sat in the main socket of a row, it leaves the row on the first load and goes into the gem inventory (the bag if that is full, never the ground); the supports of the row stay. Versions before 2.0.6 switch themselves off under PoV 7.2.1, which has the same effect as `Enabled = false` (see Configuration); we did not check them under 7.3.0.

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

- Requires Path of Valheiman 7 (beta) and Jötunn. This version is made for PoV **7.3.0**. The same file also runs under PoV 7.2.1: its offline tests pass against PoV 7.3.0, 7.2.1, 7.1.2 and 7.0.2 (516, 511, 506 and 482 cases, none failed), but 2.1.3 has been started in the game only under 7.3.0. Version 2.1.2 also passes its offline tests against PoV 7.3.0; in the game we ran only 2.1.3 there. If PoV does not fit, the mod switches itself off with a warning in the log and PoV's hex board stays. Works with PoV Ring Cells 2.x (ring cells 3 to 6). PoV Gem Extensions is optional; its auras go into the aura area. Under PoV 7.3.0 use PoV Gem Extensions 2.3.5 or newer.
- Version 2.1.3 is in regular play on our server since 2026-12-07 (PoV 7.3.0). Before that it was checked on 2026-12-07 under PoV 7.3.0: it loads on a local dedicated test server. A scripted test client in a local world (SeneaL PoV Bridge window) passed 68 of 70 checks: all checks for the hotbar sockets (messages, the gem stays, no gem lost, none on the ground) and all checks for Carrion Feast (read as Murder, leaves its row on load, lies in the gem inventory, nothing on the ground; done with a staged gem, the message on screen was not checked). The two failed checks belong to PoV's first gem lesson (see Known issues). The server operator also went through a list by hand in a test client on the test server, with these two points for this mod: drag Fan of Knives onto a hotbar socket, right-click a bound socket. No problems were reported. Not part of these runs: PoV's own skill window, buying an unlock, a second player, gamepad, a real character that carries Carrion Feast, a full first gem lesson.
- Versions 2.1.1 and 2.1.2 were checked with automated runs under PoV 7.2.1 (2.1.1: window layout, hotbar sockets and aura targets, 100 of 100 checks; 2.1.2: one-aura rule, 41 of 42 checks, Battle Hymn could not be placed for lack of Eitr, so its rule is covered by the offline tests only). 2.1.2 was in regular play on our server on 2026-12-07 under PoV 7.2.1, until the change to PoV 7.3.0.
- Version 2.0.4 went into regular play on our server under PoV 7.0.2 on 2026-12-05. The move of old boards, unlocking with chests and the window were checked in our playtests of 2.0.x.

## Known issues

- **PoV's first gem lesson (new characters, PoV 7.3.0):** before the first unlock this version keeps aura socket 1 and its support socket open for the two gems of the lesson and for nothing else. That rule passes the offline tests; a full lesson was never seen in the game. In our mod pack the lesson ends before its first step shows (seen in the automated run). Read from the code, not seen in the game, there are two causes outside this mod: PoV Gem Extensions ("One Uncut Gem") turns the two uncut lesson gems into its own Uncut Gems, and PoV Pockets can put them into a worn pocket; PoV then does not find them in the bag. Read from the code, the two gems stay with the character; only the guided steps are missing. After such an early end the two sockets stay drawn as open until the next load, but they take no gem (seen in the automated run).
- **Releasing a gem next to a hotbar socket:** a gem released outside the gem window, for example on a bag cell beside a socket, still leaves its row and goes to your bag as an item without a message. That is PoV's own way of taking a gem out. This version only protects the release on the socket itself.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Source in this repository

- `src-2.1.3`, `test-2.1.3`: the current line (2.1.3) that this page describes, built for Path of Valheiman 7.3.0. Build it with `Build-PoVGemRows-2.1.3.ps1`.
- `src`, `test`: the earlier line (2.0.4) for Path of Valheiman 7.0.2.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Rows_PoV_7_temporary

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
