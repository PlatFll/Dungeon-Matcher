# Balance v1 implementation record

## Crystal Resonance replacement — 2026-11-17

New live progression is implemented and has Stage 10 objective and Game-scene evidence; final human/device and pacing acceptance remain open. `Resources/Balance/CrystalResonance.json` owns capacity 100, notches 12/40/70, shared base charge 4/5/10/14 (Court explicitly overrides ordinary/pressure to 5/6), approach 78–88, mastery cap three and score coefficients. ZoneDefinition owns tier starts, member weights, whole-formation budgets and recipes. These remain provisional inputs. Actual completed-visit timing varies by zone, level and policy. The November 18 direction treats 5–7 minutes as a soft reference: skilled 3–4, typical 4–7 and longer defensive visits can all be valid. Duration alone does not justify numerical changes. See [the measured distributions](Validation/CRYSTAL_RESONANCE_V1_FINAL.md). Existing economy/player/enemy stat tables remain unchanged. Historical King-wave payout examples below are conditional examples, not scheduling guarantees. See [current design](PROGRESSION_PACING.md) and [validation plan](CrystalResonance/VALIDATION_PLAN.md).

Status: connected Balance v1 implemented. The 2026-10-01 clean-combat revision rounds final HP, damage, healing and shield to nearest five (positive minimum five), gates shield-breaking hits, and continues runs beyond the King. Tables below are base tuning inputs; fractional scaling coefficients remain internal until final resolution. Numerical targets remain design hypotheses; executed tests, final engine measurements and remaining tuning limits are recorded in [the validation record](Validation/BALANCE_V1_VALIDATION.md).

## Plan and authority

### New playable starting values (2026-10-11, provisional)

| Value | Dungeon Attender | Kobold Gunner |
| --- | ---: | ---: |
| Level 1 HP / growth | 120 / +10 | 85 / +8 |
| Gem damage / growth | 10 / +0.55 | 10 / +0.6 |
| Ability multiplier growth | +6% of base | +6% of base |
| Shield cap / growth | 50 / +3 | 35 / +3 |
| Affinity | Amber | Ruby |
| Ability energy | 90 | 90 |
| Ability budget | 7 collision/travel steps | 6 ordered shots |

Both use existing final five-step rounding, independent permanent levels and
shared upgrade prices. Ability-source clears do not refund energy. Minotaur
collisions use normal barrier damage plus eligible cards. Kobold enemy hits use
base 5 plus 5 per prior hit on that recipient during this cast, capped at +15,
before existing player/run modifiers and shield gating. These are first-pass
inputs, not human-validated pacing targets. Existing characters are unchanged.

Implement account persistence and independent character stats, shared mastery, cards and shield balance, hybrid encounters and bounded interference, then consumables and the connected menu/HUD loop. The original rollout compiled each stage; the Crystal Resonance rollout defers all validation to Stage 10 by explicit user instruction. Finish with disposable-save regression tests, real Play Mode checks, portrait screenshots, local pacing measurements and a reviewed PR.

The approved September 14 brief supersedes older every-fifth-wave rewards, solo milestone defaults, wave-25 King tuning, and prototype enemy numbers. Weighted overlapping eras and all existing board/damage/lifecycle invariants remain authoritative. The separate pacing attachment referenced by the brief was unavailable; `PROGRESSION_PACING.md` supplies the durable philosophy.

### Frostwake roster starting values (2026-10-11, provisional)

These are level-one base values. Existing depth scaling and clean combat rounding
remain authoritative; no new player-power scaling or HP padding is introduced.
Special intervals count accepted moves and pause through committed warnings.

| Enemy | HP | Basic damage | First/repeat moves | Special moves | Payload |
|---|---:|---:|---:|---:|---|
| Iceborn Raider | 55 | 10 | 4 | — | — |
| Harpoon Hunter | 70 | 10 | 4 | 4 | 1 mark, 2 responses, 15 damage |
| Frostfang Wolf | 40 | 5 | 2 | — | — |
| Rimecarver | 75 | 5 | 5 | 5 | 1 Frost gem, shared restriction cap |
| Shieldmaiden | 85 | 10 | 5 | 6 | 10 ally / 15 self shield |
| Rime Skald | 70 | 5 | 5 | 5 | 1.35× other allies' basic speed, 3 moves |
| Hearthkeeper | 70 | 5 | 5 | 5 | One one-hit Ember; fixed wounded ally; 5 HP on each of 3 future moves, maximum 15 |
| Frostblade Reaver | 90 | 5 + 5 | 4 | 5 | Shared Frostbite status |
| Glacier Troll | 205 | 15 | 6 | 5 | Alternate 30 shield / one column, 2 response moves; unanswered adds at most 2 Frost gems, no damage |
| Iceborn Champion | 220 | 15 | 5 | 5 | 2 response moves; separate 10 then 25 damage packets; 3 recovery moves |
| Jarl Haldra | 340 | 15 | 5 | 5 | 3 responses, Frost/Heavy/Bifrost: 20/35/50 |

