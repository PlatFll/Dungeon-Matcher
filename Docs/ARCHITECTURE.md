# Dungeon Matcher Architecture Reference

## First-play scene

`MainMenuController` checks the account's existing run, results and lesson history. For a new player, `DungeonEntryTransition` opens Tutorial. Its `DungeonTutorial` host temporarily scopes the selected character and account, loads Game additively and takes over first formation release after the normal reveal. Game remains the sole owner of battle objects. The lesson supplies a starting grid, refill colors, allowed swap and two formations. The normal pointer, board, attack, status, inspection and settlement paths own the results. The temporary account has no backing file. The real account commits the lesson receipt, Healing Bomb and training grant in one save. The third guided swap uses normal damage and stagger resolution. Scene teardown releases any remaining temporary scopes.

The single **Continue** exit opens Home. After the lesson scopes are released, `MainMenuController` selects Sir Rattlebones for the new guided visit. `MainMenuArtwork` animates only the already-committed difference. A cold start renders the saved balance. The in-memory gift amount is presentation data only.

`AccountProgression.FirstVisit` derives the next step from the existing lesson receipts and permanent level. `CompleteDungeonLesson` is the entry point for actual first-game completion. The earlier completion receipt alone does not enroll a player. `MerchantTour` uses the real Characters, Cards, Gem Mastery and Shop pages. `TutorialSpotlight` lets touches through only at the current purchase button. The existing Level Up handler calls `TryLevelUp`. The merchant reads the refreshed stats. The Cards and Gem Mastery pages are explanatory. `SaveMastery` retains ownership of the separate Healing Bomb notification.

`OfferFirstPotion` records the offer and any gold shortfall together. The normal Buy handler calls `TryPurchase`, which debits the price, grants one item, fills an empty potion slot and records the receipt atomically. On reopen, the player resumes at training, the collection explanation, Buy or the goodbye. Each new transaction is gated by the saved step. Acknowledging the goodbye records `ShopLessonId`. Profiles with an older pending invitation still use the Shop badge and optional preview.

`SettingsMenuArt` owns panel, divider and action artwork for shared dialogs across zones. Shop, Characters, Cards and Gem Mastery use the original MerchantStall and CharacterChamber skins. Reset confirmation and guide controls still use the shared dialogs. `GlobalMenuPixelRoot` fits menu stages uniformly to the usable screen. `GameplayPixelLayoutController` limits the battle column on wide displays based on available height. `BattleFloorAnchor` uses that same width for native art registration. Background walls still fill the physical screen. `MobilePolishReviewTests.GameViewsWithInsets` captures and checks these paths in a graphics-enabled Unity editor.

`TutorialSpotlight` projects the current HUD and gem bounds into the overlay. Only the two eligible swap cells pass input to the board. `MerchantSpeech` drives the shop and lesson from the same glyph timing, mouth cues, SFX and motion preferences.

## Playable expansion integration

The four playables use ordinary player definitions and ability definitions. The selection chamber loads the extra selectable entries from the production player registry. Each definition binds its own combat runtime, idle and action controller, affinity and ability engravings. The music-box gem is a HUD overlay driven by the note recorded in the performance. Its masked reel scrolls down when the required gem changes. The ability runtime times each transition and applies finale damage on arrival. The battle animator samples that progress through the passing drawings and holds the destination pose. Resuming a saved act restores its held pose directly. Timed formation slams and Waltz finales hold board settlement through their last beat, so enemy turns, wave replacement and checkpoints wait for earned hits. Damage resolves even if the HUD art is unavailable.

PlayerAbilityEnergy owns storage. PlayerAbilityController computes its capacity from effective cost and permanent level, and records the confirmed target in the existing action tape. The shared match-energy receiver tracks eligible refunds between consecutive casts. BoardController owns skill-originated clears, physical bomb identity, settled cascades and refill. The portal runtime listens only for the duration of its accepted clear. Direct area hits use EnemyActor’s normal damage and defeat processing once per living recipient.

PuppetTether redirects actions before their hostile payload. CombatMoveClock expires the tether after enemy turns settle. Final Bow consumes the tether before applying its result. The bonus manual Yank listens to the combat controller’s actual recipient. Existing combat checkpoints hold Appetite, Rift Hunger, Waltz progress, actor-local tethers and the energy refund already used. Legacy snapshots default these fields to zero.

## Global menu presentation (2026-10-12)

- MainMenuController retains navigation, character/account refresh, saved-run
  continuation and test-zone selection. MainMenuArtwork decorates those controls
  and presents the existing approved character idle. Its new gear reads/writes
  AudioPreferences and PresentationPreferences, the same owners as run settings.
- GlobalMenuSkin owns the non-zone menu asset family. GlobalMenuPixelRoot gives
  these screens one integer physical-pixel stage, independent of the battle
  canvas density. Home aligns to the safe top on taller screens; settings remain
  centered. This does not change the board or battle layout owner.
- PixelTextFitter has an opt-in native-menu em mode that measures the label's
  actual physical transform scale. Periodic typography refresh retains the
  requested native size. Other labels preserve their existing fitting behavior.
- RunControlsUI still owns modal input leases, pause/resume, confirmed exits and
  saving. The new skin reuses those callbacks and the settings gear's existing
  canvas sorting so it remains accessible during crystal travel. Missing new
  artwork retains the earlier menu/settings presentation.
- Sources: ArtSource/MenuUI/native (ASE + PNG). Import: GlobalMenuArtImporter;
  explicit build/import commands: Tools/Build-MenuArt.ps1 and Import-MenuArt.ps1.
  No zone, combat, economy, save schema or character-art changes belong here.

## Board and combat feedback (2026-10-12)

BoardController emits monotonically identified presentation receipts at the
existing swap, shatter, creation and blocker-contact boundaries. Ordinary match
particles and the central sound/haptic request now share the shatter frame;
clear/combat rewards keep their existing authoritative ordering. The legacy
GemBreakAudioController delegates that receipt or uses its optional old clip.
No observer authorizes targets, damage, refill or board release.

CombatAudioController retains the six-voice budget and now selects bounded
nonrepeating original variants through a private presentation RNG. Haptics have
their own priority/budget policy, independent of audio availability and cooldown.
BoardFeelMetrics is opt-in development instrumentation, not saved gameplay state.

RunReplayTape records the presentation profile for accepted inputs. Missing/zero
boardFeelVersion preserves the previous timing through interrupted recovery;
one uses Board Feel 2. The board returns to the current profile only after a
successful stable checkpoint. Seconds-based combat retains its old budget.
Unknown tape versions reject recovery without consuming the saved run.
See [the timing, feedback and capture contract](BOARD_FEEL_2.md).

## Frostwake and sequential player impacts (2026-10-11)

`BoardController.PlayerImpacts` holds the existing board lock from accepted
activation through sequential impacts, special chaining and final settlement.
Player runtimes select from read-only legal candidates; the board rechecks them
and owns all mutations. Direct obstacle hits reuse the normal barricade damage
path, including eligible card modifiers, charge defusing and removal callbacks.
No second resolver or character-specific board branch is introduced.

`SequentialBoardAbilityRuntime` shares only acceptance/cancellation lifecycle.
`DungeonAttenderRuntime` owns its bounded route and retry selection.
`RicochetRuntime` owns its per-cast recipient counts and one-hop enemy follow-up;
damage passes through upgrade resolution and the central `EnemyActor` receipt.
`RepeatRicochetPassiveDefinition` owns the bounded repeat bonus.
In-flight skill recovery uses the existing accepted-action journal and stable
snapshot replay; short-lived animation state is not a separate saved authority.

`PlayerImpactPresentation` observes approaching/striking/recovery callbacks from
that same resolver. It draws the Minotaur's departure, board avatar, collision
rebound and contact effects, or the Kobold's ordered tracers. It neither selects
targets nor changes damage. `IPlayerAbilityVisualState` allows repeated Fire
states and hides the original Minotaur portrait during travel without disabling
its Image or disturbing the layout. Cancellation destroys transient views.
Optional Hit/Death controller states extend the existing feedback owner; death
plays on unscaled time after combat freezes, and revival restores its clock.
PlayerDefinition's optional reference canvas preserves the new characters'
source-pixel scale while allowing transparent action padding. Zero keeps the
original sizing path for existing players.

`BoardController.Frost` owns gem-identity ice, queued encasement/consumption and
move-owned worsening. `GlacierCleaveRuntime` owns Haldra's channel/deadline,
ordinary attack pause and single consumed outcome. Generic snapshots preserve
both. An optional fracture value in each ice snapshot records intact, cracked or discharged Bifrost. Both cracked variants have Heavy Ice strength, cease growing and break on the next adjacent hit. Old saves default to intact. A photo keeps present-day ice on surviving identities; solved ice and
response deadlines do not rewind. Zone arrival clears ice and emergency
reshuffling releases it. Optional overlay art never owns ice state or timing.

`FrostwakeEnemyAbility` owns only the new rime-placement and mountain-strike
decisions. It submits to the same board encasement and `GemSetThreat` queue;
clear/conversion interrupts all marks and central player damage resolves once.
The Troll's alternating armor/strike state and armed shield-break response are
saved separately from the board-owned warning identities. Shared ShieldingAllies,
WarRhythm, ChannelHeal and player-status runtimes own the other mountain kits.
Optional `ForestEnemyMotion` clips observe those owners; missing clips retain
bounded completion and cannot leave Haldra's action lock held.

Frostwake reuses `MineEncounterSelector` for weighted teaching windows, role
caps, once-per-visit leaders and post-leader relief. Its historical
`mineEncounters` save field is per-zone-visit state and resets on travel; it is
not a second wave-spawning system. `WaveController` remains the spawn owner.

## Unified move-combat authority (2026-10-08)

New runs in all five zones use `unified-accepted-moves-v3`. One accepted manual
action advances basics, specials and timed effects once after its full cascades.
Thinking, invalid swaps, menus, free skills and presentation consume no moves.
This is an approved experiment; numerical tuning remains provisional.

Specials resolve Boss → Miniboss → Special → Normal, then left/middle/right.
All ordinary due basics follow, allowing both actions when legal. Commands consume
their participants' opportunity; channels and Stagger suppress it. Existing mine
warnings that depend on the final response drill release after that drill under
the same input hold, in rank/slot order. Birth-action summons receive no free tick.

`BoardController` retains sole acceptance and resolution ownership.
`CombatMoveClock` snapshots the accepted roster and due actions, owns the input
hold and effect-expiry boundary, and never creates a competing board resolver.
`EnemyAutoAttack` owns integer scheduling and its existing complete weapon
sequence. `EnemyStagger` owns damage eligibility, per-action pressure and expiry.
Existing kit owners retain channel cancellation, command reservations and buffs.
`RoyalDecreeRuntime` remains a generic player ability; Longer Reign uses its own
typed move-duration modifier. Numerical rules live in `GAME_DESIGN.md` and
`UNIFIED_MOVE_INTERVALS.md`.

New 24px PixelLab status icons use runtime outlined counters: moves, actual stacks,
or a neutral condition mark. Enemy sword and slot-sigil rows replace the large
attack text/radial/ability counter. Channel response moves use the same lower row,
in amber with an underline. Legacy saved profiles retain their original timing.
No old float attack timer is reinterpreted as an integer.

See [implementation and evidence](UNIFIED_MOVE_COMBAT.md). Human pacing and
physical-device acceptance remain separate from automated Unity evidence.


`EnemyDefinition` keeps separate v3 pressure intervals so v2 replay uses its
original data. `CombatClockSnapshot.IsUnified` recognizes both; only v3 selects
the new stagger tuning. `RunSession` passes the saved special-pair rule to
BoardController. Its swap, hint, useful-response and reshuffle checks recognize
special pairs, while `ResolveSpecialPairActivation` reuses bomb expansion,
central clear reporting, ordered shatter, queued crystals and normal refill.
One accepted action still owns the board until all cascades settle.
`EnemyHitFlashPresenter` retains damage flash; `EnemyCombatFeedback` no longer
subscribes to damage for transform shake and keeps attack-lunge ownership.

## Shared mechanic variation

Reuse existing resolution owners when varying a signature mechanic across zones.
Different duration, expiry, costs, rewards or targets should change the decision
without creating a competing board/damage pipeline. The durable soft rule and
current overlap audit are in [ZONE_DESIGN_RULES.md](ZONE_DESIGN_RULES.md).
The canonical status contract is [STATUS_EFFECTS.md](STATUS_EFFECTS.md); the current
revision's actual implementation state is tracked in its handoff, not inferred
from the specification alone.

PlayerActor owns `PlayerStatusRuntime`. RunSession binds accepted-action expiry;
damage, healing and new energy generation remain in their existing central paths.
Status snapshots contain values and stable source IDs, and restore after enemies.
`BoardController.ManualSlide` owns the generic extra-step plan and legality query.
RunSession supplies its flooded-Court/Slippery predicate. The ordinary TrySwap and
cascade pipeline commits the rotation; `ManualSwapPreviewView` only displays it.
Movement-rule changes share the existing reshuffle path at a safe unlocked point.

## Shared cast presentation

`EnemyActor.AbilityCastCommitted` is a presentation event emitted by the existing
ability owner after successful commitment. `EnemyAbilityNames` supplies names for
both inspection and the transient `EnemyCastAnnouncement`. Readiness/animation
events remain separate. Neither announcement nor sigil advances gameplay.

`BoardController.CollectCasterTargets` projects existing board warnings/reservations;
`BoardCasterSigilView` combines them with Court runtime targets. `WaveController`
supplies actual slot identity (triangle/square/ring). The view groups coincident
anchors and renders native glyphs above the board frame, below modals/travel.
`EnemySlotSigilView` observes the same mapping beside combat UI. No duplicate
warning/save lifecycle exists. See [CASTER_PRESENTATION.md](CASTER_PRESENTATION.md).

## Purpose

This document describes the current authoritative gameplay architecture and the invariants that future work must preserve. It names the implementation that exists in the repository; it does not convert every serialized prototype value into a permanent design rule.

