# Slim score plaque and travel crystal

The two mockups and the later [crystal close-up](References/03_Crystal_Closeup.png) in [References](References) define the plaque composition and the target cut. PixelLab produced the native masters below. The original PNGs in [PixelLab](PixelLab) retain their downloaded pixels.

| Selected source | Inputs supplied to PixelLab | Operation, seed and job |
| --- | --- | --- |
| frame.png | Clean mockup composition, prior plaque, live silver Settings art as style | Pro 192×34, 12090, `9f116702-26d9-4ff2-9453-07048ed27757` |
| clean.png | Clean mockup crystal detail and former native score crystal | Pro 24×32, candidate 0, 12091, `bb42d2c0-1791-4687-8d0e-9374881dc450` |
| charged.png | Selected clean master padded to 32×32 and the charged mockup detail | Reference edit, 12092, `cc3813b6-ffd7-44a5-935b-2e5e39dfe849` |
| closeup.png | Previous 20×26 clean export padded to 32×32 and the supplied close-up detail | Reference edit, 12094, `f4b187ad-1f31-4fa1-9a31-d7755c5e9efd` |

Each job cost 10 generations. The new close-up supersedes the earlier clean and charged drawings. Its exact planes, bevel and ivory core are registered on each native grid in the build script. The downloaded source, approved direction and final production exports are separate.

## Native production

Open the layered [LibreSprite documents](Editable) to edit the actual cels. The [build script](build.py) registers the generator pixels, trims redundant bevel rows, separates the navy inset and silver rim, cleans the small core, and exports separate contour, facet, reflection and ivory-core layers. A registered seam grows under the core as charge increases. LibreSprite exports the individual PNGs and the 4×4 travel atlas. The build checks its exports against the flattened cels byte-for-byte and records [sizes, palette, alpha, file hashes, pivot and timing](NativeManifest.json). It also reads the previous editable travel film through LibreSprite to carry the existing turning shards into the new pink palette.

Run `python ArtSource/ScoreHud/SlimRevision/build.py` with Pillow and the project’s LibreSprite installation. Set `LIBRESPRITE_EXE` for a different installation. Rebuilding regenerates the editable files from the retained masters and registration recipe.

| Component | Native registration |
| --- | --- |
| ScoreFrameSlim | 182×38. Sliced caps 12 px wide, upper and lower borders 9 px. Six added rows extend the straight sides. The track sits 12 px from the left edge and 6 px above the bottom. A 7 px gap separates the track and crystal. |
| ScoreTrack, ScoreFill | 1×7 strips. Separate upper and lower 1 px rows and one continuous center. Provisional fill remains a separate pale layer. |
| Milestones | 5×5, with one clear source row above and below. The horizontal center follows the configured threshold divided by capacity, rounded to the display grid. |
| Crystal | 20×26 logical footprint. The 20×26, 40×52 and 60×78 drawings resolve the same cut at whole-texel display sizes. All three states share their centered pivot. The clean, rising and charged appearances use the same exterior mask. The seam develops at 50% and 95% committed charge. |
| Travel | Sixteen cels at the matching density. Crop [14,11,34,37), multiplied by the selected density, from the first cel is exactly the corresponding charged HUD PNG. Existing zoom, smoke, cover and reveal timing remain owned by the transition. |

The [native-size study](Review/Native.png) and [4× enlargement](Review/Native-4x.png) show the art layers without text. Score, threshold positions, provisional fill and accepted departure all come from the existing runtime owners. See the [Game captures, recording and validation results](Review/Validation.md) for the live composite.

[Close-up comparison with the previous drawing](Review/Crystal-comparison.png)

The entire rim uses the bright silver (`#ECEAF2`) sampled from the [original powerup holder](../../SilverRoyalRelicUI/UserEditedLargeControls/Inputs/PowerUpTileSilver_Large.png). It has a thin dark outer contour and a navy inset (`#1C2438`). The crystal keeps its 20×26 footprint with 6 px above and below it. Live Resonance gains ease across the meter in whole-pixel steps. Restoring a save draws the saved fill immediately.

[Compact Game scene at 360×640 with a six-digit test score](Review/Compact-palette.png)

[Recorded Resonance gain](Review/Bright-score-fill.gif) · [Ability bar at each charge capacity](Review/Ability-charge-sections.png)
