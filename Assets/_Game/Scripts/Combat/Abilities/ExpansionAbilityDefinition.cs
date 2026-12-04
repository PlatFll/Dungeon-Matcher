using System;
using UnityEngine;

public enum ExpansionKit { Werewolf, Marionette, MusicBox, Portal }

[CreateAssetMenu(menuName="Dungeon Matcher/Abilities/Expansion")]
public sealed class ExpansionAbilityDefinition : CharacterAbilityDefinition
{
    [SerializeField] private ExpansionKit kit;
    [SerializeField, Min(1)] private int energyCost = 80;
    [SerializeField, Min(1)] private int baseDamage = 20;
    public ExpansionKit Kit => kit;
    public int BaseDamage => baseDamage;
    public override int EnergyCost => energyCost;
    public override bool AllowsMatchEnergyWhileActive => true;
    public override float MaximumSelfRefundFraction => 0.5f;
    public override Type RuntimeType => kit switch {
        ExpansionKit.Werewolf => typeof(GrandmaBiteRuntime),
        ExpansionKit.Marionette => typeof(MarionetteRuntime),
        ExpansionKit.MusicBox => typeof(ClockworkWaltzRuntime),
        _ => typeof(TentaclePortalsRuntime)
    };
}
