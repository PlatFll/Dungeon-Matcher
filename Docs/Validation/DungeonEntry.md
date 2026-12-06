# Dungeon entry and menu navigation

The [new-run recording](../../ArtSource/DungeonEntry/Review/new-run.mp4) follows Play from Home through the first enemies arriving. The [menu recording](../../ArtSource/DungeonEntry/Review/menu-screens.mp4) follows Shop, the merchant's exit, Characters, Cards, Special Gems and the return to Home. Both are silent captures of the production Unity scenes at 360 × 640, encoded using their recorded frame timestamps. The [native comparison](../../ArtSource/DungeonEntry/Review/Native-comparison.png) shows the intact and separated crystal beside the actual menu and Dungeon.

## Runtime coverage

All 13 targeted tests passed in Unity 6000.3.19f1. The repository validator also passed. Both MP4 files decoded successfully. The new-run capture spans 4.47 seconds and the menu capture spans 5.36 seconds.

- The fresh-entry test presses Play twice. It checks one cover, zero instantiated enemies during the introduction, a settled board and rendered scenery before the title, a gap between the title and the Resonance HUD, then an active first formation. It saves and continues that encounter using the same run ID.
- The tall-phone test uses 390 × 844. It opens and closes Settings and Challenges and interrupts a fresh entry during loading, wall opening, the location title and first formation. Each case rereads the account file and checks the run ID, move clock and active first encounter. The title interruption also exercises Reduced Motion.
- The regression filter includes six Resonance continuation cases, two zone-travel data cases, pending and committed travel recovery, and failed travel preparation under Reduced Motion.
- The layered wall and 30-exposure crystal loop were reopened in LibreSprite. The wall halves reproduce the editable wall, and the four non-overlapping shards reconstruct every visible pixel and alpha value of the intact crystal. Ten current reference PNGs matched the pack's recorded hashes. [Measured assets](../../ArtSource/DungeonEntry/ArtManifest.json)

The durations in the recordings are from the Editor. Cold storage latency, thermal performance and Android background/resume behavior still need a physical-device check. The interruption tests reload the scene and reread the durable file inside Unity.
