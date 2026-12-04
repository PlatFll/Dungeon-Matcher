using System.Text;
using UnityEngine;

/// <summary>Inspection copy only; the actor, board and combat systems remain authoritative.</summary>
public static class CombatGuide
{
    public static string Basics => CombatMoveClock.Unified ? CurrentUnifiedBasics + (RunSession.Current?.Zone?.Definition?.maturesStone==true ? "\n\n"+MineBasics : "") : RunSession.Current?.Zone?.Definition?.maturesStone==true ? MineBasics + "\n\n" + LegacyBasics : CombatMoveClock.MoveBasics ? LegacyBasics.Replace("Enemy attacks count seconds. Special counters and warning deadlines count completed valid moves.", "LEGACY FOREST TEST: attacks, channels, poison and supplies count accepted moves. Thinking is safe. Emerald damage gains 15%; affinity and weakness remain separate.") : CombatMoveClock.MoveEffects ? LegacyBasics.Replace("Enemy attacks count seconds. Special counters and warning deadlines count completed valid moves.", "FOREST: basic attacks count seconds. Special abilities and channels count accepted moves. Basics pause during board resolution and owned ability holds. Buffs, stagger, poison and supply cooldowns retain their move durations. Emerald damage gains 15%; affinity and weakness remain separate.") : LegacyBasics;
    private static string CurrentUnifiedBasics => CombatMoveClock.RevisedEnemyPressure
        ? UnifiedBasics.Replace("Stagger blocks two full future moves, then grants two moves of immunity.",
            "Stagger needs 60/70/80/90% of max HP by rank (Normal/Special/Miniboss/Boss). It blocks one full future move, then grants five moves of immunity.\n\nSwap any two specials to activate them without a color match. Bombs activate from their swapped cells; crystal combinations keep their combined effects.")
        : UnifiedBasics;
    private static string UnifiedBasics => LegacyBasics.Replace("Enemy attacks count seconds. Special counters and warning deadlines count completed valid moves.", "Attacks, abilities and timed effects count accepted player moves. Thinking is safe; cascades belong to their opening move. Free abilities and supplies do not spend a move. Supply cooldowns are two moves.\n\nSword: basic countdown. Slot sigil: special countdown. Amber underline: channel/impact moves. Status corner: moves, stacks, or a neutral mark for a condition.\n\nAll due specials resolve before basic attacks: Boss, Miniboss, Special, then Normal, with left-to-right ties. An enemy may use its special and basic on the same turn. Channeling and Stagger block attacks.\n\nWeakness hits build Stagger. A move with no qualifying hit reduces that enemy's partial meter; idle time does not. Stagger blocks two full future moves, then grants two moves of immunity.");
    private const string MineBasics = "IRONVEIN EXCAVATION\n\nAmber damage gains 15%; weakness and player affinity remain separate.\n\nSTONE: Brittle takes 1 hit, Hardened 2, Obsidian 3. Three ignored accepted moves advance a material. A hit delays its hardening. Damage does not turn Obsidian into a weaker material. Adjacent matches and specials can damage stones.\n\nFIXED DRILLS: the six side machines persist between waves. Each targets its aligned row and fires inward from its own side. A deliberate match using either of the two cells nearest an intake adds one charge, once per move. At four charges, the spinning bit clears its row one gem at a time, including Obsidian, then bursts. Its empty socket reloads only afterward. Enemy machinery and defeated Packbeetles can help charge it. Machine clears do not grant player damage, energy or special detonations.\n\nSMALL DRILL: the Bore Engineer's projectile stops at its first stone after exactly one durability hit, even if that stone breaks. A clear lane lets it hit you.\n\nORE-POWERED strengthens an enemy's next whole basic attack once; repeated ore refreshes it. RATTLED halves new Stagger buildup for two accepted moves. Breaking stones or firing drills does not cleanse it.\n\nStones and charges persist through waves and perks. Leaving the zone clears them. Defeat the entire Grand Delver formation to travel onward in the same endless run.";
    private const string LegacyBasics = "COMBAT BASICS\n\nMatch an enemy's weakness to damage and stagger it. A shield absorbs a whole hit, including the hit that breaks it. Later hits reach HP. Combat amounts use steps of five. Defeating the King continues the run; survive as long as you can. Affinity matches heal you. Make four or more to prepare specials.\n\nEnemy attacks count seconds. Special counters and warning deadlines count completed valid moves. Cascades, invalid swaps and inspection do not add moves.\n\nTap an enemy portrait to pause and inspect its current threat, marked cells and counter.\n\nAfter wave 2, choose a Board, Ability or Survival direction. One free Refine per run offers new cards in a chosen theme.\n\nBomb: preview the highlighted area, then confirm. Chains and ice break when their gem clears. Barricades take one hit per blast, including adjacent hits; banners fall when gems beneath them clear. Specials can extend the blast. Empty mined cells are not restored by a Bomb. Cancelling spends nothing.\n\nSuspend to Menu keeps this attempt. End Run pays completed waves once and starts over.\n\nFONT CREDIT\nThaleah by Rick Hoppmann (Tiny Worlds). CC BY 4.0.\ntinyworlds.itch.io/free-pixel-font-thaleah\ncreativecommons.org/licenses/by/4.0/";
    public static string Enemy(EnemyActor actor)
    {
        if (actor == null || actor.Definition == null) return "This slot is empty.";
        var attack = actor.GetComponent<EnemyAutoAttack>();
        string basic = $"{actor.Definition.DisplayName}\nHP {actor.CurrentHealth}/{actor.MaxHealth}   Shield {actor.CurrentShield}\n" +
            $"Weakness: {actor.AssignedGemType}\nNormal hit: {actor.Damage}" + (actor.FollowUpDamage > 0 ? $" + {actor.FollowUpDamage}" : "") +
            (CombatMoveClock.MoveBasics ? $"   Every {(CombatMoveClock.Unified ? attack.EffectiveMoveInterval : actor.Definition.AttackMoves)} moves\n" : $"   Every {actor.AttackInterval:0.#} seconds\n") +
            (attack != null ? $"Next attack: {attack.RemainingAttackTime:0.#} {(CombatMoveClock.MoveBasics ? "moves" : "seconds")}\n" : "");
        if(actor.IsWarded) basic+="WARDED: 25% reduced incoming damage while a Warden Root lives.\n";
        if(actor.FortifiedStacks>0)basic+=$"FORTIFIED x{actor.FortifiedStacks}: each pearl halves one direct player hit, then breaks. Periodic damage does not spend pearls.\n";
        if (actor.HasSpecialAbility)
        {
            var names=EnemyAbilityNames.All(actor.Definition.SpecialAbilityKind);
            if(!names.Contains("|")) names=EnemyAbilityNames.Primary(actor.Definition);
            basic += names.Replace("|", " / ") + "\n";
            basic += $"Special: {Mathf.Max(0,actor.SpecialTurnRequirement-actor.CurrentSpecialTurnCount)} valid moves to ready\n";
        }
        if (actor.Definition.SpecialAbilityKind == EnemySpecialAbilityKind.ApplyPlayerStatus && actor.Definition.appliedPlayerStatus != null)
            basic += actor.Definition.appliedPlayerStatus.displayName + ": " + actor.Definition.appliedPlayerStatus.description + "\n";
        if (actor.GetComponent<EnemyOrePower>()?.IsPowered == true) basic += "ORE-POWERED: next whole basic sequence is strengthened once. Repeated ore refreshes; it does not stack.\n";
        var heal=actor.GetComponent<EnemyChannelRuntime>();
        if(heal?.IsChanneling==true && actor.Definition.bubbleCounterHeal)
            basic+=$"PENDING HEAL: {heal.PendingHeal} HP in {heal.ResponseMoves} moves. "+
                (heal.BubblesReduceHeal ? "Collect a bubble to subtract 10 HP.\n" : "Dry channel: bubbles do not reduce it.\n");
        return basic + "\n" + (actor.Definition.UseDescriptionForInspection || actor.Definition.canFightFlooded || actor.GetComponent<MineEnemyAbility>() != null || actor.GetComponent<EnemyOrePower>() != null
                ? actor.Definition.Description : Counter(actor.Definition.SpecialAbilityKind)) +
            (RunSession.Current?.Board != null ? "\n\n"+RunSession.Current.Board.DescribeOwnedBoardThreats(actor) : "") +
            (CombatMoveClock.Active ? "\n\nOnly accepted manual actions advance special deadlines. Interrupt channels by staggering or defeating their caster. Free skills can solve threats without spending a move." : "\n\nSeconds run during combat. Only completed valid swaps/taps advance move counters; cascades and invalid swaps do not.");
    }

