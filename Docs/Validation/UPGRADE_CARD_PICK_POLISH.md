# Resonance upgrade card picker

**Review result, November 30, 2026.** The production Game scene displayed and accepted an illustrated upgrade in each of the five zones. All 29 cards have dedicated portraits. All 29 titles and effect descriptions fit at 360 × 640. The required Unity validator passed and the final targeted suite reported 43 passed, zero failed and zero skipped. A physical phone was unavailable.

![Five captures from the Game scene](UpgradeCardPick/ZoneOverview.png)

## Screen captures

| Unity Game scene | Size | What to inspect |
|---|---|---|
| [Dungeon](UpgradeCardPick/dungeon-1080x1920.png) | 1080 × 1920 | Centered crown and title, three full-row tap targets, HUD and settings visible |
| [Magical Forest](UpgradeCardPick/magical-forest-360x640.png) | 360 × 640 | Smallest tested layout, native type and compact player HUD |
| [Ironvein Excavation](UpgradeCardPick/ironvein-excavation-720x1280.png) | 720 × 1280 | Contrast against dark machinery and the stone floor |
| [Frostwake Peaks](UpgradeCardPick/frostwake-peaks-1080x2400.png) | 1080 × 2400 | Tall screen with simulated safe insets of 30 pixels on each side, 120 at the top and 105 at the bottom |
| [Drowned Court](UpgradeCardPick/drowned-court-1080x1920.png) | 1080 × 1920 | The same stone frame and paper against teal scenery |
| [Cards journal](UpgradeCardPick/journal-720x1280.png) | 720 × 1280 | The discovered entries render their definition's portrait on the existing collection screen |

The five zone screenshots show the actual production coordinator's offers. The test opens a disposable run per zone, sets Resonance just below the first threshold and finishes the encounter directly. Settlement, offer generation, discovery, persistence, input blocking, screen rendering and a pointer click then follow the game's own path. This is a targeted UI test. It does not measure run pacing.

The two curated offers below use the actual Game canvas and live definitions. They make all four frame treatments reproducible. Developing Fluid and Long Exposure appear here expressly for visual inspection. Their normal character gates still apply to real offers. The comparison crops are taken from the full captures and enlarged with nearest-neighbor sampling. The tier captions are on the review sheet only. [Three tiers on the Dungeon shell](UpgradeCardPick/tier-silver-blue-amethyst.png) · [Emerald and the longest effect at 360 × 640](UpgradeCardPick/tier-emerald-and-long-text.png)

![Four frame treatments cropped from in-game offers](UpgradeCardPick/RarityComparison.png)

## Artwork and catalog

All 29 catalog definitions had empty artwork fields on base commit `6d26f381835eaa30f4fc388d80673a54cb5b9ab8`. Each now points to its own 64 × 64 transparent sprite. The catalog supplies 11 Common, seven Uncommon, four Rare and seven Epic cards. The picker and Cards journal use the same definition references.

- PixelLab produced 29 accepted illustrations with `create_image_pro_flash`. Glass Cannon and Thicker Hide served as the pilots. Each successful request cost five subscription generations, for 145 total. The generation ledger records the prompts, seeds, source and job IDs, and per-image receipts. [Generation ledger](../../ArtSource/UpgradeCardPick/generations.json)
- The rendering reference was the approved Rattlebones still, SHA-256 `705c4c8379d56a262e287d256664db8d180a79917f4a84289bbb813730b9616c`. The current Farmer and Pan Villager references were inspected for supporting palette and silhouette guidance. [Reference register](../ArtDirection/Golden_Reference_Register.md)
- The editable portraits separate pigment and dark contours. Cleanup centers the opaque pixels, preserves native pixel dimensions and converts edge transparency to binary alpha. Horrible Encore received a second cracked crystal to show its extra target. LibreSprite batch exports were compared pixel for pixel against the cleaned layers. Unity imports use Point filtering, uncompressed textures and no mipmaps. [29-portrait contact sheet](../../ArtSource/UpgradeCardPick/PortraitReview.png) · [Editable sources](../../ArtSource/UpgradeCardPick/Editable) · [GUIDs, occupied bounds and SHA-256 values](../../ArtSource/UpgradeCardPick/portraits.csv)
- The sliced shell, crown and laurels, lower seal, glint and two heights of each rarity frame are separate native sprites. Titles, numbers and descriptions are live Thaleah text. Compact and tall rows have the same width and portrait size. Silver is still, emerald adds an occasional highlight, sapphire has brighter corner details, and amethyst adds gold facets. Reduced Motion suppresses the moving highlights. [Runtime art](../../Assets/_Game/Resources/UI/UpgradePick)

The table lists extra gates authored on each definition. The runtime additionally evaluates the active rules, owned stacks and current build before offering a card.

