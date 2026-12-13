# Dungeon Matcher • First run and mobile polish review

**Verdict.** Dungeon Matcher is strongest when the next swap lets you do something you just learned. Fill the white weakness meter on the Barricade Villager and he misses his next action. Follow the merchant from his counter to Cards and Gem Mastery, then choose which shape will make the Healing Bomb you earned. This works before you’ve earned a single coin.

I would put this build in front of players to check comprehension and phone comfort. In the 17-visit batch the three Typical level 1 openings with the default build took 5:11, 5:16 and 5:40. I would keep those different speeds. In longer play, different encounters too often have the same familiar face. A Pickaxe Delver turned up in 12 consecutive encounters. I would change the mix of supporting enemies before changing enemy health.

Two things need human feedback. Can a thumb reliably pick the intended icon when AIR and several effects are visible? Do people keep experimenting between unlocking Poison at 7 and Shield at 15? Automated input and captures cannot settle either question.

## Start here

* [Restored Shop, Characters, Cards and Gem Mastery](MobilePolish/Restored.png) · [Level-up lesson](MobilePolish/Level-up.png)
* [First trip to the Shop](MobilePolish/Shop-tour.png) · [Stagger lesson and reward](MobilePolish/Stagger.png)
* [Front end, pause, upgrades and defeat](MobilePolish/Menus.png) · [Before and after](MobilePolish/Before-after.png)
* [Options and upgrade offers across all five zones](MobilePolish/Five-zones.png)
* [Eight Android panel sizes, 2020–26](MobilePolish/Six-years.png)

### Five minutes with a fresh player

1. On a clean test profile, play the three guided swaps. Watch which gem fills white. Ask which enemy action the player prevented.
2. Return to Home. Watch where the player taps next. The Shop guide works at zero gold. On Characters, ask which stats will grow, what the level costs and whether the player has spent anything. Follow the mouse to Cards and Gem Mastery.
3. Put Healing on T. Change defender and check the same T. The unlock should remain available while the other defender keeps their own choice. Start a normal run with the first defender.
4. If you use **Start game** straight from the tutorial instead, Sir Rattlebones should enter the Dungeon immediately. Come back to the marked Shop later.

Use a separate test profile for the first-play sequence. Existing profiles with a recorded tutorial already qualify for the reward. Keep the primary save.

### What changes on a fresh profile

| When | Five-gem reward | What persists |
|---|---|---|
| Before the lesson | Color Bomb on all four shapes | The existing Color Crystal effect. Straight fours still create directional bombs. |
| Complete the Dungeon tutorial | Healing Bomb | The account saves the reward and the lesson receipt together. Both exits work. The Shop gets a gold exclamation mark. |
| First marked Shop visit | No additional grant | The mouse introduces stock and equipment, shows the next permanent upgrade in Characters, then opens Cards and Gem Mastery. Finish or Skip clears the Shop mark. Healing keeps its own mark until a real assignment saves. |
| Any one defender reaches level 7 | Poison Bomb | All defenders gain the option. Leveling two defenders to 3 and 4 is insufficient. |
| Any one defender reaches level 15 | Shield Bomb | All defenders keep it through level resets. Other defenders’ shape choices stay as they were. |

I chose Poison at 7 and Shield at 15. The two remaining gates stay legible on one screen and reward investment in a favorite character. The player makes the first assignment. Assigning Healing costs no coins and leaves potion stock unchanged.

Continue uses the run’s saved loadout. Editing a build during a suspended run affects the next run. Existing earned unlocks and valid legacy selections carry over. Older combat profiles that already bypassed the tutorial receive Healing without replaying the lesson. A failed save must leave the original state in place. An interrupted shop guide remains available until acknowledged.

## Playthrough notes and decisions

| Player moment | What was getting in the way | Change in this branch | What to watch next |
|---|---|---|---|
| First play | Knowing how to deal damage left the white fill unexplained. | Three guided swaps teach healing, attacking and staggering. The mouse points to the exact weakness and a real stagger lands. It protects the next move, followed by five moves of immunity. | Let a new player face an unprompted second Builder. Ask what a missed hit does. |
| End of tutorial | The old purple result panel disconnected the lesson from the permanent game. | Options frame, actual Healing Bomb and a short invitation. Start game uses Sir Rattlebones. Return to menu leaves the prior selection alone. | Count how many people spot the Shop mark on their own. |
| Home and Shop | The first supply visit had no order. An unavailable equip action could still read “Unequip”. | The illustrated counter and item sockets, a contextual Shop mark, accurate locked and empty labels, a visible receipt only after acceptance and a skippable guide. Active inventories remain protected. The mouse keeps the store's native voice and gestures. | Check speech at low volume. Listen for fatigue during repeat purchases. |
| A save cannot be opened | Two retry buttons could compete for input. A return from Change build could lead to the wrong page. | Show a single Options-style message. Another failed attempt updates it in place. Once the file is available, restore the intended page and the existing account. | Retest wake, phone unlock and storage recovery on Android. |
| Characters | The horizontal roster could look like it ended at the fourth defender. The guide skipped permanent progression. | Keep the original chamber, portraits, parchment and gold borders. The rail and automatic scroll show the current defender. The mouse points to the live price and next stats and explains when leveling is unavailable. | Check thumb access to Reset and Play on a small phone. Ask whether a card or level lasts into the next run. |
| Cards and the first run offer | An empty book did not tell you how to get a card. A rarity sort with zero or one result cannot do useful work. | Read the first diamond from the live configuration. Explain that all three offers enter the book and only the chosen one applies this run. Disable sorting until two entries exist. Use the Options frame with a rarity accent on each offer. | Observe a first pick and a long description. Keep rarity in words as well as color. |
| Gem Mastery | Starting with several unexplained rewards encouraged trial and error. | One initial result. The mouse explains the new option and points out both future gates. The setup preview updates the selected defender only. Locked rows explain the requirement. | Ask people to equip Healing on a second shape, switch defender, then return. |
| Touch and targeting | On short displays the instruction strip has no room. The upgrade sheet could obscure the active Options button. | Borrow the score text while aiming on compact displays. Restore it after commit or cancel. Keep Options reachable during an offer, then restore that same offer. Preserve the preview, cancellation and cooldown owners. | Try an edge tile and an attempted drag off a confirmation button. |
| Hints in bright scenery | White text disappeared against snow and equipment in the lower corners. | Size a dark slate backdrop to the visible line only. It ignores taps and disappears with the hint, including after the target falls. | Check the ends of the line at low phone brightness and over a moving waterline. |
| Incoming attacks | One countdown could stand for a pair of attacks. A lethal fast follow-up felt unexplained in the first pacing sample. | Crossed blades denote real follow-up damage. Amber denotes the last actionable countdown. Reflow timers above faces. No change to attack ordering, damage or intervention rules. | Can a player say which of two enemies can hit twice without opening either panel? |
| Hit, stagger and defense | A full shield could disappear into ordinary damage text. Floating labels could collide, cross the score or obscure a neighbor. | Break feedback uses actual shield loss. Keep stagger words in the intended lane. Suppress misleading lethal stagger. Clamp labels to the playfield. | Judge native speed with poison, a shield and two simultaneous staggers. |
| Status and AIR | The densest badge rows shrank too far or intruded on the character. | Keep fixed anchors for the player, affinity gem and HP. Wrap badges and reserve room for AIR. Reuse the inspection treatment for enemies, statuses and both zone mechanics. | Physical target sizes remain the important question. |
| Pause and travel | Different zone colors implied different controls. | Options, inspections, confirmation controls, offers and results reuse the same slate, light trim and green, gray and red actions. Local scenery, elemental effects, rarity hues and parchment speech remain specific. | Background the app during a card choice and again under travel smoke. |
| Losing and starting again | A trip to the marked Shop from Game Over required going through the roster. | Give Retry, Change build and Return to menu distinct destinations. Show the last hit, credited gold, stock, replacement value and scrollable build. The run owner still commits the payout once. | Ask what, if anything, the game charged to restock. |

