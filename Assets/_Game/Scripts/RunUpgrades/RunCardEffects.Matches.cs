using System.Collections.Generic;
using UnityEngine;
using M = RunUpgradeMechanic;

internal sealed partial class RunCardEffects
{
    internal GemType? DamageColor { get; set; }
    internal bool ManualGroup { get; private set; }
    int groups, axis, largest, mainColor, flat, percent;
    internal GemType GroupColor { get; private set; }
    internal bool decreeMoveColor, ivoryPaid;
    internal int MainColor => mainColor;
    bool readyAtStart;
    bool cascade, masonPaid, faultPaid, quietPaid, waterPaid, feverPaid, poisonFired, healingFired, pendingLeaf;
    readonly HashSet<int> openingGems = new HashSet<int>();
    internal bool OpeningGem(Gem gem) => gem != null && openingGems.Contains(gem.BoardIdentity);
    internal void BeginMove()
    {
        SyncVisit();
        var ability = Has(M.SpareWick) ? Player?.GetComponent<PlayerAbilityController>() : null;
        readyAtStart = ability != null && ability.RequiredEnergy > 0 && ability.CurrentEnergy >= ability.RequiredEnergy;
        groups = axis = largest = 0;
        decreeMoveColor = ivoryPaid = false;
        cascade = masonPaid = faultPaid = quietPaid = waterPaid = feverPaid = false;
        poisonFired = healingFired = pendingLeaf = false;
        openingGems.Clear();
    }
    internal void ReadGroups(List<List<Gem>> matched, bool deliberate, int depth)
    {
        if (!deliberate) { if (depth > 0 || groups > 0) cascade = true; return; }
        groups = matched.Count;
        foreach (var group in matched)
        {
            foreach (var gem in group) openingGems.Add(gem.BoardIdentity);
            if (group.Count <= largest) continue;
            largest = group.Count;
            mainColor = (int)group[0].Type;
            axis = group.TrueForAll(g => g.Row == group[0].Row) ? 1 :
                group.TrueForAll(g => g.Column == group[0].Column) ? 2 : 0;
        }
    }
    internal void BeginGroup(List<Gem> group, int width, int height)
    {
        ManualGroup = true;
        GroupColor = group[0].Type;
        flat = percent = 0;
        if (Has(M.SplitDecision) && groups == 2) percent += 25;
        if (Has(M.GemwrightsLoupe) && group.Count == 4) flat += 2;
        if (Has(M.Cornerstone) && !State.corner && group.Exists(g =>
            (g.Column == 0 || g.Column == width - 1) && (g.Row == 0 || g.Row == height - 1)))
        { State.corner = true; percent += 35; }
        if (State.leaf) { State.leaf = false; percent += 20; }
        if (State.ledger) { State.ledger = false; flat++; }
        if (State.mirror) { State.mirror = false; if (Player.CurrentShield > 0) percent += 25; }
        if (State.lap) { State.lap = false; percent += 40; }
        if (State.chalk && group.TrueForAll(g => g.Row == group[0].Row)) { State.chalk = false; percent += 25; }
        if (State.powder && group.Count == 3) { State.powder = false; flat += 2; }
        if (State.turnEnergy) { State.turnEnergy = false; Energy(6); }
        GemType color = group[0].Type;
        if (State.spectrumTarget != 0 && (int)color != State.spectrumColor)
        {
            var target = FirstEnemy(e => e.PersistentId == State.spectrumTarget);
            State.spectrumTarget = 0;
            target?.GetComponent<EnemyStagger>()?.RegisterDamage(8);
        }
    }
    internal int GroupDamage(int damage, int count) => ManualGroup ?
        Mathf.RoundToInt(damage * (1f + percent / 100f)) + flat * count : damage;
    internal void EndGroup(bool hitWeakness)
    {
        if (hitWeakness && State.heart) { State.heart = false; Heal(5); }
        if (hitWeakness && State.cartridge) { State.cartridge = false; Energy(10); }
        ManualGroup = false;
    }
    internal void BrokenBlocker(bool mine)
    {
        if (!masonPaid && Has(M.MasonsApron)) { masonPaid = true; Shield(5); }
        if (mine && Has(M.LeafThroughStone)) pendingLeaf = true;
    }
    internal void BrokenVine() { if (Has(M.LeafThroughStone)) pendingLeaf = true; }
    internal void MatchedWarning() { if (!faultPaid && Has(M.FaultReader)) { faultPaid = true; Energy(6); } }
    internal void Interrupted() { if (!quietPaid && Has(M.QuietBell)) { quietPaid = true; Shield(10); } }
    internal void Water() { if (!waterPaid && Has(M.SoundingLine)) { waterPaid = true; Heal(5); } }
    internal void Staggered(EnemyActor enemy, bool original)
    {
        if (original && !State.counterfoil && Has(M.Counterfoil)) { State.counterfoil = true; Energy(8); }
        var decree = Player?.GetComponent<RoyalDecreeRuntime>();
        if (decree != null && decree.CurrentTarget == enemy && !State.gavel && Has(M.BoneGavel))
        { State.gavel = true; enemy.ResolveDamageWithoutFeedback(RunUpgradeResolver.ResolveEnemyDamage(10, enemy)); }
    }
    internal int AffinityBonus(int baseHealing, bool full)
    {
        if (full && !State.secondHelping && Has(M.SecondHelping) && baseHealing > 0)
        { State.secondHelping = true; Shield(Mathf.Min(5, CombatAmounts.Round(baseHealing * (double)Player.Statuses.HealingMultiplier))); }
        if (!ManualGroup) return 0;
        int bonus = (State.lantern ? 10 : 0) + (State.emptyThrone ? 10 : 0);
        State.lantern = State.emptyThrone = false;
        return bonus;
    }
    internal void CastAccepted()
    {
        if (State.wick) Heal(5);
        State.wick = false;
        State.readyMoves = 0;
    }
    internal static int CountColors(int mask)
    {
        int count = 0;
        while (mask != 0) { mask &= mask - 1; count++; }
        return count;
    }
    internal void AfterCombatMove()
    {
        if (Player != null && !Player.IsDefeated && Has(M.LastLantern) && !State.lanternUsed &&
            Player.CurrentHealth < .3f * Player.MaximumHealth) State.lantern = State.lanternUsed = true;
    }

