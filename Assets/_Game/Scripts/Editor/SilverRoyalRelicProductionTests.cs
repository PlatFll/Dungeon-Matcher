using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public sealed class SilverRoyalRelicProductionTests
{
    const string Root=".utmp/SilverControlSizing";
    IDisposable profile,selection;
    static void Size(int w,int h)=>typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{new Vector2Int(w,h)});
    static IEnumerator Until(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 90;
        while (!ready())
        {
            if (Time.realtimeSinceStartup >= end)
            {
                var run = RunSession.Current;
                Assert.Fail($"Battle HUD fixture timed out in {run?.Zone?.Definition?.zoneId} at {Screen.width}×{Screen.height}. " +
                    $"Board ready={run?.Board?.CanCaptureContinuation}, wave active={run?.Waves?.IsWaveActive}, " +
                    $"wave ready={run?.Waves?.CanCaptureContinuation}, time scale={Time.timeScale}, " +
                    $"modal={run?.GetComponent<RunControlsUI>()?.IsModalOpen}, focused={Application.isFocused}.");
            }
            yield return null;
        }
    }
    static IEnumerator Wait(float seconds){float end=Time.realtimeSinceStartup+seconds;yield return Until(()=>Time.realtimeSinceStartup>=end);}
    static Rect Bounds(Image im)=>GameplayPixelLayoutController.ScreenRect(im.rectTransform);
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;profile?.Dispose();selection?.Dispose();profile=null;selection=null;
        RunLaunchOptions.StartingZone=null;GameplayPixelLayoutController.ValidationSafeArea=null;
        if(Application.isPlaying)yield return new ExitPlayMode();
    }
    [UnityTest] public IEnumerator ProductionControlsAcrossZonesAndCharacters()
    {
        Size(720,1280);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        Directory.CreateDirectory(Root+"/Preview");Directory.CreateDirectory(Root+"/QA");
        string[] zones={"dungeon","magical-forest","drowned-court","ironvein-excavation","frostwake-peaks","drowned-court","drowned-court","drowned-court"};
        string[] ids={"skeleton","skeleton","skeleton","skeleton","skeleton","dungeon_attender","kobold_gunner","bardley"};
        for(int c=0;c<zones.Length;c++)
        {
            string path=Path.GetFullPath(".utmp/SilverProduction/"+Guid.NewGuid()+".json");Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,JsonUtility.ToJson(new AccountSave{potions=3,bombs=3,equipPotions=true,equipBombs=true}));
            profile=AccountProgression.UseDisposableProfile(path);selection=CharacterSelectionSettings.UseTemporarySelection(ids[c]);
            RunLaunchOptions.StartingZone=zones[c];SceneManager.LoadScene("Game");yield return null;
            yield return Until(GameplayPixelLayoutTests.BattleHudReady);
            yield return Until(()=>RunSession.Current.Waves.ActiveEnemies.All(e=>e.GetComponent<EnemyLifecycleVFX>()?.IsSpawning!=true));
            var run=RunSession.Current;Assert.That(run.Player.Definition.PlayerId,Is.EqualTo(ids[c]));
            var layout=Object.FindFirstObjectByType<GameplayPixelLayoutController>();
            var controls=Object.FindFirstObjectByType<RunControlsUI>();
            var cases=c<5?new[]{new Vector3Int(360,640,0),new Vector3Int(720,1280,0),new Vector3Int(1080,1920,0),new Vector3Int(1080,2400,1)}:new[]{new Vector3Int(720,1280,0)};
            foreach(var size in cases)
            {
                GameplayPixelLayoutController.ValidationSafeArea=null;Size(size.x,size.y);
                yield return Until(()=>UnityEngine.Device.Screen.width==size.x&&UnityEngine.Device.Screen.height==size.y);
                GameplayPixelLayoutController.ValidationSafeArea=size.z==1?new Rect(24,96,size.x-48,size.y-216):(Rect?)null;
                yield return Wait(.45f);Canvas.ForceUpdateCanvases();
                var errors=GameplayPixelLayoutValidator.Validate(layout,out var report);Assert.That(errors,Is.Empty,report);
                var camera = Camera.main.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
                Assert.That(camera.refResolutionX, Is.EqualTo(360), zones[c]);
                Assert.That(camera.refResolutionY, Is.EqualTo(640), zones[c]);
                ValidateControls(layout,controls,ids[c]);
                string key=zones[c]+"-"+ids[c]+"-"+size.x+"x"+size.y+(size.z==1?"-safe":"");
                File.WriteAllText(Root+"/QA/"+key+".txt",report+"\nApproved shared controls, pixel scale, centered separate icon, margins and live wave label pass.\n");
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Root+"/Preview/"+key+".png"));yield return Wait(.2f);
            }
            controls.SettingsButton.onClick.Invoke();yield return null;
            Assert.That(controls.IsModalOpen,Is.True);Assert.That(Time.timeScale,Is.Zero);controls.Close();yield return null;
            Assert.That(Time.timeScale,Is.EqualTo(1));
            var buttons=controls.GameplayCanvas.GetComponentsInChildren<Button>();
            Assert.That(buttons.Any(b=>b.name=="CombatGuide"),Is.False);
            var bomb=buttons.Single(b=>b.name=="Bomb");int stock=run.Charges(ConsumableKind.Bomb);
            bomb.onClick.Invoke();yield return null;Assert.That(run.Board.IsSelectingTarget,Is.True);
            bomb.onClick.Invoke();yield return null;Assert.That(run.Board.IsSelectingTarget,Is.False);Assert.That(run.Charges(ConsumableKind.Bomb),Is.EqualTo(stock));
            run.Player.TryTakeDamage(25);yield return null;
            var potion=buttons.Single(b=>b.name=="HealthPotion");stock=run.Charges(ConsumableKind.HealthPotion);
            potion.onClick.Invoke();yield return null;Assert.That(run.Charges(ConsumableKind.HealthPotion),Is.EqualTo(stock-1));
            var controller=run.Player.GetComponent<PlayerAbilityController>();var energy=run.Player.GetComponent<PlayerAbilityEnergy>();
            energy.AddEnergy(1000);yield return Wait(.4f);
            var view=Object.FindFirstObjectByType<StoneAbilityButtonView>();Assert.That(view.IsRaised,Is.True);
            Assert.That(view.Glow.color.a,Is.Zero,"Ready reveals the full-color icon");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Root+"/Preview/"+zones[c]+"-"+ids[c]+"-ready.png"));yield return Wait(.2f);
            Time.timeScale=0;var position=view.Slab.anchoredPosition;var alpha=view.Glow.color.a;yield return Wait(.15f);
            Assert.That(view.Slab.anchoredPosition,Is.EqualTo(position));Assert.That(view.Glow.color.a,Is.EqualTo(alpha));Time.timeScale=1;
            bool hadMotion=PlayerPrefs.HasKey(PresentationPreferences.ReducedMotionKey);int oldMotion=PlayerPrefs.GetInt(PresentationPreferences.ReducedMotionKey);
            try
            {
                PlayerPrefs.SetInt(PresentationPreferences.ReducedMotionKey,1);yield return null;yield return null;
                Assert.That(view.Slab.anchoredPosition,Is.EqualTo(Vector2.zero));Assert.That(view.Glow.color.a,Is.Zero,"Ready reveals the full-color icon");
            }
            finally{if(hadMotion)PlayerPrefs.SetInt(PresentationPreferences.ReducedMotionKey,oldMotion);else PlayerPrefs.DeleteKey(PresentationPreferences.ReducedMotionKey);}
            int charge=energy.CurrentEnergy;buttons.Single(b=>b.name=="AbilityButton").onClick.Invoke();yield return null;
            Assert.That(energy.CurrentEnergy,Is.EqualTo(charge-controller.RequiredEnergy));
            float settleDeadline=Time.realtimeSinceStartup+90;
            while (!run.Continuation.CanCapture)
            {
                // Editor resizing can pause the Game view after an accepted cast.
                // Use the real Resume event, without releasing any board locks.
                if (Application.isBatchMode && Time.timeScale == 0 && controls.IsModalOpen)
                    GameplayPixelLayoutTests.BattleHudReady();
                if (Time.realtimeSinceStartup >= settleDeadline)
                    Assert.Fail($"{ids[c]} in {zones[c]} after cast. Board ready={run.Board.CanCaptureContinuation}, " +
                        $"busy={run.Board.IsBusy}, waves ready={run.Waves.CanCaptureContinuation}, " +
                        $"waves active={run.Waves.IsWaveActive}, clock blocked={run.MoveClock.IsBlockingWaveProgression}, " +
                        $"finished={run.IsFinished}, timeScale={Time.timeScale}, modal={controls.IsModalOpen}.");
                yield return null;
            }
            profile.Dispose();selection.Dispose();profile=null;selection=null;
        }
        yield return new ExitPlayMode();
    }
    static void ValidateControls(GameplayPixelLayoutController layout,RunControlsUI controls,string character)
    {
        var buttons=controls.GameplayCanvas.GetComponentsInChildren<Button>();
        var supply=buttons.Where(b=>b.name=="Bomb"||b.name=="HealthPotion").Select(b=>b.image).ToArray();
        var view=Object.FindFirstObjectByType<StoneAbilityButtonView>();Assert.That(view,Is.Not.Null);
        var plate=view.Slab.GetComponent<Image>();
        Assert.That(plate.sprite.name,Is.EqualTo("AbilityButtonSilver"));
        Assert.That(controls.SettingsButton.image.sprite.name,Is.EqualTo("SettingsButtonSilver"));
        Assert.That(supply.Length, Is.EqualTo(2));
        Assert.That(supply.All(im=>im.sprite.name=="PowerUpTileSilver"),Is.True);
        CollectionAssert.AreEqual(File.ReadAllBytes("ArtSource/SilverRoyalRelicUI/Production/Inputs/AbilityButtonSilver.png"),
            File.ReadAllBytes(AssetDatabase.GetAssetPath(plate.sprite)), "Ability uses the hand-edited gold-diamond plate");
        foreach (var holder in supply)
            CollectionAssert.AreEqual(File.ReadAllBytes("ArtSource/SilverRoyalRelicUI/UserEditedLargeControls/Inputs/PowerUpTileSilver_Large.png"),
                File.ReadAllBytes(AssetDatabase.GetAssetPath(holder.sprite)), "Both supplies use the hand-edited gold-diamond holder");
        Assert.That(controls.SettingsButton.image.sprite.rect.size,Is.EqualTo(new Vector2(84,84)));
        foreach(var im in supply)Assert.That(im.sprite.rect.size,Is.EqualTo(new Vector2(105,105)));
        // At HD the 2x compact grid gives a 140px holder. Choosing the
        // 1x large version by physical width alone gave only 105px here.
        bool compact = Screen.width <= 720;
        if (Screen.width == 720) Assert.AreEqual(2, layout.Current.Scale);
        foreach(var im in supply.Concat(new[]{plate,controls.SettingsButton.image,view.Engraving}))
        {
            Assert.That(im.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
            // The new source canvases already contain the approved enlargement.
            // Assert their actual display density independently of layout helpers.
            float requested = supply.Contains(im) || im==controls.SettingsButton.image ?
                (compact ? 2f/3f : 1) : 1;
            Assert.That(Bounds(im).width/im.sprite.rect.width,Is.EqualTo(layout.Current.Scale*requested).Within(.001));
            Assert.That(Bounds(im).height/im.sprite.rect.height,Is.EqualTo(layout.Current.Scale*requested).Within(.001));
            Assert.That(Bounds(im).xMin,Is.EqualTo(Mathf.Round(Bounds(im).xMin)).Within(.001));
            Assert.That(Bounds(im).yMin,Is.EqualTo(Mathf.Round(Bounds(im).yMin)).Within(.001));
        }
        Assert.That(view.Engraving.transform.parent,Is.EqualTo(view.Slab));Assert.That(view.Engraving.raycastTarget,Is.False);
        Assert.That(view.Engraving.sprite,Is.SameAs(RunSession.Current.Player.GetComponent<PlayerAbilityController>().ActiveAbility.StoneEngraving));
        if(character=="skeleton")Assert.That(view.Engraving.sprite.name,Is.EqualTo("RattleBonesAbilityIcon"));
        var icon=view.Engraving.sprite;var p=icon.texture.GetPixels32();var occupied=Enumerable.Range(0,p.Length).Where(i=>p[i].a>0).ToArray();
        float cx=(occupied.Min(i=>i%icon.texture.width)+occupied.Max(i=>i%icon.texture.width)+1)*.5f;
        float cy=(occupied.Min(i=>i/icon.texture.width)+occupied.Max(i=>i/icon.texture.width)+1)*.5f;
        var pos=view.Engraving.rectTransform.anchoredPosition;
        Assert.That(pos.x+cx-icon.rect.width*.5f,Is.EqualTo(0).Within(.51),"Visible icon horizontally centered");
        Assert.That(pos.y+cy-icon.rect.height*.5f,Is.EqualTo(-3).Within(.51),"Visible icon centered in inset");
        foreach(var im in supply)Assert.That(Bounds(im).Overlaps(Bounds(plate)),Is.False,"Supply/ability margin");
        var wave=layout.TopHud.Find("WaveTracker").GetComponent<Image>();
        Assert.That(wave.sprite.name,Is.EqualTo("ScoreFrameSlim"));
        Assert.That(wave.sprite.rect.size,Is.EqualTo(new Vector2(182,38)));
        Assert.That(wave.transform.Find("SharedWavePendant")?.gameObject.activeSelf??false,Is.False,"No duplicate skull");
        Assert.That(Bounds(wave).Overlaps(Bounds(controls.SettingsButton.image)),Is.False);
        var hud=wave.GetComponent<CrystalResonanceHud>();
        Assert.That(hud,Is.Not.Null);
        var label=wave.GetComponentsInChildren<TMP_Text>().Single(t=>t.text.Contains("SCORE"));
        label.ForceMeshUpdate();
        string score=RunSession.Current.Resonance.RunScore.ToString("N0");
        Assert.That(label.GetParsedText(),Is.EqualTo("SCORE "+score));
        var resonance = RunSession.Current.Resonance;
        var saved = resonance.State.Copy();
        try
        {
            var fiveDigits = saved.Copy();
            fiveDigits.score = 99999;
            resonance.Restore(fiveDigits);
            label.ForceMeshUpdate();
            Assert.That(label.GetParsedText(), Is.EqualTo("SCORE 99,999").Or.EqualTo("99,999 PTS"), "display the exact score and its unit");
            Assert.That(label.textBounds.min.x, Is.GreaterThanOrEqualTo(label.rectTransform.rect.xMin - .1f));
            Assert.That(label.textBounds.max.x, Is.LessThanOrEqualTo(label.rectTransform.rect.xMax + .1f),
                "five score digits fit the native plaque");
            var frame = Bounds(wave);
            var track = GameplayPixelLayoutController.ScreenRect((RectTransform)wave.transform.Find("ResonanceTrack"));
            var crystal = GameplayPixelLayoutController.ScreenRect((RectTransform)wave.transform.Find("ResonanceStoryCrystal"));
            float pixel = track.height / 7f;
            Assert.That(track.xMin - frame.xMin, Is.GreaterThanOrEqualTo(12*pixel - .1f));
            Assert.That(track.yMin - frame.yMin, Is.GreaterThanOrEqualTo(6*pixel - .1f));
            Assert.That(crystal.xMin - track.xMax, Is.GreaterThanOrEqualTo(7*pixel - .6f));
            Assert.That(frame.xMax - crystal.xMax, Is.GreaterThanOrEqualTo(8*pixel - .6f));
            Assert.That(crystal.center.y, Is.EqualTo(frame.center.y).Within(.1f));
            var camera = label.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : label.canvas.worldCamera;
            Vector2 inkTop = RectTransformUtility.WorldToScreenPoint(camera, label.rectTransform.TransformPoint(label.textBounds.max));
            Vector2 inkBottom = RectTransformUtility.WorldToScreenPoint(camera, label.rectTransform.TransformPoint(label.textBounds.min));
            Assert.That(frame.yMax - inkTop.y, Is.GreaterThanOrEqualTo(4*pixel - .1f));
            Assert.That(inkBottom.y - track.yMax, Is.GreaterThanOrEqualTo(2*pixel - .1f));
        }
        finally { resonance.Restore(saved); }
        Assert.That(wave.transform.Find("ResonanceTrack"),Is.Not.Null);
        // Requested large-phone sizes, fixed compact fallback, and precise rail
        // joins are independent of the production helper's implementation.
        float expected = compact ? 1 : 1.5f;
        Assert.That(Bounds(controls.SettingsButton.image).size,Is.EqualTo(Vector2.one*56*expected*layout.Current.Scale));
        foreach(var im in supply)
        {
            Assert.That(Bounds(im).size,Is.EqualTo(Vector2.one*70*expected*layout.Current.Scale));
            var iconRect=im.transform.Find("Icon") as RectTransform;
            var ib=GameplayPixelLayoutController.ScreenRect(iconRect);
            Assert.That(Vector2.Distance(ib.center,Bounds(im).center),Is.LessThan(.8f));
            var supplySprite=iconRect.GetComponent<Image>().sprite;
            float texel=Mathf.Max(1,Mathf.FloorToInt(48*expected*layout.Current.Scale/Mathf.Max(supplySprite.rect.width,supplySprite.rect.height)+.00001f));
            Assert.That(ib.size.x,Is.EqualTo(supplySprite.rect.width*texel).Within(.01f));
            Assert.That(ib.size.y,Is.EqualTo(supplySprite.rect.height*texel).Within(.01f));
            var count=im.transform.Find("CountBacking") as RectTransform;
            var cb=GameplayPixelLayoutController.ScreenRect(count);
            Assert.That(Bounds(im).Contains(cb.min)&&Bounds(im).Contains(cb.max),Is.True,"Count stays inside holder");
            var hint=layout.BottomHud.Find("ConsumableHint") as RectTransform;
            if(hint.gameObject.activeInHierarchy)Assert.That(Bounds(im).Overlaps(GameplayPixelLayoutController.ScreenRect(hint)),Is.False,"Holder clears HUD caption");
        }
        Assert.That(wave.enabled, Is.True);
        Assert.That(wave.type, Is.EqualTo(Image.Type.Sliced));
        Assert.That(wave.sprite.border, Is.EqualTo(new Vector4(12,9,12,9)));
        Assert.That(Bounds(wave).height, Is.EqualTo(38 * Mathf.Max(1, Mathf.RoundToInt(expected*layout.Current.Scale))).Within(.01));
        var board=RunSession.Current.Board.GetComponentsInChildren<SpriteRenderer>().Where(s=>s.name.StartsWith("CellTile"));
        foreach(var tile in board)
        {var lo=Camera.main.WorldToScreenPoint(tile.bounds.min);var hi=Camera.main.WorldToScreenPoint(tile.bounds.max);var b=Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
         foreach(var im in supply.Concat(new[]{plate,controls.SettingsButton.image,wave}))Assert.That(Bounds(im).Overlaps(b),Is.False,"Control covers board");}
    }
}
