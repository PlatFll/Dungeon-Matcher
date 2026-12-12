using UnityEngine;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

/// <summary>Only owner of the safe gameplay root and the three screen sections.</summary>
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public sealed class GameplayPixelLayoutController : MonoBehaviour
{
    public const int Inset = 4;
    public const int Gap = 6;
    // Two native 80px corners plus a 16px straight segment. The 64px button
    // has 40px clear space above/below it inside the 16px border.
    public const int BottomHeight = 176;
    public const int ReferenceBottomHeight = 156;
    public const int MaximumBottomHeight = BottomHeight + 64;
    // Leave one extra frame-width above the character band for the 80px Miner
    // action canvas on short viewports. Character texel scale stays unchanged.
    public const int MinimumBattleHeight = 4 * AssetsPPU + 16;
    public const int PreferredBattleHeight = 320;
    public const int MaximumBattleHeight = PreferredBattleHeight + PreferredBattleHeight / 2;
    public const int AssetsPPU = 64;
    public const int NativeFrameThickness = 16;
    public const int PreferredGap = 2 * NativeFrameThickness;
    public static readonly Vector2 WaveTrackerLogicalSize = new Vector2(264f, 44f);
    // Player section + section margins + enemy content padding + three 80px
    // slot allocations. Each slot includes its two 3px authored side gaps.
    public const int MinimumViewportWidth = 146 + 6 + 12 + 6 + 2 * 19 + 3 * 80;

    // The established Dungeon registration reserves 20 native units on each
    // side of a 364-unit board opening. Zone ornaments must not shrink the grid.
    public static float BoardLayoutExtent(float cells) => cells * (1f + 40f / 364f);
    public static readonly Rect SharedPlayerRegistration = new Rect(11, 28, 129, 252);
    public const float SharedTopRegistrationHeight = 298;

    // On unfolded displays the usable height, not the entire panel width,
    // determines the playfield. Keep the world backdrop full bleed. A small
    // margin beyond 9:16 accommodates gesture bars on short phones.
    private static Rect BattleBounds(Rect safe)
    {
        float width = Mathf.Min(safe.width, Mathf.Max(360f, Mathf.Floor(safe.height * .59f)));
        safe.x += Mathf.Floor((safe.width - width) * .5f);
        safe.width = width;
        return safe;
    }

    public static float BattleWidth => BattleBounds(BattleSafeArea).width;

    internal static Rect BattleSafeArea
    {
        get
        {
            Rect safe = Screen.safeArea;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            safe = ValidationSafeArea ?? safe;
#endif
            return safe;
        }
    }

    public static Geometry CalculateShared(int width, int height, Rect safe, Vector2 boardPixels)
    {
        var bounds = BattleBounds(safe);
        var result = Calculate(width, height, bounds, boardPixels,
            CombatMoveClock.Unified ? PreferredBattleHeight : MinimumBattleHeight, true);
        if (!result.Fits)
            result = CalculateCompactDungeon(width, height, bounds, boardPixels);
        else if (result.Top.width > 620)
        {
            // A 720/1440-wide 16:9 phone can otherwise halve the HUD while its
            // characters stay full size. Choose the closest native density only
            // when the portrait controls fit and the board retains its footprint.
            int scale = Mathf.Max(result.Scale + 1, Mathf.RoundToInt(bounds.width / 360f));
            var compact = CalculateCompactDungeon(width, height, bounds, boardPixels, scale);
            if (compact.Fits && compact.Top.width < 400 &&
                compact.Board.width * compact.Scale >= result.Board.width * result.Scale * .87f)
                result = compact;
        }
        if (result.Fits) result.Safe = safe;
        return result;
    }

    public Rect SharedPlayerRect(Vector2 sectionSize)
    {
        // Non-reference HUDs retain their native 176px enclosure. That extra
        // space comes from the battle region, never from the board or portrait.
        float canonicalHeight = Current.Top.height + legacyBottomExtra;
        var source = SharedPlayerRegistration;
        return new Rect(Mathf.Round(source.x * sectionSize.x / 470f),
            Mathf.Round((SharedTopRegistrationHeight - source.yMax) * canonicalHeight / SharedTopRegistrationHeight),
            Mathf.Round(source.width * sectionSize.x / 470f),
            Mathf.Round(source.height * canonicalHeight / SharedTopRegistrationHeight));
    }
    private float legacyBottomExtra;
    // Legacy HUD enclosures borrow height from TopHUD; actors keep the canonical floor.
    public float BattleFloorCompensation => legacyBottomExtra;

    public struct Geometry
    {
        public int Scale;
        public Rect Safe, Viewport, Top, Board, Bottom;
        public float BoardTexelRatio;
        public bool FractionalBoardScale;
        public bool Fits;
    }

    public Geometry Current { get; private set; }
    public RectTransform TopHud { get; private set; }
    public RectTransform BoardArea { get; private set; }
    public RectTransform BottomHud { get; private set; }
    private RectTransform safeRoot;
    private Canvas canvas;
    private CanvasScaler scaler;
    private BoardVisuals board;
    private Vector2 lastScreen;
    private Rect lastSafe;
    private Rect lastCanvasRect;
    private Vector2 lastBoard;
    private bool initialized;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static Rect? ValidationSafeArea;
    private int validationFrames;

    private void ValidateRenderedLayout(UnityEngine.Rendering.ScriptableRenderContext context, Camera renderedCamera)
    {
        // Inspect after all LateUpdate presentation and the board/PPC render
        // callbacks, never halfway through an animated frame's Update phase.
        if (renderedCamera != Camera.main || validationFrames <= 0 || --validationFrames != 0) return;
        var errors = GameplayPixelLayoutValidator.Validate(this, out string report);
        if (errors.Count == 0) Debug.Log("Pixel layout validated: " + report, this);
        else Debug.LogError("Pixel layout FAILED: " + report + string.Join("\n", errors), this);
    }
#endif

    public static Geometry Calculate(int width, int height, Rect safe, Vector2 boardPixels, int minimumBattleHeight = MinimumBattleHeight, bool referenceComposition = false)
    {
        // Transient zero/invalid device reports must not produce negative sizes,
        // divide by zero, or overwrite the last usable scene geometry.
        if (width <= 0 || height <= 0 || !Finite(safe.x) || !Finite(safe.y) ||
            !Finite(safe.width) || !Finite(safe.height) || safe.width <= 0 || safe.height <= 0 ||
            !Finite(boardPixels.x) || !Finite(boardPixels.y) || boardPixels.x <= 0 || boardPixels.y <= 0)
            return default;
        safe = Rect.MinMaxRect(Mathf.Ceil(Mathf.Max(0, safe.xMin)),
            Mathf.Ceil(Mathf.Max(0, safe.yMin)), Mathf.Floor(Mathf.Min(width, safe.xMax)),
            Mathf.Floor(Mathf.Min(height, safe.yMax)));
        // Start with the largest integer fitting actual native battle content.
        // Feasibility below includes the board and all vertical requirements.
        // Shared silver buttons and the three slots fit the responsive
        // composition from 400 units. The legacy fixed frames need all 448.
        int minWidth = referenceComposition ? 400 : MinimumViewportWidth;
        int scale = Mathf.Max(1, Mathf.FloorToInt(safe.width / (minWidth + 2 * Inset)));
        if (safe.width <= 0 || safe.height <= 0) return default;
        for (; scale >= 1; scale--)
        {
            float x = Mathf.Ceil(safe.xMin / scale) * scale + Inset * scale;
            float y = Mathf.Ceil(safe.yMin / scale) * scale + Inset * scale;
            // Even logical dimensions keep centered even-size art on the grid.
            float w = Mathf.Floor((safe.xMax - Inset * scale - x) / (2 * scale)) * 2;
            float h = Mathf.Floor((safe.yMax - Inset * scale - y) / (2 * scale)) * 2;
            int minimumBottom = referenceComposition ? ReferenceBottomHeight : BottomHeight;
            int preferredGap = referenceComposition ? Gap : PreferredGap;
            float available = h - minimumBottom - 2 * Gap - minimumBattleHeight;
            float fit = Mathf.Min(w * (referenceComposition ? .85f : 1f) * scale / boardPixels.x, available * scale / boardPixels.y);
            // Fill available space uniformly; whole texel steps made phone boards too small.
            float ratio = Mathf.Floor(fit * boardPixels.y / scale) * scale / boardPixels.y;
            if (w < minWidth || h <= 0 || ratio <= 0) continue;
            // A 1x layout can also run out of height (e.g. a 480px phone
            // with both OS bars). Let the shared caller try the compact HUD.
            if (referenceComposition && available < w * .74f) continue;
            Geometry result = new Geometry { Scale = scale, Safe = safe,
                Viewport = new Rect(x, y, w * scale, h * scale),
                BoardTexelRatio = ratio, FractionalBoardScale = Mathf.Abs(ratio - Mathf.Round(ratio)) > 0.00001f };
            float boardWidth = Mathf.Ceil(boardPixels.x * ratio / scale - 0.0001f);
            float boardHeight = Mathf.Ceil(boardPixels.y * ratio / scale - 0.0001f);
            float remainingHeight = h - minimumBottom - boardHeight;
            // Grow the enclosures only when the preferred battle would leave
            // excessive blank gutters. Art stays native; frame edges tile.
            float desiredBattle = Mathf.Clamp(remainingHeight - 2 * preferredGap,
                Mathf.Max(PreferredBattleHeight,minimumBattleHeight), Mathf.Max(MaximumBattleHeight,minimumBattleHeight));
            float battleHeight = Mathf.Min(desiredBattle, remainingHeight - 2 * Gap);
            if (battleHeight < minimumBattleHeight) continue;
            float bottomHeight = minimumBottom + Mathf.Clamp(
                remainingHeight - battleHeight - 2 * preferredGap, 0, MaximumBottomHeight - minimumBottom);
            // Centered even-size controls need an even logical enclosure too.
            bottomHeight = Mathf.Floor(bottomHeight / 2) * 2;
            // Pin both HUDs to safe edges and balance spare height around the square board.
            float bottom = 0;
            result.Bottom = new Rect(0, bottom, w, bottomHeight);
            float topY = h - battleHeight;
            float boardY = bottomHeight + Mathf.Floor((topY - bottomHeight - boardHeight) / 2);
            result.Board = new Rect(Mathf.Floor((w - boardWidth) / 2), boardY,
                boardWidth, boardHeight);
            result.Top = new Rect(0, topY, w, battleHeight);
            result.Fits = true;
            return result;
        }
        return default;
    }

    public static Geometry CalculateCompactDungeon(int width, int height, Rect safe, Vector2 boardPixels, int scale = 1)
    {
        if (width <= 0 || height <= 0 || !Finite(safe.x) || !Finite(safe.y) ||
            !Finite(safe.width) || !Finite(safe.height) || safe.width <= 0 || safe.height <= 0 ||
            !Finite(boardPixels.x) || !Finite(boardPixels.y) || boardPixels.x <= 0 || boardPixels.y <= 0) return default;
        safe = Rect.MinMaxRect(Mathf.Ceil(Mathf.Max(0,safe.xMin)),Mathf.Ceil(Mathf.Max(0,safe.yMin)),
            Mathf.Floor(Mathf.Min(width,safe.xMax)),Mathf.Floor(Mathf.Min(height,safe.yMax)));
        if (scale < 1) return default;
        float x = Mathf.Ceil(safe.xMin / scale) * scale + Inset * scale;
        float y = Mathf.Ceil(safe.yMin / scale) * scale + Inset * scale;
        float w = Mathf.Floor((safe.xMax - Inset * scale - x) / (2 * scale)) * 2;
        float h = Mathf.Floor((safe.yMax - Inset * scale - y) / (2 * scale)) * 2;
        if (w < 320 || h < 560) return default;
        const int controls = 80;
        const int compactBoard = 264;
        float minimum = Mathf.Clamp(h - controls - 2 * Gap - compactBoard, 236, MinimumBattleHeight);
        float battle = Mathf.Clamp(Mathf.Floor(h - controls - 2 * Gap - w * .85f), minimum, PreferredBattleHeight);
        float size = Mathf.Floor(Mathf.Min(w * .85f, h - battle - controls - 2 * Gap));
        float ratio = size * scale / boardPixels.x;
        return new Geometry
        {
            Scale = scale, Safe = safe, Viewport = new Rect(x, y, w * scale, h * scale),
            Top = new Rect(0, h - battle, w, battle), Bottom = new Rect(0, 0, w, controls),
            Board = new Rect(Mathf.Floor((w - size) / 2), Mathf.Floor((h - battle + controls - size) / 2), size, size),
            BoardTexelRatio = ratio, FractionalBoardScale = Mathf.Abs(ratio - Mathf.Round(ratio)) > .00001f, Fits = true
        };
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    public void Initialize()
    {
        safeRoot = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        scaler = canvas.GetComponent<CanvasScaler>();
        TopHud = safeRoot.Find("TopHUD") as RectTransform;
        BoardArea = safeRoot.Find("GameArea") as RectTransform;
        BottomHud = safeRoot.Find("BottomHUD") as RectTransform;
        board = FindFirstObjectByType<BoardVisuals>();
        if (TryGetComponent(out SafeAreaFitter safeFitter)) safeFitter.enabled = false;
        initialized = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= ValidateRenderedLayout;
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += ValidateRenderedLayout;
#endif
        Refresh(true);
    }

    private int lastMinimumBattleHeight;
    private bool lastReferenceComposition;
    private void LateUpdate() { if (initialized) Refresh(false); }

    public void Refresh(bool force)
    {
        if (board == null || TopHud == null || BoardArea == null || BottomHud == null) return;
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        Vector2 source = new Vector2(board.LayoutLocalWidth, board.LayoutLocalHeight) * AssetsPPU;
        Rect safe = Screen.safeArea;
        Rect canvasRect = canvas.pixelRect;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        safe = ValidationSafeArea ?? safe;
#endif
        // The simulator may publish Screen before resizing the actual Canvas.
        // Refit static art once that projection catches up on the next frame.
        bool referenceComposition = BattlePresentationSkin.Folder != null;
        int minimumBattleHeight = CombatMoveClock.Unified ? PreferredBattleHeight : MinimumBattleHeight;
        if (!force && referenceComposition == lastReferenceComposition && minimumBattleHeight == lastMinimumBattleHeight && screen == lastScreen && safe == lastSafe && source == lastBoard && canvasRect == lastCanvasRect) return;
        lastReferenceComposition = referenceComposition;
        lastMinimumBattleHeight = minimumBattleHeight;
        lastScreen = screen; lastSafe = safe; lastBoard = source; lastCanvasRect = canvasRect;
        // The board follows the camera in physical pixels. Keep the same
        // reference in every zone, including after a travel or window resize.
        var camera = Camera.main;
        if (camera && camera.TryGetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>(out var pixelCamera))
        {
            pixelCamera.refResolutionX = Mathf.Clamp(Screen.width, 1, 360);
            pixelCamera.refResolutionY = Mathf.Clamp(Screen.height, 1, 640);
        }
        var geometry = CalculateShared(Screen.width, Screen.height, safe, source);
        legacyBottomExtra = geometry.Fits && !referenceComposition && geometry.Bottom.height >= ReferenceBottomHeight
            ? Mathf.Max(0, BottomHeight - geometry.Bottom.height) : 0;
        if (legacyBottomExtra > 0)
        {
            geometry.Bottom.height += legacyBottomExtra;
            geometry.Board.y += legacyBottomExtra;
            geometry.Top.y += legacyBottomExtra;
            geometry.Top.height -= legacyBottomExtra;
        }
        Current = geometry;
        if (!Current.Fits)
        {
            Debug.LogError($"Gameplay pixel layout cannot fit screen {screen}, safe {safe}, board {source}.", this);
            return;
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = Current.Scale;
        scaler.referencePixelsPerUnit = AssetsPPU;
        canvas.scaleFactor = Current.Scale;
        canvas.referencePixelsPerUnit = AssetsPPU;
        canvas.pixelPerfect = true;
        // Root anchors describe physical screen edges, independent of scaler timing.
        safeRoot.anchorMin = new Vector2(Current.Viewport.xMin / Screen.width, Current.Viewport.yMin / Screen.height);
        safeRoot.anchorMax = new Vector2(Current.Viewport.xMax / Screen.width, Current.Viewport.yMax / Screen.height);
        safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        safeRoot.localScale = Vector3.one;
        SetRect(TopHud, Current.Top);
        SetRect(BoardArea, Current.Board);
        SetRect(BottomHud, Current.Bottom);
        // Device Simulator and device resize can update the Canvas one frame
        // after Screen. Resolve its new geometry before snapping static artwork.
        Canvas.ForceUpdateCanvases();
        // Keep the wave banner centered inside the battle area, directly under
        // the native 16px top frame instead of overlapping that border.
        RectTransform wave = safeRoot.Find("WaveTracker") as RectTransform;
        if (wave != null) wave.SetParent(TopHud, false);
        wave = TopHud.Find("WaveTracker") as RectTransform;
        if (wave != null)
        {
            wave.anchorMin = wave.anchorMax = wave.pivot = new Vector2(0.5f, 1);
            wave.anchoredPosition = new Vector2(0f, BattlePresentationSkin.Folder != null ? -21 : -NativeFrameThickness);
            wave.localScale = Vector3.one;
            if (wave.TryGetComponent(out Image waveImage)) GameplayPixelGrid.FitImage(waveImage,
                BattlePresentationSkin.Folder != null ? new Vector2(264, 54) : WaveTrackerLogicalSize);
        }
        if (BattlePresentationSkin.HasUnifiedControls && wave != null) BattlePresentationSkin.PlaceTopControl(wave,"Wave",TopHud);
        else if (DungeonPixelLabBattleArt.Controls is DungeonPixelLabBattleArt nativeArt && wave != null) nativeArt.PlaceControl(wave,"Wave",TopHud);
        if (TopHud.TryGetComponent(out TopBattlePresentationController presentation)) presentation.RefreshPresentation();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        validationFrames = 5;
#endif
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= ValidateRenderedLayout;
#endif
    }

    public static void SetRect(RectTransform target, Rect rectangle)
    {
        target.anchorMin = target.anchorMax = target.pivot = Vector2.zero;
        target.anchoredPosition = rectangle.position;
        target.sizeDelta = rectangle.size;
        target.localScale = Vector3.one;
    }

    // Unity layout runs on the main thread. Copy both corners before returning.
    private static readonly Vector3[] screenCorners = new Vector3[4];
    public static Rect ScreenRect(RectTransform target)
    {
        var corners = screenCorners;
        target.GetWorldCorners(corners);
        Canvas owner = target.GetComponentInParent<Canvas>();
        Camera camera = owner.renderMode == RenderMode.ScreenSpaceOverlay ? null : owner.worldCamera;
        Vector2 lo = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        Vector2 hi = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y),
            Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y));
    }
}
