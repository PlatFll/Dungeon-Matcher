# Chibi Clockwork Waltz

The original four-frame chibi idle sets the Doll’s proportions. The old battle drawings from `ce1ad2f8` supply the poses. She reaches forward in arabesque with her back leg extended, rounds her arms overhead in retiré, then crosses her feet and bows in révérence.

Open `ChibiWaltz.aseprite` in LibreSprite. Its five tags cover the opening, the two changes between holds, the reprise to arabesque and the recovery to standing. Each transition has seven drawings. The ordinary transition takes 300 ms. During the finale the same drawings play in 100 ms and each arrival deals one formation hit.

The 35 approved 80 × 80 review cels were cropped at (4, 4) to the production 73 × 73 grid. The crop keeps every occupied pixel, including the fingers above the bun. In battle the supporting slipper reaches row 69. The box stays at (9, 64) in its 73 × 106 cell. The character menu uses the original box-free idle.

Export seven cells per row with `--sheet-type rows --sheet-width 511 --sheet bodies.png`. From the parent directory, run `build_motion.py`, `export_sheets.py` and `Performance/bake.py` with Pillow. The production clips use the existing Unity slices and sprite IDs.

| PixelLab source | Job |
| --- | --- |
| Three poses from the original silhouettes and approved chibi idle | `28855097-9790-4a38-8614-a1e9519ad645` |
| Idle to arabesque | `aed57d26-0084-424f-9b5f-1683f7f7b917` |
| Arabesque to retiré | `79b6fe2f-a273-4775-beb2-96c9e886d194` |
| Retiré to révérence | `c50837c3-858b-4b7c-8ca4-246b646df9b4` |
| Reprise to arabesque | `86d215e9-03e7-452c-b595-78739a405308` |
| Return to standing | `590ce14e-2b0a-439b-9fa0-1af22337a76f` |

[Watch the three holds and finale in the Unity Game scene](Game-preview.gif).
