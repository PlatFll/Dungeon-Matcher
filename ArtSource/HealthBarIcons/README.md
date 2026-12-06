# Health bar icons

Five proposed 24 × 24 badges for the existing slot to the left of the health bar. Each can be identified by its outline as well as its color.

| Slot | Drawing |
| --- | --- |
| Player | Crimson heart with an open notch and one upper-left highlight |
| Normal | Lime skull with a round forehead and two teeth |
| Special | Cyan four-point crystal with contrasting facets |
| Miniboss | Amber skull with swept horns and angled eye sockets |
| Boss | Three-point gold crown with a central ruby |

[Compare the five badges on the battle HUD](Review.png). The bottom row shows the icons at their actual HUD size. Unity Game scene previews passed at 360 × 640 and 720 × 1280 with the Farmer, Barricade Guard, Town Marshal and King. The preview applied the sprites to the existing health bars in memory.

The editable LibreSprite file is [HealthBarIcons.aseprite](HealthBarIcons.aseprite). Its five cells run left to right in the table order. The individual PNGs have transparent backgrounds and centered silhouettes. Reopening the source in LibreSprite reproduces all five exports pixel for pixel.

PixelLab generated one 32 × 32 study per badge from an original silhouette sketch and palette. The sketches, raw generations and job identifiers are in [Sketches.png](Sketches.png), [PixelLab.png](PixelLab.png) and [generation.json](generation.json).
