using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

public sealed class ZoneTitleCard : MonoBehaviour
{
    private RectTransform strip, plaque;
    private TMP_Text label;
    private CanvasGroup group;
    private Canvas canvas;
    private Rect previousSafe;
    private Vector2 previousScreen;
    private float previousScale;
    private static WaveController directOpening;
    public static bool HoldingDirectOpening => directOpening;
    public float Alpha { set => group.alpha = value; }
    public string Title { set => label.text = value; }

    public static ZoneTitleCard Create(RectTransform parent, string name)
    {
        var rect = GameUi.Rect("LocationBanner", parent, Vector2.zero, Vector2.zero);
        var backing = rect.gameObject.AddComponent<Image>();
        backing.color = new Color(0, 0, 0, .58f);
        backing.raycastTarget = false;
        var card = rect.gameObject.AddComponent<ZoneTitleCard>();
        card.strip = rect;
        card.canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
        card.group = rect.gameObject.AddComponent<CanvasGroup>();
        card.group.blocksRaycasts = false;
        card.group.alpha = 0;
        card.label = GameUi.Label("Location", rect, name, Vector2.one, Vector2.zero, 24);
        card.Place();
        return card;
    }

    public void BindPlaque()
    {
        var tracker = FindFirstObjectByType<WaveTrackerUI>();
        plaque = tracker ? (RectTransform)tracker.transform : null;
        Place();
    }

    private void LateUpdate()
    {
        if (previousSafe != Screen.safeArea || previousScreen != new Vector2(Screen.width, Screen.height) ||
            !Mathf.Approximately(previousScale, canvas.scaleFactor)) Place();
    }

    private void Place()
    {
        var safe = previousSafe = Screen.safeArea;
        previousScreen = new Vector2(Screen.width, Screen.height);
        float scale = previousScale = Mathf.Max(.001f, canvas.scaleFactor);
        int zoom = Mathf.Max(1, BattleFloorAnchor.PhysicalPixelScale, Mathf.CeilToInt(GameplayPixelLayoutController.BattleWidth / 512f),
            Mathf.CeilToInt(Screen.height / 1024f));
        float height = 36 * zoom;
        float top = safe.yMax - 86 * zoom;
        if (plaque) top = GameplayPixelLayoutController.ScreenRect(plaque).yMin - 36 * zoom;
        float y = Mathf.Clamp(top - height * .5f, safe.yMin + height * .5f, safe.yMax - height * .5f);
        strip.sizeDelta = new Vector2(Screen.width, height) / scale;
        strip.anchoredPosition = Vector2.up * Mathf.Round(y - Screen.height * .5f) / scale;
        label.rectTransform.sizeDelta = new Vector2(Mathf.Max(1, safe.width - 28 * zoom), height) / scale;
        label.rectTransform.anchoredPosition = Vector2.right * Mathf.Round(safe.center.x - Screen.width * .5f) / scale;
        PixelTextFitter.ApplyNativeMenu(label, 32 * zoom / scale);
    }

    // Retry and direct Game-scene starts skip the gate, but still introduce the actual zone.
    public static bool BeginDirectOpening(WaveController waves)
    {
        var run = RunSession.Current;
        var tracker = FindFirstObjectByType<WaveTrackerUI>();
        if (!run || !run.Zone || !tracker || run.Continuation.IsRestoring) return false;
        var root = (RectTransform)tracker.GetComponentInParent<Canvas>().rootCanvas.transform;
        var card = Create(root, run.Zone.Definition.displayName);
        directOpening = waves;
        card.StartCoroutine(card.ShowOpening(run, waves));
        return true;
    }

    private IEnumerator ShowOpening(RunSession run, WaveController waves)
    {
        using (run.Board.AcquireExternalInputBlock())
        {
            var scenery = FindFirstObjectByType<DungeonPresentationArt>();
            while (!run.InitialStateReady || !run.Board.CanCaptureContinuation || (scenery && !scenery.HasRenderedScenery))
                yield return null;
            BindPlaque();
            float elapsed = 0;
            while (elapsed < .81f)
            {
                elapsed += Mathf.Min(Time.deltaTime, .05f);
                Alpha = Mathf.Min(Mathf.Clamp01(elapsed / .13f), Mathf.Clamp01((.81f - elapsed) / .2f));
                yield return null;
            }
            directOpening = null;
            waves.SpawnCurrentWave();
        }
        Destroy(gameObject);
    }
}
