# The Dungeon entry gate

The menu-to-game loading screen uses the original violet masonry courses across the whole screen. A pink crystal sits at the center seam. A white Thaleah tip sits inside the bottom safe area and rotates during longer loads.

## Crystal

At 360 px wide, the loading crystal occupies 48 × 72 screen pixels when whole and 62 × 82 when open. The closed pose uses the 3× score crystal’s native facets, ivory center and plum contour. Each of the 16 loop poses uses a 96 × 96 cell. The loop runs for 1.64 seconds. Reduced Motion holds the intact drawing on the wall.

Zone travel picks up the charged artwork at its exact HUD position and size. In flight it opens into the same full-sized drawing used on the wall. The first burst frame exactly matches that open pose. Four pink fragments and smaller chips scatter from an ivory flash while the smoke expands, and the last splinters fade beneath the cover. The burst uses nine 144 × 144 cels during the existing 400 ms cover phase. Resuming a saved trip under cover skips the departure burst.

When the Game scene signals readiness, the crystal travels from its current exposure to the open pose over 180 ms. Only then do the two groups of already open facets travel with the wall. The core light fades at the seam. The wall clears in 430 ms, followed by the location title and first formation. A slower load can play the whole cycle repeatedly. The animation adds no wait for a loop to finish.

## Editable sources

- `Gate.aseprite` contains the bare masonry. The top and bottom wall textures export from this single continuous image. `Masonry/00.png` and `Brazier.aseprite` document the earlier decorated design.
- `LargeCrystal/` holds the registered keys and PixelLab opening and burst outputs. `CrystalLoop.aseprite` holds the timed loop, `Crystal.aseprite` the separated gate leaves and core, and `CrystalBurst.aseprite` the fragments and impact flash.
- `build.py` registers the drawings and exports the Unity atlas with LibreSprite. `CrystalMotion/` preserves the previous gate design. [Source hashes, generation settings and atlas registration](ArtManifest.json)

The Unity Game recording at 360 × 640 shows the 48 × 72 closed crystal pixel for pixel. In the 720 × 1280 run, 41 accepted swaps and three card selections earned departure from the Dungeon to Frostwake Peaks. The captured travel ends with score 8,170 and local Resonance reset to zero.

[Loading in Unity](Review/loading-game.gif) · [Zone-travel burst in Unity](Review/zone-burst.gif) · [Full new-run recording](Review/new-run.mp4) · [Zone departure recording](Review/zone-departure.mp4)
