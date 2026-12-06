# Score crystal and zone travel

The battle HUD uses a 20 × 26 miniature of the dungeon gate crystal. Its eight colors preserve the plum contour and white core at phone resolution. The first departure frame contains the exact HUD pixels at the same apparent position and size. The sixteen 48 × 48 travel frames carry the gate crystal’s fracture and return into the smoke.

The bar measures committed Resonance for the current visit. Its three marks read their positions from the reward milestones. A lighter segment shows provisional mastery. The crystal emits white sparks from 25% upward, with increasing frequency near full charge. At 100% it can remain sealed while the capstone or a reward is outstanding. The departure animation begins when the travel controller accepts the trip. Score carries over and the next visit starts with a quiet crystal.

## Art sources

- The crystal derives from the [production gate atlas](../../Assets/_Game/Resources/UI/DungeonEntry/CrystalCycle.png). Open the [editable crystal](TravelCrystal.aseprite) in LibreSprite to inspect the registered facets and intact pose.
- PixelLab animated the original 64 × 64 plum smoke puff using the original image as both loop keys. The eight exposures roll back into the first. The ninth source frame is retained with the [source sequence](Smoke). The [editable smoke loop](TravelSmoke.aseprite) contains the native exposures used for the travel atlas.
- The [manifest](ArtManifest.json) records the source hashes, generation ID, native palettes, occupied bounds, registration and frame timings. The Unity overlay drives the fracture and return from the travel phases so loading can take as long as the destination needs. Reduced Motion uses a stationary crystal and a fading smoke cover.

## In-game recordings

The [charge and travel highlights](Review/charge-and-travel.mp4) sample one production Game-scene visit at normal playback speed. The [complete visit](Review/full-dungeon-visit.mp4) includes the accepted swaps, card choices, capstone and arrival in sequence. Both files come from the same run. The opt-in `RecordEarnedScoreCrystalTravel` editor test captures frames and a timestamped CSV when `DM_SCORE_CAPTURE` points to a fresh output directory.