| Card | Stable ID | Tier | Additional serialized gates |
|---|---|---|---|
| Aegis Reservoir | `aegis_reservoir` | Common | Shield Bomb |
| Bombsmith | `bombsmith` | Common | Row Bomb |
| Cascade Catalyst | `cascade_catalyst` | Common | — |
| Corrosive Formula | `corrosive_formula` | Common | Poison Bomb |
| Efficient Casting | `prototype_efficient_casting` | Common | Energy budget |
| Gem Grinder | `prototype_gem_grinder` | Common | — |
| Mana Spark | `prototype_mana_spark` | Common | Energy budget |
| Reinforced Flask | `reinforced_flask` | Common | Healing Bomb |
| Siegebreaker | `prototype_siegebreaker` | Common | Wave 5+ |
| Strong Remedy | `prototype_strong_remedy` | Common | — |
| Thicker Hide | `prototype_thicker_hide` | Common | — |
| Boss Hunter | `boss_hunter` | Uncommon | Wave 5+ |
| Chromatic Conductor | `chromatic_conductor` | Uncommon | Energy budget |
| Executioner | `executioner` | Uncommon | — |
| Opening Volley | `opening_volley` | Uncommon | — |
| Prepared Casting | `prepared_casting` | Uncommon | Energy budget |
| Slow Venom | `slow_venom` | Uncommon | Poison Bomb |
| Toxic Momentum | `toxic_momentum` | Uncommon | Poison Bomb, Energy budget |
| Arcane Efficiency | `arcane_efficiency` | Rare | Energy budget |
| Chain Reaction | `chain_reaction` | Rare | — |
| Emergency Plating | `emergency_plating` | Rare | Shield Bomb |
| Glass Cannon | `glass_cannon` | Rare | — |
| Developing Fluid | `developing_fluid` | Epic | gideon_glass, chronoshutter |
| Final Word | `final_word` | Epic | skeleton, royal_decree |
| Horrible Encore | `prototype_horrible_encore` | Epic | bardley, cracked_gems |
| Long Exposure | `long_exposure` | Epic | gideon_glass, chronoshutter |
| Longer Reign | `longer_reign` | Epic | skeleton, royal_decree |
| Resonant Cracks | `resonant_cracks` | Epic | bardley, cracked_gems, Energy budget |
| Sour Note | `sour_note` | Epic | bardley, cracked_gems |

## What the tests covered

| Check | Evidence |
|---|---|
| Compilation and Unity import | `Tools/Validate-Unity.ps1` exited 0 under Unity 6000.3.19f1. |
| Cards and eligibility | The imported catalog contains unique sprite references with filenames matching stable card IDs. Runtime, eligibility, stacking and exhausted-catalog tests passed. |
| Row sizing and safe area | The Game canvas rendered every catalog card at the smallest size with Reduced Motion and SFX mute enabled. Tests compare live text, detect overflowing labels, check row bounds against the safe area and verify the correct frame, native portrait and hidden glint. |
| Interaction and errors | Pointer down, up and click reached the topmost card through the real raycaster. An immediate second click awarded one stack in total. A Windows file lock made discovery persistence fail. Releasing it and retrying admitted the card once. A rejected choice left the picker open with a message. |
| Pause, exit and resume | Settings paused the pending offer and returned to the same ordered choices. Continue coverage restored a saved draft and selected build across repeated resumes. Tests exercised Game Over recovery, Retry, legacy account migration and journal navigation. |
| Lifecycle | One of the 43 top-level tests executed 93 additional cases with real Play Mode callbacks. These cover one, two, three and invalid offers, stale callbacks, disable/enable, reentry, defeat, input-token release, repeat configuration and board rewards. All 93 passed. |

**Final tested source** `ab79be780349d1a7818ddf77fdb70800273e3e9e`. The following evidence commit contains documentation and captures. The complete NUnit case list, Unity job directory and validator log name are recorded in the [test receipt](UpgradeCardPick/tests.json).

## Corrections found during review

At 360 × 640 the player HUD originally reserved a single column for status badges. That pushed the affinity gem out of the safe area. Two 24-pixel badges and their four-pixel gap fit the 59-pixel panel. Correcting the column calculation kept the rest of the HUD anchored. The eight-effect safe-area regression and the five-zone picker test both passed.

Developing Fluid exceeded the first height allowance at the native font size. The picker now measures the actual effect text and gives the entire offer taller rows when needed. On the final compact capture all four lines fit with space below them. The two lines of the main heading are independently centered so the bitmap font can render them larger.

The Refine controls and their hit targets have been removed from the picker. The coordinator's existing refinement operation, saved flags and action replay remain available for historical saves. This pass changes no rarity, card effect, stack limit or offer weight.

## Hands-on review

The screenshots verify placement and legibility at the tested Unity resolutions. Judge thumb comfort, text size and glint prominence on the intended handset. The Android SDK reported no connected device, so this pass did not install a build or verify physical touch or speaker output.