Frostwake's composition budget is 3 at entry, 4 at local 4, 6.5 at local 8,
8 at local 18 and 10 at local 26, with three slots, two disruptors, one support
and one leader maximum. Introduction windows and once-per-visit leaders use the
existing weighted selector; supports always have an escort and leader defeats
are followed by normal-enemy relief. Automated seed coverage cannot establish
human visit length or difficulty. See `Docs/Frostwake/WORKLIST.md` for evidence.

## Accepted-move pressure revision (2026-10-13)

New runs use the separate v3 data in [UNIFIED_MOVE_INTERVALS.md](UNIFIED_MOVE_INTERVALS.md).
Basic opening moves are 2–3, repeats 2–4; ability readiness is usually 2–4.
Stagger threshold fractions by rank are 0.60/0.70/0.80/0.90, duration one full
future move, immunity five. Off-color decay and Rattled remain unchanged.
HP, hit damage, permanent progression, waves and economy are unchanged in this
pass. Historical second-based tables below describe the legacy profile.
See [rationale and evidence](Validation/ENEMY_PRESSURE_AND_SPECIAL_SWAPS.md).

## Targets and economy

| Target | Range |
| --- | --- |
| Beginner failure | 2–4 minutes |
| Ordinary repeat attempt | 4–8 minutes |
| Regular wave | 12–24 seconds |
| Pressure composition | 20–35 seconds |
| Miniboss formation | 30–50 seconds |
| King formation | 45–80 seconds |
| Successful opening arc | 10–14 minutes including transitions and choices |

No time limit, death wave, damage cap or adaptive enemy scaling enforces these targets. Bardley's production ability cost is **80**, with the approved shared refund ceiling. Earlier cost-1 measurements are historical.

| Permanent progression | Bardley | Rattlebones | Gideon Glass |
| --- | ---: | ---: | ---: |
| Level 1 HP | 80 | 100 | 90 |
| HP per level | 8 | 10 | 9 |
| Level 1 gem damage | 10 | 11 | 10.5 |
| Gem damage per level | 0.65 | 0.55 | 0.6 |
| Ability damage increase per level | 7% of base | 20% of base | No direct ability damage |
| Shield cap at level 1 | 40 | 45 | 40 |
| Shield cap per level | 3 | 3 | 3 |
| Level cap | 20 | 20 | 20 |

Gideon's initial tuning uses 100 energy and five accepted manual moves per ChronoShutter photograph, with normal match energy during the hold. Two one-stack Epic Ability cards extend the catalog to 29: **Long Exposure** adds one move; **Developing Fluid** grants 10 shield once per successful rewind, subject to normal grant modifiers and capacity. Both require `gideon_glass` / `chronoshutter`. These are starting values, not measured human pacing conclusions; the ability preserves first-timeline combat gains while restoring only board state and its refill future.

Upgrade from level L costs `25 + 15*(L-1) + 5*(L-1)^2` shared gold. No XP. Stats are recomputed from immutable definitions, a run-start permanent level snapshot, then temporary card modifiers. No multiplication of already modified values.

For new players, tutorial completion supplies `max(0, UpgradeCost(1) - gold)` once if Sir Rattlebones is still level 1. After training, the first shop lesson supplies `max(0, Health Potion price - gold)` once if there is stock space. The two real purchases consume 25 and 18 gold on an empty account and leave level 2 Sir Rattlebones, one potion and zero gold. These grants are independent of run rewards. A level reset never restores eligibility.

Straight fours create Row and Column bombs from level 1. On a fresh account Color Bomb is the only selectable reward for five-gem shapes. The Dungeon lesson grants Healing Bomb on completion. Poison Bomb unlocks at permanent level 7 and Shield Bomb at 15. Each threshold uses the highest individual character level. Levels do not add together. Unlocks are shared permanently, and each character saves separate shape assignments. Existing unlocks, including valid legacy choices, are retained. Accounts that already bypass first play through combat history receive Healing too.

