# Score crystal and zone travel

Current frame, track, diamonds, charged crystal and travel exports are maintained in the [slim revision](SlimRevision/README.md).

## Battle zone badges

The board's existing 16-pixel gem, its up arrow and the zone-effect icon sit together just beneath the plaque’s lower silver rim. Each icon sits toward the inner edge of its transparent 38 × 36 touch area. Five transparent 24 × 24 PixelLab stills illustrate the local rules. The following gallery job IDs identify the source images.

| Zone | Motif | PixelLab job |
| --- | --- | --- |
| Dungeon | Split flagstone | `f99823b9-b174-4ef8-8a8c-4b4f4c52c072` |
| Magical Forest | Vine around a tile | `d25b7a04-7a1c-4009-bcf3-1f48e3eac5f4` |
| Ironvein Excavation | Drill cutting stone | `1c75c0f4-a425-400a-aa33-826ff0898df3` |
| Frostwake Peaks | Frosted block | `323568a1-3c35-4f40-8992-22be2b1fa33d` |
| Drowned Court | Curling wave and spray | `8012db51-9310-4a4e-af5f-bcd606ee32f7` |

The Ironvein export removes a detached three-pixel speck above the drill. The five [Game-scene HUD captures](../../Docs/Validation/ZoneBadgeHud.png) show each badge at the same point in a fresh visit. The [flooded Court capture](../../Docs/Validation/ZoneBadgeCourt.png) shows the badges beneath the water tint.

## Previous crystal and travel reference, 2026-12-07

The earlier battle HUD used a 20 × 26 miniature of the dungeon gate crystal. Its eight colors preserve the plum contour and white core at phone resolution. The first departure frame contains the exact HUD pixels at the same apparent position and size. The sixteen 48 × 48 travel frames carry the gate crystal’s fracture and return into the smoke.

The bar measures committed Resonance for the current visit. Its three marks read their positions from the reward milestones. A lighter segment shows provisional mastery. The crystal emits white sparks from 25% upward, with increasing frequency near full charge. At 100% it can remain sealed while the capstone or a reward is outstanding. The departure animation begins when the travel controller accepts the trip. Score carries over and the next visit starts with a quiet crystal.

## Art sources

- The crystal derives from the [production gate atlas](../../Assets/_Game/Resources/UI/DungeonEntry/CrystalCycle.png). Open the [editable crystal](TravelCrystal.aseprite) in LibreSprite to inspect the registered facets and intact pose.
- PixelLab animated the original 64 × 64 plum smoke puff using the original image as both loop keys. The eight exposures roll back into the first. The ninth source frame is retained with the [source sequence](Smoke). The [editable smoke loop](TravelSmoke.aseprite) contains the native exposures used for the travel atlas.
- The [manifest](ArtManifest.json) records the source hashes, generation ID, native palettes, occupied bounds, registration and frame timings. The Unity overlay drives the fracture and return from the travel phases so loading can take as long as the destination needs. Reduced Motion uses a stationary crystal and a fading smoke cover.

## In-game recordings

The [charge and travel highlights](Review/charge-and-travel.mp4) and the [complete visit](Review/full-dungeon-visit.mp4) document the original review build, which displayed status captions beneath the plaque. The shipped HUD keeps that space clear throughout combat and travel. The opt-in `RecordEarnedScoreCrystalTravel` editor test captures a fresh run and timestamped CSV from the current Game scene when `DM_SCORE_CAPTURE` points to a new output directory.

Sir Rattlebones earned the trip from the Dungeon to Frostwake Peaks with 57 accepted swaps and three card picks. Travel began at 2:51.004. The smoke reached full coverage at 2:51.957 and began clearing at 2:52.493. On arrival the score remained 7,170 and local Resonance returned to zero. The [frame timestamps and game state](Review/charge-samples.csv) accompany the 720 × 1280 silent recordings. The short cut skips between charge levels and runs the final departure continuously. The full visit runs for 2:54.

## Validation

Unity 6000.3.19f1 passed the repository validator and all 21 selected tests on runtime commit `737364abbc54c87acde8edbee931215efb3866bc`. These included the real visit, charge and handoff geometry, five zones across five portrait layouts, compact safe areas, Reduced Motion, focus loss, settings during travel, failed checkpoint retry, and both stages of a resumed trip. Device-specific performance still needs a physical phone check.

Reviewing the game capture exposed the normal save-restoration dialog for a few frames above the smoke. Healthy inter-zone restoration now uses the travel cover throughout. The recovery dialog remains available on restoration failure. The phone checks also caught an enemy intent icon rendering half a pixel off-grid on arrival and a narrow portrait reserving too many rows for status icons. Both layout fixes use the existing HUD owners.
