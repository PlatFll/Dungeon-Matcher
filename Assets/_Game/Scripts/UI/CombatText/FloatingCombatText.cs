using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(TMP_Text))]
public sealed class FloatingCombatText :
    MonoBehaviour
{
    private RectTransform rectTransform;
    private TMP_Text textLabel;

    private Action<FloatingCombatText>
        releaseAction;

    private Vector2 startingPosition;
    private RectTransform laneBar;
    private Vector2 laneOffset;
    private Vector2 travelDistance;

    private Color baseColor;

    private float lifetime;
    private float elapsedTime;

    private float fadeStartNormalized;
    private float startScale;
    private float peakScale;

    private bool isPlaying;

    private void Awake()
    {
        CacheReferences();
    }

    private void CacheReferences()
    {
        if (rectTransform == null)
        {
            rectTransform =
                GetComponent<RectTransform>();
        }

        if (textLabel == null)
        {
            textLabel =
                GetComponent<TMP_Text>();
        }
    }

    /*
     * Keep the original API for ordinary combat text. Callers that do
     * not need directional spreading continue to use the style's travel
     * distance and jitter exactly as before.
     */
    public void Play(
        string displayedText,
        CombatTextStyle style,
        Vector2 localPosition,
        Action<FloatingCombatText> onFinished)
    {
        Play(
            displayedText,
            style,
            localPosition,
            Vector2.zero,
            onFinished
        );
    }

    /*
     * Presentation controllers can add a deliberate travel offset on top
     * of the shared style. Enemy damage uses this to fan rapid multi-hit
     * numbers left and right without changing healing or other text kinds.
     */
    public void Play(
        string displayedText,
        CombatTextStyle style,
        Vector2 localPosition,
        Vector2 additionalTravelDistance,
        Action<FloatingCombatText> onFinished)
    {
        CacheReferences();

        if (style == null)
        {
            Debug.LogError(
                "FloatingCombatText requires a valid style.",
                this
            );

            onFinished?.Invoke(this);
            return;
        }

        if (rectTransform == null ||
            textLabel == null)
        {
            Debug.LogError(
                "FloatingCombatText is missing its " +
                "RectTransform or TMP_Text component.",
                this
            );

            onFinished?.Invoke(this);
            return;
        }

        releaseAction =
            onFinished;

        laneBar = null;
        elapsedTime = 0f;
        isPlaying = true;

        lifetime =
            Mathf.Max(
                0.05f,
                style.Lifetime
            );

        fadeStartNormalized =
            Mathf.Clamp(
                style.FadeStartNormalized,
                0f,
                0.99f
            );

        startScale =
            Mathf.Max(
                0.01f,
                style.StartScale
            );

        peakScale =
            Mathf.Max(
                0.01f,
                style.PeakScale
            );

        startingPosition =
            localPosition;

        // The new stagger label should not consume a random roll or cross a neighbouring lane.
        float horizontalJitter = style.Kind == CombatTextKind.Stagger ? 0 :
            UnityEngine.Random.Range(
                -style.HorizontalJitter,
                style.HorizontalJitter
            );

        travelDistance =
            (style.Kind == CombatTextKind.Stagger || style.Kind == CombatTextKind.Block
                ? Vector2.up * 7f : style.TravelDistance) +
            additionalTravelDistance +
            Vector2.right *
            horizontalJitter;

        baseColor =
            style.Color;

        /*
         * Prevent an accidentally transparent style
         * from making the text invisible.
         */
        baseColor.a = 1f;

        ConfigureRectTransform();
        ConfigureText(displayedText, style);

        rectTransform.anchoredPosition =
            startingPosition;

        rectTransform.localScale =
            Vector3.one *
            startScale;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        textLabel.ForceMeshUpdate();
    }

    private void ConfigureRectTransform()
    {
        rectTransform.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        rectTransform.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rectTransform.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rectTransform.sizeDelta =
            new Vector2(
                120f,
                50f
            );

        rectTransform.localRotation =
            Quaternion.identity;
    }

    private void ConfigureText(
        string displayedText,
        CombatTextStyle style)
    {
        textLabel.enabled = true;

        textLabel.text =
            displayedText;

        textLabel.fontSize =
            Mathf.Max(
                1f,
                style.FontSize
            );

        textLabel.fontStyle =
            style.FontStyle;

        textLabel.alignment =
            TextAlignmentOptions.Center;

        textLabel.enableWordWrapping =
            false;

        textLabel.overflowMode =
            TextOverflowModes.Overflow;

        textLabel.raycastTarget =
            false;

        textLabel.color =
            baseColor;

        bool callout = style.Kind == CombatTextKind.Stagger || style.Kind == CombatTextKind.Block;
        PixelTextFitter.Apply(textLabel, callout ? 13f : style.FontSize);
        textLabel.alpha = 1f;

        if (textLabel.canvasRenderer != null)
        {
            textLabel.canvasRenderer.SetAlpha(
                1f
            );

            textLabel.canvasRenderer.cull =
                false;
        }
    }

    private void Update()
    {
        if (!isPlaying)
        {
            return;
        }

        elapsedTime +=
            Time.deltaTime;

        float normalizedTime =
            Mathf.Clamp01(
                elapsedTime /
                lifetime
            );

        UpdatePosition(
            normalizedTime
        );

        UpdateScale(
            normalizedTime
        );

        UpdateFade(
            normalizedTime
        );

        if (elapsedTime >= lifetime)
        {
            Finish();
        }
    }

    internal void PinToLane(RectTransform bar, Vector2 offset)
    {
        laneBar = bar;
        laneOffset = offset;
        FitLane();
    }

    private void FitLane()
    {
        // Include the scale pop in the width budget. Two enemies can stagger
        // in the same resolve, including just before the viewport changes.
        var slot = (RectTransform)laneBar.parent;
        float width = Mathf.Clamp(slot.rect.width / Mathf.Max(1, peakScale), 52, 110);
        var size = new Vector2(Mathf.Floor(width), 32);
        if (rectTransform.sizeDelta != size) rectTransform.sizeDelta = size;
        rectTransform.position = laneBar.TransformPoint(laneBar.rect.center.x,laneBar.rect.yMax,0);
        rectTransform.anchoredPosition += laneOffset + travelDistance * EaseOutCubic(Mathf.Clamp01(elapsedTime / lifetime));
    }

    private void LateUpdate()
    {
        // A paused number keeps its original local coordinates through a
        // rotation, resize or switch of display density. Keep it on screen.
        if (!isPlaying || textLabel == null || !textLabel.canvas) return;
        if (laneBar) FitLane();
        var area = GameplayPixelLayoutController.BattleSafeArea;
        var bounds = GameplayPixelLayoutController.ScreenRect(rectTransform);
        float x = Mathf.Clamp(bounds.xMin, area.xMin, area.xMax - bounds.width) - bounds.xMin;
        float y = Mathf.Clamp(bounds.yMin, area.yMin, area.yMax - bounds.height) - bounds.yMin;
        if (Mathf.Abs(x) + Mathf.Abs(y) > .001f)
            rectTransform.anchoredPosition += new Vector2(x, y) / textLabel.canvas.rootCanvas.scaleFactor;
    }

    private void UpdatePosition(
        float normalizedTime)
    {
        float movementProgress =
            EaseOutCubic(
                normalizedTime
            );

        rectTransform.anchoredPosition =
            startingPosition +
            travelDistance *
            movementProgress;
    }

    private void UpdateScale(
        float normalizedTime)
    {
        float scale;

        if (normalizedTime < 0.2f)
        {
            float progress =
                Mathf.InverseLerp(
                    0f,
                    0.2f,
                    normalizedTime
                );

            scale =
                Mathf.Lerp(
                    startScale,
                    peakScale,
                    progress
                );
        }
        else if (normalizedTime < 0.5f)
        {
            float progress =
                Mathf.InverseLerp(
                    0.2f,
                    0.5f,
                    normalizedTime
                );

            scale =
                Mathf.Lerp(
                    peakScale,
                    1f,
                    progress
                );
        }
        else
        {
            scale = 1f;
        }

        rectTransform.localScale =
            Vector3.one *
            scale;
    }

    private void UpdateFade(
        float normalizedTime)
    {
        float alpha = 1f;

        if (normalizedTime >
            fadeStartNormalized)
        {
            alpha =
                1f -
                Mathf.InverseLerp(
                    fadeStartNormalized,
                    1f,
                    normalizedTime
                );
        }

        Color currentColor =
            baseColor;

        currentColor.a =
            Mathf.Clamp01(alpha);

        textLabel.color =
            currentColor;
    }

    private static float EaseOutCubic(
        float value)
    {
        value =
            Mathf.Clamp01(value);

        float inverse =
            1f - value;

        return
            1f -
            inverse *
            inverse *
            inverse;
    }

    private void Finish()
    {
        if (!isPlaying)
        {
            return;
        }

        isPlaying = false;

        Action<FloatingCombatText>
            callback =
                releaseAction;

        releaseAction = null;
        laneBar = null;

        callback?.Invoke(this);
    }

    private void OnDisable()
    {
        isPlaying = false;
        elapsedTime = 0f;

        if (rectTransform != null)
        {
            rectTransform.localScale =
                Vector3.one;
        }

        if (textLabel != null)
        {
            Color resetColor =
                baseColor;

            resetColor.a = 1f;

            textLabel.color =
                resetColor;

            textLabel.alpha = 1f;
        }
    }
}
