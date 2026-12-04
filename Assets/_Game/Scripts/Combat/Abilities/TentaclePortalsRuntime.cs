using System.Collections.Generic;
using UnityEngine;

public sealed class TentaclePortalsRuntime : AimedExpansionRuntime
{
    protected override ExpansionKit Kit => ExpansionKit.Portal;
    public override bool UsesBoardTarget => true;
    public int Hunger { get; private set; }
    public void Restore(int value) => Hunger = Mathf.Clamp(value,0,2);
    private BoardController castingBoard;
    private int slams;

    public static int Reach(int level) => 4 + (Mathf.Clamp(level,1,20)-1)/4;
    protected override bool CastAtCell(Vector2Int cell)
    {
        if (cell.x < 0 || cell.y < 0 || cell.x >= Board.Width || cell.y >= Board.Height || Board.GetGem(cell.x,cell.y)==null) return false;
        int reach = Reach(Player.PermanentLevel);
        bool left = cell.x < (Board.Width + 1)/2, bottom = cell.y < (Board.Height + 1)/2;
        var gems = new HashSet<Gem>();
        for (int step=0; step<Mathf.Min(reach,Board.Width); step++)
        {
            var g=Board.GetGem(left ? step : Board.Width-1-step,cell.y);
            if (g!=null) gems.Add(g);
        }
        for (int step=0; step<Mathf.Min(reach,Board.Height); step++)
        {
            var g=Board.GetGem(cell.x,bottom ? step : Board.Height-1-step);
            if (g!=null) gems.Add(g);
        }
        if (!Board.TryResolveSkillCells(gems, Finish)) return false;
        int columnEnd = left ? Mathf.Min(reach, Board.Width)-1 : Mathf.Max(0, Board.Width-reach);
        int rowEnd = bottom ? Mathf.Min(reach, Board.Height)-1 : Mathf.Max(0, Board.Height-reach);
        PortalCastView.Show(Board, new Vector2Int(left ? 0 : Board.Width-1, cell.y), new Vector2Int(columnEnd, cell.y));
        PortalCastView.Show(Board, new Vector2Int(cell.x, bottom ? 0 : Board.Height-1), new Vector2Int(cell.x, rowEnd));
        castingBoard=Board;
        castingBoard.AbilityCascadeResolved+=Gain;
        castingBoard.AbilityBombDetonated+=Gain;
        IsActive=true;
        slams=0;
        if ((left?cell.x:Board.Width-1-cell.x)<reach && (bottom?cell.y:Board.Height-1-cell.y)<reach)
        {
            Gain();
            if (Card("the_veil_thins")) Gain();
        }
        return true;
    }
    private void Gain()
    {
        if (++Hunger < 3) return;
        Hunger -= 3;
        float multiplier=Card("eldritch_crescendo")?1f+Mathf.Min(slams,5)*.2f:1f;
        slams++;
        foreach (var enemy in AreaTargets())
        {
            PortalCastView.Slam(enemy);
            AreaHit(enemy,Mathf.RoundToInt(Data.BaseDamage*multiplier));
        }
    }
    private void Finish() => Cancel();
    public override void Cancel()
    {
        if (castingBoard!=null)
        {
            castingBoard.AbilityCascadeResolved-=Gain;
            castingBoard.AbilityBombDetonated-=Gain;
            castingBoard=null;
        }
        base.Cancel();
    }
}
