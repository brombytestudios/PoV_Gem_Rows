# PoV Gem Rows

Client plugin that replaces the hex board of Path of Valheiman 7 (Equipment, Skills) with gem rows, a gem inventory and a measured DPS display.

## Features

- 10 gem rows, 3 open from the start, each further row unlocked with one Awakening Chisel.
- Each row has 1 main socket and 5 support sockets. PoV's gem rules (`GemBoard.Resolve`) stay unchanged; "neighbour" now means "same row".
- No capacity limit; the limits are the open rows and Eitr reservation.
- A gem inventory with 24 slots for gems that are not in use. Gems in it do not take effect and gain no XP.
- DPS measured over the last fights, shown to the right of each row. A fight ends after a configurable number of seconds without a hit.
- Old hex boards are converted on the first start. Gems go to the gem inventory first and are not dropped on the ground.
- Works with PoV Gem Extensions 2.x and keeps gem levels.

## Requirements

- Valheim with BepInEx.
- Path of Valheiman 7.0.1 or later (hard dependency).

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.

## Installation

Put the DLL into `BepInEx/plugins/PoV_Gem_Rows/`.

Client only: the board is part of the character profile.

Warning: if you set `Enabled` to false after rows were used, PoV cannot read the rebuilt board and discards the gems in the rows at the next save. A backup of the board is kept until the plugin is enabled again.

## Configuration

`BepInEx/config/senfdeckel.povgemrows.cfg` (descriptions in the file are in German):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| General | Enabled | true | Gem rows instead of the hex board |
| General | ShowDps | true | Show the DPS of recent fights next to each row |
| General | DpsFightGap | 5 | Seconds without a hit after which a fight counts as over |
| General | LogMigration | true | Write the conversion of old boards to the log in detail |

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-PoVGemRows.ps1`. The script expects a local Valheim dedicated server with BepInEx and PoV next to the Tools folder; adjust the paths to build elsewhere. Tests are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.
