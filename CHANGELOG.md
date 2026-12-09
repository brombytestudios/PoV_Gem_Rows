# Changelog

## 2.2.1 (2026-12-09)
- For Path of Valheiman 7.5.1 only. First version of this main package; it replaces "PoV Gem Rows (PoV 7 temporary)" (same plugin, remove the old package first, never install both).
- Skill buttons in their own line: the three buttons (Attack, Alternative attack, Right mouse button) sit centred in their own line between the aura area and the gem inventory. The heading "GEM INVENTORY" stands alone again; nothing runs into each other.
- The whole window ends above the tab bar of the SeneaL PoV Bridge (Appearance / Skill gem / Skills / Stats / CLOSE), with all rows of the gem inventory and "Total DPS". In 2.2.0 the tab bar covered rows 3 and 4 of the gem inventory. On small screens (for example 1920 × 1080 with a large interface scale) rows and slots get smaller instead of being cut off.
- Eitr in the aura area: "Active · N eitr" counts only auras that work (not switched off, not paused for lack of Eitr), the same number as PoV's "Reserved eitr". Before, switched-off auras were counted too. The heading also shows how many auras are on, for example "AURAS 6 / 6 open · 5 on · reserve +40 %".
- Nothing else changes; the Eitr reserve itself is unchanged. Server and players still need the same version.

## 2.2.0 (2026-12-09)
- For Path of Valheiman 7.5.1. Version 2.1.3 does not fit PoV 7.5.1. Not released on Hexium; 2.2.1 followed the same day.
- Skill buttons: PoV 7.5.1 replaces the hotbar sockets with three skill buttons (Attack, Alternative attack, Right mouse button). In the gem window they sit at the right of the line above the gem inventory. A skill works only when it is on a button. Bind it by clicking the button (list) or by dragging a gem from a row onto the button.
- Clicks as in PoV: right-click switches auras on or off, switches meta gems on or off and changes effect inputs. Any other gem goes into the gem inventory on a right-click. Ctrl+click moves any gem into the gem inventory. Left-click takes a gem on the cursor.
- Gems in the gem inventory do not work and do not go on a button; a message says "Only a gem in a row works on a skill button: place it in a row first". A bound gem that goes into the gem inventory keeps its button and works again once it is back in a row.
- First gem lesson (Mighty Blow and Knockback): before Eikthyr, the first support socket of the row with the lesson skill takes only the lesson's Knockback. Until the uncut skill gem is cut, the first support sockets look open but take nothing.
- The help line and the tooltips describe the new clicks; the hint "needs no hotbar socket" is gone.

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
