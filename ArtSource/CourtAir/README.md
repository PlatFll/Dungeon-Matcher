# Drowned Court AIR

One panel appears during flooding. The cyan pips empty from right to left. The last breath turns amber and gently pulses, or stays solid with Reduced Motion. AIR receipts use the existing spend and refill sequence. On a crowded portrait, status badges can use the space above the affinity gem so both AIR and the badges remain readable.

## Art sources

The live Drowned Court wave badge (`Assets/_Game/Resources/UI/ZoneEffects/drowned-court.png`) is the style reference. Its PixelLab gallery ID is `6597ae60-c7be-5785-b559-b494809b8530`. The new bubble used one 24 × 24 Pro Flash job, `8d192c4e-a2e8-4263-85f3-7cdcde9f2050`, costing five generations. [Original output](PixelLab-Bubble.png)

The original 14 × 14 inked silhouette was reduced to nine pixels with nearest-neighbor sampling. The outline was closed and the lower-right shading joined. The empty and warning states retain the same silhouette. Each editable LibreSprite file was reopened and exported to the game's point-filtered UI resources.

| Source | Native size | Opaque colors |
| --- | --- | --- |
| [Full](Full.aseprite) | 9 × 9 | 4 |
| [Empty](Empty.aseprite) | 9 × 9 | 2 |
| [Last breath](Low.aseprite) | 9 × 9 | 4 |
| [Label emblem](Emblem.aseprite) | 8 × 7 | 2 |
| [Recessed frame](Panel.aseprite) | 64 × 26 | 7 |

Each exported PNG has binary alpha, occupies its full bounding rectangle, and matches its working pixels. The frame has five-pixel slice borders. The label and receipt are live Thaleah text.

## Game view

[1080 × 1920](Game.png) · [1080 × 2400](Game-tall.png) · [Depletion, low AIR and refill](Air-sequence.gif)

The 5.75-second recording crops the player panel from 69 Game-view frames captured at 12 fps. A diagnostic setup starts at two AIR and places a bubble for the second swap. Both swaps use normal board resolution, including the spend before the refill.

## Verification

Unity 6000.3.19f1 passed the repository validator and all 24 targeted tests. The nine character definitions each passed at 360 × 640, 720 × 1280 and 1080 × 2400 with a simulated safe area on the tall viewport. Geometry checks cover the affinity gem, body, HP, centered AIR panel and stacked status buttons. Game-scene checks also cover zero AIR, the low-breath warning, Reduced Motion, pause, wet Continue, and HUD cleanup over 18 zone handoffs. Physical-device appearance remains for review.