Characters offers a confirmed **Reset to Lv 1** action for the selected character between runs. It resets only that character's permanent level; gold, inventory, equipment, records, mastery selections and earned account unlocks stay. Upgrade gold is not refunded. Reset is unavailable at level 1 and while a run is saved, preserving the run's level snapshot.

Cards after completed waves **2, 5, 9, 13, 17, 21, 25, 28**, then every four waves from **32** onward. First choice arrives early, with increasingly long play stretches. Health Potion costs 18 and heals 35% maximum HP. Shield Potion costs 22 and grants up to 25 shield for three moves. Mega Potion costs 42 and fully heals. Bomb costs 24 and clears a 3×3 area. Color Bomb costs 48 and clears one chosen color. The three new prices are initial tuning values. Each equipped type loads at most three charges once per run; stock is deducted only on accepted use. Independent five-second game-time cooldowns pause with gameplay.

Gold: each completed wave pays `5 + floor((wave-1)/3)`; milestone completion adds 12; defeating the King formation adds 60; each newly reached best wave adds 2; first King clear adds 80. No kill or summon income. Journal completed waves as they happen; finalize once on death or explicit End Run/Retry. Suspend preserves the same attempt; legacy journals without a combat snapshot settle once during recovery. Partial current waves pay zero. Early 4-wave failures earn 29 gold, enough for the first upgrade; a new best of 10 waves earns 82 before milestone bonuses (94 with the Marshal). Deeper waves pay more per comparable combat time.

Shield Bomb starts at 25 plus 2 per permanent level. Shield grants add to the cap without duration refresh. Existing 25% mitigation applies once when shield was present; final shield damage rounds to nearest five and excess is discarded. A shield-breaking hit deals no HP damage. Aegis Reservoir raises both grant and cap. HP and shield remain separate.

## Evidence

The focused Unity suite passed 231 tests with no failures/skips, including a Play Mode wrapper exercising 108 existing lifecycle cases. Actual menu/game integration, concurrent disruption, Royal mechanics, fresh special creation, account reload, independent audio persistence across a Unity restart and portrait render checks were executed. See [the validation record](Validation/BALANCE_V1_VALIDATION.md) for separate compilation, functional, visual and pacing evidence; synthetic play is not a claim about human retention.

## Enemy data

All category and individual stat multipliers are 1. The provisional 2026-10-07
shared HP curve uses linear segments through the anchors below. After wave 100,
HP uses `6 * (1 + 0.01 * (wave - 100))`: 9× at wave 150. This is tuning data,
not an enforced fight duration. Base enemy HP is unchanged.

| Global wave | HP multiplier | Damage multiplier |
| ---: | ---: | ---: |
| 1 | 1.0× | 1.00× |
| 15 | 1.4× | 1.14× |
| 30 | 2.0× | 1.29× |
| 50 | 3.0× | 1.49× |
| 70 | 4.0× | 1.69× |
| 100 | 6.0× | 1.99× |
| 150 | 9.0× | 3.4825× |

Damage retains `1 + 0.01*(wave-1)` through wave 100, then
`1.99 * (1 + 0.015*(wave-100))`. Attack intervals and special cadence do not
accelerate. Final HP/damage round once to nearest five, positive minimum five.
Player-power correction remains disabled. All three zones and summons share
`DifficultyProfile_Standard` through WaveController's global depth; travel does
not restart this curve. Continue retains saved current HP without healing.
Enemy slots remain three. New evidence is recorded in
[the roster/endless validation](Validation/ROSTER_ENDLESS_REVISION.md);
historical Balance v1 pacing measurements used the earlier HP curve.

| Enemy | Base HP | Hit(s) | Interval | Eligible from | Threat |
| --- | ---: | --- | ---: | ---: | ---: |
| Farmer | 30 | 5 | 10s | 1 | 1 |
| BasketVillager | 35 | 4 | 9s | 1 | 1 |
| PanVillager | 40 | 6 | 10s | 3 | 1 |
| Miner | 50 | 6 | 11s | 4 | 2 |
| BarricadeVillager | 45 | 6 | 11s | 5 | 2 |
| TownMarshal | 120 | 6 | 10s | 7 | 4 |
| SpearGuard | 60 | 6 | 9s | 6 | 1.5 |
| CrossbowGuard | 55 | 6 | 10s | 7 | 2 |
| BarricadeGuard | 60 | 6 | 11s | 8 | 2 |
| SiegeSergeant | 240 | 5 | 11s | 12 | 4 |
| Knight | 100 | 5 | 10s | 11 | 2 |
| SpearKnight | 100 | 3 + 5 | 11s | 12 | 2 |
| ShieldKnight | 90 | 4 | 11s | 13 | 2.5 |
| KnightCaptain | 250 | 7 | 11s | 18 | 4.5 |
| RoyalSwordsman | 130 | 4 + 5 | 11s | 19 | 2.5 |
| RoyalLancer | 140 | 3 + 7 | 12s | 20 | 2.5 |
| RoyalArbalist | 115 | 4 + 4 | 10s | 21 | 2.5 |
| RoyalStandardBearer | 105 | 5 | 12s | 22 | 3 |
| CourtMage | 95 | 5 | 12s | 23 | 3 |
| RoyalArchbishop | 210 | 5 | 12s | 24 | 4 |
| King | 480 | 9 | 11s | 29 | 7 |

