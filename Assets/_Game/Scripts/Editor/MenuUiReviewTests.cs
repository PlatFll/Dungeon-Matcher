using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

public sealed class MenuUiReviewTests
{
    private IDisposable profile, selection;
    private string output;
    [UnitySetUp] public IEnumerator SetUp()
    {
        EditorUtility.audioMasterMute = true;
        typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{new Vector2Int(1080,1920)});
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        output = Path.GetFullPath(".utmp/MenuUI/" + (Resources.Load<Sprite>("UI/GlobalMenu/Hall") == null ? "before" : "after"));
        Directory.CreateDirectory(output);
        string path = Path.Combine(output, "profile-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, JsonUtility.ToJson(new AccountSave { gold=100, potions=3, bombs=3, equipPotions=true, equipBombs=true }));
        profile=AccountProgression.UseDisposableProfile(path);
        Assert.IsTrue(AccountProgression.Current.RememberLesson(DungeonTutorial.LessonId));
        selection=CharacterSelectionSettings.UseTemporarySelection("skeleton");
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        GlobalMenuPixelRoot.ValidationSafeArea=null;
        GameplayPixelLayoutController.ValidationSafeArea=null;
        Time.timeScale=1; SceneManager.LoadScene("MainMenu"); yield return null;
        profile?.Dispose(); selection?.Dispose();
        RunLaunchOptions.StartingZone=null;
        yield return new ExitPlayMode();
    }
    private static readonly string[] HomePressButtons = { "PlayButton", "MenuSettings" };

    [UnityTest] public IEnumerator WholeButtonPressKeepsIconAndLabelWithTheFrame([ValueSource(nameof(HomePressButtons))] string buttonName)
    {
        bool reduced = PresentationPreferences.ReducedMotion;
        int oldRate = Time.captureFramerate;
        try
        {
            PresentationPreferences.SetReducedMotion(false);
            Time.captureFramerate = 60;
            SceneManager.LoadScene("MainMenu");
            yield return new WaitForSecondsRealtime(.4f);
            var button = GameObject.Find(buttonName).GetComponent<Button>();
            var face = (RectTransform)button.transform;
            var label = button.GetComponentInChildren<TMP_Text>();
            Image icon = button.GetComponentsInChildren<Image>().Single(i => i.name == "ActionIcon");
            var layers = new Graphic[] { button.image, icon, label };
            var tap = new PointerEventData(EventSystem.current) { pointerId = 17 };
            Canvas.ForceUpdateCanvases();
            var rest = layers.Select(g => PaintedBounds(g, face)).ToArray();
            Assert.That(rest.All(b => b.width > 0 && b.height > 0));
            var corners = new Vector3[4];
            face.GetWorldCorners(corners);
            string evidence = Environment.GetEnvironmentVariable("DM_BUTTON_PRESS_CAPTURE");
            void Capture(string name)
            {
                if (!string.IsNullOrEmpty(evidence))
                    ScreenCapture.CaptureScreenshot(Path.Combine(evidence, name + ".png"));
            }
            Capture("00-rest");
            yield return null;
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerDownHandler);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var pressed = layers.Select(g => PaintedBounds(g, face)).ToArray();
            for (int i = 0; i < layers.Length; i++)
            {
                Assert.That(pressed[i].width / rest[i].width, Is.EqualTo(.9f).Within(.005f), layers[i].name);
                Vector2 aligned = (rest[i].center - rest[0].center) * .9f;
                Assert.That(Vector2.Distance(pressed[i].center - pressed[0].center, aligned),
                    Is.LessThan(.15f), layers[i].name + " shares the face's center");
            }
            Assert.That(pressed[0].center.y, Is.LessThan(rest[0].center.y - .9f));
            var heldCorners = new Vector3[4];
            face.GetWorldCorners(heldCorners);
            CollectionAssert.AreEqual(corners, heldCorners, "Touch target stays at its rest position");
            Capture("01-held");
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(PaintedBounds(icon, face).width, Is.EqualTo(pressed[1].width).Within(.05f));

            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerUpHandler);
            float widest = 0;
            // The rebound uses unscaled time. Editor test frames may run much faster than the capture rate.
            float releaseEnd = Time.unscaledTime + .25f;
            for (int i = 0; Time.unscaledTime < releaseEnd; i++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                widest = Mathf.Max(widest, PaintedBounds(label, face).width);
                Capture("release-" + i.ToString("D2"));
            }
            Assert.That(widest, Is.GreaterThan(rest[2].width * 1.005f), "Lettering pops past rest on release");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(PaintedBounds(label, face).width, Is.EqualTo(rest[2].width).Within(.05f));

