# Four playable characters

Use **Characters** on the main menu and swipe the portrait shelf. Select a character and start a run. Everyone starts with zero ability energy. At permanent levels 7 and 15 the character gains room for another earned charge.

## Game-scene checks

The current chibi Doll recording follows three accepted gem swaps and all three finale impacts at game speed. The camera crop includes the music box, the dancer and the enemy health bars. The capture contains 312 consecutive rendered frames at a 20 ms game step. The Game-scene fixture observed damage on arrival at each of the three reprise poses. [Watch the approved ballet in battle](../../../ArtSource/PlayableExpansion/ChibiWaltz/Game-preview.gif)

The December 6 revision was exercised in the production Game scene at 720 × 1280. Rift Hunger opened at the right edge and all three enemies registered damage in the same frame. Three legal swaps moved the Doll into arabesque, retiré and révérence. She held the third for one second, then dealt a separate formation hit on arriving at each reprise pose. The clip checks verify five passing drawings between every pair of endpoints, including the return to idle. Replacing a board with one where the displayed color could no longer match selected another legal color without advancing the act. Unity 6000.3.19f1 passed the repository validator and all 78 tests across eight gameplay, continuation, lifecycle and menu fixtures.

[Rift Hunger across three occupied slots](RiftHunger.gif) · [Clockwork Waltz and its three-hit reprise](ClockworkWaltz.gif) · [Gem shuffle inside the socket](GemShuffle.gif)

The Waltz GIF is a continuous crop of the production player panel. Unity rendered 285 consecutive frames at a fixed capture step of 20 ms and the GIF plays those 5.7 seconds at game speed. Repeated drawings retain their full duration. The brief white flash is the player taking damage during the second pose. A second paid act is queued in this recording, so the Doll holds her last pose at the end. The separate Rift Hunger and gem-reel detail loops shorten pauses for inspection. The fixture uses a summoned King in the third slot to observe all three finale hits on a durable enemy.

![The four characters in the production Game scene](Game.png)

[The original cast captures](AbilityCasts.png) show the gem socket and the board-crossing tentacles before the December 6 performance revision.

| Character | Interaction exercised |
| --- | --- |
| Grandma Werewolf | Aim at a living enemy, accept a bite, and execute a shielded target within its HP threshold. The enemy goes through its normal defeat path and Appetite rises. |
| Haunted Marionette | Select a target for Pull the Strings and check the cost, immediate Yank, duration and saved tether. In a separate Forest encounter, a controlled Bloomcaller reaches its summon on its final tethered move. The reinforcement is suppressed and a hostile recipient takes damage. An uncontrolled caller still summons. |
| Music Box Doll | Start Clockwork Waltz, spend a second charge, and follow three displayed colors using legal board swaps. The three-hit reprise completes before the next act begins. |
| Cthulhu | Select a gem in the production board, check that the cast owns the board until it settles, and reconcile Rift Hunger with the crossing, bombs and cascades observed during the cast. |

The automated fixtures use disposable player profiles. They supply energy and set up HP, enemy formations and counters for repeatability. These checks exercise the production scenes and combat logic; they do not measure ordinary time to charge or comparative character strength.

## Validation results

Unity 6000.3.19f1 passed `Tools/Validate-Unity.ps1`. The two final Edit Mode runner batches passed **150 of 150 tests**, with zero skipped or inconclusive cases. Scene-based cases enter Play Mode in the editor.

| Batch | Passed | Coverage |
| --- | ---: | --- |
| Character and integration regression | 143 | Four Game-scene casts, charge boundaries, the character chamber, replay and continuation, accepted moves, combat damage, Bardley chains, upgrade lifecycle and presentation, and controlled and uncontrolled Forest summons. The picker rendered all 108 card definitions. |
| Channel and recovery regression | 7 | Court and Forest channel expiry, recipient loss and stagger, collected bubbles reducing a pending heal, normal cooldown cadence and resuming legacy channel states. |

The first broad pass found that Cut the Strings wrapped beyond its description box. The final pass used shorter player-facing copy with the original layout assertions. Static asset inspection also verified 15 distinct 64 × 64 card portraits and the sprite references in all eight primary animation clips.

## PixelLab card art review

The [15 approved PixelLab icons and three existing references](CardIcons.png) are shown at native size. Each shipped PNG matched the centered SHA-256 in the generation record. A Unity test loaded the production catalogue, checked each sprite's asset path and opened **Main Menu → Characters → Cards** with a disposable profile. It verified the 15 discovered rows, then displayed the same 15 cards across five offers in the Game scene and checked each row's artwork. These [Cards tab and upgrade picker captures](UnityCardIcons.png) use the installed sprites. The 14 existing character, chamber and upgrade-picker regression cases also passed.

## Device playtesting

- From a fresh level-one run, compare how many accepted moves it takes each character to earn a first cast. At levels 7 and 15, bank charges and compare spending freely with saving them for an elite.
- Check whether the red execute cue, upper-HUD tether duration and required gem on the music box read clearly on a small phone. Test selecting a foe and cancelling the cast with a thumb.
- During a long Doll performance, check whether the three immediate pulses and grouped finishing attacks read at combat speed. With Cthulhu, watch a long portal chain and distinguish a crossing from a slam.
- Try conversions against late bosses and mixed formations. The focused summon scenario covers one concrete control interaction. Physical touch, sustained frame rate and balance across all five zones still need device play.

[Gameplay rules and prototype values](../../GAME_DESIGN.md#playable-expansion-and-stored-charges) · [Approved stills, animations and generation lineage](../../../ArtSource/PlayableExpansion/README.md)
