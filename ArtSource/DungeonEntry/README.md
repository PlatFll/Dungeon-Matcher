# The Dungeon entry gate

Home opens a sealed archway when the player enters the Game scene. The arch, recessed masonry, supporting piers, bowls and footings come from one front-facing PixelLab illustration. The production pass restores the cropped left sconce, extends the flagstones into the foreground and lights the surrounding stone from the two braziers and the relic. The live loading label and tip use Thaleah.

## Crystal and fire

PixelLab animated the fracture and return as separate eight-frame generations using the intact crystal and the open four-facet pose as pinned endpoints. Both clips use the same two keys in the final film. The intervening drawings expose and turn the internal facets, then fold them back around the core. A single rose-to-amethyst color treatment carries across both directions.

The production film contains 16 distinct 128 × 128 drawings and runs for 1.64 seconds. The outer columns each carry a six-frame flame with a 125 ms exposure. The two fires play two frames apart. Reduced Motion holds the crystal intact and the flames still.

When the Game scene signals readiness, the crystal travels from its current exposure to the open pose over 180 ms. Only then do the two groups of already open facets travel with the wall. The core light fades at the seam. The wall clears in 430 ms, followed by the location title and first formation. A slower load can play the whole cycle repeatedly. The animation adds no wait for a loop to finish.

## Editable sources

- `Masonry/00.png` is the generated architectural plate. `Gate.aseprite` contains its extended stonework and light on independent layers. `Brazier.aseprite` contains the six fire exposures.
- `Crystal-PixelLab.png` is the original rose master. `CrystalMotion/` holds the pinned keys and both complete PixelLab outputs. `CrystalLoop.aseprite` contains the graded playback drawings with their exposure times. `Crystal.aseprite` contains the upper facets, lower facets and center light from the open pose for the gate reveal.
- `build.py` rebuilds the native documents and runtime PNGs using Pillow. The crystal and flames use point-filtered flipbooks. [Source hashes, jobs, seeds and atlas registration](ArtManifest.json)
- The mockups guide the composition and split silhouette. The current Dungeon violet wall supplied the PixelLab architectural material reference. The original crystal used a native crop of the current menu divider for its style reference. The new fracture and return use the crystal itself for identity.

[Full crystal loop](Review/crystal-cycle.gif) · [New run in Unity](Review/new-run.mp4) · [Menu navigation in Unity](Review/menu-screens.mp4)