Historical Balance v1 windows (Marshal 7–8, Sergeant 12–14, Captain 18–20, Minister 24–26, King 29–30) are superseded for live runs by the 2026-11-17 Crystal Resonance director. Base enemy stats and account rewards remain. The King/Minister escort exception remains; no King visit is guaranteed. See [current progression](PROGRESSION_PACING.md).

## Historical Balance v1 authored library (superseded for live Resonance runs)

45% authored opportunity, otherwise constrained existing weighted selection. No immediate recipe repeat. Global random cap: two disruptors and one support; a named recipe may explicitly allow three light disruptors within its whole-formation budget.

| Recipe | Waves | Formation | Purpose |
| --- | --- | --- | --- |
| curious-locals | 3–6 | 1 × Farmer, 1 × PanVillager | Practice target priority; threat ≤ 3 |
| first-excavation | 4–6 | 1 × Miner, 1 × Farmer | Learn mining counterplay; threat ≤ 3 |
| two-miners | 6–12 | 2 × Miner | Combine two small mining threats; threat ≤ 4 |
| village-wall | 5–9 | 1 × BarricadeVillager, 1 × BasketVillager | Break the fragile wall; threat ≤ 3 |
| chain-lesson | 7–11 | 1 × CrossbowGuard, 1 × SpearGuard | Clear the chained gem; threat ≤ 3.5 |
| guard-wall | 8–15 | 1 × BarricadeGuard, 1 × SpearGuard | Choose wall breaker or attacker; threat ≤ 3.5 |
| mining-fortification | 10–16 | 1 × Miner, 2 × BarricadeGuard | Test structural priority with capped obstacles; threat ≤ 6 |
| knight-patrol | 11–23 | 2 × Knight | Breathing room against direct attackers; threat ≤ 4 |
| shield-lesson | 13–18 | 1 × ShieldKnight, 1 × Knight | Focus the shield support; threat ≤ 4.5 |
| chains-and-spears | 14–20 | 1 × CrossbowGuard, 1 × SpearKnight, 1 × Knight | Practice chains before the Captain; threat ≤ 6 |
| royal-vanguard | 19–27 | 1 × RoyalSwordsman, 1 × RoyalLancer | Learn two-hit royal attacks; threat ≤ 5 |
| royal-fireline | 21–28 | 1 × RoyalArbalist, 1 × RoyalSwordsman, 1 × Knight | Target ranged pressure; threat ≤ 7 |
| banner-lesson | 22–25 | 1 × RoyalStandardBearer, 1 × RoyalSwordsman | Break a banner before combined pressure; threat ≤ 5.5 |
| ice-lesson | 23–26 | 1 × CourtMage, 1 × Knight | Learn freeze counterplay; threat ≤ 5 |
| court-formation | 26–28 | 1 × CourtMage, 1 × RoyalStandardBearer, 1 × RoyalSwordsman | Test freeze and banner priority; threat ≤ 8.5 |
| last-breath | 27–28 | 1 × RoyalLancer, 1 × RoyalSwordsman | A readable attacker patrol before the King; threat ≤ 5 |

Royal Arbalist now counts as a disruptor. `royal-fireline` allows its one disruptor; `court-formation` uses the same-cost Royal Swordsman escort so freeze and banner pressure stay within its two-disruptor limit. Global random formation caps are unchanged.

## Complete card review

