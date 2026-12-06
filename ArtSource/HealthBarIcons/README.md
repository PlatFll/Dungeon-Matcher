# Health bar icons

The five approved 24 × 24 badges sit to the left of the combat health bars. Each can be identified by its outline as well as its color. The production PNGs are in [the finalized HUD resources](../../Assets/_Game/Resources/UI/Finalized/) under the names `PlayerBadge`, `NormalBadge`, `SpecialBadge`, `MinibossBadge` and `BossBadge`.

| Slot | Drawing |
| --- | --- |
| Player | Crimson heart with an open notch and one upper-left highlight |
| Normal | Lime skull with a round forehead and two teeth |
| Special | Cyan four-point crystal with contrasting facets |
| Miniboss | Amber skull with swept horns and angled eye sockets |
| Boss | Three-point gold crown with a central ruby |

[Compare the previous and approved artwork](Review.png). The bottom row shows the icons at their actual HUD size in the original art review.

After integration, Unity Game scene checks at 360 × 640 and 720 × 1280 verified the visible badge beside the player, Farmer, Barricade Guard, Town Marshal and King. Each production sprite matched its approved PNG. All five zone configurations resolved the correct badge for every slot.

The editable LibreSprite file is [HealthBarIcons.aseprite](HealthBarIcons.aseprite). Its five cells run left to right in the table order. The individual PNGs have transparent backgrounds and centered silhouettes. Reopening the source in LibreSprite reproduces all five exports pixel for pixel.

PixelLab generated one 32 × 32 study per badge from an original silhouette sketch and palette. The sketches, raw generations and job identifiers are in [Sketches.png](Sketches.png), [PixelLab.png](PixelLab.png) and [generation.json](generation.json).
