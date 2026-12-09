# Slim score plaque and travel crystal

The two files in [References](References) are the approved composition and crystal targets from 9 December. PixelLab produced the native masters below. The original PNGs in [PixelLab](PixelLab) retain their downloaded pixels.

| Selected source | Inputs supplied to PixelLab | Operation, seed and job |
| --- | --- | --- |
| frame.png | Clean mockup composition, prior plaque, live silver Settings art as style | Pro 192×34, 12090, `9f116702-26d9-4ff2-9453-07048ed27757` |
| clean.png | Clean mockup crystal detail and former native score crystal | Pro 24×32, candidate 0, 12091, `bb42d2c0-1791-4687-8d0e-9374881dc450` |
| charged.png | Selected clean master padded to 32×32 and the charged mockup detail | Reference edit, 12092, `cc3813b6-ffd7-44a5-935b-2e5e39dfe849` |

Each job cost 10 generations. The other clean candidates were unused. The downloaded source, approved direction and final production exports are separate.

## Native production

Open the layered [LibreSprite documents](Editable) to edit the actual cels. The [build script](build.py) registers the generator pixels, trims redundant bevel rows, separates the navy inset and silver rim, cleans the small core, and transfers the contained seam onto the locked base silhouette. LibreSprite exports the individual PNGs and the 4×4 travel atlas. The build checks its exports against the flattened cels byte-for-byte and records [sizes, palette, alpha, file hashes, pivot and timing](NativeManifest.json). It also reads the previous editable travel film through LibreSprite to carry the existing turning shards into the new pink palette.

Run `python ArtSource/ScoreHud/SlimRevision/build.py` with Pillow and the project’s LibreSprite installation. Set `LIBRESPRITE_EXE` for a different installation. Rebuilding regenerates the editable files from the retained masters and registration recipe.

| Component | Native registration |
| --- | --- |
| ScoreFrameSlim | 182×32. Sliced caps 12 px wide, upper and lower borders 9 px. Only flat interior regions change length. |
| ScoreTrack, ScoreFill | 1×7 strips. Separate upper and lower 1 px rows and one continuous center. Provisional fill remains a separate pale layer. |
| Milestones | 5×5, with one clear source row above and below. The horizontal center follows the configured threshold divided by capacity, rounded to the display grid. |
| Crystal | 20×26, centered pivot in all three states. The clean, rising and charged appearances use the same exterior mask. The seam develops at 50% and 95% committed charge. |
| Travel | Sixteen 48×48 cels. Crop [14,11,34,37) of the first cel is exactly the charged HUD PNG. Existing zoom, smoke, cover and reveal timing remain owned by the transition. |

The [native-size study](Review/Native.png) and [4× enlargement](Review/Native-4x.png) show the art layers without text. Score, threshold positions, provisional fill and accepted departure all come from the existing runtime owners. See the [Game captures, recording and validation results](Review/Validation.md) for the live composite.