> When documentation and implementation appear to disagree, do not silently assume either is correct. Identify the discrepancy and report it before changing behavior.

## Authoritative system map

Ironvein's additive foundation is described in
[IronveinExcavation/IMPLEMENTATION.md](IronveinExcavation/IMPLEMENTATION.md).
`BoardController.Ironvein` owns material history; existing barricades still own
structural occupancy and durability. The mutation queue orders stone placement
and aging. Versioned mine snapshots extend the established continuation and
photo/travel flows. Testing eligibility does not imply live travel readiness.
`EnemyOrePower` uses `EnemyAutoAttack`'s existing next-sequence modifier token.
`MineEnemyAbility` owns definition-selected intent and saved deadlines; its board
operations use the canonical mutation queue. The move coordinator also drains
the kit's pending coroutine cleanup after the board completes its motion, so
saved preparation/basic holds cannot leak through a transient stable checkpoint.
Presentation never triggers damage. Six fixed row drills use the same mutation
queue; BoardController emits contact/travel/burst/reload observations while retaining
per-cell removal, batch deduplication and final settlement. Mine snapshot v3
migrates the old two-machine network without losing fuel. MineEnvironmentView
aligns native modular launchers to board cell centers and owns only visuals.
Rattled is a shared player status read by the central Stagger buildup calculation.
`MineEncounterSelector` reads zone recipe metadata and a WaveSpawnProfile budget;
WaveController retains spawning, global depth scaling and rewards. Successful
WaveStarted events record per-visit history in the travel snapshot. Atomic travel
resets that history only in the detached destination save. Natural stones reuse
the board's structural placement routine within environmental advancement.

| Area | Authority and principal files |
| --- | --- |
| Board state and resolution | `BoardController` partial class in `Assets/_Game/Scripts/Board/BoardController*.cs` |
| Clear identity and outcome | `BoardClearContext`, `BoardClearSource`, `BoardClearOutcome`, `BoardMatchType` |
| Gem state | `Gem`, `GemType`, `GemSpecialType` |
| Board-clear combat | `CombatController` and `GemDamageContext` |
| Player runtime state | `PlayerActor` |
| Player definitions and abilities | `PlayerDefinition`, `CharacterAbilityDefinition`, `PlayerAbilityController`, `PlayerAbilityEnergy`, `IPlayerAbilityRuntime` |
| Energy generation | `PlayerAbilityMatchEnergyGain` |
| Enemy data and runtime | `EnemyDefinition`, `EnemyDatabase`, `EnemyActor`, `EnemyAutoAttack`, `IEnemySpecialAbilityRuntime` |
| Waves and scaling | `WaveController`, `WaveSpawnProfile`, `DifficultyProfile`, `EnemyRuntimeStats` |
| Persistent account and transactions | `AccountProgression`, `AccountSave`, `AccountRunJournal`, `BalanceV1` |
| Run journal, settlement and consumables | `RunSession`; board-owned `BoardController.Consumables` |
| Zone selection and travel | `ZoneRuntimeContext`, `ZoneDefinition`, `ZoneTravelController`; atomic checkpoint through `RunContinuation` |
| Main menu navigation and first reveal | `MainMenuController` chooses the route. `MenuScreenSlide` presents in-scene pages. `DungeonEntryTransition` owns the cover, input token and first-formation handoff. |
| Typography, menus and audio | `UiTypography`, `GameUi`, `BalanceRuntimeBootstrap`, `RunControlsUI`, `AudioPreferences` |
| Run upgrades | `RunUpgradeDefinition`, `RunUpgradeCatalog`, `RunUpgradeRuntime`, `RunUpgradeResolver`, `UpgradeDraftGenerator` |
| Presentation | Board VFX controllers, enemy/player presenters, combat-text controllers, and UI components |

On fresh entry the scene loads asynchronously under a persistent canvas. The board initializes on its normal clock. All five zones can render the floor from an empty enemy slot before the first spawn or while a restored card offer holds the next wave. The reveal waits for player initialization, a settled board and a camera render of the scenery. WaveController registers its startup spawn with the transition and receives the release after the title fades. Combat snapshots become eligible after formation assembly. Until then the durable run journal can reopen its first board with the same run ID. Continue reuses the saved encounter. A pending inter-zone arrival follows its own travel and recovery path.

Backgrounding during entry still requests an immediate save. If Options would pause the opening gem drop underneath the loading screen, `RunControlsUI` waits until the entry transition is gone before showing Options and pausing the game. Normal battle pauses and the separate travel curtain keep their own timing.

## Board and modular frame presentation

### Drowned Court ownership

`BoardController.Aquatic` owns `AquaticEnvironmentState`, the accepted-move AIR
receipt, physical bubble identities, snare deadlines and the single
hostile coffer. It uses the existing clear path, structural durability and mutation
queue. Special conversion retains bubble identity; only actual player destruction
awards AIR. Consumed crystals report destruction without inventing colored-gem
rewards. `CombatMoveClock` advances the environment before enemy work and checks
suffocation after it; presentation cannot advance either.

Marine nets render at the complete cell footprint throughout their existing
three-move lifetime; remaining duration does not shrink the sprite. The optional
`HearthEmberFlameView` cycles native flame cels without changing the hearth's
stone pixels, scale or board state. It uses scaled time for pause, shows the
approved still with Reduced Motion, and retains that still if cels are missing.

Aquatic state v2 records reserve exhaustion and the next emergency pulse. The
zone definition owns 16–18 flood moves, five initial bubbles, the three-move
emergency cadence, normal/critical supply caps and critical AIR threshold.
Captured charges remain part of the reserve. Low-AIR relocation preserves the
free-bubble count and never moves a marked response target. Version-1 saves keep
their remaining tide/resources and adopt the finite-reserve rule without payout.
`AirReceipt` projects the accepted debit and individual collections to the meter;
its queued visual steps cannot change AIR or delay board ownership. Repeated
settled-move calls return before replaying the receipt or emergency supply.

Instant theft uses the existing guarded animation contact and mutation queue.
Placement requires exact surviving charge identities and a reachable adjacent
coffer response; no emergency oxygen is created by theft. Placed coffers use zero
actor ownership for occupancy, retaining the original persistent ID only as
provenance. Caster death clears snares but cannot remove or pay a coffer. Versioned
Court ability snapshots retire old theft and nonphysical Pressure warnings without
Stagger or an effect replay. Pressure cancellation precedes readiness progression.
`CourtBoardEffects` observes shell-break, owned gem-motion and coffer-motion events.
At most ten short trails and twenty-four native particles/ripples run locally;
gravity samples every fourth moved gem (eighth under Reduced Motion). Reduced
Motion suppresses ripples and lowers burst counts. Effects use no gameplay RNG,
never delay resolution, pause with scaled time and clear on drain/disable.
`CourtRevisionImporter` updates native pearl exports and
theme bindings only, preserving user-edited environments.

A royal coffer's first hit records a transient pending slide. The existing
`ClearMatches` owner resolves it after actual destruction/special conversion and
before its caller refills. A legal route is selected with saved board RNG; one
atomic rotation updates occupancy and every preserved gem identity. The normal
gem-movement enumerator presents both the gems and coffer under that same hold.
No route means no movement. Pending motion blocks checkpoint capture; completed
coordinates and remaining durability use the existing board/aquatic snapshot.

Tribute uses the existing mutation queue to consume a fixed list of surviving
oxygen overlays. It neither clears gems nor reports a player clear. The Court
runtime distributes the resulting count by Queen-first actual slot order with
definition-selected caps. `EnemyActor` owns saved Fortified stacks and consumes
one on a positive eligible direct packet, after interception picks its final
recipient. The periodic API explicitly excludes consumption. Reduction precedes
the ordinary final rounding/shield gate. `EnemyFortifiedView` projects count to
bounded native Image siblings behind/in front of VisualRoot; it cannot alter buffs.

`AquaticEnemyAbility` is definition-selected and owns fixed targets, warning and
channel stages, answer identities, rally leases and rotation state. Cantor reuses
`EnemyChannelRuntime`. Captain commands reuse the existing guarded basic sequence.
Queen uses `IEnemyFixedSlotSummonService` on `WaveController`, which validates the
announced slot and never replaces an occupant. Central damage and shield gates
retain their existing owners.

Board/enemy continuation records include versioned aquatic state. Unity JSON copy
normalizes a missing coffer to null; an empty object must not block future theft.
Photographs preserve current AIR, consumed charges and deadlines. Source effects
are cleaned on a detached snapshot before an atomic travel commit. The saved
`completedCourtVisits` count enables return formations after a completed visit.

`AquaticEnvironmentView` observes state for AIR, bubbles, snares, pressure marks
and bounded water layers. Coffer captions fit integer screen-pixel glyph heights
below the pearl; world TMP em size must not be treated as a native pixel size.
Existing layout owners consume marine theme assets;
the background owner selects one of three compositions without moving actors.
`DrownedCourtImporter` imports reviewed sheets, guarded animation contacts and
theme assets. Held Puffer basics use an optional `SpecialAutoAttackState`; a missing
clip keeps the existing generic fallback.
After the inflation cast finishes, its temporary action-pause lease is refreshed
from the remaining channel state. Inflation allows basics; ordinary channels
retain their hold until their response resolves.

Bardley's three primary bursts share one `ClearMatchesWithOrderedBursts` plan.
Presentation reveals groups sequentially while board ownership stays held; rewards
and physical destruction resolve once before refill. The retired bubble event has
no production invocation. See [the Court contract](DROWNED_COURT.md).

### Forest combat and zone travel

Board and portrait dimensions are owned by the shared gameplay layout, independent
of the active zone. `BoardVisuals.LayoutLocalWidth/Height` use the established
Dungeon board reservation; theme perimeter padding and battle-height preferences
cannot shrink the playable grid. `GameplayPixelLayoutController.CalculateShared`
preserves Dungeon's responsive uniform board fit, including the compact fallback.
The player frame uses one shared registration; older three-slice skins tile their
straight rails instead of retaining a different fixed width. Legacy lower HUDs
retain their 176px minimum by borrowing space from the battle region, never the
board or portrait. Native modular frames can follow an explicit opening through
`ResponsiveModularFrameFitter.FollowOpening`, deriving the inset from their real
corner/rail dimensions. Ornament thickness may differ; grid and portrait slots do not.
The former Forest-specific 384px reservation is superseded by this shared contract. `EnemyMoveIntentView` reserves the actual Fortified/Warded label
width through `EnemyWeaknessIndicatorUI`; the weakness gem and active status are
centered together beneath HP. Disabling/removing the intent view releases that
width. These layout rules do not resize character art or affect combat state.

`MainMenuController` starts the Game directly and clears stale development
requests. Fresh runs and Retry always begin in Dungeon;
Continue restores its checkpoint zone/state. Older journals resume under standard rules with their original charges and pending offers. The account reader ignores obsolete mode and leaderboard fields. `RunLaunchOptions.StartingZone` exists
only under UNITY_EDITOR, is consumed once by RunSession, and is ignored whenever
a saved run exists. Explicit Editor diagnostics retain live travel and the unified
move profile; the older Forest fixture remains isolated. Both menu entry and Retry
clear development flags. No player-facing zone picker, saved zone preference or
new persistence schema is introduced. Random eligible travel is unchanged.

`ForestDevelopmentEntry` selects a disposable account and an Editor-only launch
flag. `RunSession` installs `ZoneRuntimeContext` for every run, and
`CombatMoveClock` for recorded profiles or the isolated test before actors
initialize. `ZoneDefinition` supplies the affiliated gem, formations, apex and
theme. All five implemented zones are eligible for live travel; isolated fixtures retain
their own loop. `GameplayThemeDefinition` supplies
additive artwork to existing layout owners. No second UI geometry owner exists.

`ZoneTravelController` holds the existing wave gate after 100 Resonance, the entire selected capstone, victory persistence and all queued drafts settle. A dedicated saved random stream selects the destination. Pending
and committed stages are durable; `RunContinuation.TryCommitZoneTravel` atomically
stores the destination checkpoint before reloading Game. `ZoneTransitionView` is
a persistent presentation canvas and input/time hold; it never selects a region
or edits the board. Settings and modal canvases render above it. Upgrade UI binds
to the gameplay scene canvas, never this temporary curtain. Scene restoration
rebinds themes, audio and gameplay owners beneath opaque smoke. The curtain
preloads the destination's scenery assembly and survives asynchronous scene
replacement. Only the committed destination's opening formation can spawn under
cover after the destination title appears. The destination slots reveal in entrance order after the title fades. The entrance order uses the encounter seed and wave depth without advancing encounter RNG or moving enemies between formation slots. Actor IDs are reserved in formation order so the move clock keeps the same initiative. In-flight journals from the previous version retain neutral Dungeon damage and their original entrance order until the next stable checkpoint. Input and combat stay held until the formation is stable, the scene
camera has rendered the assembled scenery, and the reveal finishes. See
[travel and carryover details](Forest/CRYSTAL_TRAVEL.md).

On accepted departure, `ZoneTransitionView` takes the battle crystal's screen rectangle and suppresses the source image and its particles. The overlay maps those bounds into its own canvas and plays the fracture and rolling smoke on its unscaled clock. A durable pending trip resumes under cover and still prepares its recorded destination. A committed trip resumes its reveal. Failed or cancelled presentation releases the source image. The HUD observes committed charge, provisional mastery and the saved notch masks.

`BoardController.ZoneEnvironment` uses the existing mutation queue and mined-cell
occupancy for dungeon crumbling tiles. `ZoneRuntimeContext` queues it after legacy
completed moves; `CombatMoveClock` advances it before actor opportunities in its
profiles. Only one path runs per move. `BoardMiningVFX` observes shake, break and
materialization cues; it never sets occupancy or deadlines. Snapshot schema
`dungeonRulesVersion=2` saves the next pulse, each warned cell's break move and
each hole's restoration move. Versions 0/1 remain supported without synthesizing
warnings; existing holes retain their deadlines. Warning cells do not enter mined
occupancy until the following accepted move and must pass safety checks again.
Board photographs preserve present warning/hole state and deadlines; travel clears
them in the detached destination snapshot.

