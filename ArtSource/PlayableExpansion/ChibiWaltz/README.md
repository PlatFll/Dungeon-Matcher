# Chibi Clockwork Waltz

The original four-frame chibi idle is the identity reference. The menu uses the figure alone. Battle adds the stationary music box at (9, 64) in each 73 × 106 cell. The toe line is row 68.

Open `ChibiWaltz.aseprite` in LibreSprite to edit the 35 drawings. Its five tags cover the opening arabesque, overhead retiré, low révérence, reprise to arabesque and return to standing. Each group contains both endpoints and five passing drawings. The production clips control timing, holds and damage. The 300 ms ordinary transitions play three times as fast during the finale.

Export the full timeline as a sheet with seven 73 × 73 cells per row (`--sheet-type rows --sheet-width 511 --sheet bodies.png`). From the parent directory, run `build_motion.py`, `export_sheets.py` and `Performance/bake.py` with Pillow. Existing Unity sprite slices and clip bindings apply to the new drawings.

| PixelLab source | Job |
| --- | --- |
| Arabesque, using the original idle and held pose | `3aaef7fd-6051-42ae-a3c8-42a3235bb92e` |
| Overhead retiré | `9101f815-07f8-4ab8-b6de-0ea0de87e958` |
| Low révérence | `8f883b85-6d5c-405d-b667-b8991f9740e8` |
| Opening with raised near arm | `dd9aa639-f682-42cf-8de4-ec7b8cdd0303` |
| Arabesque to retiré | `6a05dd32-77d6-41ea-b91e-cf6d1b36e7f6` |
| Retiré to révérence | `c37d5800-13d9-4b99-aa77-396228dc08ca` |
| Reprise | `4768f8e9-9cd9-43c2-96e5-bdcd067c75f2` |
| Return to standing | `62478f81-9926-48eb-97d6-6ee8728e9287` |

The initial arabesque study held the near arm low. Its three transition studies were superseded after the arm was raised to follow the existing choreography. LibreSprite cleanup removed stray accents from the reprise, restored the blank porcelain face during recovery and hardened the alpha edges.

The standing idle supplies the head size, torso width and exposed leg length for the whole dance. Each cel is registered to the same lid. Raising an arm or bending into a bow changes the silhouette while keeping the Doll’s proportions consistent.

[Watch the idle beside the dance](Game-preview.gif). The left panel holds the idle for comparison. The right follows three accepted notes and the finale in Unity’s Game scene at the same magnification and at game speed.
