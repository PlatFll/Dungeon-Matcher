# Enemy-by-enemy sprite cleanup

2026-12-04

The integrated pass covers 444 clips across five zones. It carries 77,990 reviewed texel changes into 497 game textures, including affected fallback sprites, and synchronizes 497 source records. The scope includes the individual reviews, the subsequent outline pass, and the last seam and prop repairs.

| Zone | Changed clips |
| --- | ---: |
| Dungeon | 71 |
| Magical Forest | 83 |
| The Drowned Court | 108 |
| Ironvein Excavation | 110 |
| Frostwake Peaks | 72 |

The integration checks the before-and-after pixels of each registered sprite rectangle and the matching editable source cel. Dimensions, pivots, clip timing, events, and texture import settings retain their original bindings. The Iceborn Axeman keeps the separate body, arm, axe, and grip layers. The Town Marshal action exports incorporate the hand-edited masters used for his review.

## Unity playback follow-up

The registered production clips were played in Unity Play Mode with a 1× animation clock. An editor-only review captured the order of all 3,744 timed exposures across the 445 clips. The follow-up repairs 90 exposures in 43 clips and keeps those changes synchronized with the editable artwork. The repairs include the Briar Matriarch's robe seam, the Puffer Sentinel's dorsal spine, the Grand Delver's gauntlet, and the Harpoon Hunter's broken cheek contour.
