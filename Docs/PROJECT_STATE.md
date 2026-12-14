## First visit and fresh tester saves, 2026-12-13

Play on a fresh profile opens the Dungeon lesson with the shopkeeper. The player guides Sir Rattlebones through healing, a weakness hit, a stagger on the builder and four inspections. The lesson borrows the battle scene and uses a separate in-memory profile. **Continue** returns to Home. Its wallet counts up the first upgrade gift. The mouse guides the player through Level Up, Cards, Gem Mastery and the shop. A fresh player returns to Home with level 2 Sir Rattlebones, one equipped Health Potion, Healing Bomb unlocked and no gold left over. Play then starts a normal run. This build starts all testers in the separate `defender-v2` slot, including players with an older run. Old accounts, backups and the previous character selection remain on disk. Audio, vibration and Reduced Motion settings carry over. Keep the slot stable in later builds so progress resumes normally.

Both gifts cover only the shortfall at the current price. The player taps the real Level Up and Buy buttons. Closing the app resumes the outstanding lesson without duplicating a gift or a purchase. Shop, Characters, Cards and Gem Mastery keep their original illustrated frames. Combat info, results, reward selection, Home controls and confirmation dialogs use the Options treatment. The battle layout reserves a portrait playfield on wide screens. See [mobile polish review](Validation/MOBILE_POLISH.md) for captures, checks and physical-device follow-up.

## App icon, 2026-12-10

The launcher shows the pink-white score crystal in a torchlit dungeon shrine. Unity uses an opaque square master and exact-density Android legacy, round and adaptive icons. [Editable source and packaged previews](../ArtSource/AppIcon/README.md)

## Menu and shop scenery, 2026-12-09

Home uses a silver and gold wordmark with the pink-white crystal in DUNGEON. The layered tall hall continues Ali's floor down to native row 1279. In the shop, the page carries an upper wall and side stones into the visible area around the camera cutout. Back, currency, the merchant and the list keep their safe-area positions. [Unity captures and native sources](../ArtSource/MenuUI/MenuShopRevision/README.md)

The main menu’s arch has eleven beveled stone slabs above the inner keystone and ring. Three native drawings fit both courses between the piers at different camera insets. The logo, character and buttons stay on the safe-area stage. [In-game arch comparison](../ArtSource/MenuUI/MenuShopRevision/HomeCutoutComparison.png)

## Score HUD, 2026-12-09

The shared battle plaque has a slim silver rim and a continuous Resonance track. Cumulative score appears above it. Hollow silver, bright gold and settled gold diamonds distinguish upcoming, queued and claimed card milestones. The right-hand pink crystal uses the close-up’s hexagonal cut, diagonal upper-left reflection and narrow ivory core. It selects a registered drawing at whole-pixel scale and develops a seam with committed charge. Zone travel takes that crystal from the HUD when departure is accepted. [Native artwork and source lineage](../ArtSource/ScoreHud/SlimRevision/README.md)

The score plaque and battle Options button have a uniformly bright silver rim and dark navy inset. The ability button and both powerup holders use the original hand-edited frames with beveled silver corners and gold diamonds. The 38-pixel-tall plaque gives the meter room to animate each Resonance gain. The ability meter has two sections at permanent level 7 and three at level 15. Each section represents one stored cast at its current energy cost.

## Combat inspection and Continue

Continue returns directly to the saved board when restoration finishes. Tap an enemy, a status badge or a zone badge to pause and read its own description in the Options frame. The Marionette can cut an active tether there. End Saved Run, End Run and Retry confirm on their original buttons. The second tap uses the existing reward and save flow.

## Zone HUD and enemy arrivals

Two buttons below the score plaque identify the empowered gem and local hazard. Tap either to pause and inspect it. The Dungeon empowers Ruby, the Forest empowers Emerald, Ironvein empowers Amber, and Frostwake and the Court empower Sapphire. Each grants 15% more damage to eligible clears of its gem. All five zones introduce fresh visits with a location banner, then reveal the formation in a seeded slot order.

## Drowned Court AIR panel, 2026-12-08

When the water reaches the top, the AIR panel pops into place below the affinity gem and five bubbles appear from left to right. A wet Continue or an early AIR spend shows the current reading immediately. A single remaining breath turns amber and gently pulses. Reduced Motion shows the settled panel with a steady warning color. The board owns capacity, move costs, refills and saved flood duration. [Artwork and gameplay captures](../ArtSource/CourtAir/README.md)

## Score plaque and inter-zone crystal, 2026-12-07

The battle plaque shows cumulative score above a notched Resonance track, with the rose loading crystal on its right. The area beneath the plaque stays clear of status text. Pending mastery shimmers on the track and white sparks build from committed local charge. On accepted travel the small plaque crystal moves to the center, takes the loading crystal’s larger form and bursts into shards as rolling smoke covers the board. Restoring a durable trip resumes under cover. [Art and runtime evidence](../ArtSource/ScoreHud/README.md)

## Menu entry and Dungeon reveal, 2026-12-06

Starting a run from Home shows a plain violet tile wall, a larger drawing of the score crystal centered on its seam and a white gameplay tip at the bottom. The facets separate around the ivory center while the game prepares. Once ready, the wall opens vertically and the location title precedes the first formation. Reduced Motion holds the crystal still and fades the wall. Only opening Shop from Home uses the descending page. Characters, Cards, Special Gems, Options and Back switch directly. The character pages extend their tiled wall to the physical display edges while their controls remain inside the safe area. [Loading artwork and timing](../ArtSource/DungeonEntry/README.md)

## Four playable characters and stored charges, 2026-12-04