    internal void EndMove()
    {
        if (Player == null || Player.IsDefeated) return;
        if (Has(M.GentleLanding) && groups == 1 && largest == 3 && !cascade) Shield(5);
        if (Has(M.ThreeColorBraid))
        {
            int bit = 1 << mainColor;
            if (groups == 0) State.braidColors = 0;
            else if ((State.braidColors & bit) != 0) State.braidColors = bit | (1 << State.lastBraidColor);
            else State.braidColors |= bit;
            State.lastBraidColor = mainColor;
            if (CountColors(State.braidColors) == 3) { Energy(8); State.braidColors = 0; }
        }
        if (Has(M.CrossStitch))
        {
            int current = groups == 1 ? axis : 0;
            if (current != 0 && State.previousAxis != 0 && State.previousAxis != current)
            { Heal(5); current = 0; }
            State.previousAxis = current;
        }
        if (!CombatMoveClock.Active) AfterCombatMove();
        if (Has(M.SpareWick))
        {
            var ability = Player.GetComponent<PlayerAbilityController>();
            bool ready = readyAtStart && ability != null && ability.RequiredEnergy > 0 && ability.CurrentEnergy >= ability.RequiredEnergy;
            State.readyMoves = ready ? Mathf.Min(3, State.readyMoves + 1) : 0;
            if (State.readyMoves == 3) State.wick = true;
        }
        if (!CombatMoveClock.Active) SettleBombs();
        if (pendingLeaf) { State.leaf = true; pendingLeaf = false; }
        openingGems.Clear();
    }
}