    public static string Counter(EnemySpecialAbilityKind kind)
    {
        switch (kind)
        {
            case EnemySpecialAbilityKind.GuardingRoots: return "Immediately plants a 2-hit wooden shield Root and four spreading vines. While any Warden Root lives, all living enemies gain Warded: 25% less incoming damage, without stacking. First clear a vine beside the Root; later adjacent clears through an open side damage it. The Root is a structural source, not shield HP.";
            case EnemySpecialAbilityKind.GroveRenewal: return "Plants two linked 2-hit wooden Heartroots with spreading vines. Clear side vines, then hit through open sides. Destroy both Heartroots to stagger her. Renew the Grove: 2 moves, heals herself and all surviving allies for 20 plus 20 per living Heartroot. Verdant Surge advances existing vines without changing normal growth timing. Thorn Harvest: 3 moves, hits for 20 plus 5 per vine-covered gem, then consumes all vines. Heartroots survive. Basics pause during channels; normal cadence resumes afterward.";
            case EnemySpecialAbilityKind.ChannelHeal: return "Heals a fixed wounded ally by 20 after two future moves. Stagger or defeat the Mender to interrupt; losing its target fizzles harmlessly. Basics pause during the channel. Normal cadence resumes afterward, with no extra recovery moves.";
            case EnemySpecialAbilityKind.SpreadingVines: return "Immediately plants a 1-hit Root and four nonspreading vines. First clear a vine beside the Root; a later adjacent clear through that open side destroys it. Clear a covered gem or one directly beside it to strip the vines. Vines still allow swaps and falls. Roots and their vines leave with their owner.";
            case EnemySpecialAbilityKind.AncientBough: return "Bark Armor grants ordinary shield; breaking it staggers the Treant. Falling Bough marks a compact group of physical gems for two moves. Clear any marked gem to cancel the entire attack without Stagger. Otherwise it hits heavily and consumes the marked gems before the board settles.";
            case EnemySpecialAbilityKind.Miner: return "Mines remove board cells. Defeat their Miner to restore the holes he owns. Specials are protected from mining.";
            case EnemySpecialAbilityKind.CrossbowGuardBolt: return "Chains stop manual swaps, but fall with gravity. Clear the chained gem with a match, special or ability. Adjacent clears do not break chains; defeating the owner releases them.";
            case EnemySpecialAbilityKind.Barricade: return "Barricades occupy cells and block gravity. Damage them with adjacent matches or special blasts. They remain when their owner falls.";
            case EnemySpecialAbilityKind.ShieldingAllies: return "Grants separate shields to allies and itself. Target the support to stop repeated shielding. The hit that breaks a shield stops there; later hits reach HP.";
            case EnemySpecialAbilityKind.TownMarshal: return "Summons a protector and retreats behind it. The protector intercepts direct hits; defeating it opens the Marshal. Rally speeds living locals for " + (CombatMoveClock.MoveEffects ? "3 future moves." : "5 seconds.") + " Summoned locals survive him.";
            case EnemySpecialAbilityKind.SiegeSergeant: return "Alternates blockades and a hammer warning with at least two moves to respond. Clear either marked gem to cancel the hammer. Marks follow gems. Break his last owned blockade to remove his defence.";
            case EnemySpecialAbilityKind.KnightCaptain: return "Chains up to three gems, then advances every other living ally's normal and special readiness by one move, stopping at one. Never accelerates active warnings or ice. Clear chains or defeat their Captain.";
            case EnemySpecialAbilityKind.RoyalStandardBearer: return "His banner speeds Crown forces. Clear gems beneath it so gravity carries it to the bottom. Defeating the bearer stops new placements; the existing banner and its aura remain until it reaches the bottom.";
            case EnemySpecialAbilityKind.CourtMage: return "Encases one ordinary gem, at most three owned. True Ice stays fixed and progresses Frost to Heavy Ice to Bifrost after three ignored moves per stage. Clear beside Frost to thaw it. Beside Heavy Ice or Bifrost, one clear cracks the shell and a second breaks it. Matching the gem breaks any shell immediately. Intact Bifrost retaliates with Frostbite on a deliberate match. Blue leaking cracks mean it is safe. Specials, abilities and cascades are safe. Defeat the Mage to release its ice safely.";
            case EnemySpecialAbilityKind.AvalancheFrost: return "Glacial Armor alternates with a two-move column warning. Clear any gem in that column with a player action to cancel. Otherwise up to two ordinary gems receive Frost, with no direct hit or ice upgrade.";
            case EnemySpecialAbilityKind.ShieldbreakerCharge: return "Two-move channel, then a small impact followed by a stronger impact. Each obeys ordinary shield gating. Weakness Stagger or death cancels. Long visible recovery follows.";
            case EnemySpecialAbilityKind.HearthEmber: return "One one-hit Ember heals a fixed wounded ally by 5 HP on each of three future moves. Destroy it to stop healing and thaw one layer on up to two adjacent iced gems. Owner death extinguishes it without thawing.";
            case EnemySpecialAbilityKind.RoyalArchbishop: return "Heals wounded allies, marks Restoration runes and blesses a normal attack sequence. Clear individual runes before their move countdown ends to prevent their healing.";
            case EnemySpecialAbilityKind.King: return "Cycles Judgment, coordinated Assault and Bombardment. Clear Judgment marks; clearing ordinary gems cannot cancel a lane bombardment. Defeat or stagger the threat, plan healing/shielding and target remaining escorts. Reinforcements trigger once at half and quarter HP.";
            default: return "Match this enemy's weakness to damage and stagger it. Prioritize the most urgent attack or build a special for the next threat.";
        }
    }