The character chamber includes Grandma Werewolf, Haunted Marionette, Music Box Doll and Cthulhu alongside the existing four. Swipe the portrait shelf to reach the new characters. Rift Hunger now slams across the enemy floor from the right. The original chibi Doll idles in the character chamber and on her box in battle. She moves from an extended arabesque to an overhead retiré and a crossed-foot révérence, with her chibi proportions throughout. Clockwork Waltz scrolls the gem through the box, animates into a held ballet pose on each match, and reprises the three poses as three timed formation hits. All eight can bank two independently earned casts at level 7 and three at level 15. Each new run begins with an empty meter. Fifteen character-specific upgrades join the existing 93 cards. Their first-pass damage, energy costs and portal reach still need device playtesting. [Ability rules](GAME_DESIGN.md#playable-expansion-and-stored-charges) · [Approved stills and motion sources](../ArtSource/PlayableExpansion/README.md)

## Enemy-by-enemy sprite cleanup, 2026-12-04

Integrated the reviewed repairs from Farmer through the final five-zone outline and tear cleanup. The pass updates 444 animation clips and 3,621 timed exposures. The game imports the repaired sheets through their existing texture GUIDs, sprite IDs, pivots, and animation cues. Town Marshal's saved shading now carries through his mace and bell animations. [Integration and coverage](ArtDirection/AnimationSweep/RosterCleanup.md)

A follow-up at authored speed in Unity found and repaired small remaining cuts in 90 exposures across 43 clips, including reused poses. [Playback follow-up](ArtDirection/AnimationSweep/RosterCleanup.md#unity-playback-follow-up)

## Enemy animation repairs, 2026-12-02

Across the five zones, 45 enemy clips have local repairs to cloth, armor, hands, props and outlines. The updated masters and game sheets carry 438 pixel corrections across 99 exposures. Reef Netweaver retains the eye opening that follows its head during the cast. Town Marshal retains its hand-edited action masters.

## Run upgrade expansion, 2026-12-01

The production Resonance picker and Cards journal share 93 cards. The expansion supplies 16 matching, survival and hazard cards, 16 bomb cards and eight exclusive upgrades each for Sir Rattlebones, Bardley, Dungeon Attender and Kobold Gunner. Each new card has one stack. Character, mastery and observed hazard gates filter the live offers. Conditional rewards and physical bomb ages travel with the saved run. [Card rules and portraits](../ArtSource/RunCardWorkshop/Research.md) · [Runtime ownership](ARCHITECTURE.md#run-upgrade-ownership-and-resolution)

## Board blocker art and ice counterplay, 2026-12-01

The Game board uses the approved Dungeon barricades, Forest roots, Ironvein stone and ritual core damage stages, and the spined-oyster pearl family. Court bubbles lift the enclosed gem. Frost and Court Mage True Ice share a facet rime effect. Heavy Ice freezes silver and Bifrost glows blue. One adjacent clear thaws Frost or cracks thicker ice. Cracking Bifrost discharges its retaliation into the silver shell. A second adjacent clear removes the cracked shell, and a direct match always breaks it. The crack state follows the gem through Continue and board memories. [Ice rules](GAME_DESIGN.md#frostwake-and-new-playable-contracts-2026-10-11)

## Upgrade choice screen on the review branch, 2026-11-30

Resonance drafts use one centered stack of illustrated cards in all five zones. The 29 catalog entries supply the artwork and live effect text. The journal uses the same portraits. Silver, emerald, sapphire and amethyst frames gain detail with rarity. The visible actions are the offered cards themselves. Saved drafts and historical refinement actions remain readable. [Validation and screenshots](Validation/UPGRADE_CARD_PICK_POLISH.md)

## Current production integration, 2026-11-29

The mobile save-hardening branch keeps the account and active run offline. Android uses app-private storage and Keystore signing. iOS uses Application Support and a device-only Keychain key. The new slot starts without importing prior saves and retains a verified local backup and a retry screen if the account cannot be opened. Phone transactions now check live account integrity, and Continue reconciles recorded supply uses with inventory. See the [account storage contract](ARCHITECTURE.md#balance-v1-account-and-run-boundary).

Magical Forest vines clear when their own gem or an orthogonal neighbor is destroyed. Eligible growth attempts have a 15% bonus, within the existing cap. Zone travel keeps the artifact smoke opaque through scene replacement, opening formation assembly and the destination camera's first complete scenery frame. Combat and board input resume after the reveal.

### In-combat warning cues

Royal Decree uses Sir Rattlebones' crowned ability skull in the target's weakness slot. Both symbols display the enemy's existing stagger meter. Its white fill drains when stagger triggers. In the Dungeon, a warned tile and its occupant shake together until the break check. Reduced Motion uses a steady tint.

The two supply sockets, ability button and Options frame use the score plaque’s narrow silver bevel and blue-steel face. Combat HP uses a flat red fill in a Silverwork frame specific to the player or enemy rank. Battle viewports narrower than 448 pixels use the compact frames. The badge beside it is a crimson heart for the player, a lime skull for Normal enemies, a cyan crystal for Special enemies, an amber horned skull for Minibosses and a gold crown with a ruby for Bosses. Player status badges stack above the character and below the affinity gem. Their reserved space keeps the affinity gem, character, HP bar and shield track in place as effects appear and expire. Row and column fire clears its line in a 0.22-second burst. Swap, match, landing, explosion and hit sounds use short pitched chip tones with distinct impact transients. After special actions settle, all eligible ordinary enemy attacks begin together and the combat clock waits for their impacts and recovery.

### Merchant dialogue and typography

The shop, character chamber, Cards and Special Gems use the same Thaleah bitmap face as the HUD and home menu. The merchant reveals each line letter by letter with a short original voice chirp. Small mouth changes and a brief incoming-letter pulse follow the reveal. Punctuation leaves space between phrases. Reduced Motion uses still glyphs and the SFX setting also controls his voice. Browsing keeps his idle nod silent. The Music setting controls the shop waltz, “Under the Counter,” which crossfades with menu music on entry and exit.

### Menu and shop feedback

Home uses the Options menu’s silver-edged dark rows, a green Play/Continue action and a red End Saved Run action. The Play doorway changes to a gold key for Continue. Characters, Shop, Gem Mastery and Options share one column beneath Play. A saved run adds End Saved Run below Options. Home buttons use short rounded chip clicks. Menu button frames, icons and lettering compress together on touch and spring back on release. Their touch rectangles stay fixed. Shop purchases show the saved gold cost and stock gain. Equipment changes, level-ups, journal browsing and saved mastery assignments use distinct sounds. Tapping a discovered journal card shows its build theme and stack limit. Run card picks and successful refinements also have a confirmation cue. All menu cues follow the SFX preference. Reduced Motion uses stationary pressed shading.

### Cards journal and Special Gems

The Characters menu links to a scrollable account journal of run cards seen and a per-character Special Gems page. Four independent five-gem shape assignments inherit the previous shared setup. Bomb unlocks remain account-wide, and Continue retains the run’s original loadout.


The production Game scene uses Crystal Resonance with the latest recovered balance tuning and Early/Mid/Late encounter selection in all five zones. The ten expansion enemies, merchant shop, five two-slot supplies and rounded board Color Bomb are included together. Fresh runs start in Dungeon. Continue resumes the saved zone, crystal, encounter and equipped supplies. The saved-run menu shows Resonance progress. See the [integration evidence and remaining device checks](Validation/CRYSTAL_RESONANCE_MAIN_INTEGRATION.md). The dated candidate and testing checkpoints below record the development history.

## Selection repair and non-boss expansion — stacked review candidate, 2026-11-19

Five travel zones now use authored Early, Mid and Late ordinary formations with
member-based recurrence. Ironvein can roll its Packbeetle from authored ordinary
recipes. Ten new enemies use the approved character stills and production motion.
The Guild Bulwark uses K06 Road Escort. The Bulwark's three-move Taunt and the
Chirurgeon's single-target field heal share the existing enemy action pipeline.
The Orc Slinghunter now has one damaging stone per basic attack. Its approved stumble, the revised attacks and heal, and the seven living idles are bound to the production enemy controllers.
The production cast pass repaired 48 animation clips, including a frame-2 pixel correction to the Dungeon Miner’s original idle. The review opens on synchronized before-and-after Game captures. [Animation review](ArtDirection/AnimationSweep/Review.html)

The follow-up fixed 59 pixels in nine Dungeon idles and simplified five enemy material palettes, including the Grand Delver pilot across ejection and remount. [Motion and shading review](ArtDirection/AnimationSweep/MaterialContinuity/Review.html)

The enemy grip and cloth pass repaired 13 production clips across 11 enemies, including both free panels of the Guild Chirurgeon’s cape, the Swordsman’s steel shoulder, and the Ranger’s musket contacts. [Before and after](ArtDirection/AnimationSweep/GripAndDrape/Review.html) · [Frame-by-frame enemy roster](ArtDirection/AnimationSweep/GripAndDrape/Roster.html)

The gameplay sweep corrected milestone retention and wallet recovery, board input release, flood rendering, roster reimports, idle-channel replay and small-screen combat layout. The case ledger records affected reruns and the source used for each. [Gameplay validation and Android build results](Validation/AnimationSweep/README.md)
The feature branch is based on the Crystal Resonance review candidate.
Both development players built. Ten natural Dungeon-first runs completed 21
visits, and all 2,442 recorded inputs matched their durable journals. Stage 08
also exercised both Guild specials inside the production Game scene.
[Expansion handoff](../HANDOFF/SELECTION_EXPANSION.md)

## Crystal Resonance recovery — targeted tuning in validation (2026-11-18)

PR #234 remains draft and unmerged. All 62 prior refinement runs were recovered;
no previous Unity/test process remains, and original failures/partials are intact.
Fresh starts are Dungeon-first; Continue restores the exact saved zone.

The recovery pass corrects adjacent special-enemy repetition hidden by different
recipe labels, restores one eligible normal-only post-capstone relief encounter
when charge remains, and fixes the Editor policy's three-piece slide prediction.
Damage telemetry now retains the actual source and AIR context. No enemy stat,
oxygen, charge reward, shield, ability, economy or approved art value changed.
The 3.693-second historical capstone was Dungeon's Royal elite; its earned fast
clear remains valid power expression. Earlier wording naming Court was corrected.

Source `90bc53b` passed the required validator, 56 focused checks and 272 balance
checks, plus Android/Windows builds. Its 13 natural runs completed 25 visits:
12 defeats and one 45-minute living limit (six visits). All 3,270 durable inputs
passed the audit. Incoming ordinary encounters repeated the previous special
zero times in 485 pairs; all 22 post-capstone follow-ups were normal-only.

The new Court evidence still showed one heavy pair in every three-actor patrol
available with only Moray/Conch taught. Moray's patrol now substitutes Needlefin
for Hammerhead; Conch's heavy formation and all caps remain intact. A first-flood
escort-diversity regression reproduced the problem. Nine affected natural cases
are predeclared for final-source retesting; this checkpoint is not final acceptance.
See [recovery report](Validation/CRYSTAL_RESONANCE_RECOVERY.md) and the preserved
[previous refinement](Validation/CRYSTAL_RESONANCE_REFINEMENT.md).

## Crystal Resonance redesign — 2026-11-17, unmerged review candidate

The actual Game scene now uses cumulative score and a separate 100-point
per-zone Resonance meter. Settled full victories bank 4/5/10/14 ordinary,
pressure, miniboss and major charge; Drowned Court explicitly retains 5/6
ordinary/pressure awards after the global reduction increased sampled attrition.
Up to three intentional mastery points remain provisional until victory. Cards
queue at 12/40/70 and resolve after safe settlement. A persisted 78–88 threshold
schedules a same-zone capstone; 100 remains sealed until its complete formation
and all rewards settle. No fixed King, forced Dungeon visit or guaranteed major
boss each visit remains in the live path.

All five zones use global-depth eligibility and coherent formation data. Dungeon
locals expire after tier 1; deep visits use eligible knights/royals. Existing
board, combat, HP/shield, character powers, economy and durable travel owners are
preserved. Score carries across travel; local charge resets only at committed
arrival. Approved source sprites are unchanged; the new HUD composition and
native particles remain visual candidates for user review.

Stages 01–09 honored the complete testing embargo. Stage 10 passed the required
local Unity compiler validator, 272 full balance checks and 40 focused checks
after final tuning. Windows and Android development builds succeeded. Actual x1
Game-scene policy runs, native accepted-input journals, five-zone/phone captures,
save/travel tests and separate deep diagnostics are recorded in the
[final evidence report](Validation/CRYSTAL_RESONANCE_V1_FINAL.md).

**Balance acceptance remains provisional.** Visit duration is a soft reference:
skilled 3–4 minute, typical 4–7 minute and longer defensive visits may all be valid.
Court/deep attrition, capstone composition and mechanics exposure need review;
a 4:30 visit is not inherently too short. The target is not enforced by timers, HP padding or power-based
compensation. Natural losses and source-separated samples remain in the report;
earlier-source coverage is not presented as final-tuning coverage. No physical
phone was attached, and policy runs cannot certify human enjoyment.

This focused branch is for one unmerged PR. No merge is authorized. See
[ownership](CrystalResonance/IMPLEMENTATION.md),
[migration](CrystalResonance/SAVE_MIGRATION.md),
[design](PROGRESSION_PACING.md), and [tuning decision](Validation/CrystalResonanceEvidence/tuning-decision.json).

# Revised implementation status — 2026-09-15

The user approved implementation of the revised design, retired Bardley's testing override and authorized merging after validation. Yesterday's Balance v1 PR #157 and documentation PR #152 were merged first. See [DESIGN_V2_IMPLEMENTATION.md](DESIGN_V2_IMPLEMENTATION.md) for the exact scope, balance decisions and executed evidence.

Delivered systems include resumable combat with typed snapshots and accepted-input recovery, first-draft Board/Ability/Survival directions, one free persistent refinement, gentle mechanic introductions and post-milestone relief, useful-response checks for interference, paused inspection and learning tips, confirmed Bomb footprint, clearer loss/economy recap, independent audio settings and reduced motion. SmallHold's editable 30-frame ident is restored; its final white pose holds 1.5 extra seconds, with the Unity splash disabled.

The newer rules in this status and the owning design/architecture documents supersede the historical Balance v1 observations below. Target fight lengths remain review bands, never minimums; a deliberate early loss is not a design objective. Physical-device and human-comprehension evidence must be distinguished from automated Unity evidence.

# Dungeon Matcher — Canonical Project State

> **Read this first after `AGENTS.md`.**
>
> This is the living, high-level definition of Dungeon Matcher and the current development checkpoint. It exists so a new ChatGPT/Astra/Codex session can understand what the game is, what is already implemented, what is intentionally temporary, and what remains to do **without reconstructing the project from old chats**.
>
> **Update this file whenever a meaningful feature, balance direction, content milestone, art direction, architecture rule, or known-risk status changes.** Replace stale statements rather than accumulating a giant changelog.

---

## Approved bomb contacts and Dungeon warning/foundation revision (2026-11-15)

`codex/bomb-chain-dungeon-turn-fixes` fixes drill-triggered bomb activation and
ordinary matches formed by swapping two bombs. Dungeon crumbling now warns for
one accepted move before breaking; version-2 cell deadlines support Continue,
photographs and travel while preserving version-1 saves and two-move restoration.
The production Dungeon presentation repeats upper pillar shafts beyond the
physical screen. The rejected small corner prop groups are replaced on the review
branch by two connected PixelLab/LibreSprite stone buttress foundations, with
native joints to the existing side masonry. See `ArtSource/DungeonCornerFoundations/`.
UI button dimensions, board geometry and approved sprite pixels are unchanged.
Validation and review evidence: `Docs/Validation/BOMB_DUNGEON_TURN_FIXES.md`.
The user approved the final actual-Game visuals and gameplay fixes on 2026-11-15
and authorized PR #233 to main. The approved production presentation binds both
new foundation sprites through `Resources/UI/BattlePresentation/DungeonPixelLab`.
Fresh pre-merge Unity compilation passed; existing gameplay and five-size actual
Game evidence matches the unchanged runtime sources. No real-device test.

## Approved bomb presentation (2026-11-14)

The user selected Poison A, Healing C, Directional D and Star A. These exact
casings are bound in the shared production Game presentation, with native bubbling, healing-cross,
whole-unit directional rocking around fixed gem sockets, and a stationary star
with a complete corner-to-corner shine-only idle. Shield's casing remains unchanged.
The 16px source gems and 32px weakness facets use the current 64px gem palettes.
Row/Column VFX now use broad yellow-white travelling fire instead of generic
tile explosions; Color Crystal stars travel from source to target. Clear sets,
rewards, damage and board timing remain under their existing owners. The user
approved these sprites, animations and VFX for production and authorized PR #232's
merge. Fresh Unity compilation and all 23 affected bomb/tile-presentation checks
passed, including actual Game swaps and idle pause/replacement checks. Native
verification confirms the complete star glint, fixed silhouettes and approved
still pixels. Production Game/GemPrefab references and Resources assets resolve
to the selected art. See ArtSource/BombReadability/Validation/ProductionApproval.json
and ProductionApproval-tests.xml; the prior broader 83-test run remains separate.
No Android build or physical-device test was performed for this approval pass.


## 0. Document contract

### Last updated

## Silver Royal Relic UI — user-edited production controls (2026-11-12)

The user supplied and approved five final PNGs for the actual shared battle UI:
wave plaque 176×66, Settings 56×56, supply holder 70×70, ability frame 176×66,
and a separate 41×38 Rattlebones icon. These exact files now override the old
stone controls in every zone through the existing BattlePresentationSkin.
The wave's corners, diamond and skull retain their proportions while only straight
rail lengths respond to screen width. Each ability definition still owns its
icon; the existing slab view centers the visible drawing above the shared frame
and preserves its native ready lift, pause and Reduced Motion behavior. The
latest requested state is white while unavailable, full color when ready.
The user subsequently cleaned the Minotaur bull, Kobold revolver and Bardley
flute in LibreSprite and authorized their palette-only coloring and integration.
Their exact edited masks now use the current Minotaur fur/horn/amber colors,
the canonical cool-iron ramp and Bardley/Rattlebones gold respectively. The
three ability definitions bind separate native icons and matching ready masks;
their original edits and old assets remain preserved. Sources and evidence:
[icon color revision](../ArtSource/SilverRoyalRelicUI/IconColorRevision/README.md).
No new generation spending was needed.
The shared energy meter now uses the matching 147x24 silver casing with a
transparent 117x8 charge window. Its previous opaque painted center hid the
live fill even though charge updated correctly. The native fill mask now fits
that window; energy generation, costs and spending remain unchanged. The five
user-supplied PNGs, colored icons, environments and other UI remain unchanged.
The user subsequently cleaned the bar in LibreSprite and requested its Game
integration. The exact saved 147x24 export now replaces that casing without
changing its transparent fill window or the live charge behavior. Editable
source, previous art and verification are in
[UserEditedEnergyBar](../ArtSource/SilverRoyalRelicUI/UserEditedEnergyBar/README.md).
The user approved the white-unavailable/color-ready behavior, visible meter and
larger shared controls for integration and merge. Their final saved larger wave
(264x99), Settings (84x84) and supply holder (105x105) now replace the earlier
sources in every zone. The layout uses those native sizes without applying the
50% enlargement twice; constrained screens retain the compact uniform fit.
Wave rails remain modular, Settings square, icons centered and captions clear.
The bar, four ability icons, potion/bomb drawings and board geometry are unchanged
by this last import. Latest source authority and actual Game evidence:
[UserEditedLargeControls](../ArtSource/SilverRoyalRelicUI/UserEditedLargeControls/README.md).
Earlier generated art and user-edited source documents are preserved.
See [production handoff and actual Game evidence](../ArtSource/SilverRoyalRelicUI/Production/README.md).

## Hearth flame and full-tile Marine Net — production approved (2026-11-10)

The user accepted the Hearth Ember still and requested flame-only animation,
plus thicker Marine Net ropes covering the entire tile. The focused follow-up
on `codex/ember-flame-marine-net` preserves every stone pixel and the approved
still, adds eight 120 ms flame cels, and replaces the thin net with a native
64x64 square mesh. Net coverage stays constant until its existing expiry.
The requested LibreSprite palette follow-up matches the brown rope and pale
weights in the current Reef Netweaver's hand, with exact mesh/alpha preservation
and zero additional generation spending.
PixelLab sources, LibreSprite documents, validation and actual Game previews
are in `ArtSource/ApprovedEnemyRevisions/FlameAndFullTileNet` (11 generations).
The user approved the completed flame animation and brown-rope net for the
actual game and authorized merging [PR #228](https://github.com/PlatFll/Dungeon-Matcher/pull/228).
Both use the existing production bindings; gameplay rules remain unchanged.
Unity compilation and six focused Game checks passed, including animation,
pause, Reduced Motion, existing lifetimes and net coverage at three phone sizes.
No real-device testing has been performed for this follow-up.

## Approved enemy ability revisions — merged to production (2026-11-10)

The six approved redesigns and marine-snare presentation change are implemented
in merged [PR #227](https://github.com/PlatFll/Dungeon-Matcher/pull/227), commit
`eb4a95eb8da8f260add0beb85fcce601d54216f4`.
The user approved actual-game integration and merging that PR, then requested
PixelLab Marine Net and Hearth Ember art. Both native 32x32 replacements use the
existing production bindings; sources and the 20-generation ledger are in
`ArtSource/ApprovedEnemyRevisions/PixelLab`. The original drafts remain preserved.
Captain advances readiness; Mage uses shared owned True Ice; Troll warns a
column; Champion channels two shield-gated impacts and recovers; Hearthkeeper
places a three-move Ember; flooded Cantor healing responds to collected bubbles.
The King's command, unrelated roster, character art and zone layouts remain
unchanged. Champion 10/25 damage and three recovery moves are provisional tuning.
See [approval, decisions and validation](APPROVED_ENEMY_ABILITY_REVISIONS_2026-11-10.md).
Unity compilation and 38 automated checks passed; the PixelLab follow-up also
passed three focused Game-scene checks and final compilation. Device and human balance
testing remain outstanding; the gallery uses controlled Game-scene fixtures.

## Ironvein expanded native cave — production integration approved (2026-11-01)

The user rejected PR #219's initial zoom-to-cover correction. The replacement
uses PixelLab to extend the cave's ceiling and walls on a 480×352 native canvas,
retaining the original 240×160 cave section at its original pixel size. The
renderer uses the normal environment pixel scale; it does not magnify the scene
to fill a tall phone. The walking surface, separator, actors, board, controls,
portrait and other zones retain their current layout and assets.
Source lineage, native cleanup and Game-scene comparisons are in
[the revised report](../ArtSource/IronveinTopCoverage/NewCavern/README.md).
The user approved this expanded cave on 2026-11-01 and requested its actual Game
binding and authorized merging PR #219 with the shared-control stack. The
production assembly uses the expanded native canvas. The original zoom proposal
is superseded.

## Shared stone battle controls and four-character menu — production integration approved (2026-11-01)

Historical stone family (superseded by the user's Silver Royal Relic controls above):
all five zones used the same PixelLab/LibreSprite supply tiles, square Settings
button, solid ability slab and wave plaque. The first set read too metallic; the
user requested larger wave/Settings controls and a stronger stone material. The
current revision uses chipped matte gray stone without studs: wave up to 176×48
native pixels and Settings 56×56, with integer scale and protected corners.
The user accepted these shapes and requested the prior lighter cool-gray UI
palette. The palette-only follow-up preserves exact masks, sizing and engravings;
current evidence is in ArtSource/StoneAbilityUI/LightGrayRevision/.
Guide is removed; tapping an enemy still opens inspection.
Each ability definition supplies a crowned-skull, bull, six-chamber revolver or
flute engraving. A ready slab rises by whole pixels and softly glows white;
pause freezes it and Reduced Motion keeps a static ready cue.

Kobold now empties six rapid ordered shots without the normal per-tile flash/hold
or burst pause. Damage, passive stacking, energy cost, target selection and the
single final settlement remain unchanged. Minotaur retains his portrait leap
and seven-step charge, represented on the board by a small colored bull head.
Gideon is temporarily hidden from new character selection for the future
steampunk zone; assets, progression and existing continuation identity survive.

The expanded Ironvein cave remains bound to the actual Game scene. Board,
portrait, environment and health placements are unchanged. New native sources,
PixelLab usage and actual Game captures are in
[the stone UI handoff](../ArtSource/StoneAbilityUI/README.md) and its
[approved lighter-gray revision](../ArtSource/StoneAbilityUI/LightGrayRevision/README.md).
The user approved production integration in every zone and merging the dependency
stack PR #219 → #220 → #221. The enabled production Game scene uses these shared
Resources and runtime bindings. The final 20-case Game-scene matrix passed; the
required Unity compilation validator passed again before merge on 2026-11-01.
Automated Unity evidence is separate from phone testing; no new Android build or
physical-device test was performed for this handoff.

## Approved Dungeon connected floor and quieter ground skull (2026-11-01)

The user approved the full-width Dungeon correction and authorized production
integration and PR #222 merge after reducing the ground skull. The 128×32 native
floor continues across the physical screen behind the masked portrait; the
separator joins it without gaps. All rear pillar bases and the doorway meet the
rear edge, with small native contact shadows grounding existing props.

The ground skull's visible footprint is now 21×20 instead of 27×26, with a muted
gray-violet bone ramp and tighter contact shadow. Its original canvas, bottom
ground row and source artwork remain preserved. DungeonPixelLab.asset selects
the revised sprite through the existing production presentation architecture.
Characters, shared enemy floor line, board, UI and gameplay remain unchanged.

Actual Game checks passed at five phone/safe-area layouts, including exact
skull-only pixel comparisons and zero floor/separator gaps. Shared geometry,
portrait protection, swap/Settings and required compilation were checked.
[Final integration evidence](../ArtSource/DungeonFloorDepth/SkullPolish/README.md).
No new PixelLab spending or physical-device test; original floor generation
cost remains 10 generations.

## Approved Snowy Mountain production integration (2026-10-31)

The user approved the final Snowy Mountain library, connected sides and mounted
flags, then requested integration into the playable Frostwake zone and merge.
PR #218 binds 51 unchanged native PNGs through `SnowyMountainBattleAssembly` and
the existing `DungeonPresentationArt` owner. Frostwake now uses the same dark
64×64 cell sprite as Dungeon/Forest; gems, board fit, shared portrait dimensions,
enemy floor line, health bars, controls and gameplay remain unchanged.

The old mountain environment is bypassed at runtime. The approved vista,
snowy platform, separator, muted cobbles, masked portrait, modular board frame,
connected edge-to-edge cliffs, flags and restrained snow/glints load in `Game`.
The connected sides adapt to actual viewport/gutter dimensions without sprite
resampling. Original source artwork and all other zones are preserved.

Unity compilation and three automated integration/regression tests passed,
including five-zone geometry comparisons, eight Frostwake viewport profiles,
pixel-exact approved cliffs, input/modal checks and existing Frostwake ice checks.
See [integration evidence](../ArtSource/SnowyMountainStaged/Integration/README.md)
and its Android build result. Physical-device testing is not claimed. Existing
360×640 shared-control crowding and editor/development pixel-camera diagnostic
remain; phone-size layouts were verified independently.

## Approved Ironvein corner stations and drill foreground (2026-10-29)

The user approved the corner review and requested it in the main playable zone.
PR #217 replaces only five lower-corner decoration placements with nine modular
ore-storage and excavation props. PixelLab sources and LibreSprite editable
files remain intact. The remaining 69 placements, shared UI, gameplay and other
zones are unchanged. PR #216 moves the board rim below the drills so the loaded
bits and projectiles stay visible. The Game scene uses these through the existing
Ironvein presentation owner; no art-preview scene is required. Actual Game
captures and layout checks passed five phone/safe-area profiles, and the Unity
validator passed. See [the corner report](../ArtSource/IronveinCornerStations/README.md).

## Approved Ironvein production integration (2026-10-28)

The user approved the final floor/separator, selected cave/frames/props, six
functional row drills and contact timing, then authorized production use and
merge of PR #214/#215. The build-enabled Game scene now selects the approved
Revision04 modular artwork through `IronveinBattleAssembly` and the existing
`DungeonPresentationArt` owner. The art-only scene is not loaded in gameplay.
Seventy-four environment placements, native responsive frames, a masked cave
portrait recess and the approved shared controls replace the legacy mine view.
Source artwork and prior review scenes remain intact; no generation was spent.

The shared board/portrait rectangles, enemy floor lines and HP positions are
unchanged across five zones and five phone/safe-area profiles. The existing
board fit, gems, characters, combat, saves and other-zone presentation remain
owned by their established systems. Ironvein uses the approved native player
rendering size and shared control artwork from its review assembly.

Six row launchers retain four-charge intake, stone penetration, unrewarded
clears and the canonical board lock/settlement. The first cell shatters on
launch; later occupied cells hold the spinning bit at contact, shatter, then
allow entry. The empty socket reloads only after the far-edge burst. Legacy
mine saves migrate without losing charge. Automated production/layout, travel,
drill timing, stone and missing-view checks pass. Drowned Court's PR #212 art
is also confirmed in the actual Game scene. Physical-device execution is not
claimed. Exact compilation/build results and captures are in
[the integration report](../ArtSource/IronveinBelowTopHUD/Integration/README.md).

## Approved Drowned Court production integration (2026-10-26)

The user approved Revision04 and authorized PR #212 merge and production use.
The real build-enabled Game scene now selects 94 approved modular underwater
pieces, native portrait/board framing, the corrected clam, two coral sways and
twelve bubble tracks. Original source art and review scenes are preserved;
legacy Court scenery is bypassed by the existing presentation owner.

The shared enemy floor/HP registration matches the approved Dungeon baseline
across all five zones. Board/portrait geometry, characters, gems, shared controls,
AIR/flood, combat, save and travel ownership remain unchanged. The Court camera
retains its prior reference size; no global character or low-resolution HUD
redesign is included.

Actual Game validation passed 25 screen/zone cases and 75 source-pivot floor
checks, accepted swap, controls/pause/Reduced Motion, flooded save/resume and
18 zone handoffs. Required Unity compilation and Android IL2CPP development
build passed. Two old test failures reproduce without this art and remain
documented and unchanged. Physical-device execution is not claimed.
Zero integration generations; the approved pack retains its 107-generation
ledger. [Screenshots and full evidence](../ArtSource/DrownedCourtEnvironmentV2/Integration/README.md).

The 2026-11-08 rising-water effect was approved for game integration on 2026-11-09
in `ArtSource/DrownedCourtWaterFill`. PixelLab/LibreSprite surface animation,
small bubbles and a full-canvas depth tint replace the old flat water line in
the actual Game presentation. Cosmetic timing is independent of the unchanged
board transition and AIR rules. Actual Game captures at three phone sizes and
a safe area, pause/reduced-motion checks and Unity compilation pass. Twelve
PixelLab generations were used; no additional generation was needed for integration.

## Dungeon side architecture (2026-10-25, awaiting visual approval)

The dedicated `feature/dungeon-side-architecture-polish` branch adds native
modular pillars, recessed/skull stone, mounted chains, reused wall torches and
unlit candle groups to the existing playable Dungeon. Top HUD, battle, portrait,
board, characters, gems and lower controls remain unchanged. Fifteen new modules
and four reused parts retain editable LibreSprite sources; PixelLab usage is 30
generations. Six Game-scene phone/safe-area profiles pass with zero changed
pixels outside the side architecture. Required Unity validation passes. This
is approved for PR #211 merge and production use; no new device/build test claimed.
The follow-up uses a separate native torch with a taller flame and straight
wall bracket on the two side pillars only; upper torches are preserved. Zero
additional generations; updated gameplay captures retain the protected pixels.
[Review and verification](../ArtSource/DungeonArchitecturePolish/README.md).

## Approved Forest production integration (2026-10-25)

The user reported that the phone game still showed the old Forest after the
art-review stack merged. PR #209 had merged source assets and editor-only review
scenes, not the playable Forest bindings. This correction connects the final
`ArtPreview_ForestSurround_Fireflies` modules to the actual build-enabled `Game`
scene through the existing native presentation owner. Separate sprites retain
their exact pixels; live actors, gems, controls and gameplay remain authoritative.
The approved 24-pose waterfall, varied spirits, leaf gusts and eight lower warm
fireflies now run in player builds through `ForestAmbientMotion`.

`Game.unity` no longer references the obsolete `Dungeon_Finalized` scenery.
Dungeon/Forest bypass unused legacy tilemap instances; other zones retain their
selected art. The shared layout refreshes enemy slots after resize in every zone.
Board/portrait dimensions match across all five zones and five phone/safe-area
cases. All 25 automated cases, an accepted gem swap, Guide/Settings and motion/
Reduced Motion checks pass. Required Unity validation passed on 2026-10-25.
Android build evidence and actual in-game captures are in
[the production report](../ArtSource/ForestProductionIntegration/README.md).
Physical-device acceptance is still the user's next test. No art was regenerated,
recolored or deleted; old sources/review scenes remain historical material.

## Living Forest motion copy (2026-10-25, review only)

The user requested non-destructive motion on the latest forest scene. A separate
`ArtPreview_ForestSurround_Living` scene removes the marked right-corner sprig,
adds occasional native-pixel leaf gusts, varied spirit sizes/fade/drift rhythms,
moving upper lights and a subtle water-only waterfall shimmer. All 6,746 prior
source/art/scene/script/resource/settings files remain unchanged. Five PixelLab
generations produced three selected wisp studies; LibreSprite sources and exact
exports are retained. Unity compilation and the copied-scene motion test pass:
288 captures over 24 seconds, exact pixel doubling at 720×1360 / 1440×2720,
protected board/portrait/HUD pixels unchanged, pause/reduced motion stable.
This is an editor art preview, not production gameplay integration or device
testing. [Motion review and validation](../ArtSource/ForestSurroundRevision/LivingForest/README.md).
The current correction removes both long comet placements on a further copy,
`ArtPreview_ForestSurround_Waterfall`, and replaces the barely visible shimmer
with a 24-pose downward water-flow cycle. Its LibreSprite source, 96 matching
before/after Unity frame pairs and exact scope/hash checks pass. All 6,982 prior
files are unchanged; zero new generations used. [Current waterfall review](../ArtSource/ForestSurroundRevision/WaterfallCorrection/README.md).
The latest copied review, `ArtPreview_ForestSurround_Fireflies`, adds eight warm
fireflies around the board and lower roots using the unchanged top-HUD sprite.
All 19 previous motion tracks and 7,102 baseline files remain intact. Unity
compilation, 96 matched-time render pairs, UI clearance, Reduced Motion and
exact pixel doubling pass. Zero generations used. [Latest firefly review](../ArtSource/ForestSurroundRevision/LowerFireflies/README.md).
The user approved merging this complete Forest asset/review stack into main on
2026-10-25 through PR #209, including dependencies from PRs #206–208. Final Unity
compilation passed and the existing frame/motion evidence still matches the
current sources. At that merge the Forest artwork was still review-only; the production correction
above now binds it to the playable zone. Dungeon's
latest hybrid art is already integrated and merged through PR #205.

## Forest surround polish — Stages 3–6 complete (2026-10-24, final review)

The user approved continuing through every remaining polish stage in one run.
Nine new native PixelLab/LibreSprite modules finish the lower corner growth,
root sweeps, leafy hanging vines and four separate spirit-light placements.
Each side remains one connected stone/root formation; mushrooms, moss and small
flowers grow from its ledges and root pockets. The new branches leave a clear
margin around resonance text. The previously approved separator and upper
root joins are retained. Earlier sources and review scenes remain intact.

Unity compilation and the final review test passed at 720×1360 and 1440×2720,
with exact pixel doubling. The top battle/HUD, separator, portrait, board/gems/
frame and bottom controls/text remain pixel-identical. All 303 prior Image
bindings/rectangles and 6,721 existing art/scene/script/resource/settings files
are unchanged. The separate scene changes only two superseded lower-layer active
flags and inserts three dressing layers; no prior scene objects are removed.
All nine LibreSprite sources reopen to exact PNGs with binary alpha, canvas
clearance and connected silhouettes. Twelve actual Unity samples verify the
six-second spirit-light loop, one-pixel hover and static reduced-motion state.

Stages 3–6 used 11 subscription generations (688.20 → 677.20), zero USD credits.
The latest six-stage polish pass totals 20 debited, including Stage 1's documented
cancelled-job debit. Selected and rejected raw studies, native sources, request
receipts and validation evidence are included in the final report.

Previous still-polish checkpoint: [report and Unity gallery](../ArtSource/ForestSurroundRevision/PolishFinal/README.md).
[Separator history](../ArtSource/ForestSurroundRevision/PolishStage01/README.md),
[root-join history](../ArtSource/ForestSurroundRevision/PolishStage02/README.md), and
[earlier unified corners](../ArtSource/ForestSurroundRevision/UnifiedCorners/README.md)
remain available. Its source scene is `ArtPreview_ForestSurround_FinalPolish`;
the Living Forest copy above is the current motion-review candidate.

Draft PR #209 remains on the dedicated revision branch. This is an art-review
scene with static approved actors/UI, excluded from builds; the motion helper
is editor-only. Production gameplay integration, Android and real-device tests
are not claimed. All six polish stages are finished. Stop for final visual review;
do not merge without the user's explicit instruction.

## Forest surround revision — Stage 1 board-side roots (2026-10-24, review only)

The user locked the current upper forest/HUD and requested root-dominant board
surrounds, with lower-side and magical accent work deferred to separate approvals.
`feature/forest-zone-side-surround-revision` branches from PR #208 at `783e86bf`.
A separate art-only scene replaces eight board-side bough instances with four
placements of three native PixelLab/LibreSprite root assets. Broad exposed bark,
open curves and sparse new leaves replace the bush-wall layer; approved frame ivy
and existing lower boughs/rocks remain. One PixelLab call cost 10 generations.
Unity compilation and review tests passed at 720×1360 and 1440×2720. Top HUD/battle,
board/gems/frame, entire bottom region, shared geometry and 296 existing image
bindings/rectangles are exact. All 1,680 protected source files are unchanged.
See [Stage 1 report](../ArtSource/ForestSurroundRevision/Stage01/README.md).
Stage 1 was carried forward into the later polish pass; the final Stages 3–6
checkpoints above own the current review gate. Production integration remains
unapproved; the spirit animation is confined to the isolated review scene.

## Enchanted Forest staged pack — Stage 5 revision 02 (2026-10-24, review only)

Stages 1–4 are user-approved. The first Stage 5 dressing was rejected: thin sparse
branches and undersized stones. Revision 02 replaces it in a separate art-review
scene with four native bough modules and four large mossy boulders, sixteen layered
placements behind the approved board/frame/HUD. PixelLab used the user's current
reference and close crops plus Rattlebones; 30 generations for this correction.
LibreSprite provides exact native cleanup and eight editable sources. No stretching
or warping; the rejected first pass remains history rather than approved art.
Unity compilation and revision tests passed at 720×1360 and 1440×2720. Approved
frame/ivy pixels, top battle area, board tiles/gems, HUD controls/text and all 280
existing image bindings/rectangles remain exact. Board is still 512×512 with
64×64 cells; frame target 580×580; portrait 98×220 native. No shared runtime edits.
See [Stage 5 revision](../ArtSource/EnchantedForestStaged/Stage05/Revision02/README.md).
The separate scene is excluded from builds. Production, gameplay and other zones
are unchanged; no combat/device test is claimed. Draft PR #208 remains stacked
on #207. Stop for revision approval before Stage 6; do not merge.

## Shared zone geometry and Forest frame review (2026-10-24, unmerged PR #207)

The requested Forest rim correction follows the unchanged 512px tile opening.
Existing gameplay layout owners now use Dungeon board sizing and one portrait
registration across all five zones. Zone decoration no longer shrinks the grid;
legacy lower HUD enclosures retain their existing size. Approved image assets
and previous review scenes are preserved. The new Forest artwork is still an
art-only review; production Forest art integration and merge remain unapproved.
See [the frame-fit review](../ArtSource/ForestReworkV2/FrameFit/README.md) for
actual Unity previews, cross-zone measurements and verification limits.

## Hybrid dungeon integration (2026-10-22, approved for merge in PR #205)

The user approved the final playable Dungeon visuals, aligned corner masonry and
merge to main. Production binds 55 hybrid modules plus the two approved corner
sprites through the existing presentation owners. The original 102-asset library
and all source artwork remain preserved. The wall covers the physical display,
including cutout margins; edge masonry uses one bottom-aligned course grid and
the corners replace lower rows without overlap. The floor extends behind the
masked, banner-free portrait. Board/UI layout, gameplay, characters, gems, saves
and other zones retain their existing systems.

Actual Game captures show Rattlebones and three live enemies at six phone and
safe-area profiles. Final production binding verification is recorded in
[the approval handoff](../ArtSource/DungeonHybrid/SideMasonry/ApprovedIntegration/Report.md).
The earlier 69-test integration pass remains historical evidence. No physical-device
test or new Android build was performed for this revision.

## Staged PixelLab dungeon integration (2026-10-20, merged PR #203)

The user approved the final Stage15 library/design for Stage16 integration testing. The dedicated branch now binds all 102 approved native modules into the playable Dungeon through existing presentation owners; all 456 protected art/source files remain unchanged. A user-requested additional 64×64 cell variant was authored in LibreSprite to retain the original 64×64 gems. Dynamic native frame pieces surround the existing responsive board footprint. Integer-scaled scenery and a compact Dungeon fallback address Stage00's environment distortion and 360×640 failure. The board deliberately retains its existing uniform fractional fit where native 512px width cannot fit; the user explicitly chose this policy.

Actual Game captures include Rattlebones, three live enemies, gems, HP/intent views and functioning HUD at 720×1280, 1080×1920, 1080×2400, an inset safe area and 360×640. The final 71-test integration/regression run and repository Unity compiler validation passed. The Android IL2CPP debug build also passed (zero errors, seven warnings); exact evidence is in [Stage16's report](../ArtSource/DungeonPixelLab/Progress/Stage_16.md); physical-device testing has not been performed. Other zones and gameplay owners remain intact. Pack spending remains 65 generation-equivalents; Stage16 spent zero. The user approved the gameplay visuals and PR #203 is merged. A subsequent user-requested placement adjustment lowers Dungeon enemies and their HP row by six native pixels to the center of the 12-pixel floor strip, preserving the scenery position and approved art. [Actual gameplay gallery](../ArtSource/DungeonPixelLab/Stage16Review.html), [approved art-only handoff](../ArtSource/DungeonPixelLab/FINAL_REVIEW.md).

## Three-zone battle presentation (2026-10-18)

Current Dungeon follow-up: PR #201's side-view modular reconstruction was approved
and merged. The user then authorized applying it to the production `Game` scene,
with an in-game review before any further merge. The integration branch now binds
the 119 original modules through `ApprovedDungeonBattleArt`; existing presentation
owners place the barred doorway, shallow platform, separate torches/banners/chains,
player/wave/board frames and expanded lower masonry. One continuous wall fills the
gutters and lower HUD; padded surrounding props draw behind the board and overlay UI.

The board, TopHUD/BottomHUD, actors, health bars, controls and touch-target geometry
retain their prior owners and positions. Shared controls/cells, character/gem art,
Forest/Court and other zones remain unchanged. Current production-scene captures,
baseline geometry comparisons and executed checks are in
[the battle integration record](../ArtSource/DungeonEnvironment/BattleIntegration/README.md).
The user approved merging this integration in PR #202 on 2026-10-19. The approved native
source library is `ArtSource/DungeonEnvironment/SideViewRebuild/`; PR #199's prior
37-module perspective revision and earlier source kits remain preserved.

The user approved integrating and merging the preceding Dungeon, Forest and Drowned
Court reference-kit backgrounds. That integration established individual native
modules in Unity: 36 Dungeon and 19 each for Forest/Court; the revision above adds
one Dungeon foreground layer; the current modular follow-up supersedes that
Dungeon scenery and its frame bindings. The review assemblies and complete
board-well images are excluded. Existing presentation owners place each kit's
registered scenery, player panel, plaque, board rim and distinct side/bottom art.
One shared silver/purple control family and individual quiet stone cells serve
all three zones. Extra top/bottom enclosures and obsolete vista/ambient overlays
are suppressed, preventing duplicate floors, props and effects.

Editable LibreSprite sources, native dimensions and prior approval comparisons
remain under `ArtSource/BattlePresentation/`. The Forest/Court kits retain their
own panel and frame coordinates. The 364x369 rim opening fits the existing square
board; responsive Point-filtered scenery can have uneven physical pixel widths.
Hidden actor/label regions are reconstructed, not recovered original art. No new
generation was used. Current integration and validation evidence is in
[the integration record](../ArtSource/BattlePresentation/ReferenceIntegration/README.md).

Character/gem art, HP bars, combat, board feel, progression and balance retain
their current behavior. Ironvein and Frostwake keep their prior presentation.
Menu cleanup is the separately approved PR #198 below. Physical-device display
and touch checks remain user validation; no new golden-reference membership is implied.

## Enemy pressure and special swaps (2026-10-13)

Implementation: [PR #195](https://github.com/PlatFll/Dungeon-Matcher/pull/195),
approved by the user for integration. Unity 6000.3.19f1 validation passed, with 120 distinct passing
focused checks across the recorded runs (audio muted).
New runs use `unified-accepted-moves-v3`. All 73 definitions now provide first
basic attacks at 2–3 moves and repeats at 2–4; most ability charges are 2–4 moves.
Warning/response windows, HP, hit damage and encounter composition remain the
existing baseline. Stagger thresholds rise to 60/70/80/90% of max HP by rank;
it disables one full future move and then grants five full immunity moves.
Damage keeps its white flash and numbers without moving the enemy sprite.

Swapping two specials is a valid action without a color match. Both bombs
activate from their swapped cells through the existing deduplicated clear path;
crystal combinations retain their established effects. Pins still block swaps.
Existing saved profiles retain their previous cadence, stagger and swap rules.
Start a new run to test the new balance. Research, rationale and validation:
[enemy pressure pass](Validation/ENEMY_PRESSURE_AND_SPECIAL_SWAPS.md).

These remain human-playtest tuning values; short automated samples cannot prove
whole-run difficulty, progression balance or physical-device feel.

## Main menu and settings presentation (2026-10-13)

2026-11-08: the user saved the revised layered main-menu room in LibreSprite and
approved production integration. `ArtSource/MenuUI/AliEditedBackground` preserves
the exact original, export hashes and verification evidence. The production
`Hall`/`HallTall` resources now show that edited room; all 360x640 authored pixels
are preserved, with a native paving continuation for tall phones. Existing menu
controls, wordmark, character animation, settings and navigation are unchanged.

The menu-art checksum guard now recognizes the exact committed and historical
user-local protected-file variants, with LF/CRLF normalization only. The former
false failure used an uncommitted-file snapshot as a universal checkout baseline.
All 54 native menu checks and both protected-file variants pass; unexpected
changes still fail. No underwater artwork changed. See
`ArtSource/MenuUI/validation/Preservation-Contract.md`.

On 2026-11-09 the user also approved integrating the complete Settings Stages
05–07 UI. The exact 37 modular PNG/LibreSprite sources are preserved in
`ArtSource/MenuUI/ApprovedSettings`. Home and every zone now share the approved
larger settings panel, preference rows, and centered green/gray/red action buttons.
Ali's edited hall, main navigation artwork, and shared light-gray battle controls
are unchanged. Existing controllers retain all preference/save/pause behavior.

The supplied main-menu/settings mockups now guide the shared non-zone UI family:
native violet dungeon hall and skull portal, silver/gold wordmark, silver rims,
purple gems, live selected character, and separate green/gray/red action faces.
Main-menu settings now exposes the same persistent Music/SFX/Reduced Motion/
Vibration preferences. Existing navigation, saved runs and exit confirmations
remain owned by MainMenuController and RunControlsUI.

Art guide v1.16 documents the direction; ArtSource/MenuUI contains the contract,
reference lineage, 54 editable native assets, and validation/review evidence.
The user approved the main-menu background and authorized merging PR #193 for
testing on 2026-10-12. The latest request replaces the pending PixelLab frame pass
with authorized extraction and cleanup in LibreSprite. Thirty-three native
button/frame exports now use the reference's sculpted silver trim, purple jewels,
skull crest, settings brackets and faceted toggles. Blank faces and alpha masks
are rebuilt at runtime-native dimensions; labels remain live Thaleah. Short
green/red actions use larger lettering. The background and wordmark are unchanged.
This refinement merged through PR #196, with evidence in
ArtSource/MenuUI/FrameRevision/README.md. A follow-up extracts the fourteen button
and settings icons plus the gear from the clean mockups, adds sampled stone/enamel
face texture, and limits dark icon insets to the three controls that use them in
the reference. Native canvas sizes and live label/hit-area layout are preserved.
Current follow-up evidence is in ArtSource/MenuUI/IconRevision/README.md.
The 2026-10-16 V2 background cleanup consolidates selected interior stone
highlights and mottling while preserving the original large shadow shapes,
38-color palette, scene geometry, focal artwork and UI. The first 693-pixel
microchip pass was judged too subtle; V2 and its source audit are in
ArtSource/MenuUI/RenderingCleanupV2/README.md. An editor-only capture check uses
the same character frame and records both unobscured environment and complete
menu views. The user approved integration and merging on 2026-10-17; PR #198 is
merged with native art, protected-edge checks and Unity evidence preserved.
Global art rules are unchanged.
No generation budget was used.
Board Feel 2 and enemy-pressure v3 retain their timing, feedback and replay behavior.
Known visual differences and measured validation are in ArtSource/MenuUI/REVIEW.md.
Physical-device touch and display checks remain user validation.

## Board and combat feel checkpoint (2026-10-12)

The user authorized the Candy Crush research recommendations, regression testing
and integration. Board Feel 2 shortens ordinary swap/refill pauses, aligns grouped
match sound/vibration with shatter, adds original nonrepeating sound variants,
protects important haptic impacts, and makes pointer-down, special creation and
blocker breaks clearer through existing presentation owners. Move ownership,
special gates, damage, energy and shield rules remain unchanged. Seconds-based
combat and interrupted old replay tapes preserve their prior timing.

[The implementation contract](BOARD_FEEL_2.md) records exact values and the opt-in
phase/frame/allocation capture. [Validation](Validation/BOARD_FEEL_2.md) separates
Unity evidence from physical-device vibration, listening and frame-pacing checks.
Those device/human checks remain outstanding; synthetic timing is not proof of
touch latency or preferred feel.

## Frostwake and new playables checkpoint (2026-10-11)

The playable/foundation pass merged through PR #190. The supplied pack established the Frostwake direction, an ice/Haldra
mechanic foundation, and two complete new player characters. Haldra's revised
Glacier Cleave gives three accepted moves to thaw a marked physical gem;
remaining ice controls damage and Bifrost adds Frostbite.

The branch adds board-owned ice snapshots and sequential player impacts, plus
Dungeon Attender and Ricochet ability runtimes. Focused checks cover board locks,
durability/card damage, ability spending/pause, ricochet repeats, ice cleanup,
Haldra damage bands/Frostbite and unified save/Continue. Final Unity validation
passed with 6000.3.19f1. There are 49 distinct passing focused checks, including
production casts in all four live zones, in-flight recovery for both new players,
portrait layouts, pause/death cancellation and legacy game-over recovery.
Both characters are selectable with production PlayerDefinitions, 12 motion
clips, marker/impact art, separate progression and six original short sound cues.
Native PNG/palette checks and runtime screenshots are recorded. Physical-device
testing and listening review of the temporary cues remain unperformed.
The user locked the friendly, fully yellow-eyed Minotaur with belt keys and
Kobold B's outfit with both eyes covered and the free hand behind his back,
and explicitly authorized animation and merging after validation.
The full Frostwake production pass merged through PR #191. All eleven user-approved enemy designs have
70 selected native motion clips, data-driven kits, weighted teaching/relief
encounters, three mountain scenery variants, stone/timber UI and a temporary
original music cue. Frostwake is registered as the fifth testing/travel zone.
Haldra retains the locked three-move Glacier Cleave and pauses basic attacks
through wind-up, held warning and release. Hunter, Champion and Troll use the
existing marked-gem response system. Existing zones keep their own content.
The Minotaur's eye-only correction uses darker amber with near-black contours;
all other character pixels and the Kobold are preserved.
Integration validation and source review are complete: 24 unique affected
checks pass on their latest executions, the required Unity validator passed,
and all three portrait captures were inspected with Editor audio muted.
See [production status](Frostwake/WORKLIST.md) and [executed evidence](Validation/FROSTWAKE_PRODUCTION.md).
The user subsequently approved all facial-color revisions for integration and
merge: solid dark human eyes (including Haldra and Champion), one blue wolf iris,
and warm beige Skald skin with gray hair/beard. Seven stills and 43 motion sheets
use those exact PixelLab corrections, with unchanged native scale, alpha, GUIDs,
clips and gameplay. Guide v1.15 records the decision; silver Haldra eyes and ivory
Skald skin remain rejected review history. See [face validation](Validation/FROSTWAKE_FACE_CORRECTIONS.md).
Enemy numbers, visit pacing, new scene composition and temporary music still
need human play/listening feedback. No device performance claim is made.
See [scope, decisions and validation](FrostwakePlayables/IMPLEMENTATION.md)
and [the locked native stills](../ArtSource/FrostwakePlayables/locked/APPROVED_DESIGNS.json).

## Character animation workflow and audit

The [production repair comparison](ArtDirection/CastMotionRepairs/Review.html) covers 17 expansion animations and the 23 clips behind the 20 cast-audit findings. The comparison includes the previous game drawings and the later Swordsman, Halberdier and Axeman review versions. The actual game resolves the repaired sheets through the existing controllers and sprite IDs.

The [character animation SOP](ArtDirection/Character_Animation_SOP.md) and [per-character source index](ArtDirection/Character_Animation_Sources.md) trace the current cast back to its production drawings. The [cast audit](ArtDirection/CastMotionAudit/Review.html) includes timed playback, finding-specific frames and repair proposals. The [expansion polish review](../ArtSource/SelectionExpansion/Motion/Review/Revision03/Review.html) compares the revised native artwork with the current Unity sources.

## Global art-direction audit (2026-10-11)

The canonical art guide is now v1.17.2, including the global menu and three-zone battle direction. Rattlebones is the explicitly designated
primary rendering/motion standard; Farmer and Pan Villager remain supporting
references. Royal Swordsman, Elven Mender, Orc Trailguard and Pearl Thief are
**proposed** complementary golden additions, awaiting user review.
[The reference register](ArtDirection/Golden_Reference_Register.md) identifies
current sources/hashes separately from historical approval records.
[The cast audit](ArtDirection/Audit2026-10/REPORT.md) covers 62 enemies/summons,
three players and two disabled Grand Delver alternates, with all bound sprite
states, scores and an offline review gallery. Main proposals are selective
detail simplification, Puffer inflated-face clarity and Snapvine death cleanup.
The user subsequently authorized enemy implementation and merge. The production
pass in `ArtSource/EnemyArtCohesion/` cleans up selected material clusters/faces,
repairs clipped props and effects, corrects west-facing motion and expands all
enemy canvases without resampling. It covers 64 forms and 2,951 sprites, retaining
all 353 clip files and sprite IDs. Rattlebones/player art and gameplay remain
unchanged. PixelLab production consumed 815 generations; 223 remained afterward.
The user rejected the resulting Puffer face edit; his original facial pixels are
now restored in every affected state, retaining west-facing poses and canvas fixes.
The follow-up facing audit corrected 85 remaining east-facing drawings in Smith,
Rail Switcher, Breakwater Captain, Briar Archer, Mender and Thornkeeper using
lossless full-pose reflections only. All other 2,866 drawings, including Puffer,
remain unchanged. This corrects the initial pass's incomplete all-west claim;
no further faces were repainted. The focused source player is
`ArtSource/EnemyArtCohesion/FacingReview.html`.
Native/export and exact-reflection checks pass after the corrections. The initial pass's Unity asset and
scene checks covered every drawing at 1080×1920 and 1080×2400; Unity was not rerun
for the art-only face or facing corrections, whose imports and clips are unchanged.
See [current verification](Validation/ENEMY_ART_COHESION.md)
for limits and the final regression record. Source review and automated checks
do not establish human art approval or physical-device acceptance.
Historical art checkpoint versions below describe earlier milestones; consult
the current guide/register before any new or resumed art work.

## Unified move-combat experiment (2026-10-08)

New runs in all five zones use `unified-accepted-moves-v3`. One accepted manual
action advances basics, specials and timed effects once after its full cascades.
Thinking, invalid swaps, menus, free skills and presentation consume no moves.
This is an approved experiment; numerical tuning remains provisional.

Specials resolve Boss → Miniboss → Special → Normal, then left/middle/right.
All ordinary due basics follow, allowing both actions when legal. Commands consume
their participants' opportunity; channels and Stagger suppress it. Existing mine
warnings that depend on the final response drill release after that drill under
the same input hold, in rank/slot order. Birth-action summons receive no free tick.

Haste uses the strongest source: `max(2, round(base interval / speed))` in v3; v2 saves retain ceiling rounding. A new buff
leaves at least one response move; expiry never refunds progress. All 73 enemy
definitions have explicit new-profile first attacks at 2–3 moves and repeats
at 2–4, preserving each authored sequence. Most specials charge in 2–4 moves;
existing response windows remain intact. See [the interval table](UNIFIED_MOVE_INTERVALS.md).

Stagger lasts one full future move, then five immunity moves. Partial meter stays
still while thinking and decays once only on an action without a qualifying hit.
Normal/Special/Miniboss/Boss HP thresholds are 60/70/80/90%; decay removes
10/7.5/5/3 damage-equivalent buildup. Rattled halves new buildup. Poison periodic
damage does not build it; existing feedback-producing ability damage still does.
Royal Decree affects five full future moves; Longer Reign adds one per stack.

New 24px PixelLab status icons use runtime outlined counters: moves, actual stacks,
or a neutral condition mark. Enemy sword and slot-sigil rows replace the large
attack text/radial/ability counter. Channel response moves use the same lower row,
in amber with an underline. Legacy saved profiles retain their original timing.
No old float attack timer is reinterpreted as an integer.

See [implementation and evidence](UNIFIED_MOVE_COMBAT.md). Human pacing and
physical-device acceptance remain separate from automated Unity evidence.
The [validation record](Validation/UnifiedCombat/README.md) contains 479 unique
passing automated cases, successful Unity 6000.3.19f1 validation, 20 actual UI
captures, and four bounded opening pacing samples. No wave-count changes follow
from those short samples.


- **Ironvein integration (2026-10-08):** The user authorized all eleven
  Ironvein pack phases on `codex/ironvein-excavation` and explicitly approved
  merging PR #183 on 2026-10-08.
  The playable fourth zone has thirteen enemies plus an independent turret,
  persistent 1/2/3-hit maturing stones, two charged full-lane drills, saved
  one-sequence ore power, Rattled and the Grand Delver's breakable Core cycle.
  The Bore Engineer's small drill stops at its first stone after exactly one
  durability hit, even on break. The optional single-remount experiment is
  implemented and tested but disabled in production data.
  Fourteen native stills, 108 clips, three modular cave scenes, industrial HUD,
  mechanism VFX and original temporary music/SFX are integrated for review.
  Forty-one weighted formations teach new kits with normal escorts and provide
  relief after milestones. Saved visit history, natural stone introduction and
  four-zone random crystal travel preserve global endless difficulty and run
  resources. Six actual handoffs verify source-zone cleanup and continuation.
  The 56 current mine/affected checks pass on their latest executions; three
  synthetic-input visits completed in 7.75–10.65 game minutes without stat
  overrides. Helpful drill opportunities were uncommon under that input policy.
  Four portrait/safe-inset captures and individual native measurements are in
  [the review evidence](Validation/Ironvein/README.md). Visual, listening, human
  pacing and physical-device review remain open. Final compatibility verification
  passed 157 cases without failures/skips; the required Unity 6000.3.19f1 validator
  passed after the mine Guide update. [PR #183](https://github.com/PlatFll/Dungeon-Matcher/pull/183)
  contains this milestone. Merge approval does not establish human art,
  listening, pacing or physical-device acceptance.
  See [current implementation](IronveinExcavation/IMPLEMENTATION.md),
  [phase worklist](IronveinExcavation/WORKLIST.md) and
  [executed validation](IronveinExcavation/VALIDATION.md).

- **Date:** 2026-10-08
- **Roster/endless milestone:** [PR #182](https://github.com/PlatFll/Dungeon-Matcher/pull/182) delivers the complete revision, including the channel-lifecycle and HP-scaling work completed before the usage stop. The user explicitly authorized its integration on 2026-10-08. It removes extra channel recovery, renames The Minister, restores sequential Judgment with native strikes/finisher, adds instant Forest roots and Warded, and makes Falling Bough fully cancel when any marked gem clears. Court now has finite oxygen reserves, instant independent coffers, royal pearl rotation, all-or-nothing Pressure Lance, Nacre Tribute/Fortified and restrained underwater motion effects. The provisional shared HP curve reaches 6× at wave 100 and 9× at 150; damage/timing data and disabled player-power correction remain. Final integration fixes Forest counter space, readable buff/weakness labels, coffer counts, duplicate AIR feedback and Puffer's retained inflation pause. All 149 combined regression cases pass on their latest affected execution; the Unity validator passed again before integration. Four portrait/safe-inset shapes have been captured and reviewed. No PixelLab generations were used. Merge approval does not establish physical-device, human pacing or visual approval of the new native art. See [the worklist](ROSTER_ENDLESS_REVISION.md), [validation](Validation/ROSTER_ENDLESS_REVISION.md) and the local `.utmp/RosterEndless/Review.html` gallery.
- **Drowned Court merged baseline:** [PR #180](https://github.com/PlatFll/Dungeon-Matcher/pull/180) merged on 2026-10-05. Fourteen marine identities have stills, native motion and data-selected kits; three coral-ruin compositions and marine gameplay UI are imported. Flood/AIR, temporary thorn snares, coffers, Queen rotation, three-zone travel and continuation are implemented. The testing picker includes Court; Bardley uses three sequential cracked explosions without bubble delivery. See [the Court contract](DROWNED_COURT.md). Production consumed 182/300 separately approved PixelLab generations, with the reserve untouched. Merge approval does not imply later art or temporary music has received visual/listening approval. Evidence and remaining device gates are in the Court validation record.
- **Previous validated milestone:** Fix the King's zero-counter stall in seconds-based combat, retain command ownership through recovery, reduce forest vine pressure and enlarge enemy ability counters. Implementation and merge authorized on 2026-10-04. Command reservations can start during the move coordinator's pause of autonomous basics; action holds and stagger still block them. Vine frontier additions are halved to two and growth coverage to twelve, with root placement preserved. Ability counters have larger containers above attack timers, clear of the attack countdown. Automated Unity runs mute Editor audio without changing player audio preferences.
- **Forest checkpoint:** [PR #176](https://github.com/PlatFll/Dungeon-Matcher/pull/176) is merged: seven locked designs have 39 motion clips and approved kits, including Treant C (Old Stump). Selected blockers are Wood A, Stone B, Chain A, Thorn A, Roots B/B and dense Vines B. See [the roster contract](Forest/EXPANDED_ROSTER.md). Existing crystal travel and combat timing remain in place.

- **Current integration:** The user authorized review and merge of all open PRs on 2026-10-01. The combined candidate includes Gideon / ChronoShutter (#169), finalized visuals and Thaleah (#170), and endless combat / enemy abilities (#171). Three older draft heads (#143, #146, #149) are already ancestors of main. Integration verification is recorded in `Validation/PR_INTEGRATION_2026_10_01.md`.
- **Release scope:** [#169](https://github.com/PlatFll/Dungeon-Matcher/pull/169), [#170](https://github.com/PlatFll/Dungeon-Matcher/pull/170) and [#171](https://github.com/PlatFll/Dungeon-Matcher/pull/171) add Gideon, the finalized HUD/Thaleah, combat feedback, approved enemy actions and endless combat. Integration corrects legacy text references and Developing Fluid's displayed grant. Windows save replacement now tolerates brief file locks while preserving exactly-once settlement and failure atomicity.
- **Current verification:** The status/sigil/Court revision merged in [PR #181](https://github.com/PlatFll/Dungeon-Matcher/pull/181) has **337 unique passing affected checks**, with focused checks before broad regression and affected reruns after final corrections. This includes the eighteen-handoff soak, continuation, Bardley, King, forest and Court regressions. The mandatory Unity validator passed with 6000.3.19f1 and muted Editor audio. All four required portrait/safe-inset variants have final captures. See [revision evidence and limits](Validation/STATUS_SIGILS_COURT_REVISION.md). The merged Court milestone previously passed 213 affected cases and checked 300 native/GUID exports; see [Court evidence](Validation/DROWNED_COURT.md). Counts across milestones overlap. The historical broad production baseline's 34 lifecycle/audio failures remain separately documented. Human visual/music/pacing approval and physical-device testing remain open.
- **Previous main baseline:** PRs #159–#168 were integrated on 2026-09-27, including level reset/shared mastery, backgrounds and the accepted grounded cast family. See [reset and mastery verification](Validation/CHARACTER_RESET_MASTERY_UNLOCKS.md) and [background evidence](Validation/DUNGEON_BACKGROUND_REFINEMENT.md). The stronger #164 motion remains rejected; #165/#166 corrections and subsequent approved action clips are authoritative.
- **Art sources:** `ArtSource/` contains editable sources and production manifests; `Docs/ArtDirection/Dungeon_Matcher_Art_Direction.txt` remains the durable direction guide. The user's open Unity checkout and unrelated uncommitted work are preserved separately from the reviewed release.

### What this document is

This file is:

- the quickest authoritative **project orientation and current-state map**;
- a summary of the game fantasy, gameplay loop, pacing, balance model, visual identity, implemented systems, current risks, and next work;
- a pointer to the detailed design/architecture/balance documents that own exact rules and tables;
- the place to record intentional temporary development overrides so future work does not accidentally “fix” them.

### What this document is not

This file is **not**:

- a replacement for `GAME_DESIGN.md`, `PROGRESSION_PACING.md`, `ARCHITECTURE.md`, or detailed balance tables;
- a complete changelog;
- proof that an implementation is correct merely because it is listed here;
- permission to silently resolve a conflict between code, serialized Unity data, and design documentation.

If this summary disagrees with a detailed authoritative document or the current implementation, inspect the discrepancy and report it before changing behavior.

### Update rule for future assistants

After any meaningful project change:

1. Update **Last updated / current milestone / active PR or branch**.
2. Move finished work into **Implemented now**.
3. Remove or rewrite stale descriptions rather than preserving obsolete wording.
4. Update **Intentional temporary overrides**.
5. Update **Known risks / unresolved tuning**.
6. Update **Next priorities**.
7. If the detailed mechanic itself changed, also update its owning design/architecture/balance document.

Do not make this file a diary. It should always describe **the game as it exists and is currently intended**.

---

# 1. One-paragraph game definition

**Dungeon Matcher** is a portrait mobile pixel-art **match-3 dungeon battler / run-based progression game** built in Unity. The player is not the adventurer: the player is one of the dungeon’s monsters/denizens defending a powerful magical artifact while increasingly serious outsiders invade the dungeon. The player matches gems to damage enemies by weakness, heal through affinity, charge character abilities, create special gems, and manipulate the board. Enemies attack in real time and increasingly interfere with the board. Runs are shaped primarily by temporary card choices, while permanent character levels provide a stronger starting floor. Gold earned from runs funds character progression and optional consumables. The opening narrative escalates from locals to guards, knights, royal forces, and finally the King; later content is intended to expand into the Adventurer Guild and the wider fantasy world.

---

# 2. Core player fantasy and tone

## Fantasy

The core reversal is:

> **You are what adventurers normally fight.**

The dungeon contains something powerful enough that the outside world gradually takes the threat more seriously. The enemy roster should therefore feel like an escalating response to the player’s continued survival rather than an arbitrary list of stronger stat blocks.

The opening escalation is locked at a high level:

**LOCALS / VILLAGERS → GUARDS → KNIGHTS → ROYAL FORCES → THE KING → ADVENTURER GUILD → WIDER FANTASY WORLD**

The King is the climax of the current supported opening arc. Guild/post-King content is future work.

## Tone

The game should be:

- charming, readable, slightly spooky and magical rather than grim;
- whimsical enough for memorable enemies and characters;
- visually cohesive with a retro/indie pixel-art feel;
- mechanically clear even when enemy combinations become chaotic;
- satisfying and snappy rather than slow or over-animated.

Humor and personality are welcome, but they should not make threats unreadable.

---

# 3. Visual identity and UI direction

## Pixel-art identity

Current visual direction:

- portrait mobile presentation;
- crisp pixel-art characters, gems, frames, obstacles, icons and dungeon scenery;
- dark purple / violet / indigo dungeon-stone framing and masonry;
- very dark backgrounds with warm orange fire/torch accents;
- jewel-tone gems with strong color separation and readable silhouettes;
- cute/stylized monster proportions rather than realistic anatomy;
- short, snappy animation cycles instead of highly fluid animation for its own sake;
- gameplay readability takes priority over decorative noise.

The current player cast includes the crowned skeleton **Sir RattleBones / RattleBones**, the green slime bard **Bardley**, and brass photographer automaton **Gideon Glass**. Gideon's selected reference and native source are in `ArtSource/GideonGlass/`; the earlier simplified redraw was rejected and is superseded. His 64×64, 16-color right-facing design preserves the large hat/feather, blue lens eye, split coat and thin cane. His nine-frame idle uses 130 ms exposures; cast/hold/recovery use dedicated clips. Their silhouettes and personalities should remain distinct.

## Combat-animation art checkpoint

The prior four-idle integration is on unmerged [PR #159](https://github.com/PlatFll/Dungeon-Matcher/pull/159). The current action pass is on unmerged [PR #160](https://github.com/PlatFll/Dungeon-Matcher/pull/160), stacked on that branch. Idle sources remain nine 64×64 frames at 130 ms (1.17 seconds). Farmer now uses the user's own subsequent LibreSprite adjustment, preserved exactly. Pan Villager's approved head/body rhythm and scarf-tail polish and Rattlebones' idle are unchanged.

`ArtSource/CombatActions/` adds Farmer's rigid pitchfork thrust, the supplied Pan Villager overhead pan strike with its clipped disk completed, and polished/recolored Bardley and Rattlebones ability casts. Auto-attacks use eight frames / 680 ms with the visible hit at 320 ms (frame five); player casts use ten frames / 880 ms. The persistent source guide is [ArtDirection/Dungeon_Matcher_Art_Direction.txt](ArtDirection/Dungeon_Matcher_Art_Direction.txt), now v1.5. The same approved palettes and pixel material treatment apply across every frame.

All four idles and both player casts now stand at source row 63 in full 64×64 rectangles. Bardley's idle moves down exactly 12 pixels, without changing any drawing or losing pixels; this supersedes the previous idle-only 64×52 Unity crop. Farmer/Pan attack canvases expand symmetrically to 96×64 while retaining the same 64-pixel body scale and fixed floor/center.

The existing definition-selected controllers own idle/action playback. Accepted player activations emit one cast cue; persistent effects and rejected casts do not repeat it. Farmer/Pan use the existing enemy impact/damage flow with the clip's hit event, protected against duplicates, pause and cancellation. Their authored sprite movement replaces the generic UI lunge. Ability gameplay effects, board resolution, HP/shield rules and balance numbers are unchanged. See [the action source notes](../ArtSource/CombatActions/README.md) and [validation record](Validation/COMBAT_ACTION_VALIDATION.md). Earlier idle-pass evidence remains historical and does not describe the later user-edited Farmer or the new Bardley baseline.

The 2026-09-21 local-enemy pass extends the animation checkpoint above: Miner, Basket Villager (berries farmer), and Barricade Villager now have matching material palettes and nine-frame idles. All three have eight-frame attacks with damage on frame five; Miner and Barricade Villager have ten-frame abilities with board contact at 360 ms. The Miner swings sideways to attack and leaps into a ground strike to mine. Basket Villager gathers/releases a berry with no travelling projectile. Barricade Villager uses an axe attack and a compact kneeling plank-set ability. Sources and exact exports are in `ArtSource/LocalEnemies/`; the current guide is v1.5. Fixed 96×80 Miner canvases and 64×64/96×64 villager canvases preserve source scale and bottom-center alignment. The pixel UI presenter compensates taller canvases without moving the shared battle-floor anchor; every pose is checked for health-bar clearance after portrait resizing. Earlier four-character art remains unchanged. Ability contact/recovery extends the existing actor action ownership and authoritative board queue; HP/shield, special cadence, caps and balance are unchanged. See [local-enemy verification](Validation/LOCAL_ENEMY_ANIMATIONS.md).

The follow-up refinement on PR #161 uses the newly supplied LibreSprite idle drafts for connected head pitch, eye closure, shoulder changes and torso compression in all three local-enemy idles. It also improves the builder axe windup/follow-through and corrects the kneeling leg locally. The current presentation pass repairs disconnected candle/boot pixels, preserves the basket as a rigid carried prop, articulates the berry throw and rounds the builder's folded rear boot. Ready poses, palettes, dimensions and impact times remain unchanged. Earlier four-character art and the Miner's action drawings are preserved.

## Current presentation and feedback checkpoint

**Combat presentation (2026-10-01):** Normal, Special and Miniboss rank badges now use lime, cyan and amber respectively, preserving their silhouettes and dark outlines. The existing Boss badge is retained. Shield uses a separate six-pixel track below the HP frame. New attacks and approved abilities are tracked under `ArtSource/EnemyAttacks/`. The King uses a two-handed column-then-row Royal Gold strike with no intermediate refill. The Shield Knight raises his shield before the blue grant pulse. Other accepted concepts use their existing ability owners and shared board queue. See `Validation/ENDLESS_COMBAT_POLISH.md` for executed evidence.

**HUD, typography and effect feedback (2026-09-29):** Bottom HUD now shares the player panel's dark tiled treatment. Energy is a bar with centered ability/supply controls. New PixelLab potion, bomb and bright borderless tile states have editable native sources in `ArtSource/HudTypography/`. Thaleah covers all runtime text; healing is green, shield changes blue, damage white and poison dark green. Beneficial numbers subscribe to actual actor events, retain clamping, rise above actors and fade through the existing pool. See [validation](Validation/HUD_THALEAH_FEEDBACK.md).

**Finalized visuals v2 — review candidate (2026-09-28):** `Game.unity` now selects
`Dungeon_Finalized` through the existing background controller's optional prefab
reference. The native 512×384 modular scene and shared purple UI family live in
`ArtSource/FinalizedVisuals/`. Player/enemy bars use a universal heart and four
category badges; HP remains red and ability energy teal. Existing menu and
runtime labels use TextMeshPro. The source manifest records PixelLab lineage,
127 editable exports and pending visual approval. See
[validation and screenshots](Validation/FINALIZED_VISUAL_TARGETS_V2.md).
Current cast, animations, gems, locked board frames and gameplay rules are
preserved. The background-only checkpoint below describes the earlier pass.

The working guide is v1.9. `ArtSource/TileVfx/` preserves the four supplied LibreSprite effects and exports thirteen-frame, 390 ms tile bursts. Actual cleared tiles receive centered generic, poison, healing or shield effects at shatter; the existing board pipeline still owns gameplay and refill timing. `ArtSource/Presentation/` retains its earlier native props, consumables, menu doorway and pink-gem title logo. The current battleground and masonry sources are in `ArtSource/Backgrounds/`: cool stone wall/floor modules, subdued dungeon dressing and a dark 128×128 repeat. They replace only the selected background composition and existing surround resource. The existing battle tilemap prefab, mask, sorting and layout owners remain authoritative. No runtime, character, animation, gem, frame, menu, VFX or sound change is part of this background pass. See [background validation](Validation/DUNGEON_BACKGROUND_REFINEMENT.md) for compile, asset and actual-scene checks at 1080×1920 and 1080×2400; physical-device review remains separate.

Thirteen original short combat sounds cover grouped gem matches/landings, explosions, poison, hits, healing, shields and abilities. A bounded six-voice mix prioritizes impacts and player casts. Android/iOS haptics provide short grouped landing/impact/cast pulses with independent persistent vibration control. Feedback is suppressed during pause, focus loss and snapshot restore/replay. Physical-device vibration feel and speaker/headphone mix approval remain outstanding. Current validation evidence is recorded in `Docs/Validation/DUNGEON_PRESENTATION_POLISH.md`; previous pass evidence remains historical.

## Remaining-cast source checkpoint

The user rejected the stronger remaining-cast correction as worse. Those files
remain preserved under `ArtSource/RemainingCast/` as a rejected candidate, not as
approved motion references. Passing numerical art checks did not establish the
desired feel. Rattlebones is still the unchanged motion authority.

The user accepted the restored guard style and requested it across the opening
enemy cast. Nineteen idles from Miner through King now use this restrained cadence
and are assigned in Unity. Crossbow Guard's lower weapon contour and moving joins
are repaired. Miner, Basket Villager and Barricade Villager now use coordinated
head/body settling and low-pose blinks over anchored boots. The other three guards
are unchanged. Town Marshal, four knights, six royal units and King use
`ArtSource/RemainingCast/SelectedIdles/`; the enlarged royal helmets are retained.
Guards and local workers keep their existing source folders. All ready poses and
palettes are preserved; local attack/ability art and gameplay timing are unchanged.

The existing importer/controller/definition presentation path remains authoritative.
Unity compile and actual-scene playback/pause checks passed, including all 171
poses at 1080x1920 and 1080x2400, fixed centers/floors, integer texels and mask/HP
clearance. No device test was performed. The guide is v1.8. Rattlebones, Farmer,
Pan Villager, Bardley and Minotaur remain outside this refinement.

See [selected sources](../ArtSource/RemainingCast/SelectedIdles/README.md) and
[family integration checks](Validation/GROUNDED_ENEMY_IDLE_FAMILY.md). Prior
guard restoration and rejected correction records remain historical evidence.

## Locked/preserved art direction

- Existing gem identity and major frame language should be treated as established unless the user explicitly requests a redesign.
- Pixel art must remain sharp under the current Point-filtering / pixel-grid presentation rules.
- Do not stretch source sprites simply to make layout fit.
- Gameplay VFX should explain cause/effect, not hide the board.

## Text

Game text and numbers use **Thaleah Fat by Tiny Worlds**, with a Point-filtered monochrome TextMeshPro atlas. `UiTypography` remains the shared font authority; `PixelTextFitter` fits whole screen-pixel glyph sizes to each container. Labels remain runtime text, including wave counters, buttons, HP and combat feedback.

## Current HUD direction

The battle screen uses:

- chapter/wave information in the top HUD;
- player and enemy combat presentation above the board;
- a square match-3 board as the visual/gameplay center;
- the active ability in the bottom-center HUD;
- **Health Potion on the left** of the ability button;
- **Bomb consumable on the right**;
- safe-area-aware framing for portrait devices and cutouts.

Detailed layout ownership lives in `Docs/ARCHITECTURE.md`.

---

# 4. Core gameplay loop

## Meta loop

1. From the main menu, select a character / inspect character progression.
2. Spend shared Gold Coins on that character’s permanent level if desired.
3. Configure unlocked Gem Mastery choices.
4. Buy/equip optional Potion and Bomb consumables in the Shop.
5. Start a run.
6. Progress through waves, choosing run cards at milestones.
7. Continue past the King until death or an explicit End Run.
8. Receive Gold based on completed progress and milestone rewards.
9. Spend Gold, change build preparation, and run again.

The desired emotional loop is:

> “I know why I lost, I earned something useful, and one more upgrade, better decision, or different build could get me farther.”

## Battle loop

1. Player performs a legal gem swap.
2. The board resolves matches, created specials, special chains, clears, cascades, refill, and reshuffle.
3. Rewardable clears drive weakness damage, affinity healing, and ability energy according to their clear source/context.
4. Only after the player’s accepted board action fully settles may turn-counted enemy pressure queue board mutations.
5. Enemy auto-attacks provide separate real-time pressure.
6. Defeating all active enemies completes the wave.
7. The next wave cannot damage or mutate through stale callbacks from the old encounter.
8. At specified milestones, the run pauses for a card choice before progression continues.

One accepted board action must always resolve as one coherent authoritative sequence.

---

# 5. The four contributors to run performance

Dungeon Matcher deliberately separates four sources of success:

1. **Permanent character level = power floor.**
2. **Run cards = build trajectory / run-to-run identity.**
3. **Player skill = efficiency.**
4. **RNG = the situation the player adapts to.**

These must complement rather than replace each other.

Permanent progression should help a casual player overcome an earlier soft wall, but it must never become a hidden permission gate. A skilled low-level player with strong planning, special-gem setup, targeting and card choices must be allowed to outperform expectations.

Do not dynamically inflate enemies merely because the player is strong or clearing quickly. Strong builds are allowed to feel strong.

---

# 6. Pacing philosophy

The game should be **brisk, replayable, and suitable for multiple attempts in a session**, without forcing every run to be equally short.

Balance v1 experience targets are currently:

| Experience | Target |
| --- | --- |
| Beginner failure | ~2–4 minutes |
| Ordinary repeat attempt | ~4–8 minutes |
| Regular wave | ~12–24 seconds |
| Pressure formation | ~20–35 seconds |
| Miniboss formation | ~30–50 seconds |
| King formation | ~45–80 seconds |
| Successful opening arc including choices/transitions | ~10–14 minutes |

These are **review targets, never forced timers**.

Difficulty should rise in pulses:

**introduce → practice → combine → spike → breathe → checkpoint**

Later waves should become difficult through:

- stronger enemy combinations;
- target-priority conflicts;
- board manipulation;
- interacting abilities;
- timing pressure;
- learned mechanics being recombined;

—not primarily through giant HP pools.

Detailed progression authority: `Docs/PROGRESSION_PACING.md`.

---

# 7. Characters and permanent progression

## Current playable characters

### RattleBones

- Skeleton dungeon defender.
- Current Balance v1 Level 1 HP: **100**.
- Current Balance v1 Level 1 gem damage: **11**.
- Active ability: **Royal Decree**.
- Intended to be a more traditional/directly readable combat baseline than Bardley.

### Bardley

- Green slime bard/musician.
- Current Balance v1 Level 1 HP: **80**.
- Current Balance v1 Level 1 gem damage: **10**.
- Active ability: **Cracked Gems**.
- Cracked Gems targets ordinary gems first, cracks them, then resolves 3×3 explosions and established special/crystal interactions.
- Current Balance v1 cracked-center base damage: **20** before permanent/run modifiers.

### Gideon Glass

- Brass automaton photographer; his camera is his eye.
- Initial Level 1 HP **90**, gem damage **10.5**, shield cap **40**, Sapphire affinity.
- **ChronoShutter**, cost **100**: photograph board/refill state, play five accepted manual moves, finish resolution, then restore the photograph while retaining combat gains.
- Enemy/combat time, damage, healing, shield, energy, rewards and deaths persist. Normal matching continues to charge energy. Encounter completion and death cancel the photograph; Continue preserves active phases and the remaining move count.
- **Long Exposure** adds one move. **Developing Fluid** grants 10 shield once per successful rewind. Both are one-stack Epic character cards. Starting numbers need human balance feedback.
- Detailed rules are in `GAME_DESIGN.md`; board ownership and save compatibility are in `ARCHITECTURE.md`.

### Dungeon Attender Minotaur and Kobold Gunner

- Dungeon Attender: kind yellow-eyed labyrinth guard, belt keys, Amber affinity;
  level 1 HP 120, gem damage 10, shield cap 50. **Labyrinth Charge** costs 90:
  leap, marked landing, then seven total orthogonal collision/travel steps.
  Surviving barriers cause a visible rebound and retry, using ordinary damage.
- Kobold Gunner: both eyes covered, teal capelet, one revolver, Ruby affinity;
  level 1 HP 85, gem damage 10, shield cap 35. **Ricochet** costs 90 and makes six
  ordered board impacts with one possible enemy follow-up each. **By Ear** adds
  5 per prior hit on that enemy in the same cast, capped at +15 before modifiers.
- Both have native idle, ability/recovery, hit and defeat animation, board VFX,
  original temporary SFX and independent permanent progression. Numerical tuning
  and listening feedback remain provisional; see the implementation record.

## Permanent levels

- Each character levels **independently**.
- Characters offers a confirmed **Reset to Lv 1** action for the selected character between runs. Other characters, gold, inventory, records and earned account unlocks stay; upgrade gold is not refunded. A saved run blocks reset.
- Shared Gold Coins pay for level-ups.
- There is no XP gate in Balance v1.
- Current level cap: **20**.
- Permanent levels raise health, gem damage, ability damage and shield capacity according to character-specific growth.
- Permanent stats must be recomputed from immutable base data; never repeatedly multiply already-modified runtime values.
- Run cards remain temporary and must not become permanent character data.

Current exact tables and cost formula live in `Docs/BALANCE_V1.md`.

---

# 8. Intentional temporary development overrides

These are **not bugs** unless the user explicitly changes direction.

## Permanent Dungeon-first starts (2026-11-18 refinement)

New runs and retries begin in Dungeon.
Continue preserves the saved zone/state. The temporary menu picker and same-zone
Retry behavior are retired. Explicit Editor-only starting-zone requests remain
available for isolated diagnostics, with saved checkpoints taking precedence.
Random eligible travel after the first visit is unchanged; Dungeon can return
randomly, never because of a fixed wave. This is permanent gameplay direction.

Dungeon's provisional zone pulse breaks one or two safe ordinary cells every four
accepted moves. Holes return after two more moves; special gems, chains, warnings
and structural safety limits are respected. Environment deadlines persist across
waves, rewards and saves. Travel clears vines/roots and restores zone holes under
smoke; it never adds a free clear reward. Royal Arbalist is now a Special disruptor
with two chains per four-move cast and a two-owned cap. Other basic damage and
attack intervals retain their current values.

Forest growth tuning now adds at most two frontier vines per pulse (previously
four), plus its one edge seed, with a twelve-overlay growth cap (previously
twenty-four). Cadence stays at two accepted moves; Surge shares the reduced
frontier budget. Root placement retains all four adjacent vines. Existing saved
overlays are preserved, and growth waits until coverage falls below the cap.

The Editor-only Forest menu starts or resumes a separate save under
`.utmp/ForestPlaytest`. Twenty-two formations loop indefinitely using six starter
kits and seven approved additions. New basics count seconds and abilities count moves; older forest saves keep
their profile. Buffs, stagger, poison and supplies retain prototype move durations.
This isolated fixture loop remains separate from the temporary menu picker. Modular art and native battle motion are
implemented for review. The original forest cue is explicitly temporary and needs
listening approval. Full content must
support substantial visits without forced waits, power scaling or HP padding.
The connected live zones are Dungeon, Magical Forest, Drowned Court, Ironvein Excavation and Frostwake Peaks. Travel follows 100 Resonance plus the completed same-zone capstone and settled drafts. Global depth and unified move clocks continue. Older isolated forest fixtures retain their loop. Existing roster/art contracts remain unchanged; substantial-visit pacing needs Stage 10 evidence.

## Bardley production balance (testing override retired)

The user explicitly retired the 1-energy testing override on 2026-09-15. The committed Cracked Gems cost is **80**, with three sequential 20-damage cracked centers and a **50% shared cast-refund ceiling**. The 2026-10-04 revision removes bubble delivery and keeps the board held through all three beats before refill. At effective cost 64, the complete cast returns at most 32 energy. Every character starts a fresh run with an empty ability bar. Continue restores saved energy. These are production control values for human tuning, not a reason to force an early defeat.

Energy cards are eligible at normal costs. Tests may use isolated low-cost fixtures but must not restore a testing override to the production asset.

## Global font

Thaleah Fat is the approved global face (2026-09-29). The unmodified TTF and attribution are in `Assets/_Game/Fonts/Thaleah/`. The static bitmap atlas uses a native 16-point em, Point filtering and a bitmap shader. Runtime fitting preserves integer physical glyph scales; long guides scroll at a readable size. All game-owned TMP scene/prefab references and the TMP default use Thaleah. The raster logo remains authored brand artwork.

## Supported run endpoint

The run spans all five existing zones until death or explicit End Run. King rewards remain exactly-once account events, but the King is optional. Each visit offers cards at Resonance 12/40/70 and travels after 100 plus full capstone completion. Guild content remains future work.

---

# 9. Gem weakness, affinity, energy and abilities

## Enemy weakness

Each active enemy has an assigned gem-type weakness. Rewardable cleared gems damage enemies whose weakness matches that gem color.

## Player affinity

The player also has a gem affinity. Affinity is independent from enemy weakness and can trigger character-side effects such as healing.

## Energy

Energy generation, storage and spending are separate systems.

- Ordinary rewardable match/special clears can generate energy according to their context.
- Ability-source clears do not automatically generate energy.
- Explicitly player-owned explosion paths may retain special-energy entitlement where designed.
- Energy is spent only after the ability runtime accepts activation.
- Rejected casts cost nothing.

## Ability architecture

Abilities use generic definitions/runtimes. Character-specific rules must not be hard-coded into the shared board controller. Abilities request board-owned work when they manipulate gems.

Detailed ownership rules: `Docs/ARCHITECTURE.md`.

---

# 10. Gem Mastery and special-gem progression

Gem Mastery unlocks are shared across the account. Saved shape choices belong to the selected defender.

Fresh-profile state:

- Color Crystal is available from the start. Its board and equipment art shows the free-standing merchant rainbow gem with a diagonal white glint.
- It has no separate levels.

Color Bomb is the only initial five-gem reward. Four-gem matches still create Row and Column bombs from level 1. Further rewards unlock as follows.

- Complete the Dungeon tutorial to earn Healing Bomb.
- Reach level 7 with any defender to earn Poison Bomb.
- Reach level 15 with any defender to earn Shield Bomb.

Reaching the threshold on **any one character** unlocks it account-wide and makes it selectable in Gem Mastery for every character. Earned unlocks remain available after a level reset; previously earned access is preserved when thresholds change.

Locked shapes must still behave safely and reward ordinary matching rather than becoming dead inputs.

Valid explicit legacy mastery selections are preserved through migration.

---

# 11. Run cards

Cards are intended to be the **main reason two runs with the same character and permanent level feel different**.

Current implementation:

- 29 card definitions: the previous 27 plus Gideon's Long Exposure and Developing Fluid.
- Draft offers up to three distinct eligible cards.
- Draft RNG is separate from encounter RNG.
- Cards reset with the run.
- Card eligibility can depend on character, ability, permanent shared unlocks, equipped mastery and meaningful mechanic availability.
- Cost/energy cards are eligible for production Bardley at cost 80. Generic eligibility still excludes dead energy choices in isolated low-cost test fixtures.

Current card milestones are **12, 40 and 70 committed Resonance per visit**, each after safe combat settlement. The old wave sequence 2/5/9/13/17/21/25/28 is historical and is not used by live travel-enabled runs.

Desired build identities include:

- gem/cascade offense;
- directional bomb chains;
- poison/sustained pressure;
- shield/survival;
- ability/energy specialization;
- boss specialization;
- character-specific ability builds;
- high-risk/high-output builds such as Glass Cannon.

Strong builds are allowed to clear faster. Do not secretly normalize them through adaptive enemy scaling.

Exact current card values/rarities/caps/eligibility: `Docs/BALANCE_V1.md`.

---

# 12. Shield system

HP and shield are separate resources.

Current Balance v1 direction:

- Player Level 1 shield cap: Bardley **40**, RattleBones **45**.
- Shield cap gains **+3 per permanent level**.
- Shield Bomb grants **25 + 2 per permanent level** before run-card modifiers.
- Aegis Reservoir increases both Shield Bomb grant and shield cap so its benefit is not lost against an unchanged cap.
- Existing mitigation applies once when shield was present at the start of a damage instance. That shield gates the entire hit: shield break never overflows into HP. A subsequent independent hit can damage HP. This applies to both player and enemy shields.
- `CombatAmounts` rounds final damage, healing, shields and actor HP to multiples of five (positive minimum five, nearest step after modifiers). Legacy combat snapshots normalize these resources on restore. Internal fractional scaling coefficients, energy, economy and board-obstacle durability remain separate.
- A compact cyan shield track sits below the HP frame; HP text and rank remain visible.
- Enemy shield users have their own grants/caps and must remain counterable; shielding must not create indefinite stalemates.

Exact numbers remain balance data and should be tuned from real play evidence.

---

# 13. Gold economy

Gold Coins are the shared account currency.

Gold currently pays for:

- permanent character level-ups;
- Health Potions;
- Bomb consumables.

There is no premium currency or XP requirement in Balance v1.

Current reward model pays for completed run progress rather than enemy farming:

- completed waves;
- milestone completion;
- King completion;
- personal-best progress;
- first King clear.

No ordinary kill or summon farming income is used.

The run journal settles rewards exactly once on death or explicit End Run/Retry. King defeat records its reward flags without settling or stopping the attempt. Suspend and current-version interruption preserve the same attempt; only legacy journals without combat state settle on load. Partial unfinished waves pay nothing.

The economy goal is:

- early failed runs usually fund a meaningful early improvement;
- mid progression takes several decent runs;
- deep runs pay better in total and generally in gold/minute than deliberately farming shallow content.

Exact formula and level costs: `Docs/BALANCE_V1.md`.

---

# 14. Consumables and Shop

The mouse merchant sells five supplies from a fixed counter above a scrolling catalogue. The shopkeeper hums while browsing, comments on the purchased item and waves before ducking out when the player leaves.

| Potion slot | Gold | Effect |
| --- | ---: | --- |
| Health Potion | 18 | Restores 35% of maximum HP |
| Shield Potion | 22 | Grants up to 25 shield for three completed moves |
| Mega Potion | 42 | Restores full HP |

| Bomb slot | Gold | Effect |
| --- | ---: | --- |
| Bomb | 24 | Clears the confirmed 3×3 area |
| Color Bomb | 48 | Clears playable gems of the confirmed color |

Each slot holds one equipped item. Buying adds to persistent stock. Starting a standard run loads up to three uses of each equipped item. Accepted uses spend a charge and one owned item atomically. The two slots retain independent cooldowns and their selected items through Continue. Legacy loadouts default to Health Potion and Bomb.

---

# 15. Enemy taxonomy and encounter philosophy

## Taxonomy

Do not conflate these concepts:

- **Rank** = mechanical complexity/importance (Normal, Special, Mini-boss, Boss, future Hero).
- **Faction** = locals, guards, knights, royals, Guild, etc.
- **Race/species** = human, dwarf, slime, etc.
- **Combat role** = attacker, support, disruptor, summoner, defender, etc.

Rank is about encounter importance and mechanical load, not species or faction.

## Enemy pressure

Enemies should increasingly create behavior-based pressure and board manipulation.

Some waves should feel temporarily puzzle-like because the board has meaningful constraints, but Dungeon Matcher remains a dynamic battler rather than a sequence of fixed handcrafted puzzles.

Enemy interference must remain:

- readable;
- reversible/counterable where appropriate;
- bounded by placement/cap rules;
- queued only at safe board-resolution points;
- unable to create permanent softlocks through ordinary legal behavior.

Mini-bosses and bosses should generally use their mechanics more deliberately and powerfully than introductory Specials. “Smarter” means bounded, understandable targeting heuristics—not omniscient cheating.

---

# 16. Teaching-before-testing philosophy

Important boss mechanics should usually be foreshadowed by simpler enemies before the boss combines or escalates them.

The preferred learning rhythm is:

1. Show a simple mechanic.
2. Let the player practice against it.
3. Combine it with another pressure source.
4. Let a miniboss/boss test mastery with a stronger or more deliberate version.

This is inspired by good action/platformer encounter teaching: the player should recognize the language of a mechanic before a boss weaponizes it.

It is a guiding rule, not a requirement that every boss move must appear identically beforehand.

---

# 17. Current encounter generation and opening arc

Live travel-enabled runs use the five-zone Crystal Resonance director inside
WaveController. Global depth tiers begin at 1/6/13/25/45, provisionally. Normal
whole-formation budgets are 4/6/8/11/12, with at most three actors, two disruptors
and one support. Each ZoneDefinition declares eligible members, tier weights,
coherent ordinary recipes and complete capstone budgets. New pressure mechanics
receive small first formations. Named leaders are once per run; the King's
required Minister is the explicit escort exception. No leader is guaranteed.

The 78–88 saved approach threshold schedules the next current-zone formation,
not a teleport. Repeatable elite reserves prevent exhausted named pools from
softlocking travel. Local waves and old milestone windows remain historical
fixture inputs only. Exact data and limitations: [matrix](CrystalResonance/ENCOUNTER_MATRIX.md).

---

# 18. Current implemented opening enemy set

Balance v1 currently tunes **21 implemented enemy definitions** through the King:

- Farmer
- Basket Villager
- Pan Villager
- Miner
- Barricade Villager
- Town Marshal
- Spear Guard
- Crossbow Guard
- Barricade Guard
- Siege Sergeant
- Knight
- Spear Knight
- Shield Knight
- Knight Captain
- Royal Swordsman
- Royal Lancer
- Royal Arbalist
- Royal Standard Bearer
- Court Mage
- The Minister
- King

Endless waves reuse this roster after the King; the larger post-King roster and new factions remain future content.

---

# 19. Board-pressure mechanics and current rules of thumb

The current game includes or supports:

- mined holes;
- barricades;
- movable chains/pins;
- Court Mage freeze-style pins;
- Royal Standards;
- warning markers and delayed royal attacks;
- summons/escorts;
- enemy shielding;
- poison and other special-gem effects.

Crossbow Guard, Royal Arbalist and Knight Captain share the falling/movable chain
family. Arbalist adds two chains per use; Guard adds one, and Captain tops up to
three. Their quantity/cadence and ownership caps remain definition data.

Current Balance v1 structural safety direction includes:

- bounded mined/barricaded cells;
- bounded total pinned/frozen capacity;
- board legality checks before structural placements;
- queued mutations after board settlement;
- cleanup tied to correct ownership/lifetime.

Do not introduce direct obstacle dictionary mutations from enemy scripts.

---

# 20. Menu, settings and audio state

Current connected UI flow includes:

## Main menu

- Play / Continue with the saved character and board
- Characters
- Shop
- Gem Mastery
- Options for Music, SFX, Reduced Motion and Vibration
- selected or saved character presentation
- shared Gold display where relevant

## Characters

- four roster cards choose the character for a new run. The stats preview plays the selected battle idle with the character standing on the chamber dais;
- independent level display;
- level, HP, base damage per gem, direct ability damage, energy cost and shield cap use production character data;
- next-level improvements;
- level-up Gold price;
- affordability/max-level handling;
- confirmed reset to level 1 for the selected character, disabled during a saved run;
- the Cards tab browses the run-upgrade catalog for this character; Special Gems opens the existing mastery editor and Back returns to the roster;
- small level-up feedback/VFX.

## Shop

- five supplies across the potion and bomb equipment slots;
- purchase quantities;
- owned stock;
- Equip/Unequip state.

## In-run settings

Top-right settings control with:

- Resume / close
- Suspend to Menu (preserves the exact attempt)
- End & Retry / End Run (settles once)
- Music mute
- SFX mute
- vibration on/off
- reduced motion

Music, SFX and vibration preferences persist independently.

## Death/end-of-run

Death UI shows ending wave, last actual damage, earned gold, supply replacement value, remaining owned stock, scrollable build and Retry, Change Build and Return to Menu. Reward settlement remains exactly-once.

---

# 21. Architecture rules that must survive future work

These are non-negotiable unless the user explicitly approves an architecture redesign:

1. **BoardController owns board state/rules/resolution.**
2. Use **one authoritative board-resolution pipeline**.
3. BoardController remains **character-agnostic**.
4. Accepted board work keeps ownership until fully settled.
5. Enemy board mutations queue behind player resolution.
6. Damage stays centralized through established combat/actor flows.
7. HP and shield remain separate resources.
8. Energy generation/storage/spending remain separate responsibilities.
9. Ability energy is spent only after accepted activation.
10. VFX/presentation never becomes gameplay authority.
11. Clear contexts/results carry explicit source/identity; do not infer rules from mutable presentation or coincident numbers.
12. Prevent duplicate damage, rewards, clear reports, board mutation, callbacks and next-wave leakage.
13. Persistent account state and per-run temporary state remain distinct.
14. Card draft RNG stays separate from encounter RNG.
15. Enemy behavior stays data-driven where practical.

Read `Docs/ARCHITECTURE.md` before implementation work that touches these systems.

---

# 22. What Balance v1 currently implemented

Merged PR #157 supplied the first connected meta/balance layer, extended by the revised implementation above. Its base systems include:

- persistent shared account save/progression;
- shared Gold Coins;
- independent character levels 1–20;
- permanent stat growth;
- account-wide Gem Mastery unlock milestones;
- migration/preservation rules for existing selections;
- run reward journal and exactly-once settlement paths;
- 27-card rebalance/eligibility pass;
- player shield-cap / Shield Bomb / Aegis interaction pass;
- enemy HP/damage/cadence first-pass tuning;
- disabled player-power enemy correction;
- hybrid authored + weighted encounter generation;
- 16 authored encounter recipes;
- threat-budget and disruption-cap rules;
- escorted milestone formations;
- historical King window around waves 29–30 (superseded by Crystal Resonance);
- Crossbow/Captain shared falling-chain behavior;
- obstacle/interference caps and legality checks;
- Potion/Bomb Shop;
- inventory/equipment;
- max 3 run charges per equipped item type;
- accepted-use inventory deduction;
- independent 5-second cooldowns;
- Characters and Shop menu flows;
- run/death reward presentation and exit handling;
- paused in-run settings;
- independent persistent Music/SFX controls;
- consumable HUD slots and pixel-art sources;
- centralized Thaleah bitmap typography with container fitting;
- focused Balance v1 validation tooling and evidence.

Detailed values: `Docs/BALANCE_V1.md`.

Executed validation evidence: `Docs/Validation/BALANCE_V1_VALIDATION.md`.

---

# 23. Validation status of Balance v1

Astra/Codex reports the following on Unity **6000.3.19f1** for PR #157:

- `Tools/Validate-Unity.ps1`: success / exit 0.
- `Tools/Test-Balance.ps1`: **231 passed, 0 failed, 0 skipped**.
- One included Play Mode wrapper exercised **108 existing lifecycle cases**; do not add these to 231 as if they were extra NUnit tests.
- Actual MainMenu/Game integration was exercised.
- Fresh/existing save behavior, failure atomicity, shared unlocks, card/shield interactions, concurrent disruptors and Royal mechanics were exercised.
- Manual visible pointer play was performed.
- Short/tall portrait renders with simulated cutouts were checked.
- Independent audio persistence was checked across two Unity processes.
- Eight final engine playthroughs were run across both characters / levels / bare-equipped policies.

Important limitation:

> This is targeted implementation evidence, **not a repo-wide audit and not human retention proof**.

Physical Android touch/cutout/audio testing and broader human/build/seed balance testing remain outstanding.

---

# 24. Current known balance/tuning risks

These are the most important unresolved Balance v1 questions right now.

## Bardley is substantially stronger in synthetic testing

Historical Balance v1 measurements used an uncapped normal-cost clone, before the current refund ceiling and revised encounter teaching. They do not measure the current implementation. A casual Bardley sample reached approximately wave 28 in ~13.7 minutes, while casual RattleBones died after 10 completed waves around ~5.5 minutes.

Do **not** “fix” this by secretly scaling enemy HP based on character/player power.

Next balance work should investigate:

- Bardley target count / Cracked damage / chain leverage;
- card interactions and refund engines;
- ability energy at intended production cost;
- human planning versus the synthetic policies;
- whether RattleBones is underpowered, Bardley overpowered, or both;
- encounter pressure differences caused by their kits.

## Encounter duration variance

Several ordinary/miniboss/King formations currently resolve faster or slower than target ranges depending on board/build state. This is expected in a run-based game, but extreme outliers should be reviewed for whether they are exciting power expression or broken pacing.

## Human first-run wall is not proven

Synthetic policies are not beginner humans. The intended “readable early soft wall → useful Gold → stronger retry” loop still needs human playtest evidence.

## Current Bardley control values

The 80-energy production cost and 50% cast-refund ceiling are implemented. Further tuning should compare meaningful cast timing, board decisions and both characters at matched progression. Synthetic performance alone does not establish human enjoyment or justify a mandatory beginner loss.

---

# 25. Current next priorities

The immediate priorities are **reviewing Drowned Court and playtesting connected
three-zone travel**. Assess seconds basics, move-based counterplay, flood/AIR
readability, the fourteen Court kits and the original temporary music. The Court
review package and executed evidence are linked in `Validation/DROWNED_COURT.md`.
Human pacing, listening approval and Android touch/audio/performance remain open
release gates. Forest roots/vines and dungeon crumbling remain regression targets.
Travel/art was merged in #175. The roster animation/kit batch is delivered in
PR #176 with explicit merge approval. This batch used **121/160 PixelLab
generations**, including retries and three recorded accidental duplicate samples;
39 remain unused. All jobs settled and no credits were purchased. Earlier phase
allowances stay separate; later-zone production remains outside this batch.

Broader production priorities after that review remain:

1. **User play and iteration on the merged revised-design implementation.** PR #157 was merged before this work.
2. **Human-feel balance passes**, especially Bardley vs RattleBones and early soft-wall pacing.
3. **Tune encounter outliers** using real player behavior rather than only synthetic runs.
4. **Physical mobile validation**: Android touch, cutouts/safe areas, audio behavior and performance.
5. **Polish the progression/menu UX** after the user has lived with the first implementation.
6. **Review Thaleah on physical devices**; the global face and portrait Editor layouts are implemented.
7. **Tune production abilities** using the current 80-energy Bardley cost and shared refund ceiling as the control.
8. **Build post-King content**: Adventurer Guild, wider fantasy factions, later bosses, additional authored formations and cards as needed.
9. Near feature completion, perform another **repo-wide Astra audit/validation** rather than repeatedly re-auditing the evolving prototype after every feature.

---

# 26. Deferred / future content

Not currently complete as supported gameplay:

- Adventurer Guild era after the King;
- wider-world factions and long-run content;
- final release roster beyond the current 21 implemented opening enemies;
- physical-device typography review;
- further human tuning of Bardley and RattleBones;
- broad real-player balance telemetry/distributions;
- monetization systems (none are required for the current game loop);
- any future difficulty modes / starting-depth acceleration for very high permanent progression.

Do not infer missing future systems from old brainstorms as if they were approved implementation requirements.

---

# 27. Detailed documents and their authority

Future assistants should use this order:

1. **`AGENTS.md`** — workflow, repository safety, validation, architecture-preservation rules.
2. **`Docs/PROJECT_STATE.md`** — this file: current game definition, current milestone, implemented/missing/risks/overrides.
3. **`Docs/GAME_DESIGN.md`** — finalized mechanic behavior and durable gameplay rules.
4. **`Docs/PROGRESSION_PACING.md`** — encounter eras, run pacing, replayability, faction escalation and milestone philosophy.
5. **`Docs/ARCHITECTURE.md`** — technical ownership and invariants.
6. **`Docs/BALANCE_V1.md`** — current Balance v1 numbers, tables, card values, enemy stats, recipes, economy and first-pass rationale.
7. **`Docs/Validation/BALANCE_V1_VALIDATION.md`** — what Balance v1 was actually tested, with limits/evidence.
8. Mechanic-specific documents such as `Docs/ROYAL_SPECIALS.md` and audit documents when touching those systems.

This file summarizes; the detailed owner document wins within its domain unless the user has explicitly approved a newer direction that has not yet been documented.

---

# 28. Fast onboarding checklist for a fresh ChatGPT/Astra/Codex session

Before answering a broad project question or implementing a feature:

1. Read `AGENTS.md`.
2. Read `Docs/PROJECT_STATE.md` completely.
3. If the question is about gameplay rules, read the relevant `GAME_DESIGN.md` section.
4. If it is about waves/balance/progression, read `PROGRESSION_PACING.md` and `BALANCE_V1.md`.
5. If it changes runtime ownership/flow, read `ARCHITECTURE.md`.
6. Inspect the current code/assets/branch instead of trusting this summary blindly.
7. Check **Intentional temporary development overrides** before “fixing” suspicious values.
8. Do not ask the user to restate project history that is already captured here.
9. After the work, update this file if the project state materially changed.

---

# 29. Short identity card

If only a very short refresher is needed:

**Dungeon Matcher** is a portrait pixel-art match-3 battler. Match gems, exploit weaknesses, counter visible threats, build temporary card synergies and charge character abilities. Global depth escalates coherent zone rosters. Per-visit Resonance rewards intentional mastery and full victories, offers cards at 12/40/70, then opens travel only after 100 and the same-zone capstone. Cumulative score is separate from Resonance and Gold. Runs continue through five zones until death or explicit End Run; major bosses are occasional. Permanent levels raise starting strength without hard gates or adaptive enemy correction. Human enjoyment and device performance remain separate acceptance work.
