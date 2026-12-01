# Run card expansion study

All 64 designs were selected for the live catalog. The following study records the pre-implementation options and baseline.

**Original recommendation.** Start with the 16 cards marked *First pass* in the [illustrated catalog](Review.html). Keep the remaining 48 as a reserve for gaps that show up in play. A single visit offers only three picks. An interesting new card can make an existing build harder to assemble simply by entering the pool.

[View all 64 portraits together](PortraitSheet.png) · [Browse the native PNGs](Portraits/)

## Where the current catalog has room

The production catalog at `17f9452c` contains 29 cards. Seven are character-exclusive: two for Sir Rattlebones, three for Bardley and two existing legacy entries. Dungeon Attender and Kobold Gunner currently have no exclusive cards. The 64 proposals include eight each for the four current selection-screen characters, 16 for bombs and 16 for matching, survival and environmental counterplay. Each proposal is a single-copy run upgrade. Values and rarities are starting hypotheses.

Many current cards improve a quantity: damage, shield capacity, healing, energy, poison duration or special-chain damage. Several new proposals instead reward a choice visible on the board. **Split Decision** rewards finding two groups in one swap. **Far Fuse** makes the column in which you keep a Row Bomb matter. **Silver Thaw** gives a player facing Bifrost a reason to consider an adjacent match even when a direct one is available.

