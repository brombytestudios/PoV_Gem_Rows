![PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/375465a09128948c20679066.png)

# PoV Gem Rows (PoV 7 temporary)

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **Temporary package for Path of Valheiman 7 (beta).** PoV 7 is not on Hexium yet, so this package lists no PoV dependency: install **Path of Valheiman 7.0.2** yourself. This package exists until PoV 7 is released.

Unofficial add-on for **Path of Valheiman 7.0.2**: replaces PoV's hex skill board with clear gem rows. PoV's own gem rules (what fits where, levels, costs) stay in charge; only the layout and the unlocking change.

## Features

- **Eight gem rows**, each with one main socket and six support sockets. Rows 1 to 6 have their main socket open from the start.
- **Aura area:** six aura sockets and six support sockets, all next to each other. Auras go only there. Each additional active aura raises the Eitr reserve of all auras there by 10% (configurable).
- **Unlocking per biome:** a bar above the rows shows six brand icons (one per biome; each opens a support column in all rows and an aura column) and ring cells 3 to 6 (with PoV Ring Cells); rows 7 and 8 open by clicking one of their locked sockets. Each opens a cost window: required character level and items (trophy, brand, material) with what you have, and an "Unlock" button that works once everything is there. Items are used up. With PoV's "From Nearby Chests" talent, chests in range count too. A partial payment never unlocks; anything taken is given back. PoV's chisels do not open these sockets.
- **Gem inventory** with 48 slots for loose gems; gems granted by your gear keep their own cells.
- **DPS display:** total DPS of all your hits, and per row for the hits that can be assigned to it.
- Works with PoV's own skill window and with the SeneaL PoV Bridge window.

## Screenshots

The gem window: eight gem rows (the last two still locked), the aura area, the gem inventory and the DPS display.

![Gem window of PoV Gem Rows](https://cdn.hexium.gg/upload/3533/images/ab321543e429e2178ff04f0e.jpg)

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Gem_Rows_PoV_7_temporary/`.

**Install on the server and on every player.** Unlock costs and the aura reserve come from the server (Jötunn, admin only).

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

- Requires Path of Valheiman **7.0.2 (beta)** and Jötunn. Works with PoV Ring Cells 2.x (ring cells 3 to 6). PoV Gem Extensions is optional; its auras go into the aura area.
- Version 2.0.4 runs on our server since 2026-12-05. The move of old boards, unlocking with chests and the window were checked in our playtests; the cost window of 2.0.4 is only tested offline so far.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Source in this repository

- `src`, `test`: the released line for Path of Valheiman 7.0.2 that this page describes.
- `src-2.1`, `test-2.1`: the 2.1 development line for Path of Valheiman 7.2.1, not released yet. Build it with `Build-PoVGemRows-2.1.ps1`.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Gem_Rows_PoV_7_temporary

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