Bomb-pair swaps seed the first pass of the existing cascade resolver with both
bombs plus the pre-clear matches; match and collateral reports remain disjoint.
Drills use the same bomb expansion/clear owners. Only actual bomb footprints earn
their established effects, while ordinary machine clears and cascades stay
unrewarded. Crystal requests are deduplicated and deferred until the launch batch
has exited, preventing gravity from moving later drill targets.

Environmental vines have zone lifetime, independent of wave/reward UI lifetime.
`PrepareZoneArrival` cleans a detached destination board snapshot inside the
atomic travel commit. It clears source-zone overlays/roots/holes and safely fills
reopened cells using the saved refill stream. Failed writes leave the source
untouched. Older dungeon checkpoints carrying forest overlays discard those
overlays during restore, before rendering the destination. ZoneRuntimeContext
no longer queues global vine cleanup from scene destruction.

The `seconds-effects-move-abilities-v1` profile preserves a travelling dungeon
run's seconds for buffs, stagger, poison and supplies. `MoveEffects` selects effect
units independently of move-coordinated abilities and `MoveBasics`. Existing
forest profiles retain their serialized semantics.

`BoardController` remains the only acceptance, mutation and resolution authority.
`CombatMoveClock` observes acceptance/completion, holds an external input token
and wave gate, snapshots living actors by persistent ID, and coordinates poison,
per-actor due work and expiry. It never writes gem cells. Each owner retains its
own timing state under the recorded profile. Free actions cannot interleave a
resolving accepted turn. See [the timer audit](Forest/CLOCK_IMPLEMENTATION.md).

Mender channels own a fixed persistent recipient ID and an exactly-once terminal
sequence. Channel success/fizzle returns directly to normal readiness; interruption
leaves ordinary EnemyStagger as the only penalty. Legacy heal/Court state 2 and
forest milestone state 4 migrate to idle without replaying effects or advancing
an already-consumed rotation. Legacy recovery deadlines are read for compatibility
only. Authored animation completion and real response windows remain intact.
Rootbinder submits instant generic placements to the existing board
queue. Vines are cell-based presentation overlays in the board's saved state,
separate from chain/pin maps. Roots reuse structural occupancy, durability,
safe-placement/refill and the same mutation queue. The first vine clear records
an opened side after this clear's root-hit check; a later clear can hit through it.
A destroyed gem removes its own and orthogonally adjacent overlays in the shared
clear pass. Vines never propagate a clear into another gem. Fractional growth
uses the run's saved RNG. The environment growth deadline advances independently of forced surges. Board
photos preserve that deadline and solved/damaged root progress.

The expanded roster uses definition-selected ForestCombatAbility (rage, independent
summons, shared non-stacking rhythm) and ForestPressureAbility (fixed-cell Volley,
physical Bough marks and ordinary Treant shield). BoardController.CellThreats owns
Volley response cells (snapshot kind 3); removing a vine permanently answers its
shot. Bough uses the existing GemSetThreat (kind 1), compact selection, saved target
order and CancelOnAnyTargetLost. Any cleared/invalid target ends it without Stagger.
At release contact an unanswered Bough applies one impact then consumes its marks
under the same board hold before one environmental settlement. Legacy kind-3 Bough
warnings fizzle on restore; they cannot reconstruct their original gem identities.
Enemy continuation owners save persistent summon/buff targets, remaining effect
units, rage and Treant cycle. Thorn barricades save one safe-side bit and reuse the
structural pipeline; only opening manual clears carry the retaliation flag.
See [expanded roster rules](Forest/EXPANDED_ROSTER.md).

Version 1 snapshots keep seconds behavior. Version 2 records either the existing
`accepted-moves-v1`, `seconds-basics-move-abilities-v1`, the travel
`seconds-effects-move-abilities-v1`, `unified-accepted-moves-v2`, or the current
`unified-accepted-moves-v3` profile,
zone, completed action, next actor ID and owner state. Only settled snapshots are
committed; accepted work in flight uses the established replay journal. Unknown
profiles and invalid actor identities preserve the durable run and block play.
Spawn VFX cannot reset move readiness. Optional art never authorizes damage or
channel completion. The prototype's full contract is in
[Forest/FOUNDATION_CONTRACT.md](Forest/FOUNDATION_CONTRACT.md).

The hybrid profile uses the existing `EnemyAutoAttack` seconds coroutine. The
coordinator pauses new basic countdowns from accepted swap until settled special
work, draining a previously accepted attack before offering that work. It never
subtracts move readiness from seconds. The replay journal records elapsed frames
in this profile because idle wall time can now cause damage.

`ForestMilestoneEnemyAbility` owns Warden's named Warded sources and Matriarch's
Renew/Surge/Harvest cycle. BoardController owns all root/vine state and mutation;
normal forest growth resolves before casts. Warded source predicates are evaluated
by EnemyActor at impact and do not stack with duplicate providers. Spawn events bind
new allies immediately; restore rebuilds predicates against the restored roots.
Redirection, final five-step rounding and shield gating retain their owners.
Cast sequences are consumed before healing/damage callbacks. Root pairs trigger
existing EnemyStagger after both are destroyed. Exposure and its weakness bonus
are removed. Legacy anchors retire on save upgrade; real pins are preserved.
`ForestEnemyMotion` reuses approved clips and observes channel outcomes. The instant
Rootbinder/Warden Release clips now opt into the existing authored motion owner;
their contact cue gates a queued mutation, with the existing bounded missing-art
fallback. RootLifePulse only draws a glow child; it cannot affect occupancy or hits.

`ForestProductionImporter` binds modular scenery, clips and gameplay-only theme
sprites. The existing layout owner reserves enough battle height for 96px art;
actor transforms and PPU stay unchanged. `BackgroundMusicPlayer` owns one active
zone source and at most one outgoing source during its 0.75-second crossfade.
Opening Options keeps the current track playing and fades it to 40% of its current mix over 0.2 seconds. Closing Options restores the mix. This uses unscaled time so the in-run menu can pause combat while music continues. The battle Options gear sits beneath the Drowned Court waterline and takes a higher drawing order during zone travel so it remains tappable through the smoke.

- Modular board sprites use Full Rect import meshes. Tight corner triangulation can distort the one-pixel border under pixel snapping and make its join with a rectangular straight strip look stepped, despite matching sprite bounds and transforms.
- `BoardVisuals` creates the board background, cell tiles, rectangular gem mask, and modular frame. It assigns frame sorting once: `Effects / 100`, above board content on `BoardBackground` and `Gems`, below `WorldUI` and screen-space overlay canvases. Frame sprites are unmasked. Board motion and obstacles stay below this border. Mine drill hardware and projectiles deliberately use higher Effects orders (110-140) so launch, contact and exit remain visible across the rim; neither animation nor gameplay code owns frame sorting.
- There is no `BoardFrameSortingGuard` or additional `BoardFrame` sorting layer. An unavailable sorting-layer name can resolve to `Default` in an editor that has not reloaded project settings; a per-frame override must not replace valid initialized sorting.
### Gameplay pixel layout ownership

- **Approved Frostwake runtime binding (2026-10-31):** `SnowyMountainBattleAssembly`
  selects `SnowyMountainAssembly` only in `frostwake-peaks`. `BoardVisuals` uses
  the shared Dungeon/Forest `boardCell64` reference without changing gem scale
  or board rules. `DungeonPresentationArt.Snow` follows the existing live board,
  portrait mask, common enemy floor and physical screen bounds. Separate native
  modules form the vista, platform, muted masonry, frames and mounted banners.
  `SnowyMountainCliff` replays the approved LibreSprite connected-side assembly
  at the current height/gutter; it creates one texture/sprite per side on geometry
  changes and destroys both at teardown. It never stretches art or owns layout.
  The obsolete mountain environment and top/bottom enclosures are bypassed.
  `SnowyMountainAmbientMotion` owns only native snow/glint presentation, honors
  pause/Reduced Motion and never consumes gameplay RNG. Sources and exact
  before/after validation: `ArtSource/SnowyMountainStaged/Integration/`.


- **Approved Ironvein runtime binding (2026-10-28):** `IronveinBattleAssembly`
  selects `IronveinAssembly` only in the mine. Its source is the approved
  Revision04 assembly: 74 modular environment placements plus native frame
  aliases, the cave recess and shared control binding. `DungeonPresentationArt`
  maps those modules to the existing live board and common enemy floor. The
  walking surface surrounds that floor; the separator stays below it. Native
  pieces repeat or move without stretching. An optional `cavernBackdrop` is a
  full upper-screen native canvas, drawn at `BattleFloorAnchor.PhysicalPixelScale`
  like the other environment modules. Its bottom retains the original cave/floor
  registration; spare ceiling and side margins extend behind the physical screen
  edges and safe areas. It is never zoomed to fill the viewport. Without the
  optional sprite, the original modular cave remains the fallback.
  Board and portrait frames follow the unchanged shared
  rectangles, and the overfilled recess is clipped with RectMask2D. Mixed source
  import PPU is honored by `ResponsiveModularFrameFitter` when repeating rails.
  The Ironvein board rim is a separate world-canvas batch at `Effects / 100`,
  below the live dispensers and spinning drill bits. It uses the same native
  environment transform and retains its original BoardArea-centered dimensions.
  Only controls remain on the overlay canvas; putting this rim there would
  obscure all world projectiles regardless of their sprite sorting order.
  Existing Wave/Guide/Settings/ability/supply owners consume the approved shared
  control art through `DungeonPixelLabBattleArt.Controls`; this does not select
  Dungeon cell artwork or scenery. The old mine enclosure/background instances
  are bypassed. MineEnvironmentView still owns the six live dispensers, and
  BoardController retains all firing, contact, mutation and settlement authority.
  Review scenes and static actors/gems/UI are never instantiated in production.
  Verification: `ArtSource/IronveinBelowTopHUD/Integration/`.


