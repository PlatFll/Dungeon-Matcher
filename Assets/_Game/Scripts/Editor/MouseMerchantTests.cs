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
using Object = UnityEngine.Object;

public sealed class MouseMerchantTests
{
    private const string Output = ".utmp/MouseMerchant";
    private IDisposable profile;
    private static IEnumerator Until(Func<bool> ready, ShopMenuController foregroundShop = null)
    {
        float deadline = Time.realtimeSinceStartup + 90;
        while (!ready())
        {
            if (foregroundShop) MaintainForeground(foregroundShop);
            Assert.Less(Time.realtimeSinceStartup,deadline);
            yield return null;
        }
    }

    // A background batch Editor can deliver another focus loss after a resize,
    // even after a test simulated returning to the foreground. Send a real
    // focus event only for a lost focus during a foreground step. Never clear
    // applicationPaused here, or advance speech or the farewell ourselves.
    private static readonly FieldInfo MerchantFocus = typeof(ShopMenuController)
        .GetField("hasFocus", BindingFlags.NonPublic | BindingFlags.Instance);

    internal static void MaintainForeground(ShopMenuController shop)
    {
        if (Application.isBatchMode && !Application.isFocused && shop && shop.isActiveAndEnabled &&
            MerchantFocus.GetValue(shop) is false)
        {
            Debug.Log("Restoring foreground for the shop in the background batch Editor.");
            shop.SendMessage("OnApplicationFocus", true);
        }
    }

    internal static IEnumerator WaitForShopToClose(ShopMenuController shop)
    {
        float deadline = Time.realtimeSinceStartup + 5;
        while (shop.gameObject.activeInHierarchy)
        {
            MaintainForeground(shop);
            if (Time.realtimeSinceStartup >= deadline)
            {
                var state = typeof(ShopMenuController).GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
                    .Where(f => f.FieldType.IsPrimitive || f.FieldType.IsEnum)
                    .Select(f => $"{f.Name}={f.GetValue(shop)}");
                Assert.Fail($"Farewell did not return Home. Focus {Application.isFocused}, " +
                    $"timeScale {Time.timeScale}, {string.Join(", ",state)}");
            }
            yield return null;
        }
    }