    public static string Ability(PlayerActor player)
    {
        var controller = player != null ? player.GetComponent<PlayerAbilityController>() : null;
        if (controller == null || player.ActiveAbility == null) return "No ability available.";
        var definition = player.ActiveAbility;
        if(RunSession.Current!=null && RunSession.Current.Challenge==RunChallenge.BoardOnly)
            return "Board Only challenge\n\nAbilities and supplies are disabled for this attempt. Use weakness matches, affinity healing and specials to progress.";
        return $"{definition.DisplayName}\nEnergy {controller.CurrentEnergy}/{controller.RequiredEnergy * controller.ChargeCapacity} ({controller.StoredCharges}/{controller.ChargeCapacity} charges)\n\n{(CombatMoveClock.Unified && definition is RoyalDecreeAbilityDefinition royal ? $"Decree lasts {RunUpgradeResolver.ResolveRoyalDecreeMoves(royal.UnifiedDurationMoves)} full future moves, including all their cascades. Longer Reign adds one move per stack. Normal damage, targeting and energy rules still apply." : CombatMoveClock.MoveEffects && definition is RoyalDecreeAbilityDefinition ? "Decree lasts 3 full manual actions, or 4 with Longer Reign. Adds 5 base damage per cleared gem; normal match energy is suppressed for those actions." : definition.Description)}\n\n" +
            (definition.MaximumSelfRefundFraction >= 0 ? $"This cast can return at most {Mathf.FloorToInt(controller.RequiredEnergy*definition.MaximumSelfRefundFraction)} energy, shared by explosions, chains and cards.\n\n" : "") +
            "Matching an enemy weakness gives more energy. Affinity matches heal. Energy is spent only when activation is accepted.";
    }

