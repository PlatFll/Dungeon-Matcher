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