    private static IEnumerator Capture(string path)
    {
        var previous = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(path));
        yield return Until(() => File.Exists(path) && File.GetLastWriteTimeUtc(path) > previous && new FileInfo(path).Length > 0);
    }

    private static string Seed(AccountSave data)
    {
        Directory.CreateDirectory(Output);
        var path=Path.GetFullPath(Path.Combine(Output,Guid.NewGuid()+".json"));
        File.WriteAllText(path,JsonUtility.ToJson(data));
        return path;
    }

    private static void Size(int w,int h) => typeof(GameplayPixelLayoutTests)
        .GetMethod("SetGameViewSize",BindingFlags.NonPublic|BindingFlags.Static)
        .Invoke(null,new object[]{new Vector2Int(w,h)});

    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;
        profile?.Dispose(); profile=null;
        if(Application.isPlaying) yield return new ExitPlayMode();
    }

    [Test] public void ShopArtLoadsAsPointFilteredSprites()
    {
        var paths = Directory.GetFiles("Assets/_Game/Resources/UI/MerchantStall", "*.png");
        Assert.AreEqual(26, paths.Length);
        foreach (string file in paths)
        {
            string path=file.Replace((char)92,'/');
            string name=Path.GetFileNameWithoutExtension(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            string details=name + " resourceTexture=" + Resources.Load<Texture2D>("UI/MerchantStall/"+name) + " all=" + Resources.LoadAll("UI/MerchantStall").Length + " knownSprite=" + Resources.Load<Sprite>("UI/Consumables/Potion") + " " + importer.textureType + " " + importer.spriteImportMode + " " +
                string.Join(", ", AssetDatabase.LoadAllAssetsAtPath(path).Select(asset=>asset.GetType().Name));
            var sprite=Resources.Load<Sprite>("UI/MerchantStall/"+name);
            Assert.IsNotNull(sprite,details);
            Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode,details);
            Assert.AreEqual(1,sprite.texture.mipmapCount,details);
        }
    }

    [Test] public void FiveInventoriesShareTwoSlotsAndKeepTheirIdentityOnReload()
    {
        string path=Seed(new AccountSave {gold=200,potions=2,bombs=2,equipPotions=true,equipBombs=true});
        var account=new AccountProgression(path);
        foreach(var kind in SupplyCatalog.DisplayOrder) Assert.IsTrue(account.TryPurchase(kind));
        Assert.AreEqual(200-SupplyCatalog.DisplayOrder.Sum(SupplyCatalog.Price),account.Gold);
        Assert.IsTrue(account.SetEquipped(ConsumableKind.ShieldPotion,true));
        Assert.IsTrue(account.SetEquipped(ConsumableKind.MegaPotion,true));
        Assert.IsFalse(account.Equipped(ConsumableKind.ShieldPotion));
        Assert.IsTrue(account.SetEquipped(ConsumableKind.ColorBomb,true));
        Assert.IsFalse(account.Equipped(ConsumableKind.Bomb));
        var id=account.BeginRun("skeleton");
        account=new AccountProgression(path);
        Assert.AreEqual(1,account.Charges(id,ConsumableKind.MegaPotion));
        Assert.AreEqual(0,account.Charges(id,ConsumableKind.HealthPotion));
        Assert.IsFalse(account.TryPurchase(ConsumableKind.HealthPotion));
        Assert.IsTrue(account.TrySpendCharge(id,ConsumableKind.ColorBomb));
        Assert.IsFalse(account.TrySpendCharge(id,ConsumableKind.ColorBomb));
        Assert.AreEqual(3,account.Owned(ConsumableKind.Bomb));
        Assert.AreEqual(SupplyCatalog.Price(ConsumableKind.ColorBomb),account.PreviewReward("test").supplyValue);
    }

    [UnityTest] public IEnumerator PortraitShopScrollPurchaseEquipAndBack()
    {
        Size(720,1280);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        profile=AccountProgression.UseDisposableProfile(Seed(new AccountSave {gold=2480,potions=12,bombs=3,shieldPotions=4,megaPotions=1}));
        SceneManager.LoadScene("MainMenu");
        yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu" && Object.FindFirstObjectByType<MainMenuController>() != null);
        var menu=Object.FindFirstObjectByType<MainMenuController>();
        var shopButton=menu.GetComponentsInChildren<Button>(true).First(b=>b.name=="ShopButton");
        shopButton.onClick.Invoke();
        yield return Until(() => Object.FindFirstObjectByType<ShopMenuController>() != null);
        var shop=Object.FindFirstObjectByType<ShopMenuController>();
        Assert.IsNotNull(shop);
        yield return new WaitForSecondsRealtime(.42f);
        Assert.AreEqual(0f, MenuScreenSlide.ScreenOffset(shop.transform));
        var scroll=shop.GetComponentInChildren<ScrollRect>();
        Assert.IsNotNull(scroll, "Shop list should be available after opening the shop.");
        var merchant=(RectTransform)scroll.transform.parent.Find("Merchant");
        var coin=merchant.Find("CurrencyPlaque/Gold").GetComponent<TMP_Text>();
        foreach(var resolution in new[]{new Vector2Int(720,1280),new Vector2Int(1080,2340),new Vector2Int(540,960)})
        {
            Size(resolution.x,resolution.y);
            yield return Until(()=>Screen.width==resolution.x&&Screen.height==resolution.y);
            scroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();yield return null;yield return null;
            Assert.AreEqual(5,scroll.content.childCount);
            Assert.IsTrue(shop.GetComponentsInChildren<Image>().Where(i=>i.name=="ItemIcon").All(i=>i.sprite!=null && i.sprite.texture.filterMode==FilterMode.Point));
            foreach(var label in shop.GetComponentsInChildren<TMP_Text>())
            {
                Assert.That(label.font,Is.SameAs(GameUi.TmpFont));
                label.ForceMeshUpdate();
                Assert.IsFalse(label.isTextOverflowing,label.name+": "+label.text);
            }
            foreach (Transform row in scroll.content)
            {
                var body = row.Find("Contents");
                var well = (RectTransform)body.Find("ItemSocket");
                var icon = (RectTransform)well.Find("ItemIcon");
                Assert.That(icon.pivot, Is.EqualTo(new Vector2(.5f, .5f)));
                Assert.That(Vector3.Distance(well.TransformPoint(well.rect.center), icon.TransformPoint(icon.rect.center)), Is.LessThan(.1f));
                var socket = well.GetComponent<Image>();
                Vector4 rim = socket.sprite.border / (socket.pixelsPerUnit * socket.pixelsPerUnitMultiplier);
                // Measure empty space inside the stone on all four sides, in shop layout units.
                Bounds itemBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(well, icon);
                Assert.That(itemBounds.min.x - (well.rect.xMin + rim.x), Is.GreaterThanOrEqualTo(8f), row.name + " left");
                Assert.That(itemBounds.min.y - (well.rect.yMin + rim.y), Is.GreaterThanOrEqualTo(8f), row.name + " bottom");
                Assert.That(well.rect.xMax - rim.z - itemBounds.max.x, Is.GreaterThanOrEqualTo(8f), row.name + " right");
                Assert.That(well.rect.yMax - rim.w - itemBounds.max.y, Is.GreaterThanOrEqualTo(8f), row.name + " top");
                var group = (RectTransform)body.Find("PriceGroup");
                var price = (RectTransform)group.Find("Price");
                var priceCoin = (RectTransform)group.Find("Coin");
                float left = GameplayPixelLayoutController.ScreenRect(priceCoin).xMin;
                float right = GameplayPixelLayoutController.ScreenRect(price).xMax;
                Assert.That((left + right) / 2, Is.EqualTo(GameplayPixelLayoutController.ScreenRect((RectTransform)body.Find("Buy")).center.x).Within(1));
            }
            string stem=Output+"/Shop-"+resolution.x+"x"+resolution.y;
            yield return Capture(stem+".png");
            Vector3 position=merchant.position;
            var first=scroll.content.GetChild(0).position;
            scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();yield return null;
            Assert.AreEqual(position,merchant.position);Assert.Greater(Vector3.Distance(first,scroll.content.GetChild(0).position),10);
            Assert.IsTrue(GameplayPixelLayoutController.ScreenRect(scroll.viewport).Contains(GameplayPixelLayoutController.ScreenRect((RectTransform)scroll.content.GetChild(4)).center));
            if(resolution.x==720) {yield return Capture(stem+"-bottom.png");}
        }
        // Exercise an asymmetric safe rectangle on the ordinary production safe-area parent.
        var screen = (RectTransform)shop.transform;
        var holder = (RectTransform)screen.Find("ShopSafeArea");
        holder.anchorMin = new Vector2(.035f, .055f);
        holder.anchorMax = new Vector2(.99f, .94f);
        holder.offsetMin = holder.offsetMax = Vector2.zero;
        yield return null; yield return null;
        var insetBounds = GameplayPixelLayoutController.ScreenRect(holder);
        foreach (var control in new[] {merchant.Find("Back"), merchant.Find("CurrencyPlaque/Gold"), scroll.viewport})
        {
            Rect bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)control);
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(insetBounds.xMin - 1));
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(insetBounds.yMin - 1));
            Assert.That(bounds.xMax, Is.LessThanOrEqualTo(insetBounds.xMax + 1));
            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(insetBounds.yMax + 1));
        }
        var last=scroll.content.Find("ColorBomb/Contents");
        last.Find("Buy").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual("2,432",coin.text);
        last.Find("Equip").GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(AccountProgression.Current.Equipped(ConsumableKind.ColorBomb));
        Assert.AreEqual("MouseHelpful",merchant.Find("Shopkeeper").GetComponent<Image>().sprite.name);
        merchant.Find("Back").GetComponent<Button>().onClick.Invoke();
        // A phone app switch midway through the goodbye must pause the farewell.
        shop.SendMessage("OnApplicationFocus", false);
        shop.SendMessage("OnApplicationPause", true);
        var farewell = merchant.Find("SpeechBubble/MerchantComment").GetComponent<TMP_Text>();
        int visible = farewell.maxVisibleCharacters;
        yield return new WaitForSecondsRealtime(1.25f);
        Assert.IsTrue(shop.gameObject.activeInHierarchy);
        Assert.AreEqual(visible, farewell.maxVisibleCharacters);
        shop.SendMessage("OnApplicationPause", false);
        shop.SendMessage("OnApplicationFocus", true);
        float resumeDeadline = Time.realtimeSinceStartup + 2;
        while (farewell.maxVisibleCharacters <= visible && Time.realtimeSinceStartup < resumeDeadline)
        {
            MaintainForeground(shop);
            yield return null;
        }
        Assert.Greater(farewell.maxVisibleCharacters, visible, "The farewell resumes from the interrupted line.");
        shop.SendMessage("OnApplicationFocus", false);
        visible = farewell.maxVisibleCharacters;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.IsTrue(shop.gameObject.activeInHierarchy);
        Assert.AreEqual(visible, farewell.maxVisibleCharacters, "A second interruption stops speech even without a pause callback.");
        shop.SendMessage("OnApplicationFocus", true);
        yield return WaitForShopToClose(shop);
        Assert.IsFalse(shop.gameObject.activeInHierarchy);
    }

    [UnityTest] public IEnumerator MerchantHumsReactsAndWavesBackToHome()
    {
        Size(720,1280);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        string motionKey = PresentationPreferences.ReducedMotionKey;
        bool hadMotion = PlayerPrefs.HasKey(motionKey);
        int previousMotion = PlayerPrefs.GetInt(motionKey);
        const string sfxKey = "DungeonMatcher.Audio.SfxMuted";
        bool hadSfx = PlayerPrefs.HasKey(sfxKey);
        bool oldSfx = AudioPreferences.SfxMuted;
        const string musicKey = "DungeonMatcher.Audio.MusicMuted";
        bool hadMusic = PlayerPrefs.HasKey(musicKey);
        bool oldMusic = AudioPreferences.MusicMuted;
        int previousRate = Time.captureFramerate;
        string output = Path.Combine(Output, "Reactions", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);
        try
        {
            Time.captureFramerate = 40;
            PlayerPrefs.SetInt(motionKey, 0);
            AudioPreferences.SetSfxMuted(false);
            profile = AccountProgression.UseDisposableProfile(Seed(new AccountSave { gold = 600 }));
            SceneManager.LoadScene("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var player = BackgroundMusicPlayer.Instance;
            var tracks = Resources.Load<BackgroundMusicSettings>("Audio/BackgroundMusicSettings");
            Assert.That(tracks.ShopClip, Is.Not.Null);
            Assert.That(tracks.ShopClip, Is.Not.EqualTo(tracks.MusicClip));
            menu.ShowShop();
            var shop = Object.FindFirstObjectByType<ShopMenuController>();
            var list = shop.GetComponentInChildren<ScrollRect>();
            var header = list.transform.parent.Find("Merchant");
            var mouse = header.Find("Shopkeeper").GetComponent<Image>();
            var speech = header.Find("SpeechBubble/MerchantComment").GetComponent<TMP_Text>();
            var shopMusic = player.GetComponents<AudioSource>().Single(source => source.clip == tracks.ShopClip);
            // Streaming clips may not have finished loading in the exact frame of the click.
            float audioDeadline = Time.realtimeSinceStartup + 1f;
            while (!shopMusic.isPlaying && Time.realtimeSinceStartup < audioDeadline) yield return null;
            Assert.That(shopMusic.loop && shopMusic.isPlaying,
                $"Opening the shop starts its loop. Clip {shopMusic.clip.loadState}, loop {shopMusic.loop}, " +
                $"paused {AudioListener.pause}, focused {Application.isFocused}, DSP {AudioSettings.dspTime}");
            Assert.That(shopMusic.mute, Is.EqualTo(AudioPreferences.MusicMuted));
            player.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(shopMusic.isPlaying, "Backgrounding pauses the shop track.");
            player.SendMessage("OnApplicationPause", false);
            Assert.IsTrue(shopMusic.isPlaying, "The same shop track resumes after a phone interruption.");
            AudioPreferences.SetMusicMuted(true);
            Assert.That(player.GetComponents<AudioSource>().All(source => source.mute));
            AudioPreferences.SetMusicMuted(false);
            Assert.That(shopMusic.mute, Is.False);
            Assert.That(mouse.GetComponents<AudioSource>().Length, Is.EqualTo(1), "Only the speaking voice belongs to the shopkeeper.");
            foreach (var clip in new[] { ("Humming",16), ("Talking",6), ("Goodbye",20) })
            {
                var poses = Resources.LoadAll<Sprite>("UI/MerchantMotion/" + clip.Item1);
                Assert.AreEqual(clip.Item2, poses.Length);
                Assert.IsTrue(poses.All(s => s.rect.size == new Vector2(63,62) && s.texture.filterMode == FilterMode.Point));
            }
            var mouth = mouse.transform.Find("SpeakingMouth").GetComponent<Image>();
            var voice = mouse.GetComponents<AudioSource>().Single(a=>a.clip.name=="MerchantLetter");
            Assert.That(speech.font,Is.SameAs(GameUi.TmpFont));
            Assert.That(speech.maxVisibleCharacters,Is.LessThan(speech.text.Length));
            var openings = new System.Collections.Generic.HashSet<Sprite>();
            int observedLetters=0, capturedCharacters=-1;
            bool mouthRested=false, pulsed=false;
            string lastPose = "";
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 2.75f)
            {
                MaintainForeground(shop);
                if (mouth.enabled) openings.Add(mouth.sprite);
                int shown = speech.maxVisibleCharacters;
                if (shown != capturedCharacters)
                {
                    capturedCharacters=shown;
                    string frame=$"Greeting-{Mathf.RoundToInt(1000*(Time.unscaledTime-start)):D4}";
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,frame+".png"));
                }
                if (shown>0 && shown < speech.text.Length && voice.isPlaying) observedLetters++;
                if (shown>0 && shown<=speech.textInfo.characterCount)
                {
                    var ch=speech.textInfo.characterInfo[shown-1];
                    if (ch.isVisible)
                    {
                        var vertices=speech.textInfo.meshInfo[ch.materialReferenceIndex].vertices;
                        pulsed |= Mathf.Abs((vertices[ch.vertexIndex+2].x-vertices[ch.vertexIndex].x) -
                            (ch.topRight.x-ch.bottomLeft.x)) > .05f;
                    }
                }
                if (shown==speech.text.Length && !mouth.enabled) mouthRested=true;
                if (mouse.sprite.name.StartsWith("Humming_") && lastPose != mouse.sprite.name)
                {
                    lastPose = mouse.sprite.name;
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(output, lastPose+".png")));
                }
                yield return null;
            }
            Assert.That(observedLetters,Is.GreaterThan(1),"audible glyphs during the greeting");
            Assert.That(openings.Count,Is.EqualTo(2),"both muzzle openings");
            Assert.That(pulsed,Is.True,"the incoming glyph scales about its center");
            Assert.That(mouthRested,Is.True,"closed mouth when the greeting ends");
            Assert.IsTrue(lastPose.StartsWith("Humming_"));
            Assert.That(voice.isPlaying, Is.False, "Browsing settles into silence.");
            Assert.IsTrue(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Any(listener => listener.isActiveAndEnabled));
            list.verticalNormalizedPosition = 0;
            // The shop counts foreground browsing time. A background batch
            // Editor may lose focus during the twenty-second wait.
            yield return Until(() => speech.text.StartsWith("Well..."), shop);
            speech.ForceMeshUpdate();
            Assert.IsFalse(speech.isTextOverflowing);
            yield return Capture(Path.Combine(output,"Browsing-remark.png"));

            string[] keywords = {"scrapes","shield","fuse","health","color"};
            for (int i = 0; i < list.content.childCount; i++)
            {
                var buy = list.content.GetChild(i).Find("Contents/Buy").GetComponent<Button>();
                buy.onClick.Invoke();
                StringAssert.Contains(keywords[i], speech.text.ToLowerInvariant());
                yield return null;
                yield return Until(()=>speech.maxVisibleCharacters>0 && mouth.enabled, shop);
                Assert.That(speech.maxVisibleCharacters,Is.LessThan(speech.text.Length));
            }
            AudioPreferences.SetSfxMuted(true);
            yield return Until(()=>speech.maxVisibleCharacters==speech.text.Length, shop);
            Assert.That(voice.isPlaying,Is.False);
            Assert.That(mouth.enabled,Is.False);
            AudioPreferences.SetSfxMuted(false);
            yield return Capture(Path.Combine(output, "Purchase.png"));
            var back = header.Find("Back").GetComponent<Button>();
            back.onClick.Invoke();
            back.onClick.Invoke();
            int gold = AccountProgression.Current.Gold;
            list.content.GetChild(0).Find("Contents/Buy").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(gold, AccountProgression.Current.Gold);
            Assert.AreEqual("See you 'round!", speech.text);
            start = Time.unscaledTime;
            lastPose = "";
            while (shop.gameObject.activeInHierarchy && Time.unscaledTime - start < 1.5f)
            {
                MaintainForeground(shop);
                if (lastPose != mouse.sprite.name)
                {
                    lastPose = mouse.sprite.name;
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(output,lastPose+".png")));
                }
                yield return null;
            }
            Assert.IsFalse(shop.gameObject.activeInHierarchy);
            Assert.That(player.GetComponents<AudioSource>().Any(source => source.clip == tracks.MusicClip && source.isPlaying),
                "Leaving restores the menu track.");
            Assert.That(Time.unscaledTime-start, Is.InRange(.95f,1.4f));
            Assert.IsTrue(menu.GetComponentsInChildren<Button>().Any(b => b.name == "ShopButton"));
            yield return Capture(Path.Combine(output,"Home.png"));
            PlayerPrefs.SetInt(motionKey,1);
            menu.ShowShop(); yield return null;
            Assert.AreEqual("MouseHappy", mouse.sprite.name);
            Assert.AreEqual("Have a look around!", speech.text);
            back.onClick.Invoke(); yield return null;
            Assert.AreEqual("Goodbye_04", mouse.sprite.name);
            yield return WaitForShopToClose(shop);
            File.WriteAllText(Path.Combine(Output, "last-reaction-capture.txt"), Path.GetFullPath(output));
        }
        finally
        {
            Time.captureFramerate = previousRate;
            AudioPreferences.SetSfxMuted(oldSfx);
            AudioPreferences.SetMusicMuted(oldMusic);
            if (!hadMusic) PlayerPrefs.DeleteKey(musicKey);
            if (!hadSfx) PlayerPrefs.DeleteKey(sfxKey);
            if (hadMotion) PlayerPrefs.SetInt(motionKey,previousMotion);
            else PlayerPrefs.DeleteKey(motionKey);
        }
    }


    [UnityTest] public IEnumerator EquippedPotionAndBombUseTheirShopSpritesInBattle()
    {
        Size(720, 1280);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        yield return CheckEquippedSprites();
    }

    private IEnumerator CheckEquippedSprites()
    {
        profile = AccountProgression.UseDisposableProfile(Seed(new AccountSave {
            potions = 3, bombs = 3, equipPotions = true, equipBombs = true
        }));
        SceneManager.LoadScene("MainMenu");
        yield return Until(() => Object.FindFirstObjectByType<MainMenuController>() != null);
        Object.FindFirstObjectByType<MainMenuController>().ShowShop();
        yield return Until(() => Object.FindFirstObjectByType<ShopMenuController>()?.GetComponentInChildren<ScrollRect>() != null);
        var shop = Object.FindFirstObjectByType<ShopMenuController>();
        var list = shop.GetComponentInChildren<ScrollRect>();
        var kinds = new[] { ConsumableKind.HealthPotion, ConsumableKind.Bomb };
        var shopSprites = new System.Collections.Generic.Dictionary<ConsumableKind, Sprite>();
        foreach (var kind in kinds)
        {
            var icon = list.content.Find($"{kind}/Contents/ItemSocket/ItemIcon").GetComponent<Image>();
            Assert.IsNotNull(icon.sprite, kind.ToString());
            shopSprites.Add(kind, icon.sprite);
        }

        SceneManager.LoadScene("Game");
        yield return Until(GameplayPixelLayoutTests.BattleHudReady);
        var hud = RunSession.Current.GetComponent<RunControlsUI>().GameplayCanvas;
        var buttons = hud.GetComponentsInChildren<Button>();
        foreach (var size in new[] { new Vector2Int(360, 640), new Vector2Int(720, 1280) })
        {
            Size(size.x, size.y);
            yield return Until(() => Screen.width == size.x && Screen.height == size.y);
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var kind in kinds)
            {
                var holder = buttons.Single(button => button.name == kind.ToString());
                var icon = holder.transform.Find("Icon").GetComponent<Image>();
                Assert.That(icon.overrideSprite, Is.SameAs(shopSprites[kind]), kind.ToString());
                var frame = GameplayPixelLayoutController.ScreenRect((RectTransform)holder.transform);
                var art = GameplayPixelLayoutController.ScreenRect(icon.rectTransform);
                Assert.That(Vector2.Distance(frame.center, art.center), Is.LessThan(2f), kind.ToString());
                Assert.That(art.width, Is.InRange(1f, frame.width - 2f));
                Assert.That(art.height, Is.InRange(1f, frame.height - 2f));
            }
            yield return Capture(Path.Combine(Output, $"EquippedSupplies-{size.x}x{size.y}.png"));
        }
    }

    [UnityTest] public IEnumerator SelectedVariantsWorkInTheGameScene()
    {
        Size(720,1280);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        foreach(var kind in new[]{ConsumableKind.ShieldPotion,ConsumableKind.MegaPotion})
        {
            profile?.Dispose();
            string path=Seed(new AccountSave {potionKind=kind,bombKind=ConsumableKind.ColorBomb,shieldPotions=3,megaPotions=3,colorBombs=3,equipPotions=true,equipBombs=true});
            profile=AccountProgression.UseDisposableProfile(path);
            SceneManager.LoadScene("Game");yield return null;
            yield return Until(GameplayPixelLayoutTests.BattleHudReady);
            var run=RunSession.Current;
            Assert.AreEqual(kind,run.PotionKind); Assert.AreEqual(ConsumableKind.ColorBomb,run.BombKind);
            var button=run.GetComponent<RunControlsUI>().GameplayCanvas.GetComponentsInChildren<Button>().First(b=>b.name==kind.ToString());
            Assert.AreEqual(kind.ToString(),button.transform.Find("Icon").GetComponent<Image>().sprite.name);
            var colorSlot = run.GetComponent<RunControlsUI>().GameplayCanvas.GetComponentsInChildren<Button>().First(b => b.name == "ColorBomb");
            var colorIcon = colorSlot.transform.Find("Icon").GetComponent<Image>();
            CollectionAssert.Contains(Resources.LoadAll<Sprite>("VFX/BombRefinement/Idles/Star"), colorIcon.sprite);

            if(kind==ConsumableKind.MegaPotion) {
                Assert.IsFalse(run.TryUsePotion());run.Player.TryTakeDamage(25);
                Assert.Less(run.Player.CurrentHealth,run.Player.MaximumHealth);
                button.onClick.Invoke();Assert.AreEqual(run.Player.MaximumHealth,run.Player.CurrentHealth);
            } else {
                run.Player.GrantShield(5);button.onClick.Invoke();
                var saved=run.Player.CaptureContinuation();
                Assert.Greater(saved.potionShield,0);Assert.AreEqual(3,saved.potionShieldMoves);
                run.Player.RestoreContinuation(saved);
                for(int i=0;i<3;i++)run.Player.AdvancePotionShield();
                Assert.AreEqual(5,run.Player.CurrentShield);
            }
            Assert.AreEqual(2,run.Charges(kind));
            Assert.IsTrue(run.ToggleBombTargeting());run.CancelTargeting();Assert.AreEqual(3,run.Charges(run.BombKind));
            var gem=run.Board.GetGem(0,0);
            var targets=Enumerable.Range(0,run.Board.Width).SelectMany(x=>Enumerable.Range(0,run.Board.Height).Select(y=>run.Board.GetGem(x,y)))
                .Where(g=>run.Board.IsSupplyTarget(gem,g,1,true)).ToArray();
            Assert.IsTrue(targets.All(g=>g.Type==gem.Type));
            Assert.IsTrue(run.Continuation.SaveNow());
            Assert.IsTrue(run.TryUseBomb(gem));Assert.IsTrue(run.Board.IsBusy);
            Assert.AreEqual(2,run.Charges(run.BombKind));
            Assert.IsTrue(run.Continuation.SaveNow());
            string inFlight = File.ReadAllText(path);
            yield return Until(() =>
            {
                if (Application.isBatchMode && Time.timeScale == 0) GameplayPixelLayoutTests.BattleHudReady();
                return !run.Board.IsBusy;
            });
            Assert.IsTrue(targets.All(g=>g==null || run.Board.GetGem(g.Column,g.Row)!=g));
            SceneManager.LoadScene("MainMenu");yield return null;
            if (kind == ConsumableKind.ShieldPotion)
            {
                File.WriteAllText(path, inFlight);
                profile.Dispose();
                profile = AccountProgression.UseDisposableProfile(path);
                SceneManager.LoadScene("Game");yield return null;
                yield return Until(()=>RunSession.Current?.Continuation!=null && !RunSession.Current.Continuation.IsRestoring);
                var restored = RunSession.Current;
                Assert.IsNull(restored.Continuation.Error);
                Assert.AreEqual(ConsumableKind.ColorBomb, restored.BombKind);
                Assert.AreEqual(2,restored.Charges(restored.BombKind));
                Assert.AreEqual(2,AccountProgression.Current.Owned(restored.BombKind));
                Assert.AreEqual(2,restored.Charges(restored.PotionKind));
                restored.GetComponent<RunControlsUI>().Close();
                SceneManager.LoadScene("MainMenu");yield return null;
            }
        }
    }
}