The original 29 cards include the earlier 27 and two Gideon entries. The live catalog now has 93, including [64 single-copy cards](../ArtSource/RunCardWorkshop/Review.html). The table below records the original catalog. Numeric general-purpose stacks are bounded; expensive ability/energy cards are excluded from isolated 1-energy testing configurations. Special-dependent cards require both an account unlock and a compatible equipped mastery shape; directional bombs are always available and need no mastery slot. Affinity healing remains available on a fresh account. Rarity multipliers are Common 1, Uncommon 0.65, Rare 0.35, Epic 0.20, multiplied by the editable asset weight. The original ability-specific cards are Epic. The expansion uses its authored rarities for conditional character mechanics. Offers draw up to three distinct eligible cards without replacement using the separate draft RNG. No forced build or hidden pity selection.

| Card | Effect per stack / mechanic | Cap | Rarity | Asset weight | Additional eligibility |
| --- | --- | ---: | --- | ---: | --- |
| Aegis Reservoir | Shield Bombs grant +30% shield. Maximum shield +30%. | 3 | Common | 1 | Shield equipped |
| Arcane Efficiency | Active ability costs 15% less energy. | 2 | Rare | 1 | cost > 1 |
| Bombsmith | Row and Column Bomb chains deal +25% gem damage. | 1 | Common | 1.5 | Directional bombs |
| Boss Hunter | Deal +20% damage to Minibosses and Bosses. | 1 | Uncommon | 1 | wave 5+ |
| Cascade Catalyst | Each cascade depth adds +10% gem damage. | 1 | Common | 1.5 | Any character |
| Chain Reaction | Special chains gain +10% damage per extra detonation, up to +30%. | 1 | Rare | 1 | Any character |
| Chromatic Conductor | Color Crystal clears grant +1 extra ability energy per gem. | 1 | Uncommon | 1.5 | cost > 1 |
| Corrosive Formula | Poison ticks deal +30% damage. | 3 | Common | 1 | Poison equipped |
| Efficient Casting | -10% active ability energy cost | 2 | Common | 1 | cost > 1 |
| Emergency Plating | The first shield break each wave restores 10 shield. | 1 | Rare | 1 | Shield equipped |
| Executioner | Deal +25% damage to enemies below 30% HP. | 1 | Uncommon | 1 | Any character |
| Final Word | Royal Decree deals +25% damage per gem. | 3 | Epic | 1 | skeleton; royal_decree |
| Gem Grinder | +15% gem damage | 3 | Common | 1 | Any character |
| Glass Cannon | +30% gem and ability damage. -15% maximum HP. | 1 | Rare | 1.5 | Any character |
| Horrible Encore | +1 Cracked Gems target | 2 | Epic | 1 | bardley; cracked_gems |
| Longer Reign | Unified runs: Royal Decree lasts +1 move per stack. Legacy saves: +2 seconds. | 3 | Epic | 1 | skeleton; royal_decree |
| Mana Spark | +20% ability energy gained | 3 | Common | 1 | cost > 1 |
| Opening Volley | Deal +25% damage to enemies above 80% HP. | 1 | Uncommon | 1 | Any character |
| Prepared Casting | Begin each wave with +15 ability energy. | 1 | Uncommon | 1.5 | cost > 1 |
| Reinforced Flask | Healing Bombs restore +30% HP. | 3 | Common | 1 | Healing equipped |
| Resonant Cracks | Every third Cracked Gem detonation refunds 5 energy. | 1 | Epic | 1 | bardley; cracked_gems; cost > 1 |
| Siegebreaker | +1 durability damage to barricades | 1 | Common | 1 | wave 5+ |
| Slow Venom | Poison lasts +40% longer, but ticks deal -15% damage. | 1 | Uncommon | 1 | Poison equipped |
| Sour Note | Cracked Gem explosions deal +30% fixed damage. | 3 | Epic | 1 | bardley; cracked_gems |
| Strong Remedy | +20% healing | 3 | Common | 1 | Any character |
| Thicker Hide | +20 maximum HP and current HP | 3 | Common | 1 | Any character |
| Toxic Momentum | While any enemy is poisoned, gain +20% ability energy. | 1 | Uncommon | 1 | Poison equipped; cost > 1 |

Build routes: Gem Grinder / Cascade Catalyst / Chain Reaction reward board setup; Bombsmith supports directional chains; poison cards add sustained damage and energy; Aegis / Emergency Plating add shield capacity and recovery; Prepared Casting and efficiency support repeated casts; the two characters have distinct ability cards. Glass Cannon adds 30% damage while removing 15% maximum HP once. Its negative HP change now takes effect immediately; neither positive nor negative cards mutate the definition. Aegis increases Shield Bomb grants and shield cap together, so a grant increase does not disappear at an unchanged cap.

