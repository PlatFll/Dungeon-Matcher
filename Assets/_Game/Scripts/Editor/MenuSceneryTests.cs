using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class MenuSceneryTests
{
    private IDisposable profile;
    private static readonly string Output = Path.GetFullPath(".utmp/MenuSceneryEvidence");

    private static IEnumerator Until(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 45;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, end);
            yield return null;
        }
    }

    private static IEnumerator Capture(string filename)
    {
        string path = Path.Combine(Output, filename + ".png");
        var previous = File.GetLastWriteTimeUtc(path);
        ScreenCapture.CaptureScreenshot(path);
        yield return Until(() => File.Exists(path) && File.GetLastWriteTimeUtc(path) > previous && new FileInfo(path).Length > 0);
    }

    private static void CheckCutoutPixels(string filename, Rect safeArea, Rect hall, Sprite upper)
    {
        var shot = new Texture2D(2, 2);
        var native = new Texture2D(2, 2);
        try
        {
            Assert.IsTrue(shot.LoadImage(File.ReadAllBytes(Path.Combine(Output, filename + ".png"))));
            var pixels = shot.GetPixels32();
            int bottom = Mathf.CeilToInt(safeArea.yMax);
            for (int third = 0; bottom < shot.height && third < 3; third++)
            {
                int xMin = third * shot.width / 3;
                int xMax = (third + 1) * shot.width / 3;
                Color32 first = pixels[bottom * shot.width + xMin];
                bool textured = false;
                for (int y = bottom; y < shot.height && !textured; y += 2)
                    for (int x = xMin; x < xMax; x += 2)
                        if (!pixels[y * shot.width + x].Equals(first)) { textured = true; break; }
                Assert.IsTrue(textured, $"Empty camera-cutout band in third {third + 1} of {filename}");
            }
            Assert.IsTrue(native.LoadImage(File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(upper))));
            float scale = hall.width / native.width;
            int border = (int)upper.border.y;
            int rows = Mathf.FloorToInt((shot.height - hall.yMax) / scale);
            // Read the curved band itself on screen. A textured wall above a
            // horizontal lintel cannot satisfy these shoulder and crown checks.
            var stoneFace = new Color32(84, 69, 104, 255);
            int FaceHeight(int nativeX)
            {
                int x = Mathf.FloorToInt(hall.xMin + (nativeX + .5f) * scale);
                for (int y = shot.height - 1; y >= hall.yMax - 31 * scale; y--)
                    if (pixels[y * shot.width + x].Equals(stoneFace)) return y;
                Assert.Fail($"No arch stone at column {nativeX} in {filename}");
                return -1;
            }
            foreach (int side in new[] {0, 1})
            {
                int X(int x) => side == 0 ? x : 359 - x;
                Assert.Less(FaceHeight(X(66)), FaceHeight(X(100)));
                Assert.Less(FaceHeight(X(100)), FaceHeight(X(148)));
                Assert.Less(FaceHeight(X(148)), FaceHeight(180));
            }
            if (rows >= 40) Assert.Greater(FaceHeight(180), hall.yMax + 30 * scale);
            else if (rows >= 20) Assert.Greater(FaceHeight(180), hall.yMax + 12 * scale);

            // Just off the crown, both the outer slab and the inner keystone
            // must have a solid face at least four native pixels deep.
            int crownX = Mathf.FloorToInt(hall.xMin + 172.5f * scale);
            int faceDepth = 0, courses = 0;
            for (int row = -rows; row < 24; row++)
            {
                int y = Mathf.FloorToInt(hall.yMax - (row + .5f) * scale);
                faceDepth = pixels[y * shot.width + crownX].Equals(stoneFace) ? faceDepth + 1 : 0;
                if (faceDepth == 4) courses++;
            }
            Assert.AreEqual(2, courses, $"Outer slabs and inner crown in {filename}");
            for (int row = 0; row < rows; row += 3)
            {
                int spriteRow = row + 32;
                int sourceY = spriteRow < border ? spriteRow : border + (spriteRow - border) % (native.height - border);
                int screenY = Mathf.FloorToInt(hall.yMax + (row + .5f) * scale);
                foreach (int x in new[] {3, 22, 46, 48, 66, 113, 151, 179, 311, 334, 355})
                {
                    int screenX = Mathf.FloorToInt(hall.xMin + (x + .5f) * scale);
                    Assert.AreEqual((Color32)native.GetPixel(x, sourceY), pixels[screenY * shot.width + screenX],
                        $"Upper hall texel ({x}, {row}) on {filename}");
                }
            }
        }
        finally { Object.Destroy(shot); Object.Destroy(native); }
    }

    [UnityTearDown] public IEnumerator Cleanup()
    {
        GlobalMenuPixelRoot.ValidationSafeArea = null;
        profile?.Dispose();
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator HomeAndShopAcrossPortraitInsets()
    {
        Directory.CreateDirectory(Output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        profile = AccountProgression.UseDisposableProfile(Path.Combine(Output, Guid.NewGuid() + ".json"));
        SceneManager.LoadScene("MainMenu");
        yield return Until(() => Object.FindFirstObjectByType<MainMenuController>() != null);
        var menu = Object.FindFirstObjectByType<MainMenuController>();
        var fitter = menu.GetComponentInChildren<SafeAreaFitter>(true);
        if (!fitter) fitter = Object.FindFirstObjectByType<SafeAreaFitter>();
        var safe = (RectTransform)fitter.transform;
        Assert.IsTrue(fitter.isActiveAndEnabled);
        var sizes = new[] {new Vector2Int(720,1280), new Vector2Int(1080,1920), new Vector2Int(1080,2400), new Vector2Int(1080,2400), new Vector2Int(1080,2400), new Vector2Int(1080,2400), new Vector2Int(1080,2400), new Vector2Int(1080,2400)};
        var insets = new[] {new Rect(0,0,720,1280), new Rect(0,0,1080,1920), new Rect(0,0,1080,2280), new Rect(33,18,1035,2262), new Rect(12,36,1035,2262), new Rect(0,0,1080,2388), new Rect(0,0,1080,2040), new Rect(0,0,1080,2340)};
        for (int i = 0; i < sizes.Length; i++)
        {
            Vector2Int size = sizes[i];
            GameplayPixelLayoutTests.SetGameViewSize(size);
            yield return Until(() => Screen.width == size.x && Screen.height == size.y);
            Rect area = insets[i];
            // Feed the same physical inset to Home and the full-screen Shop.
            // Each real fitter must move its own controls, including a change of origin.
            GlobalMenuPixelRoot.ValidationSafeArea = area;
            yield return null;
            yield return new WaitForSecondsRealtime(.45f);
            string tag = i + "-" + size.x + "x" + size.y;
            var logo = GameObject.Find("DungeonMatcherLogo").GetComponent<Image>();
            var hall = GameObject.Find("MenuDungeonArtwork").GetComponent<Image>();
            Assert.IsNotNull(logo.sprite);
            Assert.IsNotNull(hall.sprite);
            Assert.AreEqual(FilterMode.Point, logo.sprite.texture.filterMode);
            Assert.AreEqual(FilterMode.Point, hall.sprite.texture.filterMode);
            yield return Capture("Home-" + tag);
            Assert.That(hall.sprite.rect.height, Is.EqualTo(1280));
            var hallBounds = GameplayPixelLayoutController.ScreenRect(hall.rectTransform);
            Assert.LessOrEqual(hallBounds.yMin, 1);
            var masonry = hall.transform.parent.Find("HallMasonry").GetComponent<Image>();
            Assert.IsTrue(masonry.isActiveAndEnabled);
            Assert.AreEqual(Image.Type.Tiled, masonry.type);
            Assert.IsFalse(masonry.raycastTarget);
            Assert.Less(masonry.transform.GetSiblingIndex(), hall.transform.GetSiblingIndex());
            Rect wall = GameplayPixelLayoutController.ScreenRect(masonry.rectTransform);
            Assert.That(wall.xMin, Is.EqualTo(0).Within(1));
            Assert.That(wall.xMax, Is.EqualTo(size.x).Within(1));
            Assert.That(wall.yMin, Is.EqualTo(0).Within(1));
            Assert.That(wall.yMax, Is.EqualTo(size.y).Within(1));
            Assert.LessOrEqual(GameplayPixelLayoutController.ScreenRect(logo.rectTransform).yMax, area.yMax + 1);
            foreach (var button in hall.transform.parent.GetComponentsInChildren<Button>())
            {
                Rect bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)button.transform);
                Assert.IsTrue(area.Contains(bounds.min) && area.Contains(bounds.max), button.name);
            }
            var upper = hall.transform.Find("HallUpperCourses").GetComponent<Image>();
            Assert.IsFalse(upper.raycastTarget);
            var crown = GameplayPixelLayoutController.ScreenRect(upper.rectTransform);
            Assert.That(crown.xMin, Is.EqualTo(hallBounds.xMin).Within(.01f));
            Assert.That(crown.xMax, Is.EqualTo(hallBounds.xMax).Within(.01f));
            Assert.That(crown.yMin, Is.EqualTo(hallBounds.yMax - 32 * hallBounds.width / 360).Within(.01f));
            Assert.GreaterOrEqual(crown.yMax + .01f, size.y);
            CheckCutoutPixels("Home-" + tag, area, hallBounds, upper.sprite);
            if (i == 2)
            {
                var peers = hall.transform.parent.Cast<Transform>()
                    .Where(t => t != hall.transform && t.gameObject.activeSelf).ToArray();
                foreach (var peer in peers) peer.gameObject.SetActive(false);
                yield return Capture("Floor-art-only");
                foreach (var peer in peers) peer.gameObject.SetActive(true);
                menu.GetComponentInChildren<MainMenuArtwork>().OpenSettings();
                yield return new WaitForSecondsRealtime(.32f);
                GameObject.Find("CloseMenuSettings").GetComponent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.32f);
                Assert.That(GameplayPixelLayoutController.ScreenRect(hall.rectTransform), Is.EqualTo(hallBounds));
            }
            menu.ShowShop();
            yield return new WaitForSecondsRealtime(.5f);
            var shop = Object.FindFirstObjectByType<ShopMenuController>();
            // This fixture measures an open, foreground shop. A batch Editor
            // can report focus loss when the Game view is resized.
            if (Application.isBatchMode && !Application.isFocused)
                shop.SendMessage("OnApplicationFocus", true);
            Assert.IsFalse(masonry.isActiveAndEnabled);
            var merchant = shop.GetComponentsInChildren<RectTransform>().First(r => r.name == "Merchant");
            var back = merchant.Find("Back").GetComponent<Button>();
            Rect backBounds = GameplayPixelLayoutController.ScreenRect((RectTransform)back.transform);
            Rect alcove = GameplayPixelLayoutController.ScreenRect((RectTransform)merchant.Find("StoneAlcove"));
            Assert.That(backBounds.yMax, Is.LessThanOrEqualTo(area.yMax + 1));
            Assert.That(backBounds.xMin, Is.GreaterThanOrEqualTo(area.xMin - 1));
            Assert.That(alcove.yMax, Is.EqualTo(area.yMax).Within(1));
            Debug.Log($"Menu scenery {tag} safe={area} alcove={alcove} back={backBounds}");
            var surround = merchant.Find("AlcoveSurround").GetComponent<RawImage>();
            Assert.IsFalse(surround.raycastTarget);
            Assert.AreEqual(i >= 2, surround.enabled);
            if (surround.enabled)
            {
                Rect spill = GameplayPixelLayoutController.ScreenRect(surround.rectTransform);
                Assert.That(spill.yMax, Is.EqualTo(size.y).Within(1));
                Assert.That(spill.xMin, Is.EqualTo(0).Within(1));
                Assert.That(spill.xMax, Is.EqualTo(size.x).Within(1));
                Assert.That(spill.yMin, Is.EqualTo(alcove.yMin).Within(1));
                Assert.That(spill.height / (surround.uvRect.height * surround.texture.height),
                    Is.EqualTo(alcove.height / 146).Within(.01f));
                Assert.That(merchant.Find("CurrencyPlaque").gameObject.activeInHierarchy, Is.True);
            }
            var speech = merchant.Find("SpeechBubble/MerchantComment").GetComponent<TMPro.TMP_Text>();
            yield return Until(() => speech.maxVisibleCharacters >= speech.textInfo.characterCount);
            yield return Capture("Shop-" + tag);
            if (i == 3)
            {
                // Move an already open shop to an equal-size safe area with a different origin.
                var shifted = insets[i + 1];
                GlobalMenuPixelRoot.ValidationSafeArea = shifted;
                yield return null;
                yield return null;
                var moved = GameplayPixelLayoutController.ScreenRect((RectTransform)merchant.Find("StoneAlcove"));
                var window = GameplayPixelLayoutController.ScreenRect(surround.rectTransform);
                Rect movedBack = GameplayPixelLayoutController.ScreenRect((RectTransform)back.transform);
                Assert.That(movedBack.xMin - backBounds.xMin, Is.EqualTo(shifted.xMin - area.xMin).Within(1));
                Assert.That(movedBack.yMax - backBounds.yMax, Is.EqualTo(shifted.yMax - area.yMax).Within(1));
                Assert.That(moved.yMax, Is.EqualTo(shifted.yMax).Within(1));
                Assert.That(moved.xMin, Is.EqualTo(shifted.xMin).Within(1));
                Assert.That(window.yMax, Is.EqualTo(size.y).Within(1));
                Assert.That(window.xMin, Is.EqualTo(0).Within(1));
            }
            back.onClick.Invoke();
            yield return Until(() => !shop.gameObject.activeInHierarchy);
            if (i == 3)
            {
                var returned = GameplayPixelLayoutController.ScreenRect(safe);
                Assert.That(returned.yMax, Is.EqualTo(insets[i + 1].yMax).Within(1));
                Assert.That(returned.xMin, Is.EqualTo(insets[i + 1].xMin).Within(1));
            }
            Assert.IsTrue(logo.isActiveAndEnabled);
            Assert.IsTrue(masonry.isActiveAndEnabled);
            Assert.IsFalse(surround.isActiveAndEnabled);
            if (i == 2)
            {
                menu.ShowShop();
                yield return null;
                menu.ShowHome();
                yield return Until(() => !shop.gameObject.activeInHierarchy);
                Assert.IsFalse(surround.isActiveAndEnabled);
            }
        }
    }
}
