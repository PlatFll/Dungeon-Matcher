using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class UnifiedMoveCombatTests
{
    [TestCase(3, 1f, 3)]
    [TestCase(3, 1.4f, 2)]
    [TestCase(3, 1.25f, 2)]
    [TestCase(4, 1.25f, 3)]
    [TestCase(2, 5f, 2)]
    public void PressureHasteRemainsUsefulAtShortIntervals(int basis, float speed, int expected)
        => Assert.That(EnemyAutoAttack.PressureMoveInterval(basis, speed), Is.EqualTo(expected));

    [TestCase(4, 1f, 4)]
    [TestCase(4, 1.4f, 3)]
    [TestCase(5, 1.25f, 4)]
    [TestCase(2, 5f, 2)]
    [TestCase(6, 1.2f, 5)]
    public void HasteUsesWholeIntervalsWithTwoMoveFloor(int basis, float speed, int expected)
        => Assert.That(EnemyAutoAttack.MoveInterval(basis, speed), Is.EqualTo(expected));

    [Test] public void UnifiedSavesNeverInterpretLegacyFloatCountdowns()
    {
        var saved = new RunCombatSnapshot { version = 2, clock = new CombatClockSnapshot { profile = CombatClockSnapshot.UnifiedProfile } };
        saved.clock.actions.nextActorId = 2;
        saved.enemies.Add(new EnemyCombatSnapshot { persistentId = 1, attackRemaining = 3.75f });
        Assert.That(RunContinuation.SupportsSnapshot(saved), Is.False);
        saved.enemies[0].unifiedAttackRemaining = 3;
        Assert.That(RunContinuation.SupportsSnapshot(saved), Is.True);
        var copy = JsonUtility.FromJson<RunCombatSnapshot>(JsonUtility.ToJson(saved));
        Assert.That(copy.enemies[0].unifiedAttackRemaining, Is.EqualTo(3));
        copy.clock.profile = CombatClockSnapshot.LegacyEffectsProfile;
        copy.enemies[0].unifiedAttackRemaining = -1;
        Assert.That(RunContinuation.SupportsSnapshot(copy), Is.True);
        Assert.That(copy.enemies[0].attackRemaining, Is.EqualTo(3.75f));
        copy.clock.profile=CombatClockSnapshot.UnifiedProfile;copy.enemies[0].unifiedAttackRemaining=3;
        foreach(float invalid in new[]{.5f,-1f,float.NaN,float.PositiveInfinity})
        {
            copy.decreeRemaining=invalid;Assert.That(RunContinuation.SupportsSnapshot(copy),Is.False);
            copy.decreeRemaining=0;copy.enemies[0].staggerRemaining=invalid;Assert.That(RunContinuation.SupportsSnapshot(copy),Is.False);
            copy.enemies[0].staggerRemaining=0;
        }
    }
}

public sealed partial class ForestFoundationPlayTests
{
    private IEnumerator LaunchWithTwoFreeSlots(string openerId="SpearGuard")
    {
        var opener=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_"+openerId+".asset");
        using(var formation=ResonanceEncounterFixture.OnNextGame(new[]{opener},"Two free summon slots"))
            yield return LaunchUnified();
        Assert.That(Run.Waves.ActiveEnemies.Count,Is.EqualTo(1));
    }

    private IEnumerator LaunchUnified(string zone = "dungeon", bool hudFixture = false)
    {
        if (AccountProgression.Current.ActiveRun != null)
        {
            SceneManager.LoadScene("MainMenu"); yield return null;
            profile.Dispose();
            System.IO.File.WriteAllText(path,JsonUtility.ToJson(new AccountSave {potions=3,bombs=3,equipPotions=true,equipBombs=true}));
            profile=AccountProgression.UseDisposableProfile(path);
        }
        RunLaunchOptions.StartingZone = zone;
        SceneManager.LoadScene("Game");
        if (hudFixture)
        {
            yield return null;
            yield return Until(GameplayPixelLayoutTests.BattleHudReady, "HUD fixture ready");
        }
        else yield return Stable();
        Assert.That(CombatMoveClock.Unified, Is.True);
        Assert.That(Run.Zone.Definition.zoneId, Is.EqualTo(zone));
        Assert.That(Run.Continuation.Capture().clock.profile, Is.EqualTo(CombatClockSnapshot.UnifiedProfile));
    }