## Permanent level price table

| Upgrade | Gold | Upgrade | Gold |
| --- | ---: | --- | ---: |
| 1 → 2 | 25 | 11 → 12 | 675 |
| 2 → 3 | 45 | 12 → 13 | 795 |
| 3 → 4 | 75 | 13 → 14 | 925 |
| 4 → 5 | 115 | 14 → 15 | 1065 |
| 5 → 6 | 165 | 15 → 16 | 1215 |
| 6 → 7 | 225 | 16 → 17 | 1375 |
| 7 → 8 | 295 | 17 → 18 | 1545 |
| 8 → 9 | 375 | 18 → 19 | 1725 |
| 9 → 10 | 465 | 19 → 20 | 1915 |
| 10 → 11 | 565 | 20 (cap) | — |

At level 5, Bardley has 110 HP, a 50 shield cap and a baseline three-gem hit of 40; RattleBones has 140 HP, a 55 shield cap and a baseline three-gem hit of 40. At level 20 those become 230 / 95 / 65 and 290 / 100 / 65. Internal fractional growth accumulates before final combat rounding; some level increases therefore cross a five-point threshold later. The character menu shows clean baseline three-gem hits and clean ability/resource values. These revised values require human balance feedback; historical pacing measurements below do not validate them.

## Enemy ability quantities and counterplay

### 2026-11-10 provisional redesign tuning

Shieldbreaker Charge starts at **10 + 25 base damage**, two separate ordinary
shield-gated packets, after **two response moves**, followed by **three full
recovery moves**. The three values are editable on the Champion definition.
The old Hallbreaker was one 30-base hit: the new 35-total attack trades a modest
increase and two-packet pressure for explicit Stagger counterplay and a longer
recovery. Existing runtime damage scaling still applies; Frostbite is not added
to the charge. These are initial tuning choices, not validated difficulty claims.

Hearth Ember's one-active limit is board-wide, including multiple Hearthkeepers.
Its specified 5×3 maximum is not increased by support count. Existing basic
damage, HP, encounter weights and special readiness cadences remain unchanged.
Human playtesting should assess Champion pressure across defensive builds and
whether the one-hit Ember presents a worthwhile counterplay choice.

Cadences below count accepted completed matching moves, not invalid swaps, cascades, consumables or environmental clears. Every board action queues behind settlement. A rejected placement adds nothing; readiness/retry remains owned by the existing ability runtime. The global structural limit is **10 mined plus barricaded cells**; standards retain their separate existing lifetime and cap. The movable-chain queue stops at **6 total pinned gems**, including existing freezes when choosing capacity. Normal random formations allow at most two board disruptors and one support; the named three-disruptor recipe is explicitly budgeted.