### Zone review

* **Dungeon** — keep the visually distinct damage and affinity gems. Teach the white meter before status inspection. The existing warning on a shaking tile should remain visible under the gem.
* **Magical Forest** — the gameplay cues worth protecting are root silhouettes and adjacent vine clears. Keep these green and brown cues local. Watch whether players confuse clearing a vine with matching its trapped color.
* **Ironvein Excavation** — separate short enemy counters and cast announcements from the score on crowded formations. Preserve the mechanical drill and stone tells. Ask what the drill will hit before changing their intensity.
* **Frostwake Peaks** — preserve the different ice states, cracks, fire source and frozen palette. The same controls and silver bars give the eye a stable reference. Check whether ice and a lit weakness are still distinct outdoors on a dim phone.
* **Drowned Court** — retain the soft wash, AIR bubbles and waterline. Place the hero, statuses and HP on fixed rows while the air display appears. Check readability with a tall defender and many effects together.

### Deliberate limits

No change to damage, enemy health, AI, card values, score rules, banked Resonance, encounter gates, hero abilities, consumable prices or character costs. No new artwork or paid generation. I kept the established crystals, mouse speech, menu button press and reduced-motion behavior. Extra bass, extra shake and extra delay on routine swaps would make repeated play harder to read. The changes use current components and assets.

## What I would borrow

