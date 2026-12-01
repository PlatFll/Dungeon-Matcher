using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class DungeonAttenderRuntime : SequentialBoardAbilityRuntime
{
    private Vector2Int? position, retry;
    private Vector2Int direction;
    protected override string StepAnimation => "Travel";
    public override bool HidePlayerCharacter => IsActive && (AnimationState=="Ability" || AnimationState=="Travel");
    public override bool Supports(CharacterAbilityDefinition definition) => definition is DungeonAttenderAbilityDefinition;
    protected override PlayerBoardImpactSequence CreateSequence(CharacterAbilityDefinition definition)
    {
        var ability=(DungeonAttenderAbilityDefinition)definition;
        position=null;retry=null;direction=Vector2Int.zero;
        var cards = RunCardEffects.Live;
        var visited = new HashSet<Vector2Int>();
        var breaks = new HashSet<Vector2Int>();
        Vector2Int? lastCell = null;
        var heading = Vector2Int.zero;
        int turns = 0, impacts = 0;
        bool barrier = false, bonusSpent = false, stumbled = false;
        return new PlayerBoardImpactSequence {Count=ability.MovementBudget,LeadSeconds=ability.JumpSeconds,
            StepSeconds=ability.StepSeconds,FirstStepSeconds=ability.LandingSeconds,RecoverySeconds=ability.RecoverySeconds,Select=SelectStep,
            BarrierDestroyed = cell =>
            {
                if (breaks.Add(cell) && breaks.Count == 2 && cards?.Has(RunUpgradeMechanic.Gatecrasher) == true) cards.HitFirst(10);
            },
            BeforeImpact = (step, target) =>
            {
                barrier = target.Barrier;
                visited.Add(target.Cell);
                if (lastCell.HasValue && lastCell.Value != target.Cell)
                {
                    var delta = target.Cell-lastCell.Value;
                    if (heading != Vector2Int.zero && (heading.x * delta.x + heading.y * delta.y) == 0) turns++;
                    heading = delta;
                }
                lastCell = target.Cell;
            },
            ExtraBarrierDamage = (step, cell) =>
            {
                int extra = step == 0 && cards?.Has(RunUpgradeMechanic.BrassHoof) == true ? 1 : 0;
                if (turns > 0 && !bonusSpent && cards?.Has(RunUpgradeMechanic.WindingHorn) == true)
                { bonusSpent = true; extra += 2; }
                return extra;
            },
            Impacted = (step, cell, survived) =>
            {
                impacts++;
                retry = survived ? cell : (Vector2Int?)null;
                if (!survived) position = cell;
                if (barrier && survived && !stumbled && cards?.Has(RunUpgradeMechanic.HornGuard) == true)
                { stumbled = true; cards.Shield(5); }
            },
            Completed = () =>
            {
                if (cards == null || impacts == 0) return;
                if (turns >= 2 && cards.Has(RunUpgradeMechanic.CorneringBell)) cards.State.turnEnergy = true;
                if (visited.Count >= 4 && cards.Has(RunUpgradeMechanic.DustCloak)) cards.Shield(5);
                if (visited.Count <= 3 && cards.Has(RunUpgradeMechanic.ShortRunway)) cards.Heal(5);
                if (impacts == ability.MovementBudget && breaks.Count > 0 && cards.Has(RunUpgradeMechanic.VictoryLap)) cards.State.lap = true;
            }
        };
    }
    public static int Priority(PlayerBoardImpactTarget target, GemType affinity)
    {
        if(target.Barrier)return 0;
        if(target.Vine || target.Frozen)return 1;
        if(target.Gem==null)return 5;
        if(target.Gem.SpecialType!=GemSpecialType.None)return 2;
        return target.Gem.Type==affinity?3:4;
    }
    private Vector2Int? SelectStep(int step,IReadOnlyList<PlayerBoardImpactTarget> targets)
    {
        if(retry.HasValue)
            foreach(var t in targets)if(t.Cell==retry.Value)return t.Cell;
        var choices=new List<Vector2Int>();int best=int.MaxValue;
        if(!position.HasValue)
        {
            foreach(var t in targets)
            {
                int score=Priority(t,Player.Definition.AffinityGemType);if(score>=5)continue;
                if(score<best){best=score;choices.Clear();}if(score==best)choices.Add(t.Cell);
            }
        }
        else
        {
            var cells=new Dictionary<Vector2Int,PlayerBoardImpactTarget>();
            foreach(var t in targets)cells[t.Cell]=t;
            foreach(var dir in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up})
            {
                var next=position.Value+dir;if(!cells.ContainsKey(next))continue;
                int score=500;
                for(int distance=1;distance<=Mathf.Max(Board.Width,Board.Height);distance++)
                {
                    if(!cells.TryGetValue(position.Value+dir*distance,out var target))break;
                    score=Mathf.Min(score,Priority(target,Player.Definition.AffinityGemType)*100+distance);
                    if(target.Barrier)break;
                }
                // Straight-line continuity breaks ties without hiding priority.
                score=score*2+(dir==direction?0:1);
                if(score<best){best=score;choices.Clear();}if(score==best)choices.Add(next);
            }
        }
        if(choices.Count==0)return null;
        var chosen=choices[GameplayRandom.Range(0,choices.Count)];
        if(position.HasValue)direction=chosen-position.Value;
        return chosen;
    }
}