| Enemy / action | Quantity and cadence | Targeting / cap | Warning, counterplay and cleanup |
| --- | --- | --- | --- |
| Miner | One hole every 5 moves | Random legal ordinary unpinned cell; 3 per owner, 4 mines globally; shared structural limit 10 | Pickaxe impact/flash. Candidate removal must preserve a legal move. Kill the Miner to queue restoration of its holes; refills/cascades finish before control returns. |
| Barricade Villager | One wooden, one-hit wall every 4 moves | Controlled random legal cells; 3 per owner | Placement materialization. Adjacent clears, bombs and abilities deal existing obstacle damage. Walls persist after death with ownership removed. |
| Barricade Guard | Two stone, two-hit walls every 4 moves | Controlled random legal cells; 4 per owner | First hit downgrades stone to wood. Same counterplay and orphan lifetime; earlier queued owners count toward the shared limit when each cast executes. |
| Siege Sergeant | Alternates three wooden walls and Hammer Time every 4 moves | Prefers a complete straight run, otherwise random distinct legal cells; 6 walls per owner; specials protected | Hammer marks one adjacent ordinary pair for 2 moves. Remove/convert/pin either identity to cancel the entire strike. Failed warning deals base 10 through the shield-aware path, removes both targets environmentally and settles. One warning per owner. Owned walls grant the established 20% damage reduction. Death cancels warning/passive; walls persist orphaned. |
| Crossbow Guard | Adds one chain every 3 moves, up to 2 owned | Ordinary unpinned gems; each placement must preserve a legal move | Same falling-chain rules as Captain: no manual swap, gravity allowed, matching/special destruction removes chain, adjacency alone does not. Death/disable queues release; emergency reshuffle can release pins. |
| Royal Arbalist | Special; adds up to two chains every 4 moves, up to 2 owned | Ordinary unpinned gems, shared six-chain cap and safe-placement checks | Two authored chain-shot contacts; retains double-shot basics. Chains use the same breaking, falling and owner-cleanup rules as Crossbow Guard. Counted as a disruptor in encounter composition; HP/damage/threat cost retained. |
| Knight Captain | Alternates top-up to 3 chains and Advance the Ranks every 4 moves | Shared chain queue; all other living allies, including leaders | Advances normal/special readiness by one move, floor one, no immediate action. Active channels/warnings/ice are unchanged. Captain does not accelerate himself. |
| Shield Knight | Every 6 moves: +10 shield to each living ally, +12 to self | Enemy shield cap 30; caster never receives its ally grant | Grants add up to the cap, with no timed expiration or refresh. Shields live on the recipient and remain if the Knight dies. Shield VFX; focus support or break shields with damage. Existing 25% hit mitigation and whole-hit shield gating remain centralized. |
| Town Marshal | Alternates one summon and a rally opportunity every 4 moves | Farmer/Pan/Basket pool; only free slots within 3 total; roster-based local eligibility | Summon becomes protector for 2 moves; killing it ends interception and resets a held-ready special. Rally is +40% attack speed for 5 seconds, non-stacking. Summons survive Marshal death; no summon income. |
| Royal Standard Bearer | One standard every 5 moves, at most one owned | Legal ordinary top-row cell; one non-gem occupant | Existing standard falls with actual gravity openings and leaves at the bottom. Clear below it to end its shared non-stacking +20% Crown attack-speed aura. It cannot be directly matched/bombed away; death orphans the standard rather than erasing it. |
| Court Mage | One True Ice encasement every 5 moves; 3 per owner | Legal ordinary unpinned cell, preserving a move | Fixed Frost/Heavy/Bifrost; 3 ignored moves per stage. One adjacent clear removes Frost. Heavy Ice and Bifrost crack once and break on a second adjacent clear. Ordinary direct intact Bifrost break retaliates 10 plus Frostbite; specials/cascades/abilities safe. Owner death releases its ice. No Dungeon ambient spawning. |
| Minister | Alternates Restoration and Benediction every 4 moves | Three distinct runes, 3-move warning; blessings on at most 2 other allies | Destroy/convert rune identities to cancel individual heals. Each survivor removes its gem environmentally and heals 3.3% of a newly chosen triage target's max HP. Need × rank weights select targets (1 / 1.15 / 1.35 / 1.6); meaningful wounded allies halve self-priority. Blessing multiplies the next accepted whole normal sequence by 1.4. Death cancels marks and unspent blessings. |
| King | Judgment → Assault → Bombardment every 4 moves; 3 when enraged | Judgment: three distinct gems for 3 moves; Bombardment: one row plus one column for 2 moves; command snapshots explicitly eligible Royals | Judgment deals base 12 on the first two contacts; only three survivors enable a provisional base-18 finisher. Consume physical marks in saved order, use authored impacts and settle once after the sequence. Bombardment lanes cannot be cancelled but preserve specials/structures and deal base 6 once. Commands use complete normal sequences at ×1.1 with 0.6s wind-up and 0.12s spacing. Surviving 50%/25% crossings each fill free slots once, never with a Minister; first crossing adds ×1.2 normal damage and ×1.25 attack speed. Death cancels outstanding actions; independent reinforcements remain. |

Teaching order: Miner and local walls precede multiple-owner recipes; Crossbow chains precede Captain chains/commands; two-hit Knights precede Royal two-hit commands; separate banner and ice recipes precede the combined court. Sergeant teaches identity-following warnings before Minister/King marks. Older low-threat opponents remain possible breathing room through declining spawn weights. Pressure derives from role combinations, not player-level compensation.

## Healing, ability and economy reasoning

Routine affinity healing accumulates from a coefficient of **1 HP per genuinely destroyed affinity gem**, then rounds the complete healing event to nearest five (positive minimum five), retaining the existing +15% per cascade-depth multiplier and global healing-card channel. The initial trial at 3 HP allowed a casual policy to repair most low-rank damage; reducing the number preserves color-based defensive agency while making healing builds and optional potions useful.

Bardley's five-target, 3×3 cracked-chain mechanics and energy entitlements are unchanged. Base fixed matching-color damage per cracked center is now **20**, plus level and existing ability/card modifiers. The initial 50-damage trial let normal-cost automated casts defeat the King formation in roughly 17–23 seconds. This change adjusts ability damage, never enemy HP to compensate for the development energy override. RattleBones retains a 100-energy, seven-second Royal Decree with base five bonus damage per gem; ability growth adds one base damage per permanent level.