* **Royal Match.** Its [power-up guide](https://dreamgames.helpshift.com/hc/en/3-royal-match/faq/6-creating-and-using-the-power-ups/) gives a shape a dependable consequence. That is useful here even though a defender can change the result. Start with one predictable result for every five, then teach the first exception with a real unlock. Keep the live shape → bomb preview visible after a choice. Preserve directional fours.
* **Empires & Puzzles.** Its [battle introduction](https://www.empiresandpuzzles.com/about) connects the same match to an attack and a character's skill. Dungeon Matcher asks the player to follow even more information. Teach cause and effect with an actual move. Show the meter, let the player complete it, then name the missed enemy action. Keep resolving the rest of the board at normal speed.
* **Candy Crush Soda Saga.** [King's accessibility discussion](https://community.king.com/en/candy-crush-soda-saga/discussion/comment/3560265) addresses the difficulty of distinguishing color-dependent objects. Retain the distinct gem silhouettes, the move number and the paired swords. Amber reinforces the last move. It carries no essential information by itself. Test this in Drowned Court with several statuses and a dim device.

These comparisons concern interaction design. They supply no player-retention estimate or reason to adopt another game's economy.

## Display strategy

Follow Android's [Unity safe-area guidance](https://developer.android.com/games/engines/unity/unity-large-screen) and [large-screen game guidance](https://developer.android.com/games/develop/multiplatform/letterboxing). Keep the board square and keep the artwork at its intended aspect. Use the height for spacing and scrollable inventory. On unusually wide displays give extra width to the setting around a central portrait stage. A wide foldable is a stress case for the same game.

* The interactive home stage scales uniformly inside the usable area. Near a whole source pixel multiple it stays on that multiple. Between steps a proportional fit avoids collapsing to a substantially smaller menu for a one-pixel cutout. The hall, shop and character room continue behind the system bars.
* The battle column uses at most 59% of usable height in width with a 360-pixel minimum where space allows. The board can scale uniformly between whole steps. The HUD, character cels, badges and backgrounds stay on their own pixel grids. Buttons, numbers and bars use the space that their lane actually has.
* Each named size below is a real panel resolution. Insets are chosen stress values in **physical pixels**. The pictures are Unity Game-view renders using runtime scenes. They cannot establish on-device FPS, Android font scaling, OEM cutout behavior or physical tap area. A screenshot labeled with a model is a test at its resolution.
* Device references include Samsung's [Galaxy S20](https://image-us.samsung.com/SamsungUS/samsungbusiness/pdfs/datasheet/HHP-UNLOCKED-S20SERIESDSHT-FEB20T-2-26-20.pdf#page=2) and [A12](https://image-us.samsung.com/SamsungUS/samsungbusiness/pdfs/spec-sheet/Galaxy-A12-Series-Spec-Sheet-V2.pdf#page=3), Sony's [Xperia 1 IV](https://www.sony.com/electronics/support/mobile-phones-tablets-mobile-phones/xperia-1-iv-512gb/specifications) and [Google's Pixel specifications](https://support.google.com/pixelphone/answer/7158570?hl=en). The remaining cases deliberately exercise low resolutions, odd pixels and cutouts.

| Panel or stress case | Screen | Insets L / T / R / B | Board width |
|---|---|---|---:|
| Galaxy A12 · 2021 | 720 × 1600 | 0 / 76 / 0 / 56 | 598 |
| Pixel 7 · 2022 | 1080 × 2400 | 0 / 108 / 0 / 84 | 904 |
| Pixel 8 Pro · 2023 | 1344 × 2992 | 0 / 134 / 0 / 96 | 1122 |
| Pixel 10 Pro · 2025 | 1280 × 2856 | 0 / 136 / 0 / 92 | 1065 |
| Pixel 10a · 2026 | 1080 × 2424 | 0 / 118 / 0 / 80 | 904 |
| Galaxy S20 · 2020 | 1440 × 3200 | 0 / 144 / 0 / 90 | 1203 |
| Xperia 1 IV · 2022 | 1644 × 3840 | 0 / 108 / 0 / 116 | 1364 |
| Pixel 9 Pro Fold · 2024 | 2076 × 2152 | 28 / 100 / 28 / 80 | 972 |
| Compact · 16∶9 | 360 × 640 | 0 / 0 / 0 / 0 | 268 |
| Compact · gesture bars | 360 × 640 | 0 / 36 / 0 / 28 | 240 |
| HD · 16∶9 | 720 × 1280 | 0 / 44 / 0 / 42 | 520 |
| Full HD · 16∶9 | 1080 × 1920 | 0 / 54 / 0 / 54 | 820 |
| QHD · 16∶9 | 1440 × 2560 | 0 / 100 / 0 / 62 | 1048 |
| Odd width · side insets | 1079 × 2399 | 13 / 121 / 13 / 71 | 880 |
| Wide VGA · 480 px | 480 × 854 | 0 / 38 / 0 / 42 | 380 |

At each size I captured Main Menu, Options, Shop, Characters, Cards, Gem Mastery, the live battle, aiming, the bomb preview and Pause. The UI checks use the production components. Portrait stress cases allow very little height or reserve part of the width. The odd resolution deliberately triggers Unity's Pixel Perfect Camera diagnostic in the Editor. It is visible in those captures. It is not a diagnostic from a physical Android device. The fallback menu uses a uniform scale between native pixel multiples. That trades occasional one-pixel variation for larger readable controls.

The regression for a tall safe region with a saved run uses a 792 × 1804 area on a 1080 × 1920 screen. The tighter vertical spacing keeps End saved run above the bottom safe edge. The foldable preserves the board and adds stonework at the sides. In landscape or on a huge display I would test a second composition before changing the portrait layout further.

The seven tall slab phone references used 83.0–83.7% of the usable width for the board, including the very tall Xperia. The square foldable used 48.1% of its usable width and 49.3% of its usable height. Narrowing the stage there was deliberate. Keeping the same width fraction on that device would leave little room for enemies, player and hands. On the 360 × 640 gesture case the board still has eight complete 30-pixel cells across. Tapping a cell that small needs a physical test.

## Pacing and difficulty

### How the visits were measured

These are real-time Unity Game scene observations using the existing `HumanLikePlaytestDriver`. All visits began from an actual Dungeon start or a destination reached by ordinary travel. Each case had a disposable local account, a seeded first board and encounter stream, an independent run ID, and real card and ability decisions. No forced wins, clocks, rewards or destinations. Profile setup for later levels supplies inventory at the start. The bot plays from a legal list, makes imperfect choices, and waits to read cards. It can find legal moves more easily than someone scanning a phone. It does not judge the new art or infer the usefulness of a warning from its color.

Time includes play, card reading and the transition until the next room becomes active for successful visits. The offer times in each row run from the start of that visit. Mastery is the extra Resonance credited for intentional play. Only the visible player swaps count in the swap column. The capstone column records the assigned encounter observed in play. A defeat may occur before it is cleared. The visit limit stops observation after travel. It does not end a run for gold. The input list, telemetry, native journals, per-visit timings and save snapshots are recorded separately.

### Three complete batches

At `7f4e6aa32f0f539b8e4bc09c13558762df8d15a8`, FreshProfiles, FirstBuild and Experienced recorded **13 runs and 17 visits** across all five zones. There were 16 exits via travel and one defeat. The successful visit limit stopped 12 runs after their designated travel. Those 12 have no Game Over payout. The records include 1,464 accepted swaps, 112 active uses, 51 choices, 307 cleared encounters, 239 mastery bonuses and 84 enemy specials. There were no back-to-back identical formation names in these visits and two short-gap repeats. Name matching alone misses similar compositions filed under different encounter names.

All three Editor batches exited successfully. I cross-checked 3,261 action and decision records, 9,243 events and 1,634 native journal entries with the visit tables, results and completion markers. The older interrupted attempts appear separately below. Changes to combat tips and save recovery have their own follow-up sample.

### Same defender, default setup

Three Typical openings with the default Color setup took **5:11, 5:16 and 5:40**. The three card offers appeared at 0:22–0:43, 1:29–1:33 and 2:47–3:26. The median opening took 97 swaps for 18 encounters. All seven default openings reached travel. The extended level 1 attempt went down to 15 HP in the Dungeon, left it with 70, and later lost its last 10 HP to a Pickaxe Delver in Ironvein. It had already received all three choices for that second visit. The loss committed 408 gold.

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Sir Rattlebones L1 · 124567 | 1 Dungeon | → Frostwake | 5:11 | 90 / 5 | 19 | 0:33 · 1:32 · 3:00 | 16 | Knight elite |
| Aggressive · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 4:39 | 77 / 5 | 19 | 0:23 · 1:04 · 2:22 | 13 | Town elite |
| Novice · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 7:08 | 112 / 6 | 19 | 0:25 · 1:55 · 4:17 | 11 | Town elite |
| Typical · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 5:16 | 97 / 5 | 18 | 0:22 · 1:29 · 2:47 | 15 | Marshal escort |
| Defensive · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 6:28 | 88 / 4 | 19 | 0:28 · 1:38 · 3:16 | 15 | Town elite |
| Skilled · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 2:52 | 51 / 4 | 19 | 0:16 · 0:56 · 1:42 | 13 | Town elite |
| Typical · Sir Rattlebones L1 · 981523 | 1 Dungeon | → Forest | 5:40 | 105 / 6 | 19 | 0:43 · 1:33 · 3:26 | 15 | Knight elite |
| Typical · Sir Rattlebones L1 · 612121 | 2 Ironvein | defeat | 4:03 | 64 / 5 | 15 | 0:30 · 2:07 · 3:17 | 11 | — |

The five policies on seed 612121 shared a starting board, character and level. Their opening visits took **51–112 accepted swaps**. The Skilled profile received 13 extra Resonance in 51 swaps (0.25 per swap). The Novice received 11 in 112 (0.10 per swap). Their decision delays also differ. Run IDs, drafts and capstones can diverge after the opening. This is a good example of the game rewarding decisions within a visit, and a poor basis for predicting a population win rate.

One Town elite group illustrates the difference. The Skilled profile cleared the Crossbow Guard, Spear Guard and Barricade Guard in **5.1 seconds**. Each of its two accepted swaps used a special. It had already picked Glass Cannon, Siegebreaker and Wax Warrant. The same formation lasted **44.5 seconds** against the Novice. That swing is worth keeping. Watch repeated three-enemy openers before changing escorts. More HP across the board would also penalize the second player.

### Healing on L

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 5:00 | 98 / 4 | 19 | 0:23 · 1:22 · 2:32 | 14 | Knight elite |
| Typical · Sir Rattlebones L1 · 981523 | 1 Dungeon | → Forest | 4:41 | 83 / 5 | 19 | 0:43 · 1:34 · 3:01 | 14 | Knight elite |
| Typical · Sir Rattlebones L1 · 124567 | 1 Dungeon | → Frostwake | 3:32 | 62 / 4 | 16 | 0:40 · 1:17 · 2:25 | 22 | Captain escort |

### What a new player can actually see

On the three post-tour accounts I assigned Healing to the L shape with the same account setter the menu uses. The runner verified that the real run had Healing on L and Color on the other three shapes. The other level 1 group used Color for all four. These accounts had no stock. The skill policies chose legal moves without any rule to force the desired shape.

| Seed | L build, first Healing seen | HP then | Distinct Healing | Other Color | Default build, distinct Color |
|---|---|---:|---:|---:|---:|
| 612121 | Move 12 at 0:48 | 85 | 3 | 1 | 6 |
| 981523 | Move 43 at 2:24 | 80 | 4 | 6 | 8 |
| 124567 | Move 8 at 0:23 | 100 | 4 | 2 | 14 |

A count is a unique gem identity and type in the native journal before an accepted action. The first observation uses the visit clock stored with that board. A gem that appeared and immediately chained away between inputs is invisible to this method. The count means the board offered a chance to see the new reward. It does not count health actually recovered or establish whether the player noticed the icon.

All three Healing visits advanced, with 11 distinct Healing Bombs visible across them. In one case the first arrived at full health. In another it appeared after 43 moves. Keep the current setup preview and make sure Healing gets a legible, short name in the tour. I would ask players whether they can predict the next L result before altering the drop rate. I would also let them test a second shape without leaving the screen.

The brisk 3:32 visit earned 22 extra Resonance through intentional matching. It took 62 swaps to clear 16 encounters, including the Captain escort. The longer 5:00 visit took 98 swaps, 19 encounters and 14 extra Resonance. The quicker win is a reasonable expression of mastery and build strength. A fixed duration would reduce that payoff.

### Farther into a run

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Bardley L7 · 981523 | 1 Dungeon | → Forest | 5:20 | 82 / 11 | 19 | 0:41 · 1:45 · 3:17 | 11 | Captain escort |
| Typical · Bardley L7 · 981523 | 2 Forest | → Frostwake | 6:23 | 100 / 15 | 18 | 0:54 · 2:48 · 4:10 | 14 | Ancient Treant |
| Defensive · Minotaur L7 · 972365102 | 1 Dungeon | → Court | 6:43 | 85 / 7 | 19 | 0:28 · 2:17 · 4:30 | 12 | Knight elite |
| Defensive · Minotaur L7 · 972365102 | 2 Court | → Forest | 9:33 | 131 / 11 | 15 | 0:42 · 3:02 · 6:58 | 14 | Pearl Thief group |
| Skilled · Kobold L15 · 124567 | 1 Dungeon | → Frostwake | 3:38 | 64 / 5 | 18 | 0:22 · 1:22 · 2:24 | 14 | Captain escort |
| Skilled · Kobold L15 · 124567 | 2 Frostwake | → Dungeon | 4:09 | 75 / 10 | 17 | 0:32 · 1:25 · 2:30 | 15 | Jarl Haldra |

The later-level fixtures all had three doses of Health Potion and three board bombs to start. This gives a look at the next zone with a stocked account. Comparing the times directly to the empty level 1 accounts would confound inventory, character, level and policy.

**Magical Forest.** Bardley saw 14 distinct encounter names in 18 fights. The first draft took 54 seconds. Nine specials resolved. In the seven logged decisions with board warnings the driver saw five with a legal answer and chose an answer on three. An Ancient Treant and Elven Scout held the capstone for 24.1 seconds. For a first-timer I would watch whether the roots and warning compete for attention. There is no need to extend this visit.

**Drowned Court.** Minotaur’s defensive run spent 539.5 seconds fighting, 23.7 in drafts and 3.9 traveling. It needed 131 swaps for 15 encounters, or 8.7 swaps per encounter versus 4.5 in that run’s Dungeon. A defensive decision deliberately takes 1.5–3 seconds after a settled board. This accounts for a substantial part of the elapsed time. The runner does not log the precise delay separately on each move.

Of 70 submerged decisions, the driver had a bubble option on 38 and took it on 32. Eight were at low AIR. No suffocation damage was recorded. Of 51 damage receipts, 13 came from Reef Spearman, 10 from Puffer Sentinel and nine from Shellback Porter. Those three basic attacks accounted for 450 damage before healing. The player spent three potions, dipped to 100 HP and left with 160. The Pearl Thief, Moray Siphoner and Hammerhead Bruiser lasted 35.6 seconds together. The main pressure was repeated contact and the cost of collecting bubbles. A stocked level 7 survivor cannot answer the question of how a novice with no supplies would fare. Keep AIR as it is for now. Ask a novice to point out the next safe move at two bubbles.

**Frostwake Peaks.** The skilled Kobold saw 13 distinct encounter names in 17 fights and used ten abilities. Jarl Haldra and a Frostfang Wolf lasted 57.6 seconds, almost a quarter of the visit, even with a level 15 defender. This is a stronger case for variation in escorts and attack patterns than for a minimum encounter time. The three successful second visits led to Frostwake, Forest and Dungeon respectively.

**Recommendation.** Keep the quick end of the range. The repeated introductions in Court are a better candidate for a future encounter mix review than the absolute time there. Watch for two repeated encounters separated by a single brief fight, and check whether the player learns anything new the second time. This sample offers no evidence for a general HP change.

### The biggest remaining pacing issue is who keeps coming back

I matched each recorded formation to its member IDs in the visit, ignoring spawn order but keeping duplicate members. This gives **308 fights started**, including the lethal fight, and 291 transitions between successive fights within a zone. None repeated an entire group immediately. In 168 transitions (58%) at least one enemy type returned straight away. Two pairs repeated after a single intervening fight, both Sword Knight with Spear Knight. Those runs used the same seed.

The second visits gave the clearest examples. The last column counts authored, positively weighted ordinary groups in that zone’s asset, across all depth tiers. It describes available content. It cannot tell us how often a recipe was eligible or rolled.

| Zone | Familiar enemy | Fights including them | Longest unbroken stretch | Distinct groups | Recipes containing them |
|---|---|---:|---|---:|---:|
| Ironvein | Pickaxe Delver | 15 of 16 | Fights 1–12 | 11 | 20 of 23 |
| Magical Forest | Elven Scout | 16 of 18 | Fights 9–18 | 14 | 19 of 23 |
| Drowned Court | Reef Spearman | 12 of 15 | Fights 1–9 | 13 | 17 of 22 |
| Frostwake | Iceborn Raider | 14 of 17 | Fights 3–11 | 13 | 17 of 18 |

In the Dungeon the longest such stretch was seven Sword Knights. The routine variety checks can pass while a player sees the same silhouette most turns. `OrdinarySelection.Choose` favors a different special and different full groups. Its specific escort check looks at the pair in a three-enemy group. A regular escort in a two-enemy group can return indefinitely. Ironvein pairs **all seven** of its introduction recipes with the Delver.

**Next experiment.** Author a few alternatives for the common introductions first. Try a Rivet Gunner or Packbeetle with an eligible mine specialist, an Elven Pathblade beside a compatible elf, a Needlefin Skirmisher on a light reef patrol and a Frostfang Wolf on a mountain patrol. Each costs the same 1.5 threat as its corresponding regular. Equal threat still allows different damage, speeds, art and oxygen interactions. Keep faction, tier, hazard and lesson constraints. If an ordinary actor has appeared three times running, favor an equally eligible group without it. Preserve required escorts, relief and capstones. Compare long streaks, legal counters, deaths, card timing and resume behavior before shipping a new selection rule. This recommendation leaves current seeded runs intact.

### Final gameplay check

Two more Typical level 1 openings ran at normal speed on `f536fba1f71729e87e685245bc9e9c1c999a764f`. These runs include the latest combat captions and load recovery. I used the normal Color setup for seed 981523 and Healing on L for 612121. Both cleared the assigned escort, chose three cards and reached the next zone through play.

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Sir Rattlebones L1 · 981523 | 1 Dungeon | → Forest | 5:17 | 97 / 5 | 18 | 0:43 · 1:33 · 3:25 | 14 | Siege escort |
| Typical · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 5:21 | 103 / 5 | 18 | 0:23 · 1:22 · 2:31 | 14 | Captain escort |

For the first seed, the first card still arrived at 0:43. The earlier default visit took 5:40. This time it took 5:17, with a different escort. For the second seed, Healing first appeared on move 12 at 85 HP, as in the earlier Healing run. Five Healing Bombs were visible across the new visit. That run took 5:21 compared with the earlier 5:00. A change of seconds here does not establish an effect from the captions. The useful checks were legal play, the intended five-gem result, saved actions, offer order and travel. The runner reported two completions and exited 0. These two visits are separate from the 17-visit tables above.

## Verification after restoring the illustrated screens

The four illustrated destinations use the same artwork as main at `3faecd098ddc`. The Shop highlights a row after an interaction. Empty and locked inventory labels, roster scrolling, the card discovery hint, the Healing notification and the new unlock rules remain. Options-style controls stay on Home, the tutorial results, guides, confirmations and combat dialogs.

### Merchant lesson and visual regression

I tested commit `498ac87d839f85ffe2a86368962e6192adf1c4aa` in an isolated copy of Unity 6000.3.19f1 with temporary profiles. All 64 changed files under `Assets` matched the branch by Git blob ID. The [original and restored pages](MobilePolish/Before-after.png) use the same 360 × 640 viewport. The [populated journal](MobilePolish/Restored.png) and the other three pages show one level 7 profile with twelve discoveries.

* **During the Dungeon lesson** the merchant explains where gold comes from and that HP and gem damage increases last across runs. This message precedes the choice between starting a run and returning home.
* **On the marked Shop visit** the mouse opens the actual Characters page. He shows the wallet, stat changes, current level and upgrade control. The price and green preview come from the selected defender. He explains saving when funds are short, spending when affordable, finishing an active run and what to do at the cap. Taps on the highlighted upgrade during the guide left both the balance and level unchanged.
* **When returning to Cards** a prior visit could leave the first card dim. Unity retained the prior row until the end of the frame. The guide now follows the newly built active row or the first-discovery panel. The compact reproduction failed before the fix and passed afterward.

**Final regression** · `FinalMenuRegression.xml` recorded 80 distinct passing tests, zero failures and zero skips. The runner exited 0. These are separate from the historical totals below.

| Suite | Passed | Coverage |
|---|---:|---|
| DungeonTutorialTests | 10 | Both exits, interruption, unlocked rewards, upgrades, guide, dismissal and input blocking |
| CharacterChamberPlayTests | 4 | Selection, upgrades, cards, saved builds, menu art and animation |
| MouseMerchantTests | 6 | Buying, equipment, shop art, speech, interruptions and use in battle |
| MenuUiReviewTests | 17 | Restored artwork, navigation, saved profiles, input, feedback and battle dialogs |
| MobilePolishReviewTests | 2 | Scale changes and 150 captures across 15 Game view configurations |
| MenuSceneryTests | 1 | Menu scenery checks |
| BalanceFreshShapesPlayTests | 2 | Actual menu changes, mastery, resets and board swaps |
| BalanceV1Tests | 38 | Progression and economy regressions |

The first scenery comparison lacked `ArtSource/MenuUI/RenderingCleanupV2/before/HallTall.png` in the temporary project. I restored the tracked reference and verified its hash. A repeat then failed during menu setup. The comparison now waits for MainMenu and the live controls and checks its component references before rendering. The original texture and layout assertions remain in force. The focused repeat and the integrated run both passed.

**Repository gate** · `powershell -ExecutionPolicy Bypass -File Tools/Validate-Unity.ps1` exited 0. Log `DungeonMatcher-UnityValidation-3e8adb52-aa09-4663-bb73-ef4d1543864c.log`. The gallery loaded all 174 image placements offline. Every resolution label matched its captured dimensions. The display insets are simulated. Physical-device input and cutouts remain to be checked.

**Android development build** · `CrystalResonanceBuild.Android` completed on the same source with zero errors and eight reported warnings. The log includes obsolete APIs, a hidden inherited member and unused declarations. I verified the 89,406,839-byte APK with `apksigner`, confirmed the ARM64 IL2CPP library and all four enabled scenes, and checked the manifest for `com.blank.dungeonmatcher` and target API 36. SHA-256 `8E9747EBD7D9FE8FA4807F53ECD70F5FDAEDFA6EB02A6E4E6FE5FB9459255893`. This was an isolated local check with the debug certificate. No release credentials, device installation or distribution were involved.

## Earlier polish validation

The source for the earlier polish pass was `a6ea347d72aea061143026b25ed54cbd6bbbd41a`, based on main `3faecd098ddc6245c1986ae0571abd0d3f6070e0`. The Android release branch is separate. Runtime checks used Unity 6000.3.19f1 and D3D11 in an isolated project. The tests used the production MainMenu, Tutorial and Game scenes with temporary saves. I compared the changed scripts and balance data with the worktree by SHA-256. I excluded pre-existing local changes to three supply imports and TimeManager.

**Repository gate.** `powershell -ExecutionPolicy Bypass -File Tools/Validate-Unity.ps1` exited 0, log `DungeonMatcher-UnityValidation-d4a8f452-9088-4098-a0ec-d921a38f45c7.log`.

**Earlier Android build.** The isolated `CrystalResonanceBuild.Android` development check exited 0. Unity reported success, zero errors, eight warnings and 424.5 seconds of build time. The APK file is 89,401,203 bytes. I checked the four packaged scene files, the ARM64 IL2CPP library, manifest and signature. `aapt2` reports API 25 minimum and 36 target. `apksigner verify` passed with one signer and a v2 signature. The build log includes existing unused members and obsolete APIs, deprecated legacy and round icon slots and toolchain diagnostics for large TextMeshPro methods. The APK uses main’s debug identity `com.blank.dungeonmatcher`. The separate SmallHold release configuration is outside this check. I did not install the APK, publish it or use release credentials.

APK SHA-256 `F410D05E1CF12008784632BFEA67D3DD835762ED197FA7C6A7144E6FC49B164A`.

### Test evidence by group

| Evidence group | What it exercises | Passed |
|---|---|---:|
| Idle03 | Account saves and recovery, rejected transactions, builds, combat, checkpoints, replay, Resonance, layout math and assets | 181 |
| Life02 | Run callbacks, upgrade lifetimes and intermissions | 52 |
| Menus12 | Home, saved runs, selections, controls, Options, combat feedback and the single Retry dialog | 21 |
| Matrix05 | 15 safe-area cases × 10 rendered views including targeting, preview, backing visibility and cancel | 1 |
| Polish03 | First play, interrupted and skipped guides, cross-character unlocks, live cards, warning and shield | 10 |
| Silver06 | Merchant, roster, loading and resume, bar and camera behavior, shape outcomes | 15 |
| Compact04 | Crowded status panels, AIR, leader counters and announcements | 12 |
| Journeys01 | Visible energy, eight empty starts, Continue, Dungeon-first play, Retry, roster, Forest channels | 11 |
| InteractionReview | Responsive swaps, 30 Hz resolution, audio, vibration, moving insets, badges, smooth fill, Decree, stagger and travel saves | 58 |
| CaptionRegression | Readable prompts alongside the existing ability meter, controls, tutorial, merchant and upgrade scenes | 15 |
| FinalAccounts3 | First-play journey with zero gold, Shop interruptions, failure recovery, saves, unlocks, progression and layout | 75 |
| ZoneContrast | Bright scenery, enemy tips, flooding and AIR, drill cracks, ice, crystal handoff, entrance order and controls | 14 |
| ShopCapture | Startup, Home, the full Shop greeting and slide, controls, draft and defeat panels | 1 |
| **Total** | **367 distinct named cases. Repeated cases counted once in the distinct total.** | **466** |

Each row names a specific Unity result file for this pass. These XMLs contain zero failures and zero skips. The table includes repeated cases after fixes. It covers selected regression suites across the revisions below. The account and picker tests deliberately deny writes to verify retry, a single reward and preservation of inventory. Those errors remain in the logs.

* Initial presentation and first-play checks used the branch started at `bc0da76200`. The idle-save and lifecycle runs include the runtime changes through `876f2ccc4a`. Silver06 and Journeys01 exercised the focus tests committed in `6ff8eb3a`. InteractionReview used that commit.
* The 17-visit pacing batch used `7f4e6aa32f0f`. Later changes addressed legibility and handling a failed load, with the real first Shop visit on zero gold added as a test in `1e2b1b79`. The Shop checks include the focus fixture at `fa6cfd62`.
* Matrix05, ZoneContrast, the two follow-up visits and the first validation of the final runtime used `f536fba1f71729e87e685245bc9e9c1c999a764f`. One later Editor-only test waits for the Shop greeting and checks the complete Back button. ShopCapture, repeat validation and the Android build use the revision at the top of this section. Both revisions have identical player code and assets. The documentation and comparison sheets follow it. No save files, credentials or Android packages are included.

I also checked the last recorded result for each case in all 94 XML files in this workspace. Every case that failed during iteration had a subsequent pass. The original one-case locked-save test passed before it was expanded to cover both Home and Change build. The table counts the two current variants only.

### What failed on the way

* **Windows checkpoints.** Early gameplay runs logged file errors while saving replay and checkpoint state. A bounded retry around the original file rotation was insufficient. Holding a reader open with delete sharing reproduced a failure. The Windows writer now flushes a copy of the previous primary and publishes that backup separately before replacing the primary. The reader regression went from failing to passing. A later long run still hit a single Windows 1175 error rotating the backup. A retry now reuses the already flushed staged copy. A persistent lock still rejects the change and the last known good data remains available. We do not know which process held the file. Android keeps its existing file replacement path. See [ReplaceFileW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew) and [MoveFileExW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw).
* **Thinking time.** The settled board produced five disk saves in 1.35 seconds. The only differences were elapsed times and the save sequence. The same check now produces zero and a longer observation gives one automatic clock checkpoint over 5.85 seconds. A first encounter with a Miner separately saved its new lesson. The test distinguishes these writes, reopens the save, verifies off-turn damage within 0.8 seconds and confirms that Pause immediately records newly earned energy. Input, unresolved actions, retries and explicit saves remain durable. Fewer disk writes alone cannot demonstrate a higher frame rate on a phone.
* **Layout.** Earlier iterations exposed an obscured enemy on a short screen, poor use of space on an unfolded screen, a cramped aim instruction, effects above a face and a bottom action that could sit below the safe edge. Rechecked the captures and the corresponding hit regions. All five zones now share a 360 × 640 camera reference.
* **Test setup.** Some checks expected a removed Cancel action, the former page title or the old unlocks. Others needed to wait for a sliding Shop to receive input, use a sortable journal with two cards, supply the approved reference art or recover from a batch Editor focus pause while resizing. One inset test moved only the old Home container above the real Shop. It now moves the simulated phone inset and checks the actual alcove, Back button, full background and Home on return. In one unfocused session the shop audio had paused, the farewell stalled and a rendered charge check captured Options on top of the meter. The reruns keep the Editor active, verify pause and resume of the track and farewell explicitly and check for an unobscured charge bar. A temporary trace failed once across an Editor domain reload. The corrected trace distinguished the Miner lesson from a combat save. A missing capture, timeout or failed run never counted as a successful review.
* **Second interruption.** A separate focus change in a batch run left the farewell paused at about 0.39 s. The test now exercises two pauses and two resumes. During the foreground checks it restores focus if an external focus loss interrupts that step. The production pause policy is unchanged.
* **First-cell Obsidian.** The drill test sometimes examined a hit after only about 6 ms of game time. The 80 ms impact flash was still playing. The corrected check keeps the original half-second limit on the game clock and inspects both cracks on the exact stone hit, including column zero. The drill animation itself stayed unchanged. I reran the crystal check after the failed session left an invalid capture.

The old compact Shop capture ran while the screen was still sliding. The new test waits for the Home button and transition shield to leave, the merchant’s line to finish, and the Back button to fit inside the screen. The comparison now shows the complete Shop.

The original local review gallery for the earlier build linked 238 screenshot files in 239 placements, including shared views. It covered the matrix, guided first game, Shop tour, eight defenders, pause and upgrade panels across the zones and before-and-after comparisons. I checked all six sections and display selectors, zoom, image decoding, keyboard navigation and the viewer at 360 CSS pixels wide. Use the latest linked sheets above for the approved menu designs and leveling lesson.

## What to test with people next

1. **Comprehension comes first.** Ask someone new to stop the next charged hit without help. If they match the right color but cannot explain the white meter, repeat the gem cue once during a real fight. Count whether they can name a basic hit, a follow-up and an interruptible effect. The last-hit line names an attacker. An optional follow-up would be naming the specific lethal skill only when its damage source identifies it unambiguously.
2. **Test thumb reach on the smallest handset.** Ask someone to inspect AIR, a status, a zone badge and an enemy with clocks running. Check cancellations on the outermost board cells. Aim for the [Android 48 dp touch-target recommendation](https://developer.android.com/guide/topics/ui/accessibility/views/apps-views) where targets can expand independently. For adjacent cells, measure wrong-target taps before enlarging any invisible hit areas. I would try a hold-to-inspect gesture or a larger readout for crowded status rows first. Check Android Back during an open guide, confirmation and suspended run as a separate device task.
3. **Measure time to the next build choice.** Poison costs 650 gold in cumulative character upgrades from level 1, and Shield costs 5,810 in total. Sharing the unlocks reduces repeated spending. It does not solve the long gap between levels 7 and 15. Record purchases and actual losses across multiple full runs. If players stop experimenting after Healing, move the first paid gate earlier or preview a Shield build. Leave threat difficulty independent of this decision.
4. **Check frame delivery on hardware.** The mobile frame-rate target is 60 FPS. Capture frame times while cascading, clearing a large combination, receiving simultaneous enemy hits, changing zones, resuming and writing checkpoints. Idle checkpoints now avoid redundant writes. The loop still captures a snapshot every 250 ms, and resolving moves can issue additional replay writes. Measure allocations, frame-time spikes and storage waits separately. Preserve the durable action boundary.
5. **Listen with a phone speaker.** Check the shop voice against purchase cues, six rapid effects under a cascade and a warning against music. Keep the current SFX priority controls, vibration budget, Options music reduction and Reduced Motion. Try thinning routine sounds before increasing the master level. A new sound or vibration deserves a specific job.

### What I left alone after inspection

* **Basic swaps and hints.** The Game scene uses a 150 ms swap, an 80 ms invalid-swap pause and a five-second hint delay. A rejection already has a short return. Keep manual decisions independent of hint timing. The tutorial highlights the required swap itself.
* **Board spectacles.** Keep the direction of line clears, square ice enclosures, glint and traveling bursts. The useful test is whether a second special remains identifiable during the first. Avoid adding a second camera jolt or a full pause to every chain.
* **Button response.** `MenuButtonFeedback` keeps a very short tap visible for 45 ms and releases over 150 ms. The icon, face and type move together. `BackgroundMusicPlayer` applies a 0.4 gain while Options is open. `CombatAudioController` and `MobileHaptics` already arbitrate competing events. There is no reason to introduce another input or audio owner.
* **Failure and retry.** Try Suspend during a card choice, retry a failed save, and check that dismissing a menu never buys a supply, collects a reward twice or charges for a restock. The safest design is to reflect the result of the existing account transaction. A button press alone cannot claim success.

## Appendix • earlier diagnostic runs

### Exploratory run • before Windows save correction

All seven attempts used level 1 Sir Rattlebones with the post-lesson unlock and no supplies. These measurements came from an early working copy on the polish branch. The runner exited 1. Six Windows save errors occurred during replay writes, so this group is useful for investigation only. It is excluded from the final pass count.

| Policy · seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · 612121 | 1 Dungeon | → Ironvein | 5:41 | 104 / 5 | 19 | 0:23 · 1:31 · 2:50 | 15 | Knight elite |
| Novice · 612121 | 1 Dungeon | → Ironvein | 6:58 | 95 / 5 | 19 | 0:25 · 1:55 · 4:53 | 11 | Knight elite |
| Skilled · 612121 | 1 Dungeon | → Ironvein | 2:54 | 52 / 4 | 19 | 0:16 · 0:56 · 1:42 | 13 | Town elite |
| Aggressive · 612121 | 1 Dungeon | defeat | 3:48 | 63 / 4 | 16 | 0:23 · 1:04 · 2:22 | 9 | Knight elite |
| Defensive · 612121 | 1 Dungeon | → Ironvein | 5:41 | 76 / 4 | 18 | 0:28 · 1:38 · 3:18 | 15 | Marshal escort |
| Typical · 612243 | 1 Dungeon | → Ironvein | 5:18 | 88 / 5 | 18 | 0:29 · 1:31 · 3:33 | 16 | Captain escort |
| Typical · 612363 | 1 Dungeon | → Ironvein | 4:42 | 77 / 5 | 20 | 0:31 · 1:30 · 2:32 | 13 | Knight elite |

* Three typical openings took 4:42–5:41 with a 5:18 median. The first choice appeared in 23–31 seconds. The successful extremes, 2:54 and 6:58, used different swap counts and different decision delays. Speed alone is a poor way to measure thoughtfulness.
* The aggressive attempt reached the Knight group on encounter 17 with 55 HP. A Spear Knight finished the player. Four contacts in one turn helped expose a real communication gap. A lone sword was showing even when a follow-up was scheduled. A paired indicator and amber final countdown now warn about that risk. The injury values are unchanged.
* Knight elite appeared in four openings. No immediately repeated formation was recorded. All six successful openings drew Ironvein. Five cases reused one seed and the other two were close in the random stream. The first destination draw was identical for those three seeds. That is sampling bias. The next group uses more widely separated seeds.
* The runner captured 147 credited gold on the defeat. The six travel saves had **no** new wallet credit yet. Ending the run at those points would have paid about 183–197 including a new best, using the configured reward table. Repeated visits cannot count on the same record bonus.

### First candidate • further Windows save failures

The three game attempts on `bc0da76200` all wrote results. The runner exited 1 again with 11 access failures, one accepting an input and ten storing checkpoints. The two visits played by the typical profile are shown separately. The defeat in Ironvein committed 329 gold. These cases are diagnostic, excluded from the final group.

| Policy · seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · 612121 | 1 Dungeon | → Ironvein | 5:00 | 91 / 5 | 19 | 0:23 · 1:30 · 2:49 | 15 | Knight elite |
| Typical · 612121 | 2 Ironvein | defeat | 3:16 | 56 / 4 | 10 | 0:50 · 2:10 | 9 | — |
| Aggressive · 612121 | 1 Dungeon | → Ironvein | 5:43 | 88 / 6 | 18 | 0:23 · 1:04 · 2:42 | 11 | Siege escort |
| Novice · 612121 | 1 Dungeon | → Ironvein | 7:04 | 110 / 6 | 19 | 0:25 · 1:57 · 4:20 | 12 | Reserve Knight patrol |

### Candidate with delete-sharing support

Results for `94ef8832f7fb3b2eeb9e56fe8c7a5d1162493348` used the proper replacement path with cooperative file readers. The first runner passed. The second had a single remaining Windows 1175 error on periodic backup replacement and exited 1. Its timing, attributed causes and choices are diagnostic. No case was censored. In all four groups, a deliberate run limit creates a near-zero-duration last row on arrival. That row is excluded from play time and completion counts.

**First runner** • clean exit, three fresh profiles

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 4:49 | 88 / 4 | 17 | 0:23 · 1:30 · 2:49 | 14 | Marshal escort |
| Typical · Sir Rattlebones L1 · 612121 | 2 Ironvein | defeat | 5:05 | 89 / 6 | 15 | 0:41 · 2:06 · 3:34 | 13 | Guardian obsidian_sentinel |
| Aggressive · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 4:33 | 74 / 6 | 19 | 0:23 · 1:04 · 2:20 | 13 | Knight elite |
| Novice · Sir Rattlebones L1 · 612121 | 1 Dungeon | → Ironvein | 6:16 | 97 / 5 | 18 | 0:25 · 1:55 · 4:19 | 11 | Marshal escort |

**Second runner** • diagnostic, five additional profiles

| Policy · hero and seed | Visit | End | Time | Swaps / abilities | Encounters beaten | Cards offered | Mastery | Capstone |
|---|---|---|---:|---:|---:|---|---:|---|
| Typical · Sir Rattlebones L1 · 981523 | 1 Dungeon | → Forest | 5:41 | 98 / 5 | 18 | 0:43 · 1:33 · 3:28 | 13 | Captain escort |
| Typical · Sir Rattlebones L1 · 124567 | 1 Dungeon | → Frostwake | 5:23 | 96 / 6 | 19 | 0:34 · 1:32 · 3:00 | 15 | Knight elite |
| Typical · Bardley L7 · 981523 | 1 Dungeon | → Forest | 5:22 | 82 / 11 | 19 | 0:41 · 1:45 · 3:18 | 11 | Captain escort |
| Typical · Bardley L7 · 981523 | 2 Forest | → Frostwake | 6:07 | 91 / 15 | 19 | 0:55 · 2:52 · 4:16 | 15 | Elite orc_rootbinder |
| Defensive · Minotaur L7 · 972365102 | 1 Dungeon | → Court | 7:55 | 100 / 9 | 19 | 0:28 · 2:18 · 4:32 | 14 | Siege escort |
| Defensive · Minotaur L7 · 972365102 | 2 Court | defeat | 9:17 | 124 / 10 | 12 | 0:49 · 4:41 · 7:19 | 12 | Capstone queen_nacre |
| Skilled · Kobold L15 · 124567 | 1 Dungeon | → Frostwake | 3:27 | 57 / 6 | 19 | 0:22 · 1:24 · 2:26 | 14 | Knight elite |
| Skilled · Kobold L15 · 124567 | 2 Frostwake | → Dungeon | 4:51 | 108 / 7 | 17 | 0:24 · 1:46 · 2:46 | 18 | Guardian glacier_troll |

The level 1 defender took a lethal 25 HP hit from the Obsidian Sentinel after reaching Ironvein’s capstone. The level 7 Minotaur and level 15 Kobold continued with a supply kit. The Minotaur reached Drowned Court, used all three potions and chose a bubble on 26 of 30 moves that offered a direct bubble choice. Five suffocation hits cost 25 HP. The final 15 HP came from Queen Nacre after leaving the water. Watch the Queen's basic rhythm alongside the Conch Marshal. Turning down the AIR cost would not directly address that ending. The simulation's board-warning counter measures marked target cells. Zero of those counters does not mean an enemy had no visible attack clock.

Two more examples show why timing alone can mislead. Bardley received a first Forest choice at 0:55 and won the visit at 6:07. Kobold’s Dungeon took 3:27 and the next room in Frostwake took 4:51. They used different characters, seeds and levels. Those timings cannot isolate the effect of skill.
