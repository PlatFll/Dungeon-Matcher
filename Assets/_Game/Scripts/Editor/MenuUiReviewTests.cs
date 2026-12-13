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
        Application.runInBackground = true;
        output = Path.GetFullPath(".utmp/MenuUI/" + (Resources.Load<Sprite>("UI/GlobalMenu/Hall") == null ? "before" : "after"));
        Directory.CreateDirectory(output);
        string path = Path.Combine(output, "profile-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, JsonUtility.ToJson(new AccountSave { gold=100, potions=3, bombs=3, equipPotions=true, equipBombs=true }));
        profile=AccountProgression.UseDisposableProfile(path);
        Assert.IsTrue(AccountProgression.Current.RememberLesson(DungeonTutorial.LessonId));
        Assert.IsTrue(AccountProgression.Current.RememberLesson(AccountProgression.ShopLessonId));
        selection=CharacterSelectionSettings.UseTemporarySelection("skeleton");
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        RunLaunchOptions.ChangeBuild=false;
        GlobalMenuPixelRoot.ValidationSafeArea=null;
        GameplayPixelLayoutController.ValidationSafeArea=null;
        yield return SceneManager.LoadSceneAsync("MainMenu");
        Time.timeScale=1;
        profile?.Dispose(); selection?.Dispose();
        RunLaunchOptions.StartingZone=null;
        yield return new ExitPlayMode();
    }
    private static readonly bool[] RetryDestinations = { false, true };

    [UnityTest] public IEnumerator LockedSaveOffersOneRetryAndReopensTheOriginalProfile(
        [ValueSource(nameof(RetryDestinations))] bool changeBuild)
    {
        string file = Path.Combine(output,"unavailable-" + Guid.NewGuid().ToString("N") + ".json");
        var original = JsonUtility.ToJson(new AccountSave { gold = 321, potions = 2 });
        File.WriteAllText(file,original);
        using (AccountProgression.OpenDisposableProfileOnDemand(file))
        {
            Button retry;
            using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                RunLaunchOptions.ChangeBuild = changeBuild;
                SceneManager.LoadScene("MainMenu");
                yield return Until(() => GameObject.Find("SaveUnavailable"));
                var notice = GameObject.Find("SaveUnavailable");
                yield return null;
                var message = notice.transform.Find("Panel/Message").GetComponent<TMP_Text>();
                message.ForceMeshUpdate();
                Assert.AreEqual(2, message.textInfo.lineCount, message.text);
                if (!changeBuild) yield return Shot("unavailable");
                var choices = notice.GetComponentsInChildren<Button>();
                Assert.AreEqual(1, choices.Length, "Only one visible retry button should receive taps.");
                retry = choices.Single();
                Assert.IsNotNull(retry.transform.Find("ActionIcon"));
                Assert.IsNull(GameObject.Find("PlayButton"));
                Click(retry);
                yield return null;
                Assert.AreSame(notice,GameObject.Find("SaveUnavailable"));
                Assert.AreEqual(1, notice.GetComponentsInChildren<Button>().Length);
                Assert.IsTrue(retry.IsInteractable());
                StringAssert.Contains("Still unavailable", message.text);
                message.ForceMeshUpdate();
                Assert.AreEqual(2, message.textInfo.lineCount, message.text);
                if (!changeBuild) yield return Shot("unavailable-again");
            }
            Assert.AreEqual(original,File.ReadAllText(file));
            Click(retry);
            yield return Until(() => GameObject.Find(changeBuild ? "CardsTab" : "PlayButton")
                && !GameObject.Find("SaveUnavailable"));
            Assert.IsFalse(RunLaunchOptions.ChangeBuild);
            Assert.AreEqual(321, AccountProgression.Current.Gold);
            Assert.AreEqual(1, Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Count(b => b.name == (changeBuild ? "CardsTab" : "ShopButton")));
            Assert.AreEqual(original, File.ReadAllText(file), "Opening must not replace a temporarily locked save.");
        }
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
            yield return Until(() => GameObject.Find(buttonName) && GameObject.Find(buttonName).transform.Find("ActionIcon"));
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
            Assert.That(button && icon && face, Is.True, "Held button must remain in the home scene");
            Canvas.ForceUpdateCanvases();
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
            var samples = Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog").Upgrades
                .Where(c => c != null).Take(2).ToArray();
            var card = samples[0];
            string priorRun = account.BeginRun("skeleton");
            Assert.AreEqual(2, samples.Length);
            Assert.True(account.RememberCardOffer(samples, samples.Length));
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
        GlobalMenuPixelRoot.ValidationSafeArea = new Rect(144, 58, 792, 1804);
        yield return null;
        yield return null;
        AssertOnScreen((RectTransform)GameObject.Find("EndSavedRun").transform, GlobalMenuPixelRoot.ValidationSafeArea.Value);
        yield return Shot("saved-tall");
        GlobalMenuPixelRoot.ValidationSafeArea = null;
        yield return null;
        yield return null;
        Assert.IsTrue(AccountProgression.Current.HasActiveRun);
        int beforeBrowsing = AccountProgression.Current.Gold;
        Click("ShopButton");
        yield return Until(() => GameObject.Find("NavigationInputShield")==null && GameObject.Find("Back"));
        yield return new WaitForSecondsRealtime(.45f);
        var shop = Object.FindFirstObjectByType<ShopMenuController>();
        MouseMerchantTests.MaintainForeground(shop);
        var actions = shop.GetComponentsInChildren<Button>().Where(b=>b.name=="Buy" || b.name=="Equip").ToArray();
        Assert.AreEqual(10, actions.Length);
        Assert.IsTrue(actions.All(button => !button.interactable), "Saved supplies remain locked while browsing.");
        foreach (var slot in actions.Where(button => button.name == "Equip"))
            Assert.That(slot.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Locked").Or.EqualTo("Equipped"));
        var speech = shop.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "MerchantComment");
        Assert.That(speech.text, Does.Contain("Finish your run"));
        yield return Until(() =>
        {
            MouseMerchantTests.MaintainForeground(shop);
            return speech.maxVisibleCharacters >= speech.text.Length;
        });
        yield return Shot("shop-run-active");
        Click("Back");
        yield return MouseMerchantTests.WaitForShopToClose(shop);
        yield return Until(() => GameObject.Find("PlayButton") && GameObject.Find("NavigationInputShield")==null);
        yield return null;
        Assert.AreEqual(beforeBrowsing, AccountProgression.Current.Gold);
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
        Assert.IsFalse(account.HasActiveRun);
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
        foreach (string id in new[] { "skeleton", "bardley", CharacterSelectionSettings.GideonPlayerId,
            CharacterSelectionSettings.MinotaurPlayerId, CharacterSelectionSettings.KoboldPlayerId,
            "grandma_werewolf", "haunted_marionette", "music_box_doll", "cthulhu" })
        {
            selection.Dispose();selection=CharacterSelectionSettings.UseTemporarySelection(id);
            Object.FindFirstObjectByType<MainMenuController>().ShowHome();yield return new WaitForSecondsRealtime(.3f);
            var actor=GameObject.Find("MenuCharacter").GetComponent<Image>();
            Assert.That(actor.sprite,Is.Not.Null);Assert.That(actor.rectTransform.rect.size,Is.EqualTo(actor.sprite.rect.size));
            if (CharacterSelectionSettings.IsSelectableCharacter(id))
            {
                Assert.True(PlayerDefinitionRegistry.TryGetDefinition(id, out var definition));
                Assert.AreSame(definition.ChamberAnimator, actor.GetComponent<Animator>().runtimeAnimatorController, id);
                if (id == "music_box_doll") Assert.AreEqual("doll-menu-idle", actor.sprite.texture.name);
            }
            ValidateNativeStage();yield return Shot("hero-"+id);
        }
    }
    [UnityTest] public IEnumerator FirstThreatPromptUsesOneLegibleLineAndFollowsItsTarget()
    {
        SceneManager.LoadScene("Game");
        yield return Until(GameplayPixelLayoutTests.BattleHudReady);
        var run = RunSession.Current;
        var controls = run.GetComponent<RunControlsUI>();
        int before = run.MoveClock.Tick;
        // A legal first formation can already include a Miner. Spawning a second
        // copy would exercise a different actor from the one the prompt tracks.
        var threat = run.Waves.ActiveEnemies.FirstOrDefault(e => e && !e.IsDefeated && e.HasSpecialAbility);
        if (!threat)
        {
            var miner = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_Miner.asset");
            Assert.IsTrue(run.Waves.TrySummonEnemy(miner, out threat));
        }
        string foeName = threat.Definition.DisplayName;
        yield return Until(() => !threat.GetComponent<EnemyLifecycleVFX>().IsSpawning);
        yield return new WaitForSecondsRealtime(.5f);
        var label = GameObject.Find("ConsumableHint").GetComponent<TMP_Text>();
        label.ForceMeshUpdate();
        StringAssert.Contains(foeName, label.text);
        var backing = label.transform.parent.Find("HintBacking").GetComponent<Image>();
        Assert.IsTrue(backing.isActiveAndEnabled);
        Assert.IsFalse(backing.raycastTarget);
        Assert.Less(backing.transform.GetSiblingIndex(), label.transform.GetSiblingIndex());
        Assert.Greater(backing.color.a, .7f);
        Assert.Greater(backing.rectTransform.rect.width, label.textBounds.size.x);
        Assert.Greater(backing.rectTransform.rect.height, label.textBounds.size.y);
        Assert.AreEqual(label.rectTransform.anchoredPosition, backing.rectTransform.anchoredPosition);
        yield return Shot("first-threat");
        Assert.AreEqual(1, label.textInfo.lineCount);
        Assert.IsFalse(label.isTextOverflowing);
        Assert.GreaterOrEqual(label.fontSize * label.canvas.rootCanvas.scaleFactor, 32f,
            "The first tip must be at least two native pixels per texel at Full HD.");
        Assert.AreEqual(before, run.MoveClock.Tick);
        threat.ResolveDamageWithoutFeedback(threat.MaxHealth * 2);
        Assert.IsTrue(threat.IsDefeated, $"Expected lethal damage for {threat.PersistentId}.");
        yield return null;
        yield return null;
        StringAssert.DoesNotContain(foeName, label.text,
            $"Never invite a tap on a defeated actor. ID {threat.PersistentId}, clock {Time.timeScale}, " +
            $"modal {controls.IsModalOpen}, active {run.Waves.ActiveEnemies.Count}.");
        Assert.AreEqual(!string.IsNullOrWhiteSpace(label.text), backing.isActiveAndEnabled,
            "Do not leave a dark box after the prompt disappears.");
        Assert.AreEqual(before, run.MoveClock.Tick);
    }

    [UnityTest] public IEnumerator FollowUpAndNextMoveAreVisibleWithoutAdvancingTheClock()
    {
        SceneManager.LoadScene("Game");
        yield return Until(GameplayPixelLayoutTests.BattleHudReady);
        var run = RunSession.Current;
        int tick = run.MoveClock.Tick;
        var defender = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Enemy_SpearKnight.asset");
        Assert.That(run.Waves.TrySummonEnemy(defender, out var knight), Is.True);
        var attack = knight.GetComponent<EnemyAutoAttack>();
        yield return Until(() => attack.IsRunning && knight.GetComponent<EnemyUnifiedIntentView>()?.ActionRoot);
        yield return new WaitForSecondsRealtime(.8f);
        foreach (var actor in run.Waves.ActiveEnemies)
        {
            var root = actor.GetComponent<EnemyUnifiedIntentView>().ActionRoot;
            Assert.AreEqual(actor.FollowUpDamage > 0, root.Find("Sword/FollowUp") != null);
        }
        var view = knight.GetComponent<EnemyUnifiedIntentView>().ActionRoot;
        var counter = view.Find("AttackMoves").GetComponent<PixelCounterText>().Face;
        var ivory = counter.color;
        for (int i = 0; i < 8 && attack.RemainingAttackTime > 1; i++) attack.AdvanceReadinessWithoutAttack();
        yield return null; yield return null;
        Assert.AreEqual("1", counter.text);
        Assert.AreNotEqual(ivory, counter.color);
        yield return Shot("double-hit");
        knight.GetComponent<EnemyStagger>().ApplyStagger(1, 1);
        yield return null; yield return null;
        Assert.AreEqual(ivory, counter.color, "Stagger pauses the attack warning.");
        Assert.AreEqual(tick,run.MoveClock.Tick);
    }

    [UnityTest] public IEnumerator BrokenShieldsReportOnlyActualLoss()
    {
        SceneManager.LoadScene("Game");
        yield return Until(GameplayPixelLayoutTests.BattleHudReady);
        var run = RunSession.Current;
        var enemy = run.Waves.ActiveEnemies.First(e => !e.HasShield);
        int hp = run.Player.CurrentHealth, enemyHp = enemy.CurrentHealth;
        Assert.AreEqual(10, run.Player.GrantShield(10));
        Assert.AreEqual(10, enemy.GrantShield(10));
        yield return new WaitForSecondsRealtime(1.1f);
        run.Player.TryTakeDamage(4);
        enemy.TryTakeDamage(4);
        int left = run.Player.CurrentShield, theirs = enemy.CurrentShield;
        Assert.That(left, Is.InRange(1,9));
        Assert.That(theirs, Is.InRange(1,9));
        int Receipts(string text) => Object.FindObjectsByType<FloatingCombatText>(FindObjectsSortMode.None)
            .Count(item => item.GetComponentInChildren<TMP_Text>().text == text);
        Assert.AreEqual(0, Receipts("BREAK -" + left));
        yield return new WaitForSecondsRealtime(1.1f);
        run.Player.TryTakeDamage(30);
        enemy.TryTakeDamage(30);
        yield return null;
        Assert.AreEqual(left == theirs ? 2 : 1, Receipts("BREAK -" + left));
        Assert.AreEqual(left == theirs ? 2 : 1, Receipts("BREAK -" + theirs));
        Assert.AreEqual(hp, run.Player.CurrentHealth);
        Assert.AreEqual(enemyHp, enemy.CurrentHealth);
        yield return Shot("shield-depleted");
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
            var back = stage.GetComponentsInChildren<Button>().Single();
            var panel = (RectTransform)stage.transform.Find("Panel");
            var rect = (RectTransform)back.transform;
            Assert.GreaterOrEqual(rect.anchoredPosition.y + (panel.rect.height - rect.rect.height) / 2, 22,
                "Leave a visible gap above the inspection frame");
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
            var size = ((RectTransform)stage.transform).rect.size;
            var safe = GlobalMenuPixelRoot.SafeArea;
            float fit = stage.name == "InspectionStage"
                ? Mathf.Min(safe.width / (size.x + 16), safe.height / (size.y + 16))
                : Mathf.Min(safe.width / size.x, safe.height / (size.y == 640 ? 600 : size.y));
            float vertical = (corners[1].y - corners[0].y) / size.y;
            Assert.That(vertical, Is.EqualTo(ratio).Within(.001f), stage.name + " uniform physical scale");
            Assert.That(ratio, Is.InRange(.96f * fit - .001f, fit + .001f), stage.name + " fit inside both safe axes");
            if (Mathf.Floor(fit + .0001f) >= .96f * fit)
                Assert.That(ratio, Is.EqualTo(Mathf.Round(ratio)).Within(.001f), stage.name + " native scale where feasible");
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
    // The Editor can reload between tests that enter and exit Play Mode.
    // Keep fixture dimensions out of the serialized iterator's transient arrays.
    private static readonly string[] SettingsZones =
        { "dungeon", "magical-forest", "drowned-court", "ironvein-excavation", "frostwake-peaks" };
    private static readonly Vector2Int[] SettingsSizes =
        { new Vector2Int(360,640), new Vector2Int(1080,2400) };
    [UnityTest] public IEnumerator ApprovedSettingsAcrossAllZones()
    {
        for (int i = 0; i < SettingsZones.Length; i++)
        {
            string zone = SettingsZones[i];
            string temporary=Path.Combine(output,"zone-"+Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(temporary,JsonUtility.ToJson(new AccountSave{potions=3,bombs=3,equipPotions=true,equipBombs=true}));
            using(AccountProgression.UseDisposableProfile(temporary))
            {
                RunLaunchOptions.StartingZone=zone;SceneManager.LoadScene("Game");
                yield return Until(GameplayPixelLayoutTests.BattleHudReady);
                var controls=Object.FindFirstObjectByType<RunControlsUI>();
                Assert.IsTrue(controls && controls.GameplayCanvas, "Combat controls missing in " + zone);
                for (int j = 0; j < SettingsSizes.Length; j++)
                {
                    var size = SettingsSizes[j];
                    typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size});
                    yield return Until(()=>Screen.width==size.x&&Screen.height==size.y);
                    GlobalMenuPixelRoot.ValidationSafeArea=size.x==1080?new Rect(24,96,1032,2184):new Rect(0,20,360,600);
                    // Screen size changes precede the camera/CanvasScaler/LateUpdate
                    // layout pass; test the settled physical touch target.
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Until(GameplayPixelLayoutTests.BattleHudReady);
                    Click("Settings");yield return new WaitForSecondsRealtime(.3f);
                    Assert.That(Time.timeScale,Is.Zero);int tick=RunSession.Current.MoveClock.Tick;
                    ValidateApprovedSettings(true);yield return Shot(zone+"-settings-"+size.x);
                    Assert.That(RunSession.Current.MoveClock.Tick,Is.EqualTo(tick));
                    Click("Resume");yield return null;Assert.That(Time.timeScale,Is.EqualTo(1));
                }
                GlobalMenuPixelRoot.ValidationSafeArea=null;
                controls.OpenSettings();
                yield return Until(() => GameObject.Find("Quit") && GameObject.Find("Resume"));
                yield return new WaitForSecondsRealtime(.3f);
                Assert.IsTrue(controls.IsModalOpen);
                Click("Quit");yield return null;
                Assert.IsTrue(GameObject.Find("Quit"), "First tap must only arm confirmation");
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
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return Until(() => GameObject.Find("PlayButton") && GameObject.Find("NativeMenuStage"));
                yield return new WaitForSecondsRealtime(.7f);
                var stage=GameObject.Find("NativeMenuStage").transform;
                Assert.IsNotNull(stage.Find("MenuDungeonArtwork"), "Hall on the native stage");
                var hall=stage.Find("MenuDungeonArtwork").GetComponent<Image>();
                Assert.IsNotNull(hall, "Hall image");
                var production=hall.sprite;
                Assert.That(AssetDatabase.GetAssetPath(production),Is.EqualTo("Assets/_Game/Resources/UI/GlobalMenu/HallTall.png"));
                Assert.IsNotNull(stage.Find("MenuCharacter"), "Actor on the native stage");
                var actor=stage.Find("MenuCharacter").GetComponent<Image>();
                Assert.IsNotNull(actor, "Actor image");
                var idle=actor.GetComponent<Animator>();
                Assert.IsNotNull(idle, "Actor idle");
                idle.enabled=false;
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
    private static void AssertPageArt(string node, string resource)
    {
        var sprite = Resources.Load<Sprite>("UI/" + resource);
        Assert.IsNotNull(sprite, resource);
        Assert.AreSame(sprite, GameObject.Find(node).GetComponent<Image>().sprite, node);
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
        menu.ShowShop();
        // This is the only menu that still slides. A fixed screenshot delay
        // can crop the header and leave part of Home in the comparison.
        var greeting = GameObject.Find("MerchantComment").GetComponent<TMP_Text>();
        yield return Until(() => !GameObject.Find("NavigationInputShield") && !GameObject.Find("ShopButton") &&
            greeting.textInfo.characterCount > 0 && greeting.maxVisibleCharacters >= greeting.textInfo.characterCount);
        AssertOnScreen((RectTransform)GameObject.Find("Back").transform, Screen.safeArea);
        yield return Capture("Shop");
        AssertPageArt("TitlePlaque","MerchantStall/Title");
        AssertPageArt("ItemSocket","MerchantStall/Socket");
        menu.ShowHome();
        menu.ShowCharacterSelect(); yield return Capture("Characters");
        AssertPageArt("AbilityParchment","CharacterChamber/Parchment");
        AssertPageArt("StatsPanel","CharacterChamber/Stats");
        var title = GameObject.Find("ScreenTitle").GetComponent<TMP_Text>();
        title.ForceMeshUpdate();
        float inkCenter = title.rectTransform.TransformPoint(title.textBounds.center).x;
        Assert.That(inkCenter, Is.EqualTo(Screen.width * .5f).Within(1), "Character title centered on the phone");
        Click("CardsTab"); yield return Capture("Cards");
        AssertPageArt("JournalIntroduction","CharacterChamber/Parchment");
        AssertPageArt("SortCards","CharacterChamber/Stats");
        menu.ShowGemMastery(); yield return Capture("Gems");
        AssertPageArt("Instructions","CharacterChamber/Parchment");
        AssertPageArt("Results","CharacterChamber/Stats");
        menu.ShowHome();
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
        Assert.AreEqual("TAP TO END RUN", GameObject.Find("Quit").GetComponentInChildren<TMP_Text>().text);
        Click("Resume"); yield return null;
        Assert.IsFalse(controls.IsModalOpen);
        Assert.IsNotNull(AccountProgression.Current.ActiveRun, "Closing the inline confirmation keeps the run");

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

    [UnityTest] public IEnumerator DefeatRoutesReturnToHomeOrRosterWithoutAnotherPayout()
    {
        foreach (bool change in new[] { false, true })
        {
            SceneManager.LoadScene("Game");
            yield return Until(GameplayPixelLayoutTests.BattleHudReady);
            var run = RunSession.Current;
            var account = AccountProgression.Current;
            int expected = account.Gold + account.PreviewReward("Defeat").Total;
            string runId = run.RunId;
            if (run.Player.HasShield) run.Player.TryTakeDamage(1000000);
            run.Player.TryTakeDamage(1000000);
            yield return Until(() => GameObject.Find("RetryButton") &&
                GameObject.Find("RetryButton").GetComponent<Button>().IsInteractable());
            Assert.AreEqual(runId, account.LastReward.runId);
            foreach (string name in new[] { "RetryButton", "ChangeBuild", "QuitToMenu" })
                AssertOnScreen((RectTransform)GameObject.Find(name).transform, Screen.safeArea);
            Click(change ? "ChangeBuild" : "QuitToMenu");
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu" &&
                GameObject.Find(change ? "CardsTab" : "ShopButton"));
            Assert.IsFalse(RunLaunchOptions.ChangeBuild);
            Assert.AreEqual(1, Time.timeScale);
            Assert.AreEqual(expected, account.Gold);
            Assert.AreEqual(runId, account.LastReward.runId);
            Assert.IsFalse(account.HasActiveRun);
        }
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
    private static IEnumerator Until(Func<bool> ready, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        float end = Time.realtimeSinceStartup + 40;
        while (!ready())
        {
            if (Time.realtimeSinceStartup >= end)
                Assert.Fail($"Timed out at line {line} in {SceneManager.GetActiveScene().name}, " +
                    $"timeScale {Time.timeScale}, focused {Application.isFocused}.");
            yield return null;
        }
    }
}
