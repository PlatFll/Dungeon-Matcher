using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Read-only presentation records. Runtime owners retain all effect rules.</summary>
public readonly struct CombatStatusDisplay
{
    public readonly string Icon, Name, Counter, Description;
    public CombatStatusDisplay(string icon, string name, string counter, string description)
    { Icon=icon; Name=name; Counter=counter; Description=description; }
    public static string Duration(float value, bool moves) => Mathf.CeilToInt(value) + (moves ? "" : "s");

    public static void Player(PlayerActor player, IReadOnlyDictionary<PlayerStatusKind, PlayerStatusDefinition> definitions, List<CombatStatusDisplay> output)
    {
        output.Clear();
        if (player == null) return;
        foreach (var kind in player.Statuses.Effects.Select(e=>e.kind).Distinct().OrderBy(k=>k))
        {
            if (definitions.TryGetValue(kind, out var data))
                output.Add(PlayerEffect(data, player.Statuses.Remaining(kind)));
        }
        var wolf=player.GetComponent<GrandmaBiteRuntime>();
        if (wolf != null && wolf.Appetite > 0)
            output.Add(new CombatStatusDisplay("Appetite","Appetite",wolf.Appetite.ToString(),
                "Three executions empower your next bite."));
        var portal=player.GetComponent<TentaclePortalsRuntime>();
        if (portal != null && portal.Hunger > 0)
            output.Add(new CombatStatusDisplay("RiftHunger","Rift Hunger",portal.Hunger.ToString(),
                "At three, tentacles strike every foe. Crossings and chains caused by your portals feed Hunger."));
        var decree=player.GetComponent<RoyalDecreeRuntime>();
        if (decree?.IsActive == true) output.Add(new CombatStatusDisplay("RoyalDecree","Royal Decree",
            Duration(decree.RemainingDuration,CombatMoveClock.MoveEffects),"Matching any gem color damages the marked enemy and builds Stagger."));
    }

    public static CombatStatusDisplay PlayerEffect(PlayerStatusDefinition data, int remaining) =>
        new CombatStatusDisplay(data.kind.ToString(), data.displayName, remaining.ToString(), data.description);

    public static void Enemy(EnemyActor actor, List<CombatStatusDisplay> output)
    {
        output.Clear();
        if (actor == null || actor.IsDefeated) return;
        var heal=actor.GetComponent<EnemyChannelRuntime>();
        if(heal?.IsChanneling==true && actor.Definition.bubbleCounterHeal)
            output.Add(new CombatStatusDisplay("Benediction","Pending heal",heal.PendingHeal.ToString(),
                  heal.BubblesReduceHeal ? "The singer is preparing to heal an ally. Each bubble you collect reduces the heal by 10 HP." :
                  "The singer is preparing to heal an ally. Stagger the singer to interrupt the heal."));
        var charge=actor.GetComponent<ShieldbreakerChargeRuntime>();
        if(charge?.RecoveryMoves>0)output.Add(new CombatStatusDisplay("MarshalRetreat","Recovering",charge.RecoveryMoves.ToString(),
            "The Champion is catching his breath after charging. He cannot attack during recovery."));
        var tether = actor.GetComponent<PuppetTether>();
        if (tether != null && tether.Moves > 0)
            output.Add(new CombatStatusDisplay("PuppetTether", "PULL THE STRINGS", tether.Moves.ToString(),
                "Enemy actions are redirected in your favor. A new cast yanks again and adds two moves, up to six."));
        if (actor.GuildTauntMoves > 0)
            output.Add(new CombatStatusDisplay("RoyalStandard", "TAUNT", actor.GuildTauntMoves.ToString(),
                "Only this warrior can receive new attacks. Defeat or stagger it to expose its allies."));
        var ember=actor.GetComponent<HearthEmberRuntime>();
        if(ember?.HasEmber==true)output.Add(new CombatStatusDisplay("Burn","Hearth Ember",ember.RemainingMoves.ToString(),
            "One-hit Ember heals its fixed ally 5 HP per future move. Destroy it to thaw nearby ice."));
        if (actor.IsWarded) output.Add(new CombatStatusDisplay("Warded","Warded","·","25% less damage while a living Warden Root remains."));
        if (actor.FortifiedStacks>0) output.Add(new CombatStatusDisplay("Fortified","Fortified",actor.FortifiedStacks.ToString(),"Each pearl halves one eligible direct hit. Poison leaves the pearl intact."));
        if (actor.GetComponent<EnemyOrePower>()?.IsPowered==true) output.Add(new CombatStatusDisplay("OrePowered","Ore-Powered","·","The next basic attack hits harder, including every hit in a combo."));
        var poison=actor.GetComponent<EnemyPoisonStatus>();
        if (poison?.IsPoisoned==true) output.Add(new CombatStatusDisplay("Poison","Poison",Duration(poison.RemainingDuration,CombatMoveClock.MoveEffects),"Poison deals damage over time until it wears off."));
        var stagger=actor.GetComponent<EnemyStagger>();
        if (stagger?.IsStaggered==true) output.Add(new CombatStatusDisplay("Stagger","Stagger",Duration(stagger.RemainingStaggerTime,CombatMoveClock.MoveEffects),"This enemy can't act. When the effect ends, it briefly resists stagger."));
        else if (stagger?.RemainingImmunityTime>0) output.Add(new CombatStatusDisplay("StaggerImmunity","Stagger immunity",Duration(stagger.RemainingImmunityTime,CombatMoveClock.MoveEffects),"You can still hurt this enemy, but you can't fill its stagger meter yet."));
        if (actor.GetComponent<ForestCombatAbility>()?.IsEnraged==true || actor.GetComponent<KingEnemyAbility>()?.IsEnraged==true)
            output.Add(new CombatStatusDisplay("Rage","Enrage","·","Stronger, faster basics for the rest of this enemy's life."));
        var ownMarshal=actor.GetComponent<TownMarshalEnemyAbility>();
        if (ownMarshal?.RetreatRemaining>0) output.Add(new CombatStatusDisplay("MarshalRetreat","Retreat",ownMarshal.RetreatRemaining.ToString(),"The designated protector intercepts direct hits. Ends if that protector falls."));
        var run=RunSession.Current;
        if(run==null) return;
        int rhythm=0,rally=0,conch=0;bool blessed=false;
        foreach(var source in run.Waves.ActiveEnemies)
        {
            if(source==null || source.IsDefeated) continue;
            var drummer=source.GetComponent<ForestCombatAbility>();
            if(drummer?.Rallies(actor)==true) rhythm=Mathf.Max(rhythm,drummer.RhythmRemaining);
            var marshal=source.GetComponent<TownMarshalEnemyAbility>();
            if(marshal?.Rallies(actor)==true) rally=Mathf.Max(rally,marshal.RallyRemaining);
            var aquatic=source.GetComponent<AquaticEnemyAbility>();
            if(aquatic?.Rallies(actor)==true) conch=Mathf.Max(conch,aquatic.RallyRemaining);
            blessed|=source.GetComponent<RoyalArchbishopEnemyAbility>()?.Blesses(actor)==true;
        }
        if(rhythm>0) output.Add(new CombatStatusDisplay("WarRhythm","War Rhythm",Duration(rhythm,CombatMoveClock.MoveEffects),"The drumbeat makes this enemy attack more often."));
        if(rally>0) output.Add(new CombatStatusDisplay("MarshalRally","Marshal rally",Duration(rally,CombatMoveClock.MoveEffects),"The Marshal’s call makes this ally attack more often."));
        if(conch>0) output.Add(new CombatStatusDisplay("RallyingConch","Rallying Conch",Duration(conch,CombatMoveClock.Unified),"The conch makes this enemy’s basic attacks hit harder."));
        if(blessed) output.Add(new CombatStatusDisplay("Benediction","Benediction","·","The next basic attack hits harder, including every hit in a combo."));
        if(run.Board.GetComponent<RoyalBannerAuraRuntime>()?.Affects(actor)==true)
            output.Add(new CombatStatusDisplay("RoyalStandard","Royal standard","·","Faster Crown basics while any supporting banner survives."));
    }
}
