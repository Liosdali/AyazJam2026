<!-- PROTOTYPE - NOT FOR PRODUCTION -->
# Tile sprites (staging)

**Hypothesis:** floors 2-5 read better with their own 16 px tile art than with the shared Kiler tiles, and every floor gets its own ground strip.

**Run:** `python gen_tiles.py` writes `out/*.png`; open `index.html` in a browser to see each floor over its backdrop (reads backdrops from `Assets/` read-only).

Format follows `Level.ArtTile()`: `wall_*.png` tiles seamlessly in 16 px cells (x % cols, row % rows); `floor_*.png` is 2 tiles tall (row 0 surface, row 1 transition).

**Status:** concluded. Applied 2026-12-05: copied to Assets/_Project/Art/Sprites/Tiles/Floors/ and assigned in SliceSetup (hub, Kiler) and TowerContent (floors 2-5).

**Findings:** each floor reads as its own place; grass and candles poke a few px above the collision line, acceptable.

## gen_pickups.py (2026-12-05)
Heal/mana orbs (9x9) and Dede's dialogue portrait (144x144, cropped from dede_sit_idle_01). Copied to Art/Sprites/Pickups and Art/Sprites/UI/Portraits.