- **Approved hybrid Dungeon integration (2026-10-22, pending PR #205):** the same
  `DungeonPixelLabBattleArt` resource has an optional hybrid module/placement binding.
  It overrides only approved matching art names, keeping the earlier 102 modules
  available. `DungeonPresentationArt` builds the selected architecture and props on
  its existing native world canvas, aligned to the unchanged live floor. Modular
  controls use the approved Wave/Control/Resonance families with separate ornaments.
  The board's overfilled dark inset belongs to that world canvas below the live
  SpriteRenderer board; only its native frame is in overlay UI. The portrait keeps
  its existing RectMask2D. The hybrid wall overfills the physical screen behind
  cutout/safe-area margins; only live UI retains the safe viewport. Native half
  tiles are completed when repeating beyond the reference assembly.
  Side masonry uses a physical-bottom course grid and physical left/right edges,
  independently of the safe UI viewport. Approved corner sprites replace lower
  courses on that grid instead of overlapping them.
  No gameplay owner or competing layout system is added.
  Board/section/health-row geometry is unchanged; existing uniform fractional board
  fit and integer scenery scale remain intentional. Actual-game evidence is in
  `ArtSource/DungeonHybrid/Integration/`. This supersedes the selected Dungeon art
  binding only; the earlier library and other-zone paths remain preserved.

- **Approved Drowned Court runtime binding (2026-10-26):**
  `DrownedCourtBattleAssembly` selects `CourtAssembly` only for Court, preserving
  the original shared control/cell selection and camera reference. Its 94 pieces
  and 15 motion tracks reference the approved Revision04 sprites by GUID.
  `DungeonPresentationArt.Court` uses the existing native world-canvas owner;
  `ResponsiveModularFrameFitter` surrounds the live board and portrait, and a
  RectMask2D clips the overfilled portrait recess. Source floor row 208 maps to
  `BattleFloorAnchor`, keeping the live actor/HP/UI geometry authoritative.
  `DrownedCourtAmbientMotion` samples approved 12 Hz cosmetic poses using scaled
  time and Reduced Motion; it never consumes gameplay RNG or advances combat.
  The tilemap owner skips legacy Court scenery when this binding is present.
  Art remains modular and unchanged. Evidence: `ArtSource/DrownedCourtEnvironmentV2/Integration/`.

- **Approved Forest runtime binding (2026-10-25):** The existing
  `DungeonPixelLabBattleArt` native presentation resource now also selects
  `ForestPixelLab` for the Forest zone. Its `ForestBattleAssembly` references the
  final approved separate sprite placements and motion frames, exported from
  the last review scene without static actors, gems, labels or controls.
  `DungeonPresentationArt.Forest` maps those modules onto the shared live board,
  portrait and combat floor. Native art pixels remain integer-scaled; complete
  sprites move and rails repeat instead of stretching the drawings. The world
  canvas stays below gems; live modular frames and masked portrait stay in UI.
  `ForestAmbientMotion` carries the approved 27 cosmetic tracks into builds,
  obeying scaled time/pause and Reduced Motion without gameplay RNG or ownership.
  `Game` uses runtime-zone presentation and no longer serializes the obsolete
  Dungeon_Finalized binding. The tilemap owner skips unused environments for
  Dungeon/Forest and retains the established other-zone path. Existing enemy-slot
  geometry refresh now runs after resizing in every zone. Phone evidence and
  source-preservation records: `ArtSource/ForestProductionIntegration/`.

- **Dungeon PixelLab Stage16 (2026-10-20, merged PR #203):** `DungeonPixelLabBattleArt`
  binds the 102 approved modules plus an additive 64px cell through Resources.
  The existing `DungeonPresentationArt` owns a non-interactive world-space canvas
  below the board, using whole physical source pixels and repeated masonry/floor
  pieces. `ResponsiveModularFrameFitter` assembles native corners, rails and clamps;
  existing portrait, wave and control owners consume those pieces. The portrait
  backing overfills a RectMask2D interior. The art-only preview is never instantiated.
  The 64px gems and board's previous uniform responsive fit remain authoritative;
  its native rim is placed around the live board rather than rescaling gem art.
  `GameplayPixelLayoutController` uses a Dungeon-only 360px fallback if the normal
  layout cannot fit. It retains uniform fractional board scaling by explicit user
  choice; integer native environment pixels do not imply integer board scaling on
  narrow physical screens. Character floor registration follows the live HP row,
  preserving animation pivots; resize changes refresh existing enemy-slot layout.
  `BattleFloorAnchor.EnemyFloorInset` now applies the approved six-native-pixel
  inset in every zone. `EnemySlotUI` also compensates the older HUD enclosure
  offset through `GameplayPixelLayoutController.BattleFloorCompensation`, keeping
  the original board/portrait rectangles. `PixelPerfectBattleCharacterUI` applies
  the same HP-relative source-floor registration in all five zones, preserving
  per-sprite pivots, image pixel snapping and the existing character sizing.
  Dungeon and Forest retain their approved floor line; scenery compensates for
  the inset so its rear edge, gate, props and platform remain in position.
  Independent pre-change Game captures and strict cross-zone/unchanged-rectangle
  assertions live in `SharedEnemyFloorTests` and Drowned Court Revision03 QA.
  Existing ability, consumable, settings, Guide and save/combat owners stay in place.
  Forest/Court and other-zone paths retain the previous implementation. The user
  approved the gameplay visuals; merged PR #203 supersedes the Dungeon binding below.
  Evidence: `ArtSource/DungeonPixelLab/Progress/Stage_16.md`.


- **Dungeon approved modular integration (2026-10-18):** `ApprovedDungeonBattleArt`
  binds the original 119 SideViewRebuild sprites and placement manifest by GUID.
  `DungeonPresentationArt` selects it only for Dungeon. The shallow stage consumes
  the existing combat-floor anchor; `ReferenceKitSurface` fits full native pieces
  inside decorative children without writing gameplay section rectangles. One
  tiled world wall covers the camera. Full padded side props and lower corners use
  Default-layer renderers below the board, with no SpriteMask trimming; overlay
  controls remain above them. `PlayerAreaThreeSliceFrameController`, `WaveTrackerUI`
  and `BoardVisuals` consume their original layout extents and replace only art.
  Eight board-rim pieces map the new opening into the existing reserved border,
  preserving board size, center and cell ratio. Shared controls/cells and other
  zone paths remain unchanged. Production-scene baseline comparisons, layering,
  Point-filtering, real-swap, pause and safe-area evidence live in
  `ArtSource/DungeonEnvironment/BattleIntegration/`. Complete review images and
  preview-only labels are never drawn as live UI. This supersedes only the
  Dungeon scenery/frame bindings in the earlier reference-kit entry below.

- **Approved three-zone reference kits (2026-10-17):** the user approved the native
  reconstruction. `DungeonPresentationArt` consumes separate registered PNGs
  for wall, arch, floor, player backing and side/bottom dressing. It does not
  import the assembled review screen. The existing tilemap owner suppresses the
  previous vista and old ambient overlays while a reference kit is selected.
  Forest/Court use separate far, middle and floor modules. Ironvein/Frostwake
  retain their current environment. `ReferenceKitSurface` fits a module within its existing
  owner's rectangle and rounds physical edges. Scenery and the wave/Guide/gear
  plates use Point-filtered responsive fitting; characters, item/ability icons
  and other controls keep their integer texel policy. The validator checks the
  registered rectangles explicitly, as well as safe bounds and Point filtering.
  `PlayerAreaThreeSliceFrameController` maps the approved player panel rectangle.
  `BoardVisuals` fits the 400x406 Dungeon or 410x414 Forest/Court rim around the unchanged square board using
  its 364x369 source opening; its 1.37% source-opening aspect correction affects
  only the rim. Individual cell tiles still belong to crumbling/board visuals.
  No resolution, input, RNG, hit, gem, enemy or move-clock behavior changes.
  The six shared control modules and quiet cell tiles are reused across
  Dungeon/Forest/Court. Native panel, plaque and well coordinates come from the
  approved source registrations; the runtime never loads the review assemblies.
  Forest/Court's arena ends at reference y=288, where the board rim starts. Its
  floor sprite excludes the ten source rows behind that rim; the owned slice is
  released with the presentation component.

- **Three-zone reference presentation (2026-10-14):** the existing geometry owner
  selects a 156px minimum bottom area, six-pixel preferred gaps and an 85% maximum
  board-width fit for Dungeon/Forest/Court. Their unified-combat top minimum is
  320px; other themes keep their existing reservations. Bottom heights round to
  even logical pixels so centered controls cannot land on half pixels. These
  three zones omit the extra top/bottom enclosures. The background owner pins
  their finite 768x512 vista to the top of its open mask; all 96 native tiles
  appear once. `BoardVisuals` consumes 28 unique atlas slices, including inward
  ornament space, at the board's existing uniform scale. No board rules or
  resolution timings are changed by this presentation geometry.

- **Current enemy art sources (2026-10-11):** `ArtSource/EnemyArtCohesion/`
  supersedes the older enemy source rectangles mentioned below. Native staging
  preserves sprite GUID/fileIDs and clip bytes. Expanded canvases use a fixed
  source floor four pixels above the bottom; `PixelPerfectBattleCharacterUI`
  compensates that pivot after stable 64-pixel reference sizing. The development
  layout validator measures opaque enemy bounds for containment, retaining full
  rectangles for integer scale checks. No pose-dependent trimming, gameplay
  timing change or new presentation owner is introduced. Player art is unchanged.

- `BattleBackgroundTilemapController` owns world-background placement and clipping. Its generated rectangular SpriteMask follows the TopHUD interior inset by the native 16px frame and covers only the authored Default/-100 through -70 background orders. The board mask covers BoardBackground through WorldUI, excluding the background without changing board SpriteRenderer or UI sorting. Tilemaps retain authored unit scale, cell size and 64 PPU. The map origin is snapped to the 1/64 world grid after the Pixel Perfect Camera projection update, and the floor marker consumes that snapped baseline. The screen-space battle frame remains above the world background. Battle scenery uses only the Tilemap; the legacy section images, sprite floor settings, and fitted world sprite have been retired. `BattleBackgroundViewportValidation.Run` checks oversized-tile leakage, production board-mask isolation, scale and floor alignment at 1080x1920 and 1080x2400 in a graphics-enabled batch editor (omit `-quit`; the validation exits after its frame loop completes).

- `GameplayPixelLayoutController`, installed on the gameplay safe root by `RuntimeScenePresentationBootstrap` for every scene load, is the only writer of that root, `TopHUD`, `GameArea`, and `BottomHUD`. `SafeAreaFitter` is disabled on that root; other scenes may continue using it. Device constraints come from `UnityEngine.Device.Screen.width`, `height`, and `safeArea`: Unity's simulator-aware API, identical to `Screen` in device builds. All constraints enter the geometry calculation together. There are no guessed mobile bezel sizes or gap-limited HUD movements after fitting.
- The gameplay Canvas uses Constant Pixel Size at the largest positive integer scale fitting the native 448px minimum battle-content width plus safe padding. This minimum derives from the 146px player section, section/content margins, and three 80px enemy-slot allocations. Vertical feasibility (256px battle minimum, 176px bottom, two 6px gaps, and the board) can reduce that integer scale. The old 540x960 reference does not impose arbitrary scale thresholds. Canvas reference PPU remains 64. The safe viewport is rounded inward to this logical grid with four additional logical pixels on each edge. Decorative backgrounds may remain edge-to-edge; framed content uses the reported safe area plus pixel-grid padding.
- The stack has two gaps of at least six logical pixels, with a preferred gap of two native frame thicknesses (32px). The bottom enclosure starts at 176 logical pixels: two native 80px corners plus a 16px straight section. The 176×64 ability button sits 24 logical pixels below the enclosure center, flanked by 64×64 potion/Bomb slots at x=±136. The original energy art is rotated 90 degrees above the button with a runtime energy count. These controls fit inside the native borders without changing the enclosure or board geometry. The battle region has a 256px minimum, 320px preferred height and 480px maximum. When surplus height would create large empty gutters, the battle enclosure grows first, then the bottom enclosure can add up to one 64px art cell (240px maximum). Only tiled enclosure geometry grows; art and character scales remain governed by their existing pixel-grid consumers. TopHUD and BottomHUD anchor to the upper and lower safe viewport edges. The square board fills the available width/height and remains centered between them; remaining surplus height is split between the gaps with at most one logical pixel difference. Inward rounding plus four logical pixels of breathing room keeps the entire framed content inside the reported safe area.
- `BoardLayoutController` consumes the assigned `GameArea`. Its render callback is registered in Start, after URP Pixel Perfect Camera's OnEnable callback, so it measures the actual updated projection before fitting. It uses the assigned uniform fit ratio and converts that ratio to world scale using the current camera mapping and Assets PPU (64). The board center is snapped in physical screen coordinates. PPC's per-renderer world-grid snapping stays off: that separate 1/64-world-unit grid conflicts with a board scaled by 0.5 under a 2x camera projection. Render scale remains 1 and MSAA remains off.
- **Phone board sizing:** the board fills the available width or remaining height, whichever limits it, using uniform fractional scaling when needed. This supersedes the earlier integer-only / below-552px exception following phone feedback: that policy nearly halved the board width at 1080px. Canvas and HUD art retain integer scaling; board source texels can occupy uneven physical pixel widths under Point filtering. The validator checks the assigned ratio and uniform frame scaling rather than requiring integer board texels.
- `ResponsiveModularFrameFitter` owns only frame internals and keeps native corners/edge density. Tiling may terminate at a whole source-texel boundary; partial texels and arbitrary tile-density scaling are forbidden. `BottomHudModularFrameController` builds the shared frame but never resizes the HUD or positions the ability. Mirrored frame pieces retain unit-magnitude axis signs for reflection.
- `PlayerAreaThreeSliceFrameController` retains the custom player frame and owns its section geometry, including the arena's native 16px border plus a six-pixel interior gap. The player section retains its pre-expansion height: min(290, available TopHUD height) minus the existing 22px top/bottom insets, vertically centered in the battle area with at most half a logical pixel of grid rounding. Its character/base floor receives the same centering offset so the player HUD retains its internal arrangement. The battle enclosure can grow beyond its 320px preferred height while this player frame remains capped. The former `PlayerAreaFrameSpacingController` is removed. `TopBattleLayoutController` builds battle content; `TopBattlePresentationController` consumes the assigned height and positions the floor and contents without partitioning the screen.
- `AbilityButtonUI` owns the shared 176x66 button, native 147x24 silver energy frame with a transparent 117x8 live-fill window, and display-only integer fill steps. The existing 176x64/144x32 layout remains a legacy fallback. It never resizes its enclosing HUD. Pixel-art UI roots use `(1,1,1)`, with native dimensions or source-texel-compatible RectTransform sizes. `GameplayPixelGrid` and `PixelPerfectBattleCharacterUI` use the same physical screen phase; character width and height share one integer physical source-texel ratio rather than independently rounded dimensions. Board gems use native presentation scale; generation, matching, energy, damage, and shield behavior remain independent of this presentation policy.
- `PlayerHudCenteringController` is the final owner of the player sprite/gem/health-bar stack after responsive layout and pixel sizing. It keeps four logical pixels between their fixed containers, then centers their combined bounds inside PlayerPanel. A disabled legacy Image does not hide a container whose modular health-bar children still render. The stack uses full fixed animation bounds, never per-pose opaque bounds.
- Combat idle production sources live in `ArtSource/CombatIdles/`. Explicit editor helper `CombatIdleImporter.Run` copies the PNGs unchanged and authors Point/FullRect sprites and looping `Image.m_Sprite` clips under `Assets/_Game/Art/CombatIdles/` and `Assets/_Game/Animations/CombatIdles/`. All four loops contain nine 130 ms frames (1.17 seconds). All four use fixed 64×64 slices and bottom-center pivots; Bardley's source contact is now normalized to row 63 across idle and ability. Existing `PlayerBattleCharacterPresenter` and `EnemyVisualPresenter` consume the four definition references. Animation curves contain no transforms or combat events; gameplay/impact timing retains its existing owners. `CombatIdleValidation.Run` is an opt-in graphics-enabled batch Play Mode check of the production Game scene; see `Docs/Validation/COMBAT_IDLE_VALIDATION.md`.
- Combat actions live in `ArtSource/CombatActions/`. `CombatActionImporter.Run` extends the existing four controllers: 8-frame, 680 ms Farmer/Pan auto-attacks and 10-frame, 880 ms player ability casts, each returning to Idle. Enemy sheets are 96×64 with a 16-pixel symmetric canvas expansion; existing 64-pixel reference sizing preserves body scale and bottom-center floor. Player idle/cast slices are both 64×64.
- `PlayerAbilityController.AbilityActivated` emits once after runtime acceptance and successful energy spend; `PlayerBattleCharacterPresenter` consumes it for the optional Ability trigger. The presenter installs on subsequent scene loads as well as initial startup. State/energy notifications and persistent effects do not retrigger a cast. Gameplay effects still belong to the ability runtime.
- Farmer/Pan opt into `timeAutoAttackFromAnimation` and `useAuthoredAutoAttackMotion`. `EnemyCombatFeedback` skips its generic UI lunge for these definitions. `CharacterAnimationPlayback.AutoAttackImpact` relays the 320 ms event through `EnemyActionAnimationPresenter`, which resolves it in the same frame's LateUpdate after Unity has applied the Image sprite curve. The queued presentation ID rejects cancelled/replaced hits. Existing `EnemyAutoAttack` payload/ownership guards remain authoritative; a 670 ms completion event acknowledges recovery, and the clip ends at 680 ms. Scaled-clock timeouts pause with gameplay and still resolve/release missing-animation actions. A new accepted authored hit restarts its own clip, preventing a cancelled clip's late event from supplying a replacement attack's hit.
- `CombatActionValidation.ImportAndRun` is the opt-in graphics-enabled production-scene check for the above clips, events, accepted ability casts and every pose's portrait grounding/centering. It uses disposable account profiles, never the user's run.
- Local enemy sources live in `ArtSource/LocalEnemies/`. `CombatActionImporter.ImportLocalEnemies` uses the same importers to extend Miner, Basket Villager and Barricade Villager without reimporting the original four. Miner uses fixed 96×80 cells; the other two use 64×64 idles and 96×64 actions. All retain bottom-center pivots and the existing 64-pixel reference scale. `PixelPerfectBattleCharacterUI` compensates taller center-pivoted Image canvases on the actor root, preserving the layout-owned spawn anchor and feedback-owned VisualRoot. The offset is constant across the Miner's states and recomputed for resized pixel scales; it never follows the airborne silhouette. All three floor rectangles must agree and clear their health bars.
- These three enemies opt into authored auto-attack motion. Miner and Barricade Villager additionally opt into `useAuthoredSpecialAbilityMotion`: an accepted special receives an actor action ID and directly restarts Ability. The 360 ms contact is relayed after the sprite update; the 870 ms completion releases recovery. `EnemySpecialActionAvailability` waits for a settled board before starting these authored specials, including when two enemies become ready together. BoardController's existing mutation queue accepts optional impact gating for barricade placement as well as mining. It retains capacity checks, pause-aware three-second missing-impact fallback, cancelled-owner checks, and centralized environmental clear/refill. Authored barricades begin their existing materialization on contact; older untimed placement retains its prior visual sequence. Presenter completion fallback covers missing recovery events after contact.
- `LocalEnemyAnimationValidation.ImportAndRun` checks these eight clips in a graphics-enabled production Game scene with disposable profiles, including actual damage, mining/build contact, missing-event fallback, pause, cancellation and every pose at two portrait sizes.
- `CombatIdleImporter.ImportEnemyFamily` imports the selected nineteen enemy idles from Miner through King using `LocalEnemies/`, `GuardIdles/` and `RemainingCast/SelectedIdles/`. `ImportGuards` remains the four-guard subset. The existing nine-frame/130ms Point/FullRect import and definition-selected controllers remain authoritative; no runtime owner is added. Source names map SwordKnight to Enemy_Knight, RoyalMage to Enemy_CourtMage and RoyalArcanist to Enemy_RoyalArchbishop. Only visual references change; local action states/events and generic guard/knight/royal action feedback retain their existing timing. `CombatIdleValidation.ImportEnemyFamilyAndRun` verifies source bytes, actual scene playback/pause and all 171 poses at two portrait sizes. The stronger `RemainingCast/Idles` candidate remains rejected and is not an import source.
- Editor/development `GameplayPixelLayoutValidator` reports device/logical/physical rectangles, gaps, clearance, source-texel ratio, board origin, frame piece bounds, scale, missing pieces, and known competing layout components. It checks frame, artwork and text containment, bounded section heights, square board geometry, balanced gaps and Point-filtered imported pixel art. `GameplayPixelLayoutTests` provides 112 geometry and actual-scene cases (16 resolutions × seven safe areas), invalid-input and deliberate scene-violation checks, and a separate seven-profile Device Simulator run using the actual device API without an override. Fixtures and provenance live in `Scripts/Editor/PortraitDevices`; reports and screenshots go to `.utmp/PortraitLayout`. Screenshot inspection remains separate from numeric assertions.
- `Dungeon Matcher > Validation > Board Frame Play Mode` exercises production swaps using temporary Play Mode fixtures and saves native Game View screenshots plus a renderer report under `.utmp/FrameVerification`. Passing renderer assertions does not replace visual inspection of the captured frames.

## BoardController ownership

`BoardController` is the authority for board rules and mutable grid state. Its partial files divide implementation by concern, but compile into one component and one ownership domain.

It owns:

- the `Gem[,]` grid, playable-cell state, swaps, matching, gravity, refill, and reshuffle;
- special-gem creation, activation, expansion, and chaining;
- mined cells, pinned gems, barricades, and their interaction with clears;
- board-clear contexts and the handoff to combat, healing, energy, and presentation consumers;
- acceptance and serialization of board-changing player abilities and enemy mutations.

`BoardController` must remain character-agnostic. Character and enemy runtimes may request generic board work, but must not mutate the grid, gem coordinates, obstacle dictionaries, or resolution state directly.

Do not create a second resolver, gravity pass, special-chain engine, or obstacle mutation coroutine outside this authority.

## Deterministic board-resolution pipeline

One accepted board action follows one authoritative, ordered resolution pipeline. Seeded `SavedRandom` streams and the bounded continuation journal also reproduce accepted inputs across saved-run recovery. The board/refill stream can be restored independently for a board photograph; enemy and encounter randomness retain their present state. See combat continuation ownership below for scope and compatibility.

For an ordinary player swap, `BoardController.TrySwap` performs this sequence:

1. Validate the two gems and acquire board ownership with `isBusy` before animation or mutation.
2. Swap the grid positions and visuals.
3. Resolve a supported color-crystal interaction, or find matches created by the swap.
4. Reverse an invalid ordinary swap without producing a valid-turn event.
5. For a valid match, call `ResolveCascades` and retain board ownership until it completes.
6. Release `isBusy`, then invoke `ValidPlayerMoveCompleted` exactly once for the accepted player move.

Color-crystal, double-color-crystal, and accepted board-changing ability paths have specialized orchestration, but reuse the same board-owned clear, special expansion, gravity/refill, cascade, and reshuffle operations. They are not independent board resolvers.

## Board busy and ownership rules

- The private `isBusy` flag represents active board ownership.
- Public `BoardController.IsBusy` is broader: it is true when `isBusy` is true or when `HasPendingBoardMutation` reports an active or queued structural mutation.
- Pointer input, selection, hints, forced reshuffles, and board-changing ability acceptance gate on the busy/pending-mutation state.
- Once an action is accepted, ownership must be acquired synchronously and held until all gameplay state, cascades, refill, and required reshuffle are complete.
- Never release the board between substeps of one logical action. That would allow overlapping input, duplicate resolution, or an enemy mutation to enter mid-cascade.
- `ProcessBoardMutations` waits for current board work, sets `isBusy`, drains the shared mutation queue serially, and releases ownership in `finally`.
- External systems should use accepted request methods such as `TryQueueMineRandomCell`, `TryQueuePinRandomGem`, `TryQueuePlaceBarricades`, and the matching cleanup queues. They must not start competing board coroutines.

The ownership invariant prevents double resolution, duplicate rewards, duplicate damage, duplicate mutation, and recursive trigger bugs.

## Clear, cascade, and refill flow

`ResolveCascades` is the ordinary resolution loop:

1. Build connected match groups and special-gem creation requests.
2. Expand the initial clear set through bomb/special chaining.
3. Report the authoritative match and additional special clears to combat and VFX with their source and cascade depth.
4. Run `ClearMatches`, preserving any gem selected to become a newly created special.
5. Resolve color crystals triggered by bomb paths according to the protected/queued crystal sequence.
6. Run `CollapseAndRefillBoard` and wait for movement and landing presentation to settle.
7. Scan the settled board for new matches and repeat with the next cascade depth.
8. When no matches remain, reshuffle if no legal move exists.

`ClearMatches` is the board-state removal point. `CollapseAndRefillBoard` compacts movable gems into playable destinations, respects non-playable cells and pinned gems, creates replacements, updates grid coordinates, and waits for their movement.

Environmental mutations call `ResolveEnvironmentalBoardChange`, which reuses collapse/refill, settled-board matching, cascade resolution, and reshuffle. Environmental destruction deliberately bypasses normal clear rewards unless a specific rule reports a clear context.

## Special-gem chaining

- `BuildBombExpandedClearSet` uses a queue plus visited/clear sets to expand row, column, poison, healing, and shield bomb effects without recursive activation or duplicate clears.
- Color crystals reached by bomb expansion are protected from the immediate explosion and represented by `BombTriggeredCrystalRequest`; they activate against the refilled board in the defined sequence.
- Normal color-crystal, bomb-plus-crystal, bomb-triggered-crystal, and double-crystal paths all return to board-owned refill, cascade, and reshuffle operations.
- `SpecialGemCreationRequest` identifies the one matched gem preserved as the new special. Only genuinely destroyed colored gems are rewardable.
- A color crystal's hidden original `GemType` is explicitly excluded from damage, healing, energy, and other color-based rewards.
- Expanded clear sets and visited sets are authoritative. Presentation must not independently discover or add gameplay targets.
- Expansion computes targets without applying bomb effects. Genuine activation paths opt into `ClearMatches` special activation; it commits effects when all gem shell/icon renderers hide at shatter. Environmental removal and double-crystal sweeps retain non-activating removal semantics.

Preserve current chaining and obstacle interaction semantics unless an approved feature explicitly changes them.

## Combat and damage flow

For normal and special board clears:

1. `BoardController` constructs a `BoardClearContext` containing gem type, rewardable gem count, trigger count, cascade depth, clear source, and match type.
2. It invokes `BoardClearResolved` for systems that consume the clear itself, including `PlayerAffinityHealing` and active clear-driven ability effects.
3. It passes the context to `CombatController.ResolveGemClear`, or to `ResolveFixedGemDamage` for the established fixed-damage ability path.
4. `CombatController` creates a `GemDamageContext`, raises `BeforeGemDamage`, and targets each active initialized enemy whose `AssignedGemType` matches the clear's gem type.
5. `EnemyActor.TryTakeDamage` is the final authority for shield-aware enemy damage, HP mutation, and defeat.
6. `BoardController` emits `BoardClearOutcomeResolved` with whether a matching enemy was damaged. Energy generation consumes this outcome rather than trying to infer combat success separately.

This ordering keeps clear identity, weakness matching, damage modifiers, actual health mutation, and downstream rewards distinct while preventing duplicate reports.

Player damage follows its own actor authority: `EnemyAutoAttack` calls `PlayerActor.TryTakeDamage`, and `PlayerActor` resolves shield and HP effects. Healing and shield grants also enter through separate `PlayerActor` methods.

Specialized current paths must be understood before modification. `RoyalDecreeRuntime` applies its per-gem bonus through `EnemyActor.ResolveDirectDamage`. The weakness presenter reads its current target and the recipient's `EnemyStagger` owns buildup throughout. Separately, `EnemyPoisonStatus` uses `EnemyActor.TryTakeDamageWithoutFeedback`; those paths keep health mutation in `EnemyActor` but do not pass through the normal `CombatController` gem-clear pipeline. Treat them as explicit existing behavior, not as permission for new features to bypass the appropriate established damage flow.

## Player definitions and ability runtime responsibilities

### `PlayerDefinition`

A `ScriptableObject` containing stable player identity, base maximum health, affinity gem type, presentation references, and active/passive definition references. `PlayerActor` is initialized from the selected or fallback definition and owns runtime health state.

### `CharacterAbilityDefinition`

An abstract `ScriptableObject` containing stable ability identity, UI data, energy cost, and an optional `RuntimeType`. Concrete definition types own ability-specific tunable data, not runtime state.

### `PlayerAbilityController`

The character-agnostic activation coordinator. It:

- reads the active definition from `PlayerActor`;
- locates a supporting `IPlayerAbilityRuntime`, adding the declared `RuntimeType` when necessary;
- checks player state, runtime state, runtime support, activation legality, and available energy;
- calls the runtime first and spends energy only after `TryActivate` succeeds;
- cancels the runtime if the post-acceptance spend unexpectedly fails;
- exposes state for the ability UI.

Runtimes may be serialized scene components or definition-declared components. The current scene serializes `RoyalDecreeRuntime`; `CrackedGemsAbilityDefinition` declares `CrackedGemsRuntime` for generic installation.

### Ability runtimes

`IPlayerAbilityRuntime` defines support, activation checks, accepted activation, active state, cancellation, and state-change notification. A concrete runtime owns character-specific target selection, duration/state, subscriptions, and presentation coordination. Board-changing runtimes must ask `BoardController` to accept and own the mutation.

Known implementation boundary: `BoardController.CrackedGems.cs` currently contains the board-owned resolution required by `CrackedGemsRuntime`, exposed through ability-named methods. The grid mutation still follows board ownership and the standard clear/combat/refill flow, but the API is less generic than the intended character-agnostic boundary. Report this discrepancy before any refactor or behavior change; do not use it as precedent for adding more character rules to `BoardController`.

## Ability energy separation

Energy has three separate owners:

- **Generation:** `PlayerAbilityMatchEnergyGain` subscribes to `BoardClearOutcomeResolved` and calculates gains from clear source, match shape, cleared count, and whether a matching enemy was damaged. `BoardClearContext.GrantsSpecialEnergy` permits player-owned bomb/crystal clears and explicitly opted-in Cracked explosions during abilities. Other Ability clears remain ineligible and ordinary match energy remains paused during active abilities.
- **Storage:** `PlayerAbilityEnergy` owns current energy, maximum energy, clamping, reset, addition, spending, and `EnergyChanged`.
- **Spending:** `PlayerAbilityController` checks the definition's cost and spends only after runtime acceptance.

Do not merge these responsibilities. In particular, a board clear should describe its source accurately; changing it to `Match` or `Bomb` to obtain energy would create an unintended refund path.

Enemy white-flash presentation has one material writer, `EnemyCombatFeedback`. Poison requests a timed hit flash from that owner; expiry combines with current stagger state instead of restoring a captured temporary value. Disable and defeat clear temporary state.

Player shield combat numbers consume `PlayerActor.ShieldDamaged`, which contains actual shield loss after mitigation. HP numbers continue to consume actual `DamageTaken`, in a separate display lane. At zero shield, `PlayerPanelUI` hides the compact `ShieldBarUI` track immediately. Both actor presentations retain their HP fill and text. The shared shield geometry uses the modular HP frame's content insets, preventing the legacy full-size blue overlay.

## Enemy data and runtime responsibilities

- `EnemyDefinition` is the per-enemy `ScriptableObject` for identity, prefab and presentation, base combat values, spawn eligibility/weight, category, special-ability kind and cadence, and ability-specific data currently represented there.
- `EnemyDatabase` supplies eligible weighted definitions.
- `WaveSpawnProfile` produces a category-based `WaveSpawnPlan`; `DifficultyProfile` converts a definition, wave, category modifiers, and player-power input into `EnemyRuntimeStats`.
- Every zone and summoned actor reaches the same `WaveController.CreateEnemy`
  path and serialized `DifficultyProfile_Standard`, using global `currentWave`.
  Local zone visit position never resets stat scaling. The 2026-10-07 provisional
  HP anchors and post-100 growth live in that profile; damage/speed/cadence fields
  retain their previous settings, and player-power correction is off. Continue
  restores the saved global wave before creation, then restores saved current HP
  against the recalculated cap without granting health.
- `WaveController` selects definitions, instantiates the configured prefab, initializes `EnemyActor`, assigns a gem weakness, initializes `EnemyAutoAttack`, and asks `EnemySpecialAbilityRuntimeFactory` to install the configured runtime.
- `EnemyActor` owns runtime HP, shield, weakness, scaled stats, defeat, and the valid-player-turn counter that makes a special ready.
- `EnemyAutoAttack` owns continuous attack cadence and sends player damage through `PlayerActor`. Definitions may optionally provide one follow-up auto-attack hit and a non-negative delay after the primary presentation's completed-return acknowledgement. The primary and follow-up are independently scaled and resolved as separate `PlayerActor.TryTakeDamage` calls inside the same attack cadence. For a follow-up sequence, `EnemyAutoAttack` retains action ownership while `EnemyCombatFeedback` acknowledges each generic lunge's impact and completed return using that hit's presentation ID. The next hit cannot begin before the required return acknowledgement and configured follow-up delay, and the cooldown cannot begin before the final return; one-shot guards and real-time fallbacks prevent duplicate damage or presentation-dependent stalls. Definitions with no follow-up retain the established single-hit path.
- `MinerEnemyAbility`, `CrossbowGuardEnemyAbility`, and `BarricadeEnemyAbility` react to runtime events and request BoardController-owned mutations. They do not directly change the grid.
- `ShieldingAlliesEnemyAbility` consumes the authoritative active-enemy roster supplied by `WaveController` and grants shield through each living target's `EnemyActor`. It does not mutate the board, HP, or UI directly.

Shared board code must never switch on a concrete enemy identity. Add enemy behavior through definition data and an enemy runtime that requests generic operations.

## Wave and enemy board-manipulation timing

The 2026-11-10 revisions retain this queue. Court Mage ownership extends the
shared Frost map with persistent actor IDs; old frozen pins migrate at restore.
Column warnings extend `CellResponseThreat` rather than introducing another
warning pipeline. Their physical destruction receipt must originate from player
resolution, excluding cascades produced inside an enemy/environment mutation.
Hearth Ember uses ordinary one-hit barricade occupancy/destruction; a board move
event advances exactly-once fixed-target healing. Owner/target death requests
queued removal without the player-break thaw reward. Travel removes Ember and
ice alongside existing zone-owned cleanup.

`ShieldbreakerChargeRuntime` owns its saved channel and recovery; both impacts
use `PlayerActor.TryTakeDamage` independently. `EnemyChannelRuntime` records
Cantor pending healing and receives actual bubble receipts, excluding enemy
mutation context. Existing AIR and snare accounting is unchanged. Captain
readiness helpers only change counters, with a one-move floor and held-state
guards; King's immediate command path is untouched.

- `BoardController.NotifyValidPlayerMoveCompleted` is called once after a successful player swap has completely resolved. Cascades never call it independently.
- `WaveController` snapshots active enemies and calls `EnemyActor.RegisterValidPlayerTurn` once per active enemy for that completed move.
- Ready enemy runtimes may immediately queue board work. All mining, pinning, cleanup, and barricade requests share `pendingBoardMutations` and `ProcessBoardMutations`.
- The mutation processor waits until the player's resolution releases `isBusy`, then owns the board until every queued structural change, refill, resulting cascade, and reshuffle has settled.
- Cascades caused by enemy/environmental board changes do not count as additional player turns.
- Some enemy runtimes also listen to `ValidPlayerMoveCompleted` to retry a ready action when an earlier board state had no legal target; the ready state is not permission to mutate outside the queue.
- When a final enemy dies during board resolution, `WaveController.AdvanceToNextWaveWhenReady` waits for `BoardController.IsBusy` to become false before spawning the next wave. This prevents old cascades from damaging new-wave enemies.

Wave transitions also expose generic registered `IWaveProgressionGate`
instances. The run-upgrade coordinator holds this gate after waves divisible by
five, waits for the board to settle, presents the choice, and releases the gate
after one accepted selection. `WaveController` does not know about upgrade UI,
and the UI never increments waves or spawns encounters.

External modal gameplay input uses disposable reference-counted tokens owned by
`BoardController`. These block pointer begin/end, selection, drag/swipe, and swap
acceptance without marking an already-running resolution busy or interrupting
it.

## Run upgrade ownership and resolution

`RunUpgradeRuntime` is scene/run scoped and is the authority for selected stable
upgrade IDs and stack counts. It resets on a new battle-scene run and never
persists temporary upgrades through `PlayerPrefs`. Definitions and the catalog
are immutable `ScriptableObject` data; runtime application never mutates them.

`UpgradeDraftGenerator` filters wave bounds, stable `PlayerId`/`AbilityId`, max
stacks, prerequisites, and bidirectional exclusions, then performs weighted
selection without replacement. Its dedicated `System.Random` is seeded from the
encounter seed through a stable mix but never reads or advances the encounter
RNG instance.

Gameplay systems query the side-effect-free `RunUpgradeResolver` only at their
existing authoritative resolution point. Numeric ordering is base, summed flat,
summed additive percentage, stable-ID multiplicative, then clamp/round. Missing
runtime state returns the base value. Current hooks are normal gem-clear damage
(fixed ability damage remains distinct), maximum HP, healing, shield grants,
ability-energy gain/cost, barricade durability damage, and Cracked Gems target
count. Typed mechanic capabilities are the extension boundary for non-numeric
behavior.

The expanded catalog grants typed mechanics at the same pick transaction. `RunUpgradeRuntime` owns `RunCardEffects` and its optional checkpoint snapshot. Accepted swaps supply opening groups, physical gem identities and actual line clears. Character abilities supply their own center, route and recipient receipts. The actor, board and ability owners still apply health, shield, energy, status durations, durability and enemy damage. Settled checkpoints retain banked effects, visited hazards and directional bomb creation moves. Restoring ownership does not grant a pick or replay its effects.

## HP and shield system separation

`CombatAmounts` defines final combat quantities in five-point steps. Actor damage, healing, grants, caps and revival enforce it; `EnemyRuntimeStats` and `DifficultyProfile` normalize scaled enemy values. Continuation restores old odd-valued resources into the same units. Float scaling coefficients remain internal until resolution. Energy and board durability are outside this policy.

King completion updates the existing run journal without setting `RunSession.IsFinished` or finalizing rewards. The wave gate releases normally; normal death/explicit-end settlement pays the King bonus once. Existing roster selection, named-leader exclusions and endless difficulty curves continue beyond wave 30.

`PlayerActor` owns separate `currentHealth`/`maximumHealth` and `currentShield`/`maximumShield` values, normalized values, and event streams.

- `Heal` affects HP only.
- `GrantShield` affects shield only and enforces the shield cap.
- `TryTakeDamage` applies the configured reduction when shield was active at the start of the attack, consumes shield, and gates the entire hit from HP whenever shield was initially present.
- Defeat is determined by HP, not shield; revival restores HP and resets shield.
- `PlayerPanelUI` presents shield separately from HP and consumes the separate events.
- `CombatController.HealPlayerFromBomb` and `GrantPlayerShieldFromBomb` call the corresponding distinct actor methods.

Never reuse HP fields/events for shield or change shield rules as a side effect of unrelated combat work.

`EnemyActor` independently owns enemy `currentHealth` and `currentShield` state. Enemy shields are distinct from HP and use their own cap, normalized value, grant API, and change/damage events.

- All established damage sources remain shield-aware by entering through `EnemyActor.TryTakeDamage` or `TryTakeDamageWithoutFeedback`.
- If shield was active at the start of a hit, `EnemyActor` applies the enemy shield reduction and final five-point rounding once to the whole hit, consumes shield, and discards excess. The next separate unshielded hit uses full damage. The initial shield state is captured before callbacks, so Emergency Plating cannot make the same hit consume a second shield pool.
- `GrantShield` changes shield only and clamps it to the enemy shield cap. Ability runtimes must use this API rather than changing HP or presentation.
- Enemy defeat remains based on HP reaching zero. Initialization resets shield so it cannot persist between enemy instances or waves.
- `EnemySlotUI` observes enemy shield events and updates the compact `ShieldBarUI` track below the HP frame while shield is active. HP and rank art remain visible. It is presentation-only, and missing shield presentation cannot prevent gameplay resolution.

## Gameplay and VFX/presentation separation

- `BoardController.TileBursts` snapshots actual destroyed tile centers before clear and emits immutable `TileBurstVFXContext` batches at shatter. `TileBurstVFXController` pools centered native sprites; absent art retains existing procedural fallbacks. Overlapping families choose one deterministic material per cell; preserved rewards and protected crystals are excluded. The cue adds no gameplay wait. `GemsLanded` coalesces first gravity contacts per rendered movement frame, including completion after a long frame.
- `CombatAudioController` observes committed board/actor/ability events, groups cues, applies a six-voice priority/headroom budget, and suppresses pause/focus/recovery playback. Actor heal/shield/status notifications describe actual effects only. `MobileHaptics` coalesces short system-respecting Android/iOS feedback; unsupported devices omit it. These consumers never change combat or board state.
- `DungeonPresentationArt` decorates the existing layout: world masonry behind the masked scene, inset tiled HUD/player backgrounds, and menu art. `NativePixelArtwork` retains integer physical menu-art scaling. `DungeonPresentationArtImporter` dresses the existing environment prefab at its authored scale/sorting; it does not introduce a second scenery/layout owner.

- Gameplay code computes authoritative targets, clear sets, damage, and state transitions before presentation consumes them.
- Board presentation is driven through contexts/events such as `GemMatchVFXRequested`, `BombVFXRequested`, `CrackedGemTargetsSelected`, and the color-crystal VFX context. VFX controllers must not add gameplay targets or mutate board state.
- `ClearMatches` and movement coroutines may wait for presentation timing, but the grid and clear sets remain authoritative.
- Missing optional sprites, presenters, or VFX components must fall back safely or skip presentation without changing the gameplay result.
- Animation Events may coordinate an enemy impact frame, but gameplay has timeout/fallback paths so a missing event or interrupted clip cannot leave an attack or board mutation soft-locked.
- Presenters such as enemy lifecycle/combat feedback, board VFX controllers, combat text, and player UI observe runtime events. They do not own HP, shield, weakness, wave, or board state.

## ScriptableObject and Unity serialization considerations

Unity serialization is part of the architecture, not an incidental editor detail.

- `PlayerDefinition`, concrete `CharacterAbilityDefinition` assets, `EnemyDefinition`, `EnemyDatabase`, `DifficultyProfile`, and `WaveSpawnProfile` carry gameplay configuration through serialized assets.
- `Assets/_Game/Scenes/Game.unity` serializes the live component graph and many tuned fields, including references among `BoardController`, `CombatController`, `WaveController`, `PlayerActor`, energy/ability components, and their data assets.
- `EnemyPrefab_General.prefab` provides the current common enemy runtime component base; `EnemyDefinition` assets reference the prefab and per-enemy data.
- Serialized scene, prefab, and asset values override C# field initializers. Changing a C# default alone does not update an existing serialized value.
- Script, asset, sprite, scene, and prefab links rely on GUIDs in `.meta` files. Preserve `.meta` files and inspect GUID references when moving or replacing serialized content.
- Renaming or changing the type of a serialized field can discard data unless migration is handled deliberately. Inspect all affected scenes, prefabs, and assets rather than assuming compilation proves the wiring is intact.
- All `BoardController` partial fields serialize onto the single `BoardController` component in the scene.
- Runtime-added components are not a substitute for required serialized data unless the architecture explicitly provides safe discovery/default behavior.

## Enemy summoning, interception, and temporary attack-speed modifiers

The Town Marshal feature adds three reusable enemy-runtime capabilities without moving ownership into `BoardController`:

- `IEnemySummonService` is the narrow contract used by enemy runtimes that need to request a real enemy spawn. `WaveController` implements it because the wave system owns enemy slots, active-enemy membership, weakness assignment, scaled runtime stats, prefab initialization, lifecycle VFX, and wave-completion accounting.
- `WaveController.TrySummonEnemy` may only use a genuinely free configured enemy slot. A successful summon is initialized through the same `CreateEnemy` path as normal wave enemies, added to `activeEnemies`, and therefore remains an independent wave member until defeated. Enemy runtimes must not instantiate enemy prefabs or mutate the active roster themselves.
- `EnemySpecialAbilityRuntimeFactory` may pass the summon service to runtimes that require it. Runtimes that do not summon remain unaware of this capability.
- `EnemyActor` owns optional one-hop damage interception through `SetDamageRedirectTarget` / `ClearDamageRedirectTarget`. Normal `TryTakeDamage` may redirect one incoming damage instance to the designated living enemy, but the redirected hit is resolved with further redirection disabled so interception cannot recurse through a chain. `TryTakeDamageWithoutFeedback` bypasses interception, preserving already-applied damage-over-time behavior.
- Damage interception changes only the destination of the established actor damage call. The receiving actor still owns shield reduction, HP mutation, feedback, and defeat. Combat and board systems do not special-case the Town Marshal.
- `EnemyAutoAttack` owns a runtime attack-speed multiplier in addition to the definition/difficulty-derived base interval. Temporary buffs accelerate the existing countdown rather than creating a second attack loop, changing attack damage, or rewriting serialized base stats. Resetting the multiplier returns the same attack loop to normal speed.
- Town Marshal's retreat visual is presentation-only. The runtime's authoritative protection state is the `EnemyActor` redirect target and its move-limited lifetime; missing or replaced art cannot change whether damage is intercepted.

These capabilities are generic infrastructure. Future summoners, bodyguards, or temporary speed buffs may reuse them, but their lifetime, ownership, persistence, targeting, and balance rules must remain explicit per mechanic rather than inferred from Town Marshal.

## Validation workflow

For C# gameplay, runtime, or editor changes, run from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/Validate-Unity.ps1
```

The script reads the exact editor version from `ProjectSettings/ProjectVersion.txt`, locates that editor (or uses `UNITY_EXE`), launches Unity in batch mode, and fails on a nonzero exit or recognized compilation/project-open errors.

- Diagnose and fix failures caused by the change before treating implementation as complete.
- If Unity cannot validate because the project is open elsewhere, report validation as blocked.
- Run relevant automated tests when they exist.
- Distinguish static/code review from Unity runtime verification.
- Never claim Unity validation passed unless the script actually completed successfully.
- Documentation-only changes do not require Unity validation. Art-only changes that do not affect Unity serialization or runtime code also do not require it.

## Siege Sergeant integration

- `SiegeSergeantEnemyAbility` owns the alternating cadence, one pending warning, stagger/action availability, cleanup and conditional defence. Definition data supplies warning moves, base hammer damage and defence reduction alongside the existing barricade fields.
- `BoardController` remains character-agnostic. `TryQueuePlaceBarricades` has opt-in straight-line preference and special-gem protection; existing callers keep their old defaults. Candidate selection is repeated at execution to account for preceding mining or obstacle requests.
- `BoardController.TargetedClears` adds generic gem-pair marking and environmental clearing to the existing mutation queue. `GemPairThreat` retains gem identity, owner, deadline and consumed state. A due strike is queued from valid-move notification where possible and revalidated at execution; refill cannot inherit a warning. The queue holds board ownership through both-target removal and complete settlement. The processor yields initially so instant metadata-only requests cannot leave a stale coroutine handle.
- `EnemyActor.IncomingDamageMultiplier` is an optional runtime provider, reset on initialization. It is evaluated after interception and before shield handling inside the authoritative damage path. The Sergeant supplies a live owner-count-based provider and clears it during cleanup. No board logic knows which enemy uses this hook.
- `EnemyRuntimeStats.DamageMultiplier` carries the unrounded difficulty/category/individual damage scale so special damage does not inherit rounding error from the basic attack. Existing constructor callers default to multiplier 1.
- `BoardHammerThreatVFX` listens to board marking/impact events, procedurally creates its pixel hammer texture and white sweep, tracks warning identities for presentation, and cleans up its sprites/textures/transient objects. Gameplay never waits for VFX completion.
- `ExactWaveRule.fixedEnemies` optionally specifies per-slot identities while preserving category-based rules. `WaveController` validates fixed definitions against category, minimum wave, prefab and database membership. The wave-16 rule requests one Mini-boss and fixes its identity to the Sergeant; no concrete enemy identity is hard-coded into the spawner.
- Unity editor validation is available at `Dungeon Matcher > Validation > Siege Sergeant`, or `-executeMethod SiegeSergeantValidation.Run`. It exercises actual target-selection helpers, gem identity/cancellation, ownership-based defence, direct/DoT damage, asset references, baseline stats and the fixed checkpoint. Run the normal `Tools/Validate-Unity.ps1` compilation gate first; Play Mode VFX/pacing verification remains separate.

## Weighted chapter pools and formation commands

- `WaveController` records successfully spawned Mini-boss/Boss definitions for adjacent-encounter exclusion. All weighted/fallback draws share that exclusion; already seen major Bosses remain excluded. Independent validation run fixtures reset both milestone and encounter history explicitly.

- `WaveSpawnProfile` remains the category/count planner; `EnemyDatabase` filters eligible definitions and evaluates their age-relative weight curves. `WaveController.BuildEncounter` resolves the complete composition before spawning through `CreateEnemy`. Definition-owned escort pools constrain all other slots when a Mini-boss is selected; they never create a second spawn path. Ordinary fixed overrides are removed from the standard profile, while the existing solo checkpoints remain.
- `WaveController` owns a private `SavedRandom` through its `System.Random` interface, initialized from its recorded encounter seed. Category planning, definition/escort draws and weakness shuffling use that same instance. The separate board/refill and gameplay streams are described under combat continuation ownership; rewinding a board does not rewind encounter selection.
- `KnightCaptainEnemyAbility` owns preference, one shared four-move special opportunity, wind-up and cancellation. Chain Volley retains the shared pin queue. Advance the Ranks calls readiness-only helpers on other living allies, with a one-move floor and no ready/cast dispatch. Active channels and warnings retain their deadlines. It no longer reserves or performs allied attacks; that flow belongs to the King's Royal Assault.
- `TryQueueTopUpMovablePins` extends the single board mutation queue. It selects ordinary gems at execution, uses existing pin ownership and `HasAvailableMove`, and tops up only to the cap. A separate movable-pin set distinguishes swap-only chains from fixed bolts. Gravity skips fixed pins only; input/legal-move checks reject both. Adjacent clears release bolts only. Gem destruction, special conversion, owner cleanup and emergency reshuffles release chains through established ownership cleanup. No board code identifies a Captain.
- Shield Knight's category is Special; its asset compensates category/wave multipliers for the wave-17 introduction baseline. Shield grants and shield-aware damage remain owned by the existing runtime and `EnemyActor`; player shields are unchanged.

## Royal milestone integration

Command reservation uses the existing `EnemyAutoAttack` eligibility checks, with
one distinction: a move coordinator's pause of autonomous timed basics does not
block reservation for an explicit special command. Pause, stagger, occupied
actions, existing reservations, death and the King's Bombardment hold still
reject it. This lets King Assault execute in live seconds
profiles without granting extra autonomous attacks.
Reservations remain held through the final inter-strike spacing, and the move
coordinator waits for those reservations as well as animation actions. The
completed move and continuation checkpoint therefore observe the reset special
counter and advanced cycle together.

- `RoyalArchbishopEnemyAbility` and `KingEnemyAbility` are installed through the existing factory. They own their shared cast cycles, warning handles, retries, cleanup and rank/roster decisions. `EnemySpecialActionAvailability` and explicit idle/action checks gate new casts; due effects use the same stagger/idle conditions without holding board ownership while waiting.
- `EnemyActor.SurvivedHealthDamage` publishes before/after HP after a nonlethal centralized damage instance, including DoT. The King records crossing latches here, queues ordered threshold batches and applies Enrage; it never polls HP or mutates health. `SetSpecialTurnRequirement` changes the effective requirement without discarding accumulated valid moves. Restoration uses the existing `RestoreHealth` API.
- `EnemyAutoAttack` owns source-keyed persistent normal-damage/speed modifiers and next-sequence damage modifiers. Accepted attacks capture one product for primary/follow-up damage and consume next-sequence modifiers once. Optional `PerformCommandStrike` scaling is scoped to the King's command. Enrage multiplies the existing timer countdown independently of the legacy banner/rally speed channel. Removing one source cannot erase another source's modifier.
- `BoardController.TelegraphedClears` extends `pendingBoardMutations` with mark-set and lane requests. Gem sets track owner, identities, deadline and one-shot state. `Gem.SetSpecialType` cancels marks on replacement. Marking changes metadata only, preserving legal moves. Environmental clearability includes frozen ordinary gems but excludes specials and all non-playable structural cells. Clear requests use `ClearMatches(..., null)` without reward reporting and settle once via `ResolveEnvironmentalBoardChange`; no alternate resolver or special chain path exists. Due requests recheck stagger at execution and release their queued flag if deferred.
- `BoardTelegraphVFX`, `EnemyBlessingView` and `EnemyRoyalPhaseView` only observe state/events. Board art slots serialize on the existing `Game.unity` BoardController; missing assets use procedural/presentation fallbacks. Per-lane gameplay pacing is independent of VFX availability and uses the existing clear timings.
- `WaveSpawnProfile.SelectMilestone` retains historical fixture behavior only. Live Resonance selection occurs in `WaveController.ResonanceEncounters`, using ZoneDefinition depth profiles and the saved same-zone capstone. Actual actors still spawn through the single existing wave pipeline. Required escorts, stat curves and free-slot summons remain owned by their original systems. See [Resonance ownership](CrystalResonance/IMPLEMENTATION.md).

## Balance v1 account and run boundary

`AccountProgression` owns the wallet, character levels, unlocks, inventory, equipment and active run in a single versioned account. It flushes a temporary snapshot, atomically publishes the file, and then updates the in-memory state. A failed write rejects the transaction. A verified backup can recover the previous complete transaction. The Editor and desktop use `defender-v2/account-v1.json` under `Application.persistentDataPath`.

In the Windows Editor and Windows player, the writer flushes a copy of the current save and replaces the old backup separately before publishing the new primary. A reader that allows deletion can finish reading its original snapshot. A reader denying replacement still blocks the transaction. Recovery from a good backup preserves the damaged primary under a separate name. Only a short list of Windows sharing and replacement errors is retried, with both source names still present. A persistent error leaves the purchase, lesson or run change uncommitted. Android retains its existing replacement path.

`RunContinuation` samples checkpoints every 250 ms. On a settled move-based board with an empty tape it compares the complete gameplay snapshot with the previous save, ignoring only the sequence number and six elapsed time counters. If those alone changed, it can defer the periodic write for up to five seconds. Explicit saves, accepted actions, ability cancellation, in-flight replay, retries and pause keep their existing persistence boundaries. No replay or save schema changes are required.

Android and iOS keep two local copies in a private `defender-v2/account-store` directory. The mobile envelope contains an eight-byte format identifier, a 32-byte HMAC-SHA256 over the SHA-256 digest of the exact UTF-8 account payload, and that payload. Both primary and backup must pass verification before JSON parsing. Android signs through an Android Keystore key and stores the files under `getNoBackupFilesDir()`. iOS stores them under Application Support, excludes that directory from backup, and uses a device-only Keychain key accessible after first unlock. Signing requires no account, connectivity or interactive unlock prompt. [Android Keystore](https://developer.android.com/privacy-and-security/keystore) · [Apple Keychain accessibility](https://developer.apple.com/documentation/security/ksecattraccessibleafterfirstunlockthisdeviceonly)

This test release gives every installation the same fresh start. `AccountProgression.SaveSlot` names a stable storage directory and scopes the selected character preference. It is independent of the build number and the account schema. Production opens it without importing the prior JSON, protected store, legacy mastery preferences or old character choice. Their original data stays in place. Shared presentation and audio preferences keep their keys. Two authenticated copies of the initial phone account are flushed in a sibling staging directory, then one rename publishes the store. Once enrolled, a damaged slot uses its own verified backup or shows the retry screen. Relaunches, reinstalls over an existing app and future updates that retain this slot resume its progress.

Phone accounts also keep a session-keyed HMAC of the last accepted in-memory snapshot. Before a transaction can sign new progress, the account verifies the state that authorized it. An unexpected edit rejects that operation and restores the last verified snapshot when available. The continuation sandbox has its own session seal. Checkpoints take their reward counters and supply charges from the account journal. Each recorded potion or bomb requires its corresponding debit, and replay must finish with the original inventory before publishing. Prototype combat, wave and special-gem inspector commands compile only in the Editor.

The protection covers ordinary file edits, direct edits to live account values, and copying a protected wallet to another installation with a different key. A modified client or privileged process can still change gameplay or roll back a complete valid local snapshot. Device loss, clearing app storage and uninstalling can remove progress. The protected account has no cross-device restore service.

CharacterProgress stores the four shape assignments. AccountSave retains the original shared defaults and the union of presented run card IDs. The combat offer UI records discovery after displaying a valid offer, including restored and refined drafts. Only explicit legacy mastery selections are grandfathered. Existing selection/preferences are not rewritten during migration. Disposable profile, selection and mastery scopes support tests without wiping the user's save. Temporary cards are stored only in the active run continuation, never as permanent account upgrades.

`AccountProgression.TryResetLevel` uses the same atomic save transaction to reset one known character to level 1 between runs. It rejects an active journal or an already-level-1 character, retains wallet/inventory/equipment/records and earned unlocks, and does not refund upgrade gold. Row/Column bombs and Color Crystals are always available. Healing is a lesson reward, excluded from level checks. Poison and Shield unlock at individual levels 7 and 15. The additive account unlock list retains earned access after resets or threshold changes. Character-select feedback compares actual ownership before and after an upgrade so releveling cannot announce an old unlock as new.

`RunSession` begins one journal before player initialization, snapshots permanent level/charges/mastery, records sequential completed waves, and gates progression if a journal write fails. `OriginalEncounterDefinitions` captures initial successfully spawned members, including actors defeated during entrance; summons never add income. Rewards are previewed separately and credited once on death, victory or explicit End Run/Retry. Suspend, application quit and current-version interruption preserve the attempt. Only legacy journals lacking continuation state settle on load. Partial waves pay nothing. The UI exposes save retry without inventing a second reward calculation.

The merchant routes purchases and loadout changes through `AccountProgression`. The journal stores one potion and one bomb identity alongside legacy per-slot counters. The saved identities select inventory, icon and effect for new uses and replay. Shield Potion records its expiring portion inside the player shield snapshot. Bomb previews and accepted clears share the board target predicate.

Potion healing uses `PlayerActor.Heal` plus the established healing resolver. Bomb acceptance locks the board before committing inventory, then uses existing bomb expansion, clear reporting, shatter activation, crystal chains, collapse/cascade and emergency reshuffle. Invalid targets/cancellation never spend. Consumable clears do not count as accepted matching moves. Board ownership continues through settlement; VFX and settings never own resolution.

Permanent HP/gem/ability/shield values derive from immutable `PlayerDefinition` data at the journal's run-start level, then `RunUpgradeResolver` applies temporary modifiers. Bardley's serialized cost is now 80. `AbilityRefundBudget`, owned by `PlayerAbilityMatchEnergyGain`, caps generated energy from the complete accepted cast at half the effective cost. The runtime and board must both finish before the budget ends. `PlayerAbilityController` still spends only after acceptance. Wave-start energy remains separate from cast refunds.

### Combat continuation ownership

Account persistence publishes wallet/journal changes only after the flushed temporary file replaces the durable save. Windows replacement sharing/lock errors (32, 33, 1175) receive at most three retries with 20/40/60 ms delays using that same transaction; other errors, including partial-move failures, are not retried. Persistent failures keep the current wallet/journal unchanged and return the existing save error.

`RunContinuation` coordinates typed value snapshots; each board/combat/upgrade owner captures and restores its own fields. Snapshot boundaries exclude board mutation, enemy animation actions, attack reservations, spawns and death effects. The board snapshot maps gem/cell ownership to enemy slots, never persisted instance IDs. Enemy definitions and cards resolve through existing catalogs. Restore creates actors through the existing wave controller, restores cells/status/timers/build, reconnects owner abilities, and resumes readiness without replaying wave-start bonuses. No absence time advances combat.

`SavedRandom` exposes stable encounter, draft, gameplay and board-refill states. New boards seed a separate stream once from `GameplayRandom`; generation, refills, reshuffles and random board-special choices use that stream. Enemy board-target choices remain on `GameplayRandom`, isolated from presentation randomness. Older v1 checkpoints with no board-stream state keep their shared-stream behavior for continuation compatibility. `RunFrameRecorder` records frame deltas before gameplay Update; `RunContinuation` checkpoints in LateUpdate. Accepted swaps, abilities, supplies and card decisions are journaled before effects. A supply's debit and accepted-action record share one atomic account transaction. If interrupted between stable boundaries, a short frame journal replays accepted inputs through the existing gameplay pipeline from the last snapshot. Recovery uses an isolated in-memory account, restoring pre-action stock and counters; only successful replay publishes the recovered account. Failure retains the durable original and blocks play with a return-to-menu option. This is recovery of a saved attempt, not a second board resolver or a general network rollback system.

### Board photographs and persistent ability presentation

`BoardController.Memory` exposes generic capture/validate/restore operations using the existing `BoardCombatSnapshot` and shared cell reconstruction. It has no character/card rules. Logical gem identities let current enemy warnings follow surviving targets after reconstruction without rewinding their deadlines. `Gem.RetireForStateRestoration` skips physical destruction side effects: replacing a photograph must not release nearby pins or enqueue banner gravity. Board restoration emits one presentation/state event, never a clear, completion or reward event. WaveController resynchronizes the existing standard aura from the restored board.

`ChronoShutterRuntime` owns the bounded photograph, owner references, accepted-move countdown, phase timers and temporary input lock. It waits for both board and enemy-action settlement before restoration. Encounter completion, defeat, disable and cancellation dispose its lock and photograph. Active state serializes through `RunContinuation`; owner instance IDs become encounter slots on disk and living actor references on resume. Rewinding/recovery snapshots contain no photograph and cannot grant Developing Fluid again. Typed `BoardMemoryMoves` and `BoardMemoryRewindShield` card channels use `RunUpgradeResolver`; shield storage and capacity remain in PlayerActor.

Optional `IPlayerAbilityPresentation` supplies Idle/Ability/Hold/Recovery and a move counter to the existing player presenter. The generic definition flag `AllowsMatchEnergyWhileActive` permits ordinary energy gain during the hold without changing other abilities' behavior. `GideonGlassImporter` imports approved native PNGs and explicit timing from `ArtSource/GideonGlass`, creates point-filtered 64×64/bottom-center sprites, and authors image-only clips with no gameplay events. The fixed cast, rewind and recovery timers remain authoritative if optional presentation is unavailable.

Snapshot versions/layouts and catalog references are validated during reconstruction. Fresh runs interrupted before their first snapshot may regenerate the initial board; no input is accepted without a durable checkpoint. See `DESIGN_V2_IMPLEMENTATION.md` for executed scenarios and the limits of validation.

`EncounterRecipe` adds editable whole formations to the existing spawn profile. Ordinary random rolls and fallback fills respect whole-formation threat, support/disruptor limits, eligibility and narrative escorts. Named leaders are excluded after appearance; the required Archbishop escort is the explicit exception. Mining/barricade candidates reserve cells and test legal moves before commitment; shared structural limits are rechecked when queued mutations execute. Crossbow and Captain use the same movable-pin pipeline; Mage freezes retain their distinct state and breaking semantics.

`RunControlsUI` owns only its pause and external-input token. It restores the prior time scale only if its own pause is still active and disposes only its own token. Confirmed exits settle account state before scene loading. `AudioPreferences` stores independent music, SFX and vibration preferences; each consumer applies its own state. `Resources/UI/Typography.asset` references the Thaleah Fat TTF and static bitmap TMP atlas. Current potion, bomb and bright tile sources are under `ArtSource/HudTypography` (earlier sources remain in `ArtSource/Presentation` and `ArtSource/Consumables`); quantity/cooldown labels are fitted runtime text.

## Shared pixel typography and effect numbers

`UiTypography` supplies the Thaleah TTF and static 16-point bitmap TMP atlas. `GameUi` configures new labels, while `BalanceRuntimeBootstrap` applies the same family to scene and dynamically created text. `PixelTextFitter` measures containers and selects whole physical-pixel glyph scales; build recaps keep a readable scrolling size. `HudTypographyImporter` binds serialized game labels and the TMP default to the same font/material.

`CombatTextController` observes actual player/enemy healing, shield gain/loss and damage events. It does not calculate or apply combat changes. `EnemyPoisonStatusPresenter` retains poison-tick ownership, preventing duplicate ordinary damage numbers. `CombatTextStyles_Default` defines opaque type colors, rise and fade timing; `FloatingCombatText` uses the existing pool with immediate Thaleah setup. Re-enabling the controller rebinds current enemies without duplicate subscriptions.


### Authored enemy ability contact and recovery (October 2026)

Judgment uses the existing gem-set request's optional per-target coroutine. The board snapshots surviving identities in saved order, consumes each through `ClearMatches(..., null)`, awaits the ability-owned motion/damage callback, and defers banner gravity until the single final environmental settlement. The callback receives index and survivor count; BoardController selects no King state or damage value. The King owns the three named motions, finisher condition and death cancellation. The existing accepted action identity, board busy flag and continuation guard cover the entire sequence.

`EnemyActor.SpecialMotion` extends the existing accepted special-action identity with a named animation state, numbered contact cues and completion. `EnemyActionAnimationPresenter` relays authored contacts after the current Image sprite is applied. Duplicate or stale action cues cannot release another cast. Ability runtimes still select effects and own cadence. Single-contact Miner/Barricade abilities retain their established event protocol.

The existing board-mutation queue captures prepared special motions. It starts presentation only after acquiring the board, waits for the contact cue, performs the existing mutation and retains ownership through recovery. Missing animation events have scaled-time fallbacks; pause stops them. Royal Bombardment is one generic two-lane request: column, row, recovery, one environmental settlement. Death cancels later strikes and still settles prior holes. The board never selects character animation states, damage or balance rules.

Non-board shields, summons and blessings wait for their owning actor's contact before applying through existing runtime/actor APIs. Commands finish the gesture before releasing reserved normal attack sequences. Definition flags and existing controllers select all authored art; missing optional visuals cannot stall gameplay indefinitely.

`KingEnemyAbility` commits to Bombardment from the accepted sword raise through the warning, both strikes, recovery and board settlement. It owns an `EnemyAutoAttack.SetActionPaused` hold, preserving the remaining cooldown and rejecting normal or commanded attacks. Other King specials and reinforcement gestures wait behind this commitment. Restoring an active lane warning restores the hold; completion, cancellation, disable and death release only the King's hold. Other owners' holds remain intact.

Enemy weakness indicators reserve the six-unit shield track plus clearance below the HP frame, including their materialization/death overshoot. The reserved lane remains at zero shield to avoid jumps on shield grant or break.


### Shared battle control family (2026-11-01)

`BattlePresentationSkin.Controls` supplies one native control layout for all five
battle zones. The existing `RunControlsUI`, `AbilityButtonUI`, `WaveTrackerUI` and
`GameplayPixelLayoutController` apply it; they keep their existing interactions,
charge authority and safe-area/section ownership. Shared control resources are
independent of the zone's `Folder`, scenery, health art and environment scale.
The old per-zone control families remain as asset fallbacks/history.

Settings, supply plates, ability plate and energy shell use equal native
X/Y scale from the integer Canvas scale. Top controls do not use
`ReferenceKitSurface`'s responsive environment registration. The new wave uses
native tiled rails/corners and a separate attached pendant; live labels use
`PixelTextFitter`. Compact bottom controls occupy existing free space without
moving the board, and the optional caption is suppressed when it cannot fit.
The existing enemy intent view still clamps its rows below the live wave badge.
No control helper advances combat, mutates board state or writes saves.

### Stone engraving presentation and rapid ordered impacts (2026-11-01)

`StoneAbilityButtonView` is an optional child presentation of `AbilityButtonUI`.
The existing Button/PlayerAbilityController remain the sole input and energy
owners. Definition-owned `StoneEngraving`/`ReadyStoneEngraving` select the symbols;
one shared socket/slab supplies the material. Whole-pixel translation exposes the
socket, without resampling or scaling artwork. Game pause freezes the state;
Reduced Motion removes translation/pulse. Missing optional engraving data retains
the existing icon fallback. RunControlsUI no longer creates Guide in any art path;
enemy, status and zone inspection share the Options frame. RunControlsUI owns their input block and restores the prior time scale on close. Successful Continue resumes directly after replay.

The 2026-11-12 user-edited Silver controls take precedence in `BattlePresentationSkin.Shared`.
`StoneAbilityButtonView` retains its existing role/name but renders the shared
approved silver frame with definition-owned icons as separate non-raycast children.
Visible alpha bounds determine native icon centering, so differing transparent
padding never offsets the engraving. The frame itself provides its dark translated
shadow; the old stone socket is not layered beneath the new silhouette.
The wave plaque is five exact source columns: corners and central ornaments stay
native, while uniform rails tile to the existing responsive width. No gameplay
system or zone-specific UI copy is introduced.

`PlayerBoardImpactSequence.ImmediateImpact` is a generic presentation option used
by Ricochet. It skips normal clear flash/hold and the post-burst wait while still
awaiting each authoritative clear, keeping targets, specials, reward attribution,
cancellation, input locking and one final refill/cascade in BoardController.
Existing callers default to their prior timing. Minotaur's definition supplies
an optional `BoardAvatar`; his presentation uses the colored bull icon at native
board-pixel scale instead of the old full-body marker. Portrait leap and collision
logic are unchanged. The old marker stays available only as a missing-art fallback.

CharacterSelectionSettings separates known saved identities from currently
selectable characters. Gideon remains known for save sanitation/continuation,
but the new-run menu and persistent selection setter exclude him. No save schema
or stored progression is removed.


### Shared Silver control sizing and user-edited art (2026-11-12)

`BattlePresentationSkin.Controls` owns the approved larger wave, Settings and
supply holders. Their user-edited source canvases are 264x99, 84x84 and 105x105.
Normal layouts display these at native logical scale; the former 1.5x enlargement
is already present in the source and must not be applied again. Unit transforms
and Point filtering remain required. Constrained layouts use the existing compact
logical sizes through a uniform two-thirds source fit. This scoped compact fit
does not change the native policy for actors, ability, meter, frames or icons.

The wave uses five lossless source columns with widths 36/78/36/66/48. Only the
two identical-column rails shorten. Logical widths advance in four-unit steps
so both full-size and compact joins stay on physical pixel boundaries. Source
padding, colors and ornament placement remain exactly as the user saved them.

Top HUD widths below 400 logical pixels retain compact controls. Supply holders
also retain compact sizing when their HUD is shorter than 156 logical pixels.
The larger holders preserve the nine-unit ability gap and keep at least six
logical pixels above the optional caption, raising within the HUD when necessary.
Potion/bomb icons use the established integer pixel fitter, and quantity labels
stay inside their holder. Board dimensions, shared section mapping, hit callbacks,
and energy/gameplay authority are unchanged.


## Crystal Resonance (2026-11-17)

Live progression now follows [the authoritative ownership record](CrystalResonance/IMPLEMENTATION.md). WaveController remains the sole spawn owner; BoardController remains the sole resolver. RunSession owns score/local Resonance and receipt persistence; RunUpgradeCoordinator consumes sequential safe notches; existing atomic travel resets only the committed destination copy. Stage 10 compilation, affected regressions and real Game input samples have executed; see [the evidence and acceptance limits](Validation/CRYSTAL_RESONANCE_V1_FINAL.md).


### Ordinary encounter selection and Guild support

WaveController filters the zone's serialized roster, prerequisites, threat budget
and live tide state. OrdinarySelection draws from those legal recipes using the
encounter RNG. CrystalResonanceSnapshot stores the last four actual formations
and the run's zone teaching history. Old saved runs initialize absent lists on
use. A scheduled capstone restores its saved member IDs.

GuildSupportAbility runs through CombatMoveClock's normal action opportunity and
the actor's special-motion contact. EnemyActor owns Taunt lifetime and damage
eligibility. The weakness UI reads protection while retaining the original gem
type. Field Medicine uses EnemyActor.RestoreHealth. See the
[ability specification and implementation notes](SelectionExpansion/STAGE04.md).