    [UnityTest] public IEnumerator UnifiedBasicsUseAcceptedMovesAndResumeExactIntegers()
    {
        yield return LaunchUnified();
        var enemy = Run.Waves.ActiveEnemies.First();
        var attack = enemy.GetComponent<EnemyAutoAttack>();
        Set(attack, "unifiedRemaining", 4);
        int hits = 0;
        attack.AttackStarted += _ => hits++;
        yield return new WaitForSeconds(1.2f);
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(4));
        for (int expected = 3; expected >= 1; expected--)
        {
            yield return Move();
            Assert.That(attack.RemainingAttackTime, Is.EqualTo(expected));
            Assert.That(hits, Is.Zero);
        }
        var saved = new EnemyCombatSnapshot();
        attack.CaptureContinuation(saved);
        attack.RestoreContinuation(saved);
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(1));
        yield return Move();
        Assert.That(hits, Is.EqualTo(1));
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(attack.EffectiveMoveInterval));
    }

    [UnityTest] public IEnumerator UnifiedHasteNeverGrantsImmediateOrFractionalBasic()
    {
        yield return LaunchUnified();
        var attack = Run.Waves.ActiveEnemies.First().GetComponent<EnemyAutoAttack>();
        Set(attack, "unifiedRemaining", 2);
        object first = new object(), second = new object();
        attack.SetNormalAttackModifiers(first, 1, 1.4f);
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(1));
        attack.SetNormalAttackModifiers(second, 1, 1.25f);
        Assert.That(attack.EffectiveMoveInterval, Is.EqualTo(2), "haste sources do not multiply");
        yield return new WaitForSeconds(.5f);
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(1));
        attack.RemoveNormalAttackModifiers(first);
        attack.RemoveNormalAttackModifiers(second);
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(1), "expiry does not refund progress");
        yield return Move();
        Assert.That(attack.RemainingAttackTime, Is.EqualTo(3));
    }

    private void DurableUnifiedFixture()
    {
        Set(Run.Player, "maximumHealth", 9995); Set(Run.Player, "currentHealth", 9995);
        foreach (var actor in Run.Waves.ActiveEnemies)
        {
            typeof(EnemyActor).GetProperty("RuntimeStats", Flags).SetValue(actor,
                new EnemyRuntimeStats(1, 1, 9995, 5, 0, 10, actor.SpecialTurnRequirement));
            Set(actor, "currentHealth", 9995);
        }
    }

    [UnityTest] public IEnumerator UnifiedStaggerProtectsBirthThenOneFutureMoveAndFiveImmunityMoves()
    {
        yield return LaunchUnified(); DurableUnifiedFixture();
        var actor = Run.Waves.ActiveEnemies.First();
        var stagger = actor.GetComponent<EnemyStagger>();
        var attack = actor.GetComponent<EnemyAutoAttack>();
        Set(attack, "unifiedRemaining", 1);
        int hits = 0; attack.AttackStarted += _ => hits++;
        yield return Move(() => stagger.RegisterDamage(Mathf.CeilToInt(stagger.DamageThreshold)));
        Assert.That(stagger.RemainingStaggerTime, Is.EqualTo(1)); Assert.That(hits, Is.Zero);
        yield return new WaitForSeconds(.3f);
        Assert.That(stagger.RemainingStaggerTime, Is.EqualTo(1));
        yield return Move(); Assert.That(stagger.IsStaggered, Is.False); Assert.That(hits, Is.Zero);
        Assert.That(stagger.RemainingImmunityTime, Is.EqualTo(5));
        for (int remaining = 4; remaining >= 0; remaining--)
        {
            Assert.That(stagger.ApplyStagger(1, 1), Is.Zero, "forced Stagger respects immunity");
            stagger.RegisterDamage(99999);
            Assert.That(stagger.StaggerMeterNormalized, Is.Zero);
            yield return Move();
            Assert.That(stagger.RemainingImmunityTime, Is.EqualTo(remaining));
        }
        Assert.That(hits, Is.GreaterThanOrEqualTo(2), "immunity provides actual attack opportunities");
        Assert.That(stagger.ApplyStagger(.5f, .5f), Is.EqualTo(1));
    }

    [UnityTest] public IEnumerator UnifiedPartialStaggerDecaysOnlyOnceAfterAnUnansweredMove()
    {
        yield return LaunchUnified(); DurableUnifiedFixture();
        var actor = Run.Waves.ActiveEnemies.First(); var stagger = actor.GetComponent<EnemyStagger>();
        stagger.RegisterDamage(60); float initial = stagger.StaggerMeterNormalized;
        yield return new WaitForSeconds(.4f);
        Assert.That(stagger.StaggerMeterNormalized, Is.EqualTo(initial));
        yield return Move(); float after = stagger.StaggerMeterNormalized;
        Assert.That(after, Is.EqualTo(initial - stagger.OffColorDecayDamage / stagger.DamageThreshold).Within(.00001f));
        stagger.ExpireAcceptedMove(Run.MoveClock.Tick);
        Assert.That(stagger.StaggerMeterNormalized, Is.EqualTo(after), "same action cannot drain twice");
        yield return Move(() => { stagger.RegisterDamage(5); stagger.RegisterDamage(5); });
        Assert.That(stagger.StaggerMeterNormalized, Is.EqualTo(after + 10 / stagger.DamageThreshold).Within(.00001f));
    }

    [UnityTest] public IEnumerator DecreeUsesTheSameWeaknessSlotAndMeterThroughCastHitsAndExpiry()
    {
        yield return LaunchWithTwoFreeSlots();
        DurableUnifiedFixture();
        var actor = Run.Waves.ActiveEnemies.Single();
        var stagger = actor.GetComponent<EnemyStagger>();
        var indicator = actor.GetComponentInParent<EnemySlotUI>()
            .GetComponentInChildren<EnemyWeaknessIndicatorUI>(true);
        var icon = indicator.GetComponent<UnityEngine.UI.Image>();
        var fill = indicator.transform.Find("StaggerWhiteFill").GetComponent<UnityEngine.UI.Image>();
        var weakness = icon.sprite;
        var skull = Resources.Load<Sprite>("UI/BattlePresentation/Silver/RattleBonesAbilityIcon");
        Assert.That(skull, Is.Not.Null);
        Assert.That(weakness, Is.Not.Null);
        Assert.That(GameObject.Find("RoyalDecreeMark"), Is.Null);

        stagger.RegisterDamage(Mathf.RoundToInt(stagger.DamageThreshold * .32f));
        float earned = stagger.StaggerMeterNormalized;
        yield return CaptureEnvironment("decree-1-weakness");
        Assert.That(icon.overrideSprite, Is.SameAs(weakness));
        Assert.That(fill.fillAmount, Is.EqualTo(earned).Within(.0001f));

        Run.Player.GetComponent<PlayerAbilityEnergy>().AddEnergy(100);
        Assert.That(Run.Player.GetComponent<PlayerAbilityController>().TryActivate(), Is.True);
        var decree = Run.Player.GetComponent<RoyalDecreeRuntime>();
        yield return CaptureEnvironment("decree-2-crown");
        Assert.That(icon.enabled, Is.True);
        Assert.That(icon.overrideSprite, Is.SameAs(skull));
        Assert.That(fill.sprite, Is.SameAs(skull));
        Assert.That(fill.fillAmount, Is.EqualTo(earned).Within(.0001f));

        var otherColor = actor.AssignedGemType == GemType.Ruby ? GemType.Emerald : GemType.Ruby;
        var clear = new BoardClearContext(otherColor, 3, 0, BoardClearSource.Match);
        int hp = actor.CurrentHealth;
        Call(decree, "HandleBoardClearResolved", clear);
        int damage = hp - actor.CurrentHealth;
        Assert.That(damage, Is.Positive);
        float updated = earned + damage / stagger.DamageThreshold;
        Assert.That(stagger.StaggerMeterNormalized, Is.EqualTo(updated).Within(.0001f));
        for (int turn = 1; turn <= 5; turn++)
            decree.ExpireAcceptedMove(decree.AppliedMove + turn);
        yield return CaptureEnvironment("decree-3-expired");
        Assert.That(decree.IsActive, Is.False);
        Assert.That(icon.overrideSprite, Is.SameAs(weakness));
        Assert.That(fill.sprite, Is.SameAs(weakness));
        Assert.That(fill.fillAmount, Is.EqualTo(updated).Within(.0001f));
    }

    [UnityTest] public IEnumerator WeaknessAndCrownDrainOnStaggerWhileCombatWaitsForAMove()
    {
        yield return LaunchWithTwoFreeSlots();
        DurableUnifiedFixture();
        var actor = Run.Waves.ActiveEnemies.Single();
        var stagger = actor.GetComponent<EnemyStagger>();
        var slot = actor.GetComponentInParent<EnemySlotUI>();
        var fill = slot.GetComponentInChildren<EnemyWeaknessIndicatorUI>(true)
            .transform.Find("StaggerWhiteFill").GetComponent<UnityEngine.UI.Image>();
        var decree = Run.Player.GetComponent<RoyalDecreeRuntime>();
        Run.Player.GetComponent<PlayerAbilityEnergy>().AddEnergy(100);
        Assert.That(Run.Player.GetComponent<PlayerAbilityController>().TryActivate(), Is.True);
        // A real off-colour Decree hit is the hit that crosses the rank-specific threshold.
        stagger.RegisterDamage(Mathf.CeilToInt(stagger.DamageThreshold) - 1);
        var color = actor.AssignedGemType == GemType.Ruby ? GemType.Emerald : GemType.Ruby;
        Call(decree, "HandleBoardClearResolved", new BoardClearContext(color, 3, 0, BoardClearSource.Match));
        yield return null;
        Assert.That(stagger.IsStaggered, Is.True);
        Assert.That(fill.fillAmount, Is.GreaterThan(.95f));
        yield return CaptureEnvironment("decree-4-stagger");
        yield return Until(() => fill.fillAmount < .82f, "a partially revealed skull is rendered");
        Assert.That(fill.fillAmount, Is.InRange(.01f,.99f));
        float partial = fill.fillAmount;
        Time.timeScale = 0f;
        yield return null;
        partial = fill.fillAmount;
        yield return CaptureEnvironment("decree-4b-partial");
        yield return new WaitForSecondsRealtime(.15f);
        Assert.That(fill.fillAmount, Is.EqualTo(partial).Within(.01f), "pause freezes the reveal");
        decree.Cancel();
        yield return null;
        Assert.That(fill.sprite, Is.SameAs(fill.transform.parent.GetComponent<UnityEngine.UI.Image>().sprite));
        Assert.That(fill.fillAmount, Is.EqualTo(partial).Within(.01f), "changing symbols mid-drain preserves its height");
        Time.timeScale = 1f;
        float revealDeadline = Time.time + .8f;
        yield return Until(() => Time.time >= revealDeadline, "game time advances after unpausing");
        yield return null;
        Assert.That(fill.fillAmount, Is.Zero, $"time {Time.time}, drain start " +
            Get(fill.GetComponentInParent<EnemyStaggerWeaknessFillUI>(), "drainStart"));
        Assert.That(fill.enabled, Is.False);
        Assert.That(stagger.IsStaggered, Is.True, "thinking does not spend stagger turns");
        yield return CaptureEnvironment("decree-5-revealed");
    }

    [UnityTest] public IEnumerator UnifiedDecreeAffectsFiveCompleteMovesAndSurvivesContinue()
    {
        yield return LaunchUnified(); DurableUnifiedFixture();
        Run.Player.GetComponent<PlayerAbilityEnergy>().AddEnergy(100);
        Assert.That(Run.Player.GetComponent<PlayerAbilityController>().TryActivate(), Is.True);
        var decree = Run.Player.GetComponent<RoyalDecreeRuntime>();
        Assert.That(decree.RemainingMoves, Is.EqualTo(5));
        yield return new WaitForSeconds(.3f); Assert.That(decree.RemainingMoves, Is.EqualTo(5));
        for (int n = 4; n >= 1; n--) { yield return Move(); Assert.That(decree.RemainingMoves, Is.EqualTo(n)); }
        var snapshot = Run.Continuation.Capture();
        Assert.That(snapshot.decreeRemaining, Is.EqualTo(1));
        float savedPressure = decree.CurrentTarget.GetComponent<EnemyStagger>().StaggerMeterNormalized;
        Assert.That(Run.SuspendToMenu(), Is.True); yield return null;
        SceneManager.LoadScene("Game");
        yield return Until(() => Run?.Continuation != null && !Run.Continuation.IsRestoring, "unified Continue");
        Run.GetComponent<RunControlsUI>().Close(); yield return Stable(); DurableUnifiedFixture();
        decree = Run.Player.GetComponent<RoyalDecreeRuntime>();
        Assert.That(CombatMoveClock.Unified, Is.True); Assert.That(decree.RemainingMoves, Is.EqualTo(1));
        var resumedIcon = decree.CurrentTarget.GetComponentInParent<EnemySlotUI>()
            .GetComponentInChildren<EnemyWeaknessIndicatorUI>(true).GetComponent<UnityEngine.UI.Image>();
        yield return null;
        Assert.That(resumedIcon.overrideSprite.name, Is.EqualTo("RattleBonesAbilityIcon"));
        Assert.That(decree.CurrentTarget.GetComponent<EnemyStagger>().StaggerMeterNormalized,
            Is.EqualTo(savedPressure).Within(.0001f));
        yield return Move(); Assert.That(decree.IsActive, Is.False);
        var longer=Resources.Load<RunUpgradeDefinition>("RunUpgrades/RunUpgrade_LongerReign");
        Assert.That(RunUpgradeRuntime.Current.TryApply(longer,Run.Waves.CurrentWave),Is.True);
        Run.Player.GetComponent<PlayerAbilityEnergy>().AddEnergy(100);
        Assert.That(Run.Player.GetComponent<PlayerAbilityController>().TryActivate(),Is.True);
        Assert.That(decree.RemainingMoves,Is.EqualTo(6),"Longer Reign adds one move to the five-move base");
    }

    [UnityTest] public IEnumerator UnifiedHasteOwnersResumeAndExpireWithoutRemovingOtherSources()
    {
        yield return LaunchWithTwoFreeSlots("Farmer");
        var marshalData=AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_TownMarshal.asset");
        var drummerData=Resources.Load<ZoneDefinition>("Zones/magical-forest").enemies.First(d=>d.EnemyId=="orc_drummer");
        Assert.That(Run.Waves.TrySummonEnemy(marshalData,out var marshal),Is.True);
        Assert.That(Run.Waves.TrySummonEnemy(drummerData,out var drummer),Is.True);
        yield return Stable();DurableUnifiedFixture();
        var target=Run.Waves.ActiveEnemies[0];var attack=target.GetComponent<EnemyAutoAttack>();
        Assert.That(attack.EffectiveMoveInterval,Is.EqualTo(3),"test recipient can actually be hastened");
        Set(attack,"unifiedRemaining",4);
        Call(drummer.GetComponent<ForestCombatAbility>(),"ApplyRhythm");
        marshal.GetComponent<TownMarshalEnemyAbility>().RestoreContinuation(new EnemyCombatSnapshot
        {rallyRemaining=3,rallyExpiryMove=3,rallyTargets=new List<int>{Run.Waves.ContinuationSlot(target)}},Run.Waves.ContinuationEnemy);
        Assert.That(attack.EffectiveMoveInterval,Is.EqualTo(2));Assert.That(attack.RemainingAttackTime,Is.EqualTo(3));
        Assert.That(Run.SuspendToMenu(),Is.True);yield return null;SceneManager.LoadScene("Game");
        yield return Until(()=>Run?.Continuation!=null && !Run.Continuation.IsRestoring,"haste Continue");
        Run.GetComponent<RunControlsUI>().Close();yield return Stable();DurableUnifiedFixture();
        target=Run.Waves.ContinuationEnemy(0);attack=target.GetComponent<EnemyAutoAttack>();
        Assert.That(attack.RemainingAttackTime,Is.EqualTo(3),"restoring both sources never shortens twice");
        drummer=Enemy("orc_drummer");drummer.ResolveDamageWithoutFeedback(999999);yield return Stable();
        Assert.That(attack.EffectiveMoveInterval,Is.EqualTo(2),"Marshal remains after Drummer death");
        marshal=Enemy(marshalData.EnemyId);marshal.SetSpecialTurnRequirement(99);
        yield return Move();yield return Move();yield return Move();
        Assert.That(attack.EffectiveMoveInterval,Is.EqualTo(3));
        Assert.That(marshal.GetComponent<TownMarshalEnemyAbility>().RallyRemaining,Is.Zero);
    }

    [UnityTest] public IEnumerator UnifiedAllSpecialsPrecedeBasicsByRankThenSlot()
    {
        yield return LaunchWithTwoFreeSlots();
        var shield = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_ShieldKnight.asset");
        Assert.That(Run.Waves.TrySummonEnemy(shield, out var left), Is.True);
        Assert.That(Run.Waves.TrySummonEnemy(shield, out var right), Is.True);
        yield return Stable(); DurableUnifiedFixture();
        var boss = UnityEngine.Object.Instantiate(shield);
        try
        {
            Set(boss, "category", EnemyCategory.Boss); Set(right, "definition", boss);
            var order = new List<string>();
            var basicFrames = new List<int>();
            var landed = new List<int>();
            foreach (var actor in Run.Waves.ActiveEnemies)
            {
                int slot = Run.Waves.ContinuationSlot(actor);
                actor.SpecialAbilityUsed += _ => order.Add("S" + slot);
                var attack = actor.GetComponent<EnemyAutoAttack>();
                attack.AttackStarted += _ =>
                {
                    order.Add("B" + slot);
                    basicFrames.Add(Time.frameCount);
                };
                attack.AttackResolved += (_, damage, applied) => { if (applied && damage > 0) landed.Add(slot); };
                Set(actor.GetComponent<EnemyAutoAttack>(), "unifiedRemaining", 1);
                if (actor.HasSpecialAbility) actor.SetSpecialTurnRequirement(1);
            }
            yield return Move();
            CollectionAssert.AreEqual(new[] { "S2", "S1", "B0", "B1", "B2" }, order);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, landed, "One damaging impact per attacker.");
            Assert.That(basicFrames.Distinct().Count(), Is.EqualTo(1), "All three basic wind-ups start together.");
            Assert.That(Run.Waves.ActiveEnemies.All(e => !e.GetComponent<EnemyAutoAttack>().IsAttackSequenceInProgress));
        }
        finally { if (right != null) Set(right, "definition", shield); UnityEngine.Object.Destroy(boss); }
    }

    [UnityTest] public IEnumerator UnifiedSummonDoesNotReceiveItsBirthActionTick()
    {
        yield return LaunchUnified(); DurableUnifiedFixture();
        var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_ShieldKnight.asset");
        EnemyActor summoned = null;
        yield return Move(() => Assert.That(Run.Waves.TrySummonEnemy(data, out summoned), Is.True));
        yield return Stable();
        Assert.That(summoned.CurrentSpecialTurnCount, Is.Zero);
        Assert.That(summoned.GetComponent<EnemyAutoAttack>().RemainingAttackTime, Is.EqualTo(data.PressureFirstAttackMoves));
        yield return Move();
        Assert.That(summoned.CurrentSpecialTurnCount, Is.EqualTo(1));
        Assert.That(summoned.GetComponent<EnemyAutoAttack>().RemainingAttackTime, Is.EqualTo(data.PressureFirstAttackMoves - 1));
    }

    [UnityTest] public IEnumerator UnifiedConchRallyUsesThreeFutureMovesAndPreservesContinue()
    {
        yield return LaunchUnified("drowned-court");
        var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(
            AssetDatabase.FindAssets("conch_marshal t:EnemyDefinition").First()));
        Assert.That(Run.Waves.TrySummonEnemy(data, out var conch), Is.True);
        yield return Stable(); DurableUnifiedFixture();
        var kit = conch.GetComponent<AquaticEnemyAbility>();
        conch.SetSpecialTurnRequirement(99); // Isolate expiry from a legal three-move recast.
        Call(kit, "ApplyRally");
        Assert.That(kit.RallyRemaining, Is.EqualTo(3));
        yield return new WaitForSeconds(.4f); Assert.That(kit.RallyRemaining, Is.EqualTo(3));
        yield return Move(); Assert.That(kit.RallyRemaining, Is.EqualTo(2));
        var saved = new EnemyCombatSnapshot(); kit.CaptureContinuation(saved, Run.Waves.ContinuationSlot);
        kit.RestoreContinuation(saved, Run.Waves.ContinuationEnemy);
        Assert.That(kit.RallyRemaining, Is.EqualTo(2));
        yield return Move(); Assert.That(kit.RallyRemaining, Is.EqualTo(1));
        yield return Move(); Assert.That(kit.RallyRemaining, Is.Zero);
    }
}
