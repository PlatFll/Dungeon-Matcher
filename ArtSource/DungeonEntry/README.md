# The Dungeon entry gate

The menu-to-game loading screen uses the original violet masonry courses across the whole screen. A small pink crystal sits at the center seam. A white Thaleah tip sits inside the bottom safe area and rotates during longer loads.

## Crystal

The lock uses the score HUD’s pink crystal with its plum outline. At 360 px screen width the closed crystal occupies 16 × 24 screen pixels. All 16 poses share a 32 × 32 cell and the same display scale. The four facets travel a few pixels apart around the ivory center, reaching 22 × 28 pixels in the open hold. The gate draws the entire animation at integer scale for larger displays.

PixelLab generated separate opening and closing motions between the pinned keys. The native pass restores the HUD palette, registers the center and removes a bulging glint. LibreSprite exports the loop and three release layers. One full loop lasts 1.64 seconds. Reduced Motion holds the crystal intact and fades the wall.

When the Game scene signals readiness, the crystal travels from its current exposure to the open pose over 180 ms. Only then do the two groups of already open facets travel with the wall. The core light fades at the seam. The wall clears in 430 ms, followed by the location title and first formation. A slower load can play the whole cycle repeatedly. The animation adds no wait for a loop to finish.

## Editable sources

- `Gate.aseprite` contains the bare masonry. The top and bottom wall textures export from this single continuous image. `Masonry/00.png` and `Brazier.aseprite` document the earlier decorated design.
- `CompactCrystal/` holds the new pinned keys and original PixelLab frames. `CrystalLoop.aseprite` is the timed 16-frame edit. `Crystal.aseprite` contains the two groups of facets and the center used in the reveal.
- `build.py` registers the drawings and exports the Unity atlas with LibreSprite. `CrystalMotion/` preserves the previous gate design. [Source hashes, generation settings and atlas registration](ArtManifest.json)

In the 360 × 640 Game capture, 35 fully covered frames matched the exported wall everywhere outside the tip and crystal. The intact crystal matched the HUD sprite pixel for pixel, including its plum contour. The loading and interruption tests passed for new runs, Continue and Reduced Motion. The Unity 6000.3.19f1 repository validator passed.

[Loading screen in the Game scene](Review/compact-crystal-game.gif) · [Full crystal loop (4× detail)](Review/crystal-cycle.gif) · [New run in Unity](Review/new-run.mp4) · [Menu navigation in Unity](Review/menu-screens.mp4)
