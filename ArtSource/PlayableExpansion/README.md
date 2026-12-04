# Playable character expansion

On December 4, 2026 the user approved the four characters' idle and ability stills in Revision 03. The eight original PNGs and the separate music box are in `Approved`. The marionette uses the face from the first stills. The doll's winding key stays on her back. The empty box accepts the game's 16×16 gem at (20, 12). Cthulhu's casting arm enters his portal.

`PixelLab` contains the eight generation receipts and 48 source drawings. Each job used the approved idle as its first frame and the approved idle or contact pose as its last. `build_motion.py` assembles those drawings for playback, restores the doll's key during the arm lift, and preserves Cthulhu's hood and face across his cast. The exposure lists include recovery to the original idle. The doll body and box are independent layers.

The user confirmed that Perfect Tempo pulses on every correct note. All three larger attacks play together on act completion. Rift Hunger gains progress from a tentacle crossing, a cascade caused by that cast, or a bomb detonated by that cast. The wolf uses the Boss threshold for Heroes, including the upgraded threshold. Controlled summons cancel the reinforcement and strike a hostile target once. Pull the Strings costs 80 energy.

The 15 card illustrations use the approved character palettes and silhouettes. `build_card_portraits.py` renders their native-pixel artwork, and `bind_cards.py` binds the portraits and definitions to the production upgrade catalogue. Rebuilding these illustrations does not require another PixelLab job.