An early matching opportunity deals roughly 30–33 matching-color damage before cascades/cards: early 30–40 HP enemies usually take one or two productive matches, while mixed weaknesses reward choosing the useful colors. Low-rank attacks now deal 4–6 rather than the initial 2–3, so inefficient color choices have a visible cost. Regular Knight attacks can be less damaging than a Guard's; higher HP, two-hit variants and support combinations supply their distinct pressure. Enemy HP/damage scale only 29% from wave 1 to 30, keeping composition dominant.

First best at wave 4 pays 29 gold versus the first 25-gold level; level 5 costs 260 total gold from level 1. A first King completion on wave 29 pays 517 (271 progress + 48 milestones + 60 King + 58 best + 80 first clear); repeating it pays 379. Wave 30 totals are 533 first / 393 repeat. A full three-potion/three-Bomb kit costs 126, so supplies are an optional spending tradeoff. Level 20 costs 13,585 gold cumulatively and is unnecessary for the supported opening arc; baseline level-5 clears without items are part of validation.

## Persistence and failure policy

The account stores the wallet, per-character levels, shared unlocks, supply inventory and equipment, best progress, first-King flag, one active journal and the last reward. On phones, a device key authenticates the saved account and its backup. This testing release starts a separate `defender-v2` profile on all platforms. Older balances and active runs stay in the previous slot. See the [storage contract](ARCHITECTURE.md#balance-v1-account-and-run-boundary). Transactions flush a temporary snapshot and atomically replace the current file before publishing state. Purchases, leveling, charge deductions and payouts cannot partly update memory when a disk write fails. Recovery can use the backup to restore the previous complete transaction. Unreadable files and unsupported versions are preserved.

Legacy mastery preferences stay untouched and grant no unlocks in the fresh profile. Scene Retry resets temporary cards, board actors and per-run charge snapshots while preserving permanent levels, shared unlocks, inventory and wallet. Audio uses separate persistent music/SFX keys. Automated and Play Mode tests use disposable account files and temporary character/mastery scopes; audio restart validation restores the original keys and values.

## Editable implementation locations

- Economy, shared unlock schedule, shield-bomb growth, consumable values, shared interference caps and card cadence: `Assets/_Game/Resources/Balance/BalanceV1.json`.
- Immutable player growth: `Resources/Players/Player_Bardley.asset` and `Player_Skeleton.asset`; ability data under `Data/Player Abilities`.
- Individual enemy stats, cadence, roles and escorts: `Data/Enemies/Enemy_*.asset`; wave bands, opportunity windows, threat curve and recipes: `Data/Balance/WaveSpawnProfile_Standard.asset`; scaling: `DifficultyProfile_Standard.asset`.
- Card effects, rarity, weights, caps and eligibility: `Resources/RunUpgrades/*.asset`, with existing typed mechanic implementations in `RunUpgradeResolver`/`RunUpgradeGameplayHooks`.
- Typography family: `Resources/UI/Typography.asset` (Thaleah TTF and its TextMesh Pro bitmap atlas). Art: `ArtSource/Consumables/*.ase`, redraw scripts, source crop and `Tools/Build-ConsumableArt.ps1`; imported runtime sprites in `Resources/UI/Consumables`.
- Repeatable checks: `Tools/Test-Balance.ps1`, `Tools/Validate-Unity.ps1`, and Unity's **Dungeon Matcher → Validation → Balance v1 Integration / Pacing** menu actions. The detailed final evidence is in [Validation/BALANCE_V1_VALIDATION.md](Validation/BALANCE_V1_VALIDATION.md).
## Ironvein provisional local encounter budget (2026-10-08)

The fourth zone retains the existing global HP/depth curve and clean combat
rounding. Its separate `IronveinEncounterBudget` WaveSpawnProfile limits local
composition threat: 3 at entrance, 4 at local 4, 5 at 6, 7 at 8–12, 8 at 20,
10 at 28+. Authored formations have at most three actors, two board disruptors,
one support and one leader. Named leaders appear once per connected zone visit;
the turret only appears through Machinist. Teaching and relief rules are in
[Ironvein implementation](IronveinExcavation/IMPLEMENTATION.md).
All mine numbers and visit length remain provisional. Automated seed coverage
is not evidence of human pacing; see the separate validation record.
