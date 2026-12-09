# The Dungeon entry gate

Home opens a sealed archway when the player enters the Game scene. The arch, recessed masonry, supporting piers, bowls and footings come from one front-facing PixelLab illustration. The production pass restores the cropped left sconce, extends the flagstones into the foreground and lights the surrounding stone from the two braziers and the relic. The live loading label and tip use Thaleah.

## Crystal and fire

The lock uses the score HUD’s pink crystal with its plum outline. At 360 px screen width the closed crystal occupies 16 × 24 screen pixels. All 16 poses share a 32 × 32 cell and the same display scale. The four facets travel a few pixels apart around the ivory center, reaching 22 × 28 pixels in the open hold. The gate draws the entire animation at integer scale for larger displays.

PixelLab generated separate opening and closing motions between the pinned keys. The native pass restores the HUD palette, registers the center and removes a bulging glint. LibreSprite exports the loop and three release layers. One full loop lasts 1.64 seconds. The outer flames use 125 ms exposures. Reduced Motion holds the crystal intact and the flames still.

When the Game scene signals readiness, the crystal travels from its current exposure to the open pose over 180 ms. Only then do the two groups of already open facets travel with the wall. The core light fades at the seam. The wall clears in 430 ms, followed by the location title and first formation. A slower load can play the whole cycle repeatedly. The animation adds no wait for a loop to finish.

## Editable sources

- `Masonry/00.png` is the generated architectural plate. `Gate.aseprite` contains its extended stonework and light on independent layers. `Brazier.aseprite` contains the six fire exposures.
- `CompactCrystal/` holds the new pinned keys and original PixelLab frames. `CrystalLoop.aseprite` is the timed 16-frame edit. `Crystal.aseprite` contains the two groups of facets and the center used in the reveal.
- `build.py` registers the drawings and exports the Unity atlas with LibreSprite. `CrystalMotion/` preserves the previous gate design. [Source hashes, generation settings and atlas registration](ArtManifest.json)

The 360 × 640 production Game capture contains the intact HUD crystal pixel for pixel, including its plum contour. The loading and interruption tests passed for new runs, Continue and Reduced Motion. The Unity 6000.3.19f1 repository validator passed.

[Real-time Game crop](Review/compact-crystal-game.gif) · [Full crystal loop (4× detail)](Review/crystal-cycle.gif) · [New run in Unity](Review/new-run.mp4) · [Menu navigation in Unity](Review/menu-screens.mp4)
