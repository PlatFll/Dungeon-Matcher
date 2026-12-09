# Score HUD v2 validation

The revised crystal was tested in the production Game scene at `1e82a56e90d9fbc557383b73941f57bd95093dce`. The Unity 6000.3.19f1 repository validator passed. All six focused integration tests passed, covering five zones, six viewport layouts, visual feedback, the flooded Court, pause and Reduced Motion, handoff geometry, and a naturally earned trip. Local XML and logs are in `.utmp/SlimScore/closeup-review`.

The [side-by-side comparison](Crystal-comparison.png) uses the submitted reference, the previous native sprite and a nearest-neighbor enlargement from the [actual Game capture](Clean-crystal-game.png). All opaque pixels of the clean 60×78 sprite matched the Game image at x=801, y=109 in the 1080×2400 capture.

## Game evidence

The final crystal retains the approved dark-plum contour. At 1080×2400, every opaque pixel of the clean and charged crystals matched the native exports in the Game scene, including all 392 dark-plum pixels in each 3× sprite. A pre-merge check caught a charging sparkle drawn between physical pixels on its first frame. With the sparkle aligned from spawn, the five-zone layout suite and travel handoff test both passed. Results are in `.utmp/SlimScore/approved-outline-merge/results.xml`. The repository Unity validator also passed.

- [Charge and departure recording](charge-and-travel.mp4). Early clips jump between earned charge levels. The final departure plays continuously at recorded speed. The 720×1280 run used accepted board input and card picks. [Frame timestamps and observed state](Visit.csv).
- [Three actual charge states](Earned-charge.png). At 0% the body is clean. At 52% the center seam is visible. At 97% the seam extends within the same contour, with small local white sparks.
- [Same HUD in five zones](Five-zones.png). These 1080×1920 Game captures use an injected presentation fixture at score 12,345 and 70 committed charge. The [compact screen](compact-game.png), [full Dungeon screen](dungeon-game.png), [Drowned Court](drowned-court-game.png) and [submerged Court](submerged-game.png) retain the surrounding player HUD, badge row and Settings button.

The recorded Dungeon visit earned three cards and reached departure at 166.545 seconds after 57 swaps. Score was 6,445 and charge was 100. The last of 1,920 samples, at 170.037 seconds in Ironvein Excavation, showed score 6,445 and charge 0.

## Checks

| Area | Evidence |
| --- | --- |
| Source and imports | Eighteen editable LibreSprite documents exported and compared against their flattened cels. At each of the three densities, the charged sprite is byte-identical to the correspondingly scaled [14,11,34,37) crop of the first travel cel. Clean, rising and charged crystals share the [2,1,18,25) occupied rectangle multiplied by the selected density. Point filtering, uncompressed default import, no mipmaps, centered pivot. |
| Milestones | Actual runtime marker centers follow the live thresholds and capacity, including a separate 15/48/87-of-120 fixture. A 5 px marker fits in the 7 px channel with 1 px clearance above and below. Tests checked immediately below, at and above 12, 40 and 70, including provisional fill and queued/claimed appearance. |
| Layout and score | Five zones at six Game-view sizes from 360×640 to 1170×2532, including 1080×1920, 1080×2400 and simulated safe areas. The fallback preserved every digit of the maximum supported integer with US and French grouping. The zone-badge tests verified the gap below the rim and the independent inspect buttons. |
| Charge and handoff | Sealed full charge, capstone and reward state, accepted travel, cumulative score across arrival, failed preparation, retry, both resume stages, pose registration, pause/focus and Reduced Motion. The existing travel cover and enemy/board systems own the transition. |
| Water | Wet and dry Court captures at three sizes. The plaque and Settings receive the existing flood tint; the HUD continues to accept the existing interactions. |

## Earlier frame revision

The preceding plaque revision at `ee9cff270ead0c862bc604677f18b61e8c11312b` had **23 distinct passing checks**. The geometry/score suite passed 3/3. The travel and regression batch passed 17/19 on its first pass. The feedback fixture timed out waiting for its forest scene to settle, and the following smoke fixture encountered a null run in its setup. Both passed when rerun with the flood fixture, 3/3. Local XML and logs are under `.utmp/SlimScore/geometry3`, `final-travel` and `final-regressions`.

An earlier recording was interrupted after Settings opened and the simulated player stopped making moves. Its partial data was excluded. The recorder now uses the actual Resume button when it encounters that panel. All phone sizes here were exercised in the Unity editor. Physical-device readability and touch feel remain for device review.
