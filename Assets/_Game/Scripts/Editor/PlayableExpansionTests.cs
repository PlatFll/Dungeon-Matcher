using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class PlayableExpansionTests
{
    private static readonly string[] Ids={"grandma_werewolf","haunted_marionette","music_box_doll","cthulhu"};
    [TestCase(1,1)] [TestCase(6,1)] [TestCase(7,2)] [TestCase(14,2)] [TestCase(15,3)] [TestCase(20,3)]
    public void StoredChargesEarnedIndependently(int level,int capacity)
    {
        var go=new GameObject();
        try
        {
            var e=go.AddComponent<PlayerAbilityEnergy>(); e.ConfigureStorage(80,level);
            Assert.AreEqual(0,e.CurrentEnergy); e.AddEnergy(79); Assert.IsFalse(e.TrySpendEnergy(80));
            e.AddEnergy(1); Assert.AreEqual(80,e.CurrentEnergy);
            e.AddEnergy(int.MaxValue); Assert.AreEqual(capacity*80,e.CurrentEnergy);
            for(int i=0;i<capacity;i++) Assert.IsTrue(e.TrySpendEnergy(80));
            Assert.IsFalse(e.TrySpendEnergy(80));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    [Test] public void RegisteredCharactersHaveMotionAndFifteenScopedCards()
    {
        var cards=Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog");
        var seen=cards.Upgrades.Where(c=>Ids.Contains(c.RequiredPlayerId)).ToArray();
        Assert.AreEqual(15,seen.Length);
        Assert.AreEqual(RunUpgradeRarity.Uncommon,seen.Single(c => c.UpgradeId == "porcelain_grace").Rarity);
        Assert.AreEqual(RunUpgradeRarity.Rare,seen.Single(c => c.UpgradeId == "perfect_pirouette").Rarity);
        Assert.IsTrue(seen.All(c => c.Artwork != null));
        foreach(var id in Ids)
        {
            Assert.IsTrue(CharacterSelectionSettings.IsSelectableCharacter(id));
            Assert.IsTrue(PlayerDefinitionRegistry.TryGetDefinition(id,out var actor));
            Assert.IsInstanceOf<ExpansionAbilityDefinition>(actor.ActiveAbility);
            Assert.IsNotNull(actor.BattleCharacterSprite);
            Assert.IsTrue(actor.BattleAnimatorController.animationClips.Any(c=>c.name.EndsWith("-idle")));
            Assert.IsTrue(actor.BattleAnimatorController.animationClips.Any(c=>c.name.EndsWith("-action")));
            Assert.IsTrue(seen.Where(c=>c.RequiredPlayerId==id).All(c=>c.RequiredAbilityId==actor.ActiveAbility.AbilityId));
        }
        Assert.IsFalse(CharacterSelectionSettings.IsSelectableCharacter("gideon_glass"));
        Assert.AreEqual(20,BalanceV1.Current.levelCap);
    }
    [Test] public void RankAndReachBoundaries()
    {
        Assert.AreEqual(.2f,GrandmaBiteRuntime.Threshold(EnemyCategory.Special,false));Assert.AreEqual(.175f,GrandmaBiteRuntime.Threshold(EnemyCategory.Miniboss,true));
        Assert.AreEqual(.10f,GrandmaBiteRuntime.Threshold((EnemyCategory)100,false));Assert.AreEqual(.125f,GrandmaBiteRuntime.Threshold((EnemyCategory)100,true));
        Assert.AreEqual(4,TentaclePortalsRuntime.Reach(1));Assert.AreEqual(8,TentaclePortalsRuntime.Reach(20));
    }
    [UnityTest] public IEnumerator GameSceneFourKitsAcceptCastAndPreserveTheirState()
    {
        typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
            .Invoke(null,new object[]{new Vector2Int(720,1280)});
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return Until(() => Screen.width > 0 && Screen.height > Screen.width, "portrait Game View");
        foreach(var id in Ids)
        {
            string dir=Path.GetFullPath(".utmp/PlayableExpansionProfiles");Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(file,JsonUtility.ToJson(new AccountSave{potions=2,bombs=2}));
            using(AccountProgression.UseDisposableProfile(file))
            using(CharacterSelectionSettings.UseTemporarySelection(id))
            {
                SceneManager.LoadScene("Game");
                yield return Until(()=>RunSession.Current?.Continuation?.CanCapture==true && RunSession.Current.Waves.IsWaveActive,id+" fresh game");
                var run=RunSession.Current;var player=run.Player;var ability=player.GetComponent<PlayerAbilityController>();
                Assert.AreEqual(id,player.Definition.PlayerId);Assert.AreEqual(0,ability.CurrentEnergy);
                Assert.IsNotNull(player.GetComponent(player.ActiveAbility.RuntimeType));
                var energy=player.GetComponent<PlayerAbilityEnergy>();energy.AddEnergy(ability.RequiredEnergy);
                var enemy=run.Waves.ActiveEnemies.First(e=>e!=null && e.CanReceivePlayerAttack);
                int slot=run.Waves.ContinuationSlot(enemy), hp=enemy.CurrentHealth, cost=ability.RequiredEnergy;
                yield return Screenshot(id);
                if (id == "grandma_werewolf")
                {
                    var image = GameObject.Find("PlayerCharacter").GetComponent<UnityEngine.UI.Image>();
                    var gem = (RectTransform)GameObject.Find("PlayerAffinityGem").transform;
                    var ink = CharacterChamberPlayTests.VisibleBoundsIn(gem,image);
                    Assert.That(ink.center.x,Is.EqualTo(gem.rect.center.x).Within(image.rectTransform.rect.width / image.sprite.rect.width + 1));
                }
                if(id=="music_box_doll")
                {
                    Assert.IsTrue(ability.RequestActivation());var w=player.GetComponent<ClockworkWaltzRuntime>();
                    Assert.AreEqual(3,w.Progress.notesLeft);Assert.GreaterOrEqual(w.Progress.note,0);
                    Assert.IsTrue(run.Board.GetImmediateResponses().Any(o=>o.Clears.Any(g=>g!=null && (int)g.Type==w.Progress.note)));
                    energy.AddEnergy(cost);Assert.IsTrue(ability.RequestActivation());Assert.AreEqual(6,w.Progress.notesLeft);
                    Assert.AreEqual(6,run.Continuation.Capture().waltz.notesLeft);
                    yield return Screenshot("music-box-note");
                    var note = UnityEngine.Object.FindFirstObjectByType<MusicBoxNoteView>();
                    Assert.IsNotNull(note);
                    var image = note.transform.Find("RequiredGem").GetComponent<UnityEngine.UI.Image>();
                    Assert.IsTrue(image.enabled && image.sprite != null, "Required color must be visible on the box.");
                    for (int beat = 1; beat <= 3; beat++)
                    {
                        yield return Until(() => w.Progress.note >= 0 && !run.Board.IsBusy && !run.Board.IsExternalInputBlocked &&
                            run.Waves.IsWaveActive && CombatMoveClock.Current?.IsBlockingWaveProgression != true, "next dance beat");
                        var move = run.Board.GetImmediateResponses().First(o => o.Clears.Any(g => g != null && (int)g.Type == w.Progress.note));
                        run.Board.ReplayPlayerSwap(move.Source.Column,move.Source.Row,move.Target.Column,move.Target.Row);
                        int expectedBeat = beat;
                        yield return Until(() => w.Progress.completed == expectedBeat, "one pulse per accepted note");
                    }
                    Assert.AreEqual(3,w.Progress.notesLeft,"One paid act remains after its opening flourish.");
                }
                else if(id=="cthulhu")
                {
                    Assert.IsTrue(ability.RequestActivation());Assert.IsTrue(run.Board.IsSelectingTarget);Assert.AreEqual(cost,energy.CurrentEnergy);
                    Assert.IsTrue(ability.IsChoosingCell);
                    var target=run.Board.GetGem(2,2);Assert.IsNotNull(target);
                    var rift = player.GetComponent<TentaclePortalsRuntime>();
                    rift.Restore(2);
                    int events = 1;
                    void Record() => events++;
                    run.Board.AbilityBombDetonated += Record;
                    run.Board.AbilityCascadeResolved += Record;
                    run.Board.BeginPointerGesture(target,Vector2.zero,1);
                    Assert.IsTrue(run.Board.IsBusy);
                    Assert.IsFalse(ability.IsChoosingCell);
                    Assert.GreaterOrEqual(UnityEngine.Object.FindObjectsByType<PortalCastView>(FindObjectsSortMode.None).Length,2);
                    yield return new WaitForSeconds(.13f);
                    yield return Screenshot("portal-cast");
                    yield return Until(()=>!run.Board.IsBusy && !ability.IsAbilityActive,"portal settlement");
                    Assert.AreEqual((2+events)%3, rift.Hunger, "Only this cast's crossing, cascades and physical bomb detonations count.");
                    run.Board.AbilityBombDetonated -= Record;
                    run.Board.AbilityCascadeResolved -= Record;
                    Assert.LessOrEqual(energy.CurrentEnergy,cost/2);
                }
                else
                {
                    Assert.IsTrue(ability.RequestActivation());Assert.IsTrue(ability.IsChoosingEnemy);Assert.AreEqual(cost,energy.CurrentEnergy);
                    Assert.IsTrue(ability.SelectEnemy(enemy));
                    if(id=="grandma_werewolf")
                    {
                        Assert.Less(enemy.CurrentHealth,hp);
                        if (!enemy.IsDefeated)
                        {
                            enemy.ResolveDirectDamage(Mathf.Max(0,enemy.CurrentHealth-CombatAmounts.Step));
                            enemy.GrantShield(8);
                            energy.AddEnergy(cost);
                            Assert.IsTrue(ability.TryActivateAt(slot,0), $"execute: slot {slot}, target {enemy.CanReceivePlayerAttack}, HP {enemy.CurrentHealth}, energy {energy.CurrentEnergy}, ready {ability.CanActivate}, blocked {run.Board.IsExternalInputBlocked}, save {run.Continuation.Error}, scale {Time.timeScale}");
                            Assert.IsTrue(enemy.IsDefeated, "An eligible shielded foe can be executed.");
                            Assert.AreEqual(1,player.GetComponent<GrandmaBiteRuntime>().Appetite);
                        }
                    }
                    else
                    {
                        Assert.AreEqual(80,cost);
                        Assert.AreEqual(0,energy.CurrentEnergy);
                        Assert.AreEqual(2,enemy.GetComponent<PuppetTether>().Moves);
                        energy.AddEnergy(cost);Assert.IsTrue(ability.TryActivateAt(slot,0));Assert.AreEqual(4,enemy.GetComponent<PuppetTether>().Moves);
                        var savedTether = enemy.CaptureContinuation(slot);
                        Assert.AreEqual(4,savedTether.puppetMoves);
                        enemy.RestoreContinuation(savedTether);
                        Assert.AreEqual(4,enemy.GetComponent<PuppetTether>().Moves, "Restore must never add duration to a live tether.");
                    }
                }
                SceneManager.LoadScene("MainMenu");yield return null;yield return null;
            }
        }
        yield return new ExitPlayMode();
    }
    private static IEnumerator Screenshot(string id)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
        var folder = Path.GetFullPath(".utmp/PlayableStillsDec04/GameCaptures");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder,id+".png");
        var before = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        yield return null;
        ScreenCapture.CaptureScreenshot(path);
        yield return Until(() => File.Exists(path) && File.GetLastWriteTimeUtc(path) > before && new FileInfo(path).Length>0,"Game capture "+id);
    }
    private static IEnumerator Until(Func<bool> condition,string label)
    {
        float end=Time.realtimeSinceStartup+60;
        while(!condition()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;
        if(EditorApplication.isPlaying){SceneManager.LoadScene("MainMenu");yield return null;yield return new ExitPlayMode();}
    }
}