            // Down and up in one tick still paint a pressed frame.
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerUpHandler);
            Canvas.ForceUpdateCanvases();
            Assert.That(PaintedBounds(label, face).width, Is.EqualTo(pressed[2].width).Within(.05f));

            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerExitHandler);
            tap.dragging = true;
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(PaintedBounds(icon, face).width, Is.EqualTo(rest[1].width).Within(.05f));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));

            PresentationPreferences.SetReducedMotion(true);
            tap.dragging = false;
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerDownHandler);
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < layers.Length; i++)
                Assert.That(PaintedBounds(layers[i], face), Is.EqualTo(rest[i]), "Reduced Motion " + layers[i].name);
            Assert.That(button.image.canvasRenderer.GetMesh().colors32[0].r, Is.LessThan(255));
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerUpHandler);
        }
        finally
        {
            Time.captureFramerate = oldRate;
            PresentationPreferences.SetReducedMotion(reduced);
        }
    }

    private static Rect PaintedBounds(Graphic layer, RectTransform face)
    {
        var mesh = layer.canvasRenderer.GetMesh();
        Assert.That(mesh, Is.Not.Null, layer.name);
        // TMP's buffer can have unused capacity after a label changes.
        int count = layer is TMP_Text text ? text.textInfo.meshInfo[0].vertexCount : mesh.vertexCount;
        Assert.That(count, Is.GreaterThan(0), layer.name);
        var vertices = mesh.vertices;
        Vector2 Point(int i) => face.InverseTransformPoint(layer.transform.TransformPoint(vertices[i]));
        Vector2 min = Point(0), max = min;
        for (int i = 1; i < count; i++)
        {
            Vector2 p = Point(i);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    [UnityTest] public IEnumerator MenuSoundAndReceiptsFollowProductionControls()
    {
        bool muted = AudioPreferences.SfxMuted;
        try
        {
            AudioPreferences.SetSfxMuted(false);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            var account = AccountProgression.Current;
            var card = Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog").Upgrades.First(c => c != null);
            string priorRun = account.BeginRun("skeleton");
            Assert.True(account.RememberCardOffer(new[] { card }, 1));
            Assert.True(account.FinalizeRun(priorRun, "Defeat"));
            Assert.True(account.HasDiscoveredCard(card.UpgradeId));
            Click("ShopButton");
            var player = Object.FindFirstObjectByType<MenuSoundPlayer>();
            Assert.NotNull(player);
            var voices = player.GetComponents<AudioSource>();
            Assert.True(voices.Any(v => v.clip != null && v.clip.name.StartsWith("Press")));
            var shop = Object.FindFirstObjectByType<ShopMenuController>();
            var first = shop.GetComponentInChildren<ScrollRect>().content.GetChild(0).Find("Contents");
            var buy = first.Find("Buy").GetComponent<Button>();
            var equip = first.Find("Equip").GetComponent<Button>();
            int price = SupplyCatalog.Price(ConsumableKind.HealthPotion);
            int oldStock = account.Owned(ConsumableKind.HealthPotion);
            int oldGold = account.Gold;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(buy.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(oldGold, account.Gold);
            ExecuteEvents.Execute(buy.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(buy.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(oldGold - price, account.Gold);
            Assert.AreEqual(oldStock + 1, account.Owned(ConsumableKind.HealthPotion));
            Assert.AreEqual($"-{price} GOLD", shop.GetComponentsInChildren<TMP_Text>().Single(t=>t.name=="GoldSpent").text);
            Assert.True(first.Find("Details/Owned").GetComponent<TMP_Text>().text.Contains("+1"));
            var coinVoice = voices.Single(v => v.clip != null && v.clip.name == "Coin");
            yield return Until(() => coinVoice.timeSamples > 0);
            AudioPreferences.SetSfxMuted(true);
            Assert.True(voices.All(v => !v.isPlaying));
            equip.OnPointerClick(pointer);
            Assert.False(account.Equipped(ConsumableKind.HealthPotion));
            Assert.True(voices.All(v => !v.isPlaying));
            AudioPreferences.SetSfxMuted(false);
            equip.OnPointerClick(pointer);
            Assert.True(account.Equipped(ConsumableKind.HealthPotion));
            Assert.True(voices.Any(v => v.clip != null && v.clip.name == "Socket"));
            for (int i = 0; i < oldGold / price && buy.interactable; i++) buy.OnPointerClick(pointer);
            Assert.False(buy.interactable);
            int remaining = account.Gold;
            int remainingStock = account.Owned(ConsumableKind.HealthPotion);
            buy.OnPointerClick(pointer);
            Assert.AreEqual(remaining, account.Gold);
            Assert.AreEqual(remainingStock, account.Owned(ConsumableKind.HealthPotion));
            Assert.That(buy.GetComponentInChildren<TMP_Text>().text, Does.StartWith("Need"));
            shop.GetComponentsInChildren<Button>().Single(b => b.name == "Back").OnPointerClick(pointer);
            yield return Until(() => !shop.gameObject.activeInHierarchy);
            Click("CharactersButton");
            yield return null; // Let the newly opened chamber place its roster before the next touch.
            Click("BardleyButton");
            Click("CardsTab");
            yield return null;
            Click(card.UpgradeId);
            Assert.That(GameObject.Find("HowCardsWork").GetComponent<TMP_Text>().text, Does.Contain(card.DisplayTitle));
            Click("SortCards");
            yield return null;
            Click(card.UpgradeId);
            Assert.That(GameObject.Find("HowCardsWork").GetComponent<TMP_Text>().text, Does.Contain("Upgrades"));
            Click("SpecialGemsTab");
            var shape = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "LShape");
            shape.OnPointerClick(pointer);
            Assert.AreEqual("L", GameObject.Find("SetupShape").GetComponent<TMP_Text>().text);
            Assert.True(voices.Any(v => v.clip != null && v.clip.name == "Page"));
        }
        finally { AudioPreferences.SetSfxMuted(muted); }
    }

    [UnityTest] public IEnumerator OptionsLowersAndRestoresThePlayingMenuTrack()
    {
        SceneManager.LoadScene("MainMenu");
        yield return new WaitForSecondsRealtime(1f);
        var track = BackgroundMusicPlayer.Instance.GetComponents<AudioSource>().Single(s => s.isPlaying);
        float volume = track.volume;
        bool muted = AudioPreferences.MusicMuted;
        Click("MenuSettings");
        yield return new WaitForSecondsRealtime(.35f);
        Assert.That(track.isPlaying, Is.True);
        Assert.That(track.volume, Is.EqualTo(volume * .4f).Within(.0001f));
        Click("CloseMenuSettings");
        yield return Until(() => !GameObject.Find("MenuSettingsOverlay"));
        yield return new WaitForSecondsRealtime(.35f);
        Assert.That(track.isPlaying, Is.True);
        Assert.That(track.volume, Is.EqualTo(volume).Within(.0001f));
        Assert.That(AudioPreferences.MusicMuted, Is.EqualTo(muted));
    }

    [UnityTest] public IEnumerator HomeNavigationPreferencesAndSavedRunContinue()
    {
        SceneManager.LoadScene("MainMenu");yield return new WaitForSecondsRealtime(.6f);
        var menu=Object.FindFirstObjectByType<MainMenuController>();
        Click("CharactersButton");yield return null;Assert.That(Object.FindFirstObjectByType<CharacterSelectMenuController>(),Is.Not.Null);
        menu.ShowHome();
        // Immediate pages no longer create a slide shield. Let the re-enabled
        // home canvas register its hit areas before the next pointer event.
        yield return null;
        yield return Until(()=>GameObject.Find("NavigationInputShield")==null);
        Click("ShopButton");yield return null;Assert.That(Object.FindFirstObjectByType<ShopMenuController>(),Is.Not.Null);
        yield return Until(()=>GameObject.Find("NavigationInputShield")==null);
        menu.ShowHome();
        yield return null;
        menu.ShowGemMastery();yield return null;Assert.That(GameObject.Find("SpecialGemBuild"),Is.Not.Null);
        menu.ShowHome();
        yield return null;
        yield return Until(()=>GameObject.Find("NavigationInputShield")==null);
        bool music=AudioPreferences.MusicMuted,sfx=AudioPreferences.SfxMuted,vibration=AudioPreferences.VibrationMuted,motion=PresentationPreferences.ReducedMotion;
        try
        {
            Click("MenuSettings");yield return new WaitForSecondsRealtime(.3f);
            var dimHits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=new Vector2(2,2)},dimHits);
            Assert.That(dimHits.Count,Is.GreaterThan(0));
            Assert.That(dimHits[0].gameObject.name,Is.EqualTo("MenuSettingsOverlay"),"modal covers the full screen outside inset HomeScreen");
            yield return Shot("menu-settings");
            Click("Music");Assert.That(AudioPreferences.MusicMuted,Is.EqualTo(!music));
            Click("SFX");Assert.That(AudioPreferences.SfxMuted,Is.EqualTo(!sfx));
            Click("Vibration");Assert.That(AudioPreferences.VibrationMuted,Is.EqualTo(!vibration));
            Click("ReducedMotion");Assert.That(PresentationPreferences.ReducedMotion,Is.EqualTo(!motion));
            Click("CloseMenuSettings");yield return null;Assert.That(GameObject.Find("MenuSettingsOverlay"),Is.Null);
        }
        finally
        {
            AudioPreferences.SetMusicMuted(music);AudioPreferences.SetSfxMuted(sfx);
            AudioPreferences.SetVibrationMuted(vibration);PresentationPreferences.SetReducedMotion(motion);
        }
        Click("PlayButton");
        yield return Until(()=>RunSession.Current!=null && RunSession.Current.Continuation?.CanCapture==true && RunSession.Current.Waves.IsWaveActive);
        Assert.That(RunSession.Current.Zone.Definition.zoneId,Is.EqualTo("dungeon"));
        Assert.That(GameObject.Find("TestingZonePicker"),Is.Null,"normal Play goes straight to the Dungeon");
        string id=AccountProgression.Current.ActiveRun.id;
        yield return Until(()=>GameObject.Find("EntryInputShield")==null);
        Click("Settings");yield return null;
        Click("Retry");yield return null;Assert.AreEqual("TAP TO RETRY",GameObject.Find("Retry").GetComponentInChildren<TMP_Text>().text);Assert.That(Time.timeScale,Is.Zero);
        Assert.That(GameObject.Find("Suspend"),Is.Not.Null);
        Click("Suspend");yield return Until(()=>Object.FindFirstObjectByType<MainMenuController>()!=null);
        yield return new WaitForSecondsRealtime(.3f);
        AssertHomeButtonGroups();
        yield return Shot("saved-run");
        Assert.That(AccountProgression.Current.ActiveRun.id,Is.EqualTo(id));
        Click("EndSavedRun");
        Assert.AreEqual("TAP TO END RUN",GameObject.Find("EndSavedRun").GetComponentInChildren<TMP_Text>().text);
        Assert.IsNull(GameObject.Find("EndRunConfirmation"));
        Assert.AreEqual(id,AccountProgression.Current.ActiveRun.id);
        Click("PlayButton");yield return Until(()=>RunSession.Current!=null&&RunSession.Current.Continuation.CanCapture&&RunSession.Current.Waves.IsWaveActive);
        Assert.IsFalse(RunSession.Current.GetComponent<RunControlsUI>().IsModalOpen,"Continue returns directly to play");
        Assert.That(AccountProgression.Current.ActiveRun.id,Is.EqualTo(id));Assert.That(Time.timeScale,Is.EqualTo(1));
        yield return Until(()=>GameObject.Find("EntryInputShield")==null);
        Click("Settings");yield return null;
        Click("Suspend"); yield return Until(()=>Object.FindFirstObjectByType<MainMenuController>()!=null);
        yield return new WaitForSecondsRealtime(.3f);
        var account=AccountProgression.Current;
        int gold=account.Gold, reward=account.PreviewReward("End Run").Total;
        Click("EndSavedRun"); Assert.AreEqual(id,account.ActiveRun.id);
        Click("EndSavedRun"); yield return null;
        Assert.IsNull(account.ActiveRun);
        Assert.AreEqual(gold+reward,account.Gold);
        Assert.IsNull(GameObject.Find("EndSavedRun"));

    }
    [UnityTest] public IEnumerator NativeMenuLayoutsFitSafeAreasAndEveryPlayable()
    {
        SceneManager.LoadScene("MainMenu");yield return new WaitForSecondsRealtime(.4f);
        foreach(var size in new[]{new Vector2Int(1080,1920),new Vector2Int(1080,2400),new Vector2Int(720,1280)})
        {
            typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size});
            yield return Until(()=>Screen.width==size.x&&Screen.height==size.y);
            GlobalMenuPixelRoot.ValidationSafeArea=new Rect(0,40,size.x,size.y-80);
            yield return new WaitForSecondsRealtime(.6f);
            AssertHomeButtonGroups();
            ValidateNativeStage();yield return Shot(size.y+"-safe-area");
            Click("MenuSettings");yield return new WaitForSecondsRealtime(.2f);
            ValidateApprovedSettings(false);yield return Shot(size.y+"-home-settings-safe-area");
            Click("CloseMenuSettings");yield return null;
        }
        GlobalMenuPixelRoot.ValidationSafeArea=null;
        foreach(string id in new[]{"skeleton","bardley",CharacterSelectionSettings.GideonPlayerId,CharacterSelectionSettings.MinotaurPlayerId,CharacterSelectionSettings.KoboldPlayerId})
        {
            selection.Dispose();selection=CharacterSelectionSettings.UseTemporarySelection(id);
            Object.FindFirstObjectByType<MainMenuController>().ShowHome();yield return new WaitForSecondsRealtime(.3f);
            var actor=GameObject.Find("MenuCharacter").GetComponent<Image>();
            Assert.That(actor.sprite,Is.Not.Null);Assert.That(actor.rectTransform.rect.size,Is.EqualTo(actor.sprite.rect.size));
            ValidateNativeStage();yield return Shot("hero-"+id);
        }
    }
    [UnityTest] public IEnumerator TappingCombatDetailsExplainsOnlyTheSelectedSubject()
    {
        SceneManager.LoadScene("Game");
        yield return Until(()=>RunSession.Current?.Continuation?.CanCapture==true && RunSession.Current.Waves.IsWaveActive);
        var run=RunSession.Current;
        yield return Until(()=>!DungeonEntryTransition.HoldsFirstFormation && !Object.FindObjectsByType<EnemyLifecycleVFX>(FindObjectsSortMode.None).Any(v=>v.IsSpawning));
        var slot=Object.FindObjectsByType<EnemySlotUI>(FindObjectsSortMode.None).First(v=>v.CurrentEnemy!=null);
        var enemy=slot.CurrentEnemy;
        var inspect=slot.transform.Find("InspectEnemy").GetComponent<Button>();
        Click(inspect);
        yield return null;
        void Verify(string title,string description)
        {
            Assert.AreEqual(0,Time.timeScale);
            Assert.IsTrue(run.Board.IsExternalInputBlocked);
            var stage=GameObject.Find("InspectionStage");
            Assert.NotNull(stage.transform.Find("Panel/CrownedCrest"));
            Assert.AreEqual(title,stage.transform.Find("Panel/SettingsHeading").GetComponent<TMP_Text>().text);
            var body=stage.transform.Find("Panel/DetailText").GetComponent<TMP_Text>();
            body.ForceMeshUpdate();
            Assert.AreEqual(description,body.text);
            Assert.IsFalse(body.isTextTruncated);
            Assert.That(body.fontSize,Is.GreaterThanOrEqualTo(18f),"Description must be comfortably readable at the reference phone size.");
            Assert.AreEqual(1,stage.GetComponentsInChildren<Button>().Length);
        }
        Verify(enemy.Definition.DisplayName,CombatGuide.Enemy(enemy));
        yield return Shot("inspection-enemy");
        Click("CloseDetail");yield return null;
        var burn=Resources.Load<PlayerStatusDefinition>("PlayerStatuses/Burn");
        var sapped=Resources.Load<PlayerStatusDefinition>("PlayerStatuses/Sapped");
        var slippery=Resources.Load<PlayerStatusDefinition>("PlayerStatuses/Slippery");
        run.Player.Statuses.Apply(slippery,enemy);
        run.Player.Statuses.Apply(burn,enemy);
        run.Player.Statuses.Apply(sapped,enemy);
        yield return null;yield return null;
        var badges=Object.FindFirstObjectByType<PlayerStatusPanel>().StatusRoot.GetComponentsInChildren<Button>();
        foreach(var effect in new[]{sapped,burn,slippery})
        {
            Click(badges.Single(b=>b.image.sprite==CombatStatusStrip.Icon(effect.kind.ToString())));
            yield return null;
            Verify(effect.displayName,effect.description);
            if(effect==sapped)yield return Shot("inspection-status");
            Click("CloseDetail");yield return null;
        }
        enemy.GrantFortified(1);
        yield return null;yield return null;
        var fort=enemy.GetComponent<EnemyUnifiedIntentView>().Statuses.GetComponentsInChildren<Button>()
            .Single(b=>b.image.sprite==CombatStatusStrip.Icon("Fortified"));
        Click(fort); yield return null;
        Assert.AreEqual("Fortified",GameObject.Find("SettingsHeading").GetComponent<TMP_Text>().text);
        StringAssert.Contains("pearl",GameObject.Find("DetailText").GetComponent<TMP_Text>().text);
        Click("CloseDetail");yield return null;
        Assert.AreEqual(1,Time.timeScale);
        Assert.IsFalse(run.Board.IsExternalInputBlocked);
    }
    private static void Click(string name)
    {
        var button=GameObject.Find(name)?.GetComponent<Button>();
        Assert.That(button,Is.Not.Null,name);
        Click(button);
    }
    private static void Click(Button button)
    {
        string name=button.name;
        Assert.That(button.interactable,Is.True,name);
        Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)button.transform;
        var canvas=button.GetComponentInParent<Canvas>().rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var pointer=new PointerEventData(EventSystem.current)
        {position=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Assert.That(hits.Count,Is.GreaterThan(0),name+" hit area");
        Assert.That(hits[0].gameObject.GetComponentInParent<Button>(),Is.EqualTo(button),name+" unobstructed hit area");
        ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    private static void ValidateNativeStage()
    {
        foreach(var stage in Object.FindObjectsByType<GlobalMenuPixelRoot>(FindObjectsSortMode.None))
        {
            var corners=new Vector3[4];((RectTransform)stage.transform).GetWorldCorners(corners);
            float ratio=(corners[3].x-corners[0].x)/((RectTransform)stage.transform).rect.width;
            Assert.That(ratio,Is.EqualTo(Mathf.Round(ratio)).Within(.001f),"integer native stage scale");
            foreach(var text in stage.GetComponentsInChildren<TMP_Text>())
            {text.ForceMeshUpdate();Assert.That(text.isTextTruncated,Is.False,text.name+": "+text.text);Assert.That(text.isTextOverflowing,Is.False,text.name+": "+text.text);}
            foreach(var image in stage.GetComponentsInChildren<Image>())
                if(image.sprite!=null)Assert.That(image.sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
            foreach(var button in stage.GetComponentsInChildren<Button>().Where(b=>b.name=="Music"||b.name=="SFX"||b.name=="ReducedMotion"||b.name=="Vibration"))
            {
                var text=button.transform.Find("Label").GetComponent<TMP_Text>();
                float step=16/ratio;
                float approvedSize=Mathf.Max(step,Mathf.Floor(22/step+.0001f)*step);
                Assert.That(text.fontSize,Is.EqualTo(approvedSize).Within(.01f),button.name+" uses approved 22-em rows at integer physical glyph scale");
                Assert.That(((RectTransform)button.transform).rect.size,Is.EqualTo(new Vector2(264,44)));
                Assert.That(AssetDatabase.GetAssetPath(button.image.sprite),Does.EndWith("/SettingsV2/Row.png"));
            }
        }
    }
    [UnityTest] public IEnumerator CaptureMenusAndPreservePause()
    {
        foreach (int height in new[]{1920,2400})
        {
            typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{new Vector2Int(1080,height)});
            yield return Until(()=>Screen.width==1080 && Screen.height==height);
            SceneManager.LoadScene("MainMenu"); yield return new WaitForSecondsRealtime(.7f);
            Assert.That(Object.FindFirstObjectByType<MainMenuController>(),Is.Not.Null);
            yield return Shot(height+"-main-menu");
            RunLaunchOptions.StartingZone="dungeon";
            SceneManager.LoadScene("Game");
            yield return Until(()=>RunSession.Current!=null && RunSession.Current.Continuation.CanCapture && RunSession.Current.Waves.IsWaveActive);
            // The second viewport resumes the attempt suspended by the first.
            Assert.IsFalse(RunSession.Current.GetComponent<RunControlsUI>().IsModalOpen);
            yield return new WaitForSecondsRealtime(.7f);
            var controls=Object.FindFirstObjectByType<RunControlsUI>();
            controls.OpenSettings(); yield return new WaitForSecondsRealtime(.3f);
            if(Resources.Load<Sprite>("UI/GlobalMenu/Panel")!=null)
                Assert.That(GameObject.Find("NativeSettingsStage"),Is.Not.Null,"capture the settings panel, not the continuation guide");
            Assert.That(Time.timeScale,Is.Zero); int tick=RunSession.Current.MoveClock.Tick;
            yield return Shot(height+"-settings");
            Assert.That(RunSession.Current.MoveClock.Tick,Is.EqualTo(tick));
            controls.Close(); yield return null; Assert.That(Time.timeScale,Is.EqualTo(1));
            Assert.That(RunSession.Current.SuspendToMenu(),Is.True); yield return null;
        }
    }
    private IEnumerator Shot(string name)
    {
        Canvas.ForceUpdateCanvases(); yield return new WaitForSecondsRealtime(.3f);
        if(Resources.Load<Sprite>("UI/GlobalMenu/Hall")!=null)ValidateNativeStage();
        File.WriteAllLines(Path.Combine(output,name+".text.txt"),Object.FindObjectsByType<GlobalMenuPixelRoot>(FindObjectsSortMode.None)
            .SelectMany(s=>s.GetComponentsInChildren<TMP_Text>()).Select(t=>$"{t.transform.parent.name}/{t.name}: em={t.fontSize}; rect={t.rectTransform.rect.size}; preferred={t.GetPreferredValues(t.text)}; text={t.text.Replace('\n',' ')}"));
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
        yield return new WaitForSecondsRealtime(.3f);
    }
    [UnityTest] public IEnumerator ApprovedSettingsAcrossAllZones()
    {
        foreach(string zone in new[]{"dungeon","magical-forest","drowned-court","ironvein-excavation","frostwake-peaks"})
        {
            string temporary=Path.Combine(output,"zone-"+Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(temporary,JsonUtility.ToJson(new AccountSave{potions=3,bombs=3,equipPotions=true,equipBombs=true}));
            using(AccountProgression.UseDisposableProfile(temporary))
            {
                RunLaunchOptions.StartingZone=zone;SceneManager.LoadScene("Game");
                yield return Until(()=>RunSession.Current?.Continuation?.CanCapture==true&&RunSession.Current.Waves.IsWaveActive);
                var controls=Object.FindFirstObjectByType<RunControlsUI>();
                foreach(var size in new[]{new Vector2Int(360,640),new Vector2Int(1080,2400)})
                {
                    typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size});
                    yield return Until(()=>Screen.width==size.x&&Screen.height==size.y);
                    GlobalMenuPixelRoot.ValidationSafeArea=size.x==1080?new Rect(24,96,1032,2184):new Rect(0,20,360,600);
                    // Screen size changes precede the camera/CanvasScaler/LateUpdate
                    // layout pass; test the settled physical touch target.
                    yield return new WaitForSecondsRealtime(.4f);
                    Click("Settings");yield return new WaitForSecondsRealtime(.3f);
                    Assert.That(Time.timeScale,Is.Zero);int tick=RunSession.Current.MoveClock.Tick;
                    ValidateApprovedSettings(true);yield return Shot(zone+"-settings-"+size.x);
                    Assert.That(RunSession.Current.MoveClock.Tick,Is.EqualTo(tick));
                    Click("Resume");yield return null;Assert.That(Time.timeScale,Is.EqualTo(1));
                }
                GlobalMenuPixelRoot.ValidationSafeArea=null;
                controls.OpenSettings();yield return null;Click("Quit");yield return null;
                Assert.AreEqual("TAP TO END RUN",GameObject.Find("Quit").GetComponentInChildren<TMP_Text>().text);
                Click("Resume");yield return null;
                SceneManager.LoadScene("MainMenu");yield return new WaitForSecondsRealtime(.2f);
            }
        }
    }

    private static void ValidateApprovedSettings(bool battle)
    {
        var stage=GameObject.Find(battle?"NativeSettingsStage":"SettingsStage").GetComponent<RectTransform>();
        var panel=(RectTransform)stage.Find("Panel");
        Assert.That(panel.rect.size,Is.EqualTo(new Vector2(304,battle?532:348)));
        Assert.That(panel.Find("CrownedCrest"),Is.Not.Null);
        foreach(var action in panel.GetComponentsInChildren<FramedActionContent>())
        {
            var button=action.GetComponent<Button>();var rect=(RectTransform)button.transform;
            var label=action.GetComponentInChildren<TMP_Text>();label.ForceMeshUpdate();
            var icon=action.transform.Find("ActionIcon").GetComponent<Image>();
            // Inspect the actual imported PNG alpha independently of the layout's authored bounds.
            var pixels=new Texture2D(2,2,TextureFormat.RGBA32,false);
            pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(icon.sprite)));
            int minX=pixels.width,minY=pixels.height,maxX=-1,maxY=-1;
            for(int y=0;y<pixels.height;y++)for(int x=0;x<pixels.width;x++)if(pixels.GetPixel(x,y).a>.5f)
            {minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
            var ir=icon.rectTransform;
            float left=ir.anchoredPosition.x+ir.rect.xMin+minX;
            float iconRight=ir.anchoredPosition.x+ir.rect.xMin+maxX+1;
            float iconCenterY=ir.anchoredPosition.y+ir.rect.yMin+(minY+maxY+1)*.5f;
            Object.Destroy(pixels);
            var tb=label.textBounds;var tp=label.rectTransform.anchoredPosition;
            float textLeft=tp.x+tb.min.x,right=tp.x+tb.max.x;
            Assert.That(textLeft-iconRight,Is.EqualTo(12).Within(1),button.name+" icon/label clearance");
            Assert.That((left+right)*.5f,Is.EqualTo(0).Within(1),button.name+" whole painted group centered");
            Assert.That(iconCenterY,Is.EqualTo(0).Within(1),button.name+" icon vertically centered");
            Assert.That(tp.y+tb.center.y,Is.EqualTo(0).Within(1),button.name+" text vertically centered");
            Assert.That(left-rect.rect.xMin,Is.GreaterThanOrEqualTo(28));
            Assert.That(rect.rect.xMax-right,Is.GreaterThanOrEqualTo(28));
        }
        Rect safe=GlobalMenuPixelRoot.ValidationSafeArea??UnityEngine.Device.Screen.safeArea;
        var corners=new Vector3[4];panel.GetWorldCorners(corners);
        foreach(var point in corners)
        {
            Assert.That(point.x,Is.InRange(safe.xMin,safe.xMax));
            Assert.That(point.y,Is.InRange(safe.yMin,safe.yMax));
        }
    }
    [UnityTest] public IEnumerator CaptureControlledBackgroundCleanupComparison()
    {
        string root=Path.GetFullPath("ArtSource/MenuUI/RenderingCleanupV2");
        string destination=Path.Combine(root,"captures");Directory.CreateDirectory(destination);
        var baselineTexture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        Assert.That(baselineTexture.LoadImage(File.ReadAllBytes(Path.Combine(root,"before/HallTall.png"))),Is.True);
        baselineTexture.filterMode=FilterMode.Point;
        var baseline=Sprite.Create(baselineTexture,new Rect(0,0,360,800),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        try
        {
            foreach(int height in new[]{1920,2400})
            {
                typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic)
                    .Invoke(null,new object[]{new Vector2Int(1080,height)});
                yield return Until(()=>Screen.width==1080&&Screen.height==height);
                SceneManager.LoadScene("MainMenu");yield return new WaitForSecondsRealtime(.7f);
                var stage=GameObject.Find("NativeMenuStage").transform;
                var hall=stage.Find("MenuDungeonArtwork").GetComponent<Image>();
                var production=hall.sprite;
                Assert.That(AssetDatabase.GetAssetPath(production),Is.EqualTo("Assets/_Game/Resources/UI/GlobalMenu/HallTall.png"));
                var actor=stage.Find("MenuCharacter").GetComponent<Image>();
                actor.GetComponent<Animator>().enabled=false;
                actor.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/CombatIdles/Rattlebones_Idle.png")
                    .OfType<Sprite>().Single(s=>s.name=="Rattlebones_Idle_00");
                yield return null;
                var originalStates=stage.Cast<Transform>().ToDictionary(t=>t,t=>t.gameObject.activeSelf);
                string layout=BackgroundLayoutRecord(stage);
                foreach(bool cleaned in new[]{false,true})
                {
                    hall.sprite=cleaned?production:baseline;
                    foreach(var entry in originalStates)entry.Key.gameObject.SetActive(entry.Value);
                    yield return ControlledShot(Path.Combine(destination,height+(cleaned?"-after-full.png":"-before-full.png")));
                    Assert.That(BackgroundLayoutRecord(stage),Is.EqualTo(layout),"Only the hall texture may change");
                    foreach(var entry in originalStates)if(entry.Key!=hall.transform)entry.Key.gameObject.SetActive(false);
                    yield return ControlledShot(Path.Combine(destination,height+(cleaned?"-after-environment.png":"-before-environment.png")));
                }
                foreach(var entry in originalStates)entry.Key.gameObject.SetActive(entry.Value);
                hall.sprite=production;
                File.WriteAllText(Path.Combine(destination,height+"-layout.txt"),layout);
            }
        }
        finally{Object.Destroy(baseline);Object.Destroy(baselineTexture);}
    }
    private static string BackgroundLayoutRecord(Transform stage)
    {
        return string.Join("\n",stage.GetComponentsInChildren<RectTransform>(true).Select(t=>
            t.name+"|"+t.anchoredPosition+"|"+t.sizeDelta+"|"+t.localScale+"|"+t.pivot));
    }
    [UnityTest] public IEnumerator InspectProductionMenuAndCombatSurfaces()
    {
        string directory = Path.GetFullPath(".utmp/GameUiAlignment/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var size = new Vector2Int(360, 640);
        typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { size });
        yield return Until(() => Screen.width == size.x && Screen.height == size.y);
        IEnumerator Capture(string name) => ControlledShot(Path.Combine(directory, name + ".png"));

        SceneManager.LoadScene("Startup");
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Capture("Startup");
        yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu");
        yield return new WaitForSecondsRealtime(.7f);
        var menu = Object.FindFirstObjectByType<MainMenuController>();
        yield return Capture("Home");
        AssertHomeButtonGroups();
        Click("MenuSettings"); yield return Capture("HomeSettings"); Click("CloseMenuSettings");
        yield return null;
        yield return Until(()=>GameObject.Find("MenuSettingsOverlay")==null);
        menu.ShowShop(); yield return Capture("Shop"); menu.ShowHome();
        menu.ShowCharacterSelect(); yield return Capture("Characters");
        var title = GameObject.Find("ScreenTitle").GetComponent<TMP_Text>();
        title.ForceMeshUpdate();
        float inkCenter = title.rectTransform.TransformPoint(title.textBounds.center).x;
        Assert.That(inkCenter, Is.EqualTo(Screen.width * .5f).Within(1), "Character title centered on the phone");
        Click("CardsTab"); yield return Capture("Cards");
        menu.ShowGemMastery(); yield return Capture("Gems"); menu.ShowHome();
        menu.PlayGame();
        yield return Until(() => RunSession.Current?.Continuation?.CanCapture == true && RunSession.Current.Waves.IsWaveActive);
        yield return new WaitForSecondsRealtime(.8f);
        var controls = Object.FindFirstObjectByType<RunControlsUI>();
        yield return Capture("Combat");
        var hud = Object.FindFirstObjectByType<CrystalResonanceHud>();
        var scoreLabel = hud.GetComponentsInChildren<TMP_Text>().First(t => t.text.Contains("SCORE"));
        var saved = RunSession.Current.Resonance.State.Copy();
        var charged = saved.Copy();
        charged.score = 999999;
        charged.charge = 100;
        RunSession.Current.Resonance.Restore(charged);
        yield return Capture("CombatFull");
        var crystal = (RectTransform)hud.transform.Find("ResonanceStoryCrystal");
        var crystalCorners = new Vector3[4];
        crystal.GetWorldCorners(crystalCorners);
        scoreLabel.ForceMeshUpdate();
        Assert.That(scoreLabel.rectTransform.TransformPoint(scoreLabel.textBounds.max).x,
            Is.LessThan(crystalCorners[0].x),scoreLabel.text);
        var barCorners=new Vector3[4];
        ((RectTransform)hud.transform.Find("ResonanceTrack")).GetWorldCorners(barCorners);
        Assert.That(barCorners[3].x,Is.LessThan(crystalCorners[0].x));
        RunSession.Current.Resonance.Restore(saved);
        controls.OpenEnemyDetail(RunSession.Current.Waves.ActiveEnemies[0]);
        yield return Capture("Inspect");
        controls.Close(); yield return null;
        controls.OpenSettings(); yield return Capture("Paused");
        Click("Quit"); yield return Capture("EndConfirmation");
        Click("Cancel"); yield return null; controls.Close(); yield return null;

        var offer = AssetDatabase.FindAssets("t:RunUpgradeDefinition").Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<RunUpgradeDefinition>).Take(3).ToArray();
        var draft = Object.FindFirstObjectByType<UpgradeChoiceUI>(FindObjectsInactive.Include);
        Assert.That(draft.Show(offer, _ => true), Is.True);
        yield return Capture("Draft");
        Click("Settings"); yield return null;
        Assert.That(controls.IsModalOpen, Is.True);
        Click("Resume"); yield return null;
        Assert.That(draft.IsOpen, Is.True, "Resuming preserves the pending offer");
        foreach (var phone in new[] { new Vector2Int(340,680), new Vector2Int(1080,2340), size })
        {
            GameplayPixelLayoutController.ValidationSafeArea = null;
            GlobalMenuPixelRoot.ValidationSafeArea = null;
            typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { phone });
            yield return Until(() => Screen.width == phone.x && Screen.height == phone.y);
            // Compact battle content needs a usable 328 x 628, including its outer gutters.
            var safe = phone == size ? new Rect(0,4,360,632) : new Rect(6, 18, phone.x - 12, phone.y - 42);
            GameplayPixelLayoutController.ValidationSafeArea = safe;
            GlobalMenuPixelRoot.ValidationSafeArea = safe;
            yield return Capture("Offer-" + phone.x);
            var row = Object.FindFirstObjectByType<UpgradeCardView>();
            Assert.That(row, Is.Not.Null, "An upgrade choice is visible");
            var offerPanel = (RectTransform)row.transform.parent;
            AssertOnScreen(offerPanel, safe);
            foreach (var button in offerPanel.GetComponentsInChildren<Button>())
                AssertOnScreen((RectTransform)button.transform, safe);
        }
        GlobalMenuPixelRoot.ValidationSafeArea = null;
        GameplayPixelLayoutController.ValidationSafeArea = null;
        draft.Hide();
        var player = RunSession.Current.Player;
        if (player.HasShield) player.TryTakeDamage(1000000);
        player.TryTakeDamage(1000000);
        yield return new WaitForSecondsRealtime(3);
        yield return Capture("Defeat");
        AssertOnScreen(GameObject.Find("GameOverPanel").GetComponent<RectTransform>(), Screen.safeArea);
    }

    private static void AssertOnScreen(RectTransform rect, Rect safe)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var left = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        var right = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        Assert.That(left.x, Is.GreaterThanOrEqualTo(safe.xMin + 3), rect.name);
        Assert.That(left.y, Is.GreaterThanOrEqualTo(safe.yMin + 3), rect.name);
        Assert.That(right.x, Is.LessThanOrEqualTo(safe.xMax - 3), rect.name);
        Assert.That(right.y, Is.LessThanOrEqualTo(safe.yMax - 3), rect.name);
    }

    private static void AssertHomeButtonGroups()
    {
        var stage = GameObject.Find("NativeMenuStage");
        var safe = GlobalMenuPixelRoot.ValidationSafeArea ?? Screen.safeArea;
        var rows = new List<string> { "PlayButton", "CharactersButton", "ShopButton", "GemMasteryButton", "MenuSettings" };
        if (AccountProgression.Current.ActiveRun != null) rows.Add("EndSavedRun");
        var buttons = stage.GetComponentsInChildren<Button>().OrderByDescending(b=>((RectTransform)b.transform).anchoredPosition.y);
        CollectionAssert.AreEqual(rows,buttons.Select(b=>b.name).ToArray());
        Assert.AreEqual("OPTIONS",stage.transform.Find("MenuSettings").GetComponentInChildren<TMP_Text>().text);
        Assert.IsNull(stage.transform.Find("Tagline"));
        var occupied = new List<Rect>();
        foreach (var control in stage.GetComponentsInChildren<Button>())
        {
            var rect = (RectTransform)control.transform;
            AssertOnScreen(rect, safe);
            var box = new Rect(rect.anchoredPosition - rect.rect.size / 2, rect.rect.size);
            Assert.False(occupied.Any(previous => previous.Overlaps(box)), control.name + " overlaps a Home control");
            occupied.Add(box);
            Assert.That(control.image.type, Is.EqualTo(Image.Type.Sliced), control.name);
            Assert.That(control.image.sprite.border.x, Is.GreaterThan(0), control.name);
        }
        foreach (var group in stage.GetComponentsInChildren<FramedActionContent>())
        {
            var art = group.transform.Find("ActionIcon").GetComponent<Image>();
            string symbol = group.name switch
            {
                "PlayButton" => AccountProgression.Current.ActiveRun == null ? "Play" : "Continue",
                "GemMasteryButton" => "Mastery",
                "EndSavedRun" => "End",
                _ => group.name.Replace("Button", "")
            };
            string asset = group.name == "MenuSettings" ? "Cog" : "Icon" + symbol;
            Assert.That(art.sprite, Is.SameAs(GlobalMenuSkin.Load("HomeActions/" + asset)), group.name);
            Assert.That(art.rectTransform.rect.size, Is.EqualTo(art.sprite.rect.size), group.name + " native icon size");
            var pixels = new Texture2D(2, 2);
            pixels.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(art.sprite)));
            int first = pixels.width, last = -1;
            for (int y = 0; y < pixels.height; y++)
            for (int x = 0; x < pixels.width; x++)
                if (pixels.GetPixel(x,y).a > .5f) { first = Mathf.Min(first,x); last = Mathf.Max(last,x); }
            Object.Destroy(pixels);
            float iconStart = art.rectTransform.anchoredPosition.x + art.rectTransform.rect.xMin;
            var label = group.GetComponentInChildren<TMP_Text>();
            label.ForceMeshUpdate();
            var bounds = label.textBounds;
            Assert.That(label.textInfo.lineCount, Is.EqualTo(1), group.name + " label fits one line");
            Assert.False(label.isTextTruncated, group.name);
            float textStart = label.rectTransform.anchoredPosition.x;
            float left = iconStart + first;
            float right = textStart + bounds.max.x;
            Assert.That(textStart + bounds.min.x - (iconStart + last + 1), Is.GreaterThanOrEqualTo(6), group.name);
            Assert.That((left + right) * .5f, Is.EqualTo(0).Within(1), group.name);
            Assert.That(left - ((RectTransform)group.transform).rect.xMin, Is.GreaterThanOrEqualTo(7), group.name);
        }
    }

    private static IEnumerator ControlledShot(string path)
    {
        Canvas.ForceUpdateCanvases();yield return new WaitForSecondsRealtime(.15f);
        ScreenCapture.CaptureScreenshot(path);yield return new WaitForSecondsRealtime(.3f);
    }
    private static IEnumerator Until(Func<bool> ready)
    { float end=Time.realtimeSinceStartup+40; while(!ready()) {Assert.That(Time.realtimeSinceStartup,Is.LessThan(end));yield return null;} }
}