    public static string Build(RunUpgradeRuntime runtime)
    {
        var text = new StringBuilder("CURRENT BUILD\n\n");
        if (runtime != null && runtime.Catalog != null)
            foreach (var card in runtime.Catalog.Upgrades)
            {
                int stacks = runtime.GetStackCount(card.UpgradeId);
                if (stacks > 0) text.AppendLine($"{card.DisplayTitle} x{stacks}: {card.Description}");
            }
        if (text.Length < 20) text.Append("Your first build choice arrives after wave 2. Board, Ability and Survival offers give three different directions.");
        return text.ToString();
    }
    public static string Continue(RunSession run)
    {
        var text=new StringBuilder($"Continue wave {run.Waves.CurrentWave}\n{run.Player.Definition.DisplayName}: {run.Player.CurrentHealth} HP / {run.Player.CurrentShield} shield\n");
        text.AppendLine($"Supplies: {run.Charges(run.PotionKind)} {SupplyCatalog.Name(run.PotionKind)} / {run.Charges(run.BombKind)} {SupplyCatalog.Name(run.BombKind)}\n");
        foreach(var enemy in run.Waves.ActiveEnemies)
            text.AppendLine($"{enemy.Definition.DisplayName}: next attack in {enemy.GetComponent<EnemyAutoAttack>()?.RemainingAttackTime:0.#} {(CombatMoveClock.MoveBasics ? "moves" : "seconds")}");
        text.AppendLine("\nNo combat time passed while you were away. Resume when ready.\n");
        text.Append(Build(RunUpgradeRuntime.Current));return text.ToString();
    }
}
