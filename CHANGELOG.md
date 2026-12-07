# Changelog

## 2.1.3 (2026-12-07)
- For Path of Valheiman 7.3.0. The same file still runs under PoV 7.2.1.
- Hotbar sockets: a gem released over a hotbar socket that does not take it stays where it is. Before, it left its row and went to your bag as an item without a message.
- A message says why. For a skill on another key than the main attack: "Fan of Knives is used with: Alternative attack. It needs no hotbar socket". The same message comes on a left-click on such a gem in a row, and its tooltip has the line "Alternative attack: needs no hotbar socket" (or Block and so on). For a gem from the gem inventory: "Only a gem in a row goes into a hotbar socket: place it in a row first".
- The help line of the window and the tooltip now say what a right-click on a gem in a row does here: it goes into the gem inventory. The right-click itself is unchanged.
- PoV 7.3.0: PoV's new gem card shows no capacity line, because the rows have no capacity.
- PoV 7.3.0, first gem lesson: before the first unlock, aura socket 1 and its support socket take the two gems of the lesson and nothing else. See "Known issues" in the README.
- All changes are on the player's side. Server and players still need the same version.

## 2.1.2 (2026-12-06)
- Aura area: the supports Following Wind and Battle Hymn (PoV Gem Extensions) support only one aura. Without a choice that is the first aura in the row that takes the support, switched-on auras first.
- While picking targets for one of them, a click on another aura moves the target; a click on the current target lets the support rest.
- Their tooltip in the aura area says "Supports only one aura."

## 2.1.1 (2026-12-06)
- Gem inventory in four rows of twelve instead of six rows of eight (still 48 slots, same order).
- The height saved goes to the sockets above (unlock bar, rows, aura area); they are larger now.

## 2.1.0 (2026-12-06)
- Aura area: pick per support which auras it works on. Left-click a support, then click auras to switch them on or off for it; a click on the support ends the choice. Without a choice a support works on every aura there, as before.
- The choice stays with the gem and is saved per character. PoV checks a new link and can refuse it (for example when the Eitr is not enough).
- Coloured marks under each aura and the rim of a support show which supports work on which auras.
- The extra Eitr reserve per additional active aura is unchanged.

## 2.0.6 (2026-12-06)
- Runs under Path of Valheiman 7.2.1. Earlier versions switch themselves off there.
- Hotbar sockets of PoV 7.2: dragging a gem from a row onto a hotbar socket binds it and the gem stays in its row. A gem in the gem inventory does not go into a socket; place it in a row first. A granted gem put on a socket goes to the first free main socket of a row.

## 2.0.5 (2026-12-05)
- Hotbar binds of PoV 7.1.1 and later in the row window: a right-click while choosing a hotbar slot cancels the choice instead of moving the gem to the gem inventory; a click into the gem inventory ends the choice.
- More log lines for hotbar binds. Nothing changes under PoV 7.0.2.

## 2.0.4 (2026-12-05)
- First release on Hexium.
- Gem rows with unlocking per biome, aura area, gem inventory (48), cost window with an "Unlock" button, DPS display.
- Unlocking needs the full payment; anything taken is given back otherwise. Items in chests count with PoV's "From Nearby Chests" talent.