| Evidence | Applied design decision |
| --- | --- |
| Wizards’ design discussion explains how cards with individually understandable effects can gain depth through combinations. [Living in Synergy](https://magic.wizards.com/en/news/making-magic/living-synergy-2013-02-25) | Most proposals spend ordinary game events. Mason’s Apron pays for a blocker you can already break. It works on its first pick and becomes more attractive alongside a blocker-damage card. |
| Subset describes enemy telegraphs as the basis for planning a counter on a turn. [Into the Breach](https://subsetgames.com/itb.html) | Quiet Bell rewards a confirmed interruption. Fault Reader rewards clearing a warned floor cell. Both leave the warning visible and the deadline intact. |
| The Gems of War rules distinguish exceptional match-size payouts. Its design can reserve a benefit for some sizes even when all are legal matches. [Mana and Gem Mastery](https://support.505games.com/hc/en/gems-of-war/articles/mana-gem-mastery-and-mana-surge-186) | Give exactly-three and exactly-four matches different build roles. Gentle Landing pays for a quiet three; Gemwright’s Loupe rewards a four; Spare Socket rewards actual creation on a five. This preserves a reason to choose among available swaps. |
| The same game gives special gems different activation routes, including player matching and destruction by effects. [Heroic Gems](https://support.505games.com/hc/en/gems-of-war/articles/heroic-gems-153) | Twin Fuses pays once for a deliberate bomb swap. Crossfire Seal instead watches a chain. Merely seeing two bombs disappear should never award the swap bonus. |
| Mega Crit’s GDC presentation pairs iterative changes with measurements of card choices and outcomes. [Metrics Driven Design and Balance](https://media.gdcvault.com/gdc2019/presentations/Giovannetti_Anthony_SlayTheSpire.pdf) | Log offers, picks, opportunities and successful triggers separately. Compare like-for-like runs before interpreting high win rates. A late rare card is disproportionately seen by builds that already survived. |

## How far the pool can stretch

This is an exact first-offer calculation for one illustrative account. Sir Rattlebones starts in Dungeon at wave parameter 1, owns no cards, has an energy budget, and can make all six bomb types through unlocked lines and equipped five-match rewards. No conditional zone hazard has appeared. Every proposed card has base weight 1. The existing introductory draft draws one card in each of Board, Ability and Survival. Rarity multipliers are 1, 0.65, 0.35 and 0.20.

| Pool | Eligible cards | Total Board weight | Chance the first offer contains Gem Grinder |
| --- | ---: | ---: | ---: |
| Current game | 22 | 7.825 | 12.8% |
| Current + shortlisted proposals | 32 | 10.475 | 9.5% |
| Current + all proposals | 58 | 15.625 | 6.4% |

Gem Grinder’s weight is 1. Its exposure in this draft is therefore 1 divided by total eligible Board weight. The shortlist adds ten eligible options for this particular account. Six shortlisted entries are gated out. Later drafts draw without replacement across the eligible pool and need a separate calculation. A fresh account with fewer mastery unlocks will see a different mix. [Reproduce the calculation](draft_exposure.py) · [Production draft generator](../../Assets/_Game/Scripts/RunUpgrades/UpgradeDraftGenerator.cs) · [Current mastery eligibility](../../Assets/_Game/Scripts/Mastery/GemMasterySettings.cs)

## Builds worth trying first

| Build | Picks and player decision | What to watch |
| --- | --- | --- |
| Patient defender | Gentle Landing + Cross-Stitch. Choose a quiet three, then rotate the orientation of the next straight match. | Does taking a defensive swap buy enough time to survive? Check for players prolonging a harmless encounter to farm healing. |
| Line engineer | Far Fuse + Crossfire Seal, with existing Bombsmith. Carry a horizontal bomb toward the edge or spend it early to trigger a vertical one. | Compare natural opportunities on boards with legal line specials. An edge bonus should never make a central detonation feel wasted. |
| Crown succession | Wax Warrant + Heir Apparent. Put Royal Decree on a likely kill when a second enemy is present, or use it for immediate Stagger pressure on a leader. | Check boss immunity, damage redirection, saved mark duration and successor progress. Solo leaders must not produce a phantom successor. |
| Percussion | Downbeat + Tuning Fork. Cast Bardley near blockers while matching the cast’s likely center colors to enemy weaknesses. | Bardley selects the centers. Evaluate the board before casting and sample actual center outcomes across seeds. Keep the existing refund ceiling. |
| Breach crew | Brass Hoof + Horn Guard. A breakable barrier rewards the landing; a sturdier barrier pays on the first stumble. | Both cards should present a useful decision about when to cast. Dungeon Attender chooses his own route. Repeated obstacle contacts must never farm shield. |
| Ricochet specialist | Sixth Bell + Trick Shot. A lone target favors the existing repeat-hit passive, while an escorted target gives Trick Shot a chance to pay. | Count actual protected or redirected recipients and score both single-enemy and three-enemy formations. The player chooses the timing of a volley, not each individual shot. |

## Offer rules and balance tests

- **Bomb access.** Test the selected character’s simultaneous loadout. Dual-type cards need both types available; Row-or-Column needs either. A journal discovery or shop consumable alone cannot qualify a mastery card. The current single `requiredSpecial` field covers a single requirement. A dual requirement needs an explicit eligibility predicate.
- **Character access.** Check both player identity and matching active ability. Ability-dependent proposals also need exclusion from Board Only even when their payout is defensive. Run-only progress belongs in the saved upgrade state. A resume never replays a payout.
- **Zone access.** Offer the four situational proposals after the relevant hazard appears. A zone-specific pick can go dormant on travel; retain ownership and reactivate on a later eligible visit. Show that limitation on the offer. First-pass Silver Thaw should be tested on at least one natural return visit.
- **Event ownership.** Read settled board outcomes and confirmed combat receipts. Count distinct physical objects and actual damage recipients. A natural expiry, photo restore, dead caster or emergency shuffle cannot masquerade as a player interrupt. Observe mixed match/bomb actions, death during a chain, two protected targets and multiple collisions with the same blocker.
- **Bounded payouts.** Percentage bonuses affect only the named hit or group. Apply once against the same base as the existing resolver. Shield and HP gains respect caps; a full bar cannot manufacture an actual-heal receipt. A banked effect stores one charge, is consumed once, and card-generated effects never arm themselves. Unless a card names another lifetime, banked rewards last through the next encounter or travel within that run. Clear them at run end.
- **Character economy.** Bardley’s whole cast shares its current refund ceiling. Minotaur and Gunner earn deferred energy only from the specified later manual match. Test each at the energy cap, on an empty target list, on an interrupted restore and against an enemy that redirects damage.
- **First-pass measurements.** For each offer record legal loadout, current character, level, visit, rarity and eligible pool. For each pick count qualifying opportunities, paid triggers, useful HP/shield after caps, added damage and turns until first useful payout. Track accepted swaps and pre-cast board state for route- and ricochet-dependent designs. Split novice and skilled policies and compare dungeon-first seeds in pairs. A card that pays too rarely needs its gate or trigger revisited before increasing its numbers.
- **Player review.** Show the actual picker at phone size. Ask a player to describe one eligible move and one ineligible move before picking. After the next trigger ask what changed and why. Prioritize far-edge line damage, the difference between a cracked center and collateral, and intact versus discharged Bifrost. The draft calculation cannot establish enjoyment, balance or readability in play.
