# The Dungeon entry gate

This is the menu-to-Game transition artwork submitted for review on December 6, 2026. The main menu uses vertical page slides for its other destinations.

## Art sources

The gate combines the game's current quiet and violet Dungeon wall tiles, support blocks and torch fixture with a newly drawn arch, keystone and rose-lit sconces. The editable masonry, arch and sconces are separate layers in `Gate.aseprite`. The live title, tips and loading label use Thaleah.

PixelLab Pro Flash produced the master crystal in one generation job costing five generations. The actual style reference was a 24 × 16 center crop from the 184 × 16 menu divider supplied with the pack. Job `e0b842df-653d-4f25-81f0-38ef70484891` produced gallery image `14ad8bc4-93af-5836-b1fc-6be1a180615a`. The original 80 × 96 image is `Crystal-PixelLab.png`. The native pass widens its faceted silhouette and separates its existing pixels along two seams. All four shards retain one common 52 × 78 origin. Their rest positions reconstruct the intact drawing. The separate white core appears as the shards separate.

`Crystal.aseprite` holds the four editable shards. `CrystalLoop.aseprite` has 30 editable exposures of 45 ms each. `build.py` reconstructs the layered documents and native PNGs from these sources at repository root. Unity loads the two 512 × 512 halves and individual sprites from `Resources/UI/DungeonEntry` using Point filtering. The halves meet on the horizontal centerline. The 512 × 1024 canvas allows quiet stone to extend beyond the reference phone crop.

## Playback

The crystal separates by up to 15 native pixels horizontally and 12 vertically during a 1.35-second loop. A new tip can appear after six seconds. The loader can exit from any phase. On readiness the crystal finishes separating over 180 ms, then the gate opens over 430 ms. The location title fades in over 130 ms, holds for 480 ms, and fades over 200 ms before the first spawn. Reduced Motion crossfades the wall in place. Menu pages travel in 280 ms, and Reduced Motion opens them immediately.

The review recordings use the real Game and MainMenu scenes with a disposable local account. Durations reflect the Unity Editor session and depend on the device and which assets are already loaded.
