using System.Collections.Generic;
using UnityEngine;

public sealed class GrandmaBiteRuntime : AimedExpansionRuntime
{
    protected override ExpansionKit Kit => ExpansionKit.Werewolf;
    public override bool UsesBoardTarget => false;
    public int Appetite { get; private set; }
    public void Restore(int value) => Appetite=Mathf.Clamp(value,0,3);
    public static float Threshold(EnemyCategory rank,bool improved)
    {
        if (rank==EnemyCategory.Miniboss) return improved?.175f:.15f;
        if (rank==EnemyCategory.Normal || rank==EnemyCategory.Special) return improved?.25f:.2f;
        return improved?.125f:.1f;
    }
    public bool CanExecute(EnemyActor target) => target!=null && target.CanReceivePlayerAttack &&
        target.CurrentHealth<=target.MaxHealth*Threshold(target.Definition.Category,Card("sharper_teeth"));
    protected override bool CastAtEnemy(EnemyActor target)
    {
        bool eligible=CanExecute(target);
        bool feast=Appetite==3;
        if (feast) Appetite=0;
        int slot=Run.Waves.ContinuationSlot(target);
        var color=target.AssignedGemType;
        if (eligible) target.ResolveExecution();
        else Hit(target,Mathf.RoundToInt(Data.BaseDamage*(feast?2.5f:1f)));
        if (eligible && target.IsDefeated)
        {
            Appetite=Mathf.Min(3,Appetite+1);
            if (Card("grandmas_cooking")) Player.Heal(Mathf.CeilToInt(Player.MaximumHealth*.15f));
            if (Card("sharing_is_caring"))
                foreach (var e in Enemies()) if (Mathf.Abs(Run.Waves.ContinuationSlot(e)-slot)==1) Hit(e,Data.BaseDamage/2);
            if (Card("what_a_big_appetite"))
            {
                var gems=new HashSet<Gem>();
                for(int x=0;x<Board.Width;x++) for(int y=0;y<Board.Height;y++)
                {
                    var gem=Board.GetGem(x,y);
                    if(gem!=null && gem.Type==color && gem.SpecialType!=GemSpecialType.ColorCrystal) gems.Add(gem);
                }
                IsActive=Board.TryResolveSkillCells(gems,Cancel);
            }
        }
        Notify();
        return true;
    }
}
