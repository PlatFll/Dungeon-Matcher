using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UpgradeChoiceUI : MonoBehaviour
{
    private const string OverlayName = "RuntimeUpgradeChoiceOverlay";
    private const float CardStep = UpgradeCardView.CardHeight + 8f;
    private const float ModalWidth = 344f;
    private Canvas rootCanvas;
    private RectTransform overlayRect;
    private readonly UpgradeCardView[] cardViews =
        new UpgradeCardView[UpgradeDraftGenerator.DefaultChoiceCount];
    private Func<RunUpgradeDefinition, bool> trySelect;
    private bool selectionPending;
    private IReadOnlyList<RunUpgradeDefinition> unsavedOffer;
    private int visibleOfferCount;
    private object choiceSession;
    private RectTransform shell;
    private RectTransform frame;
    private TMP_Text retryMessage;

    public event Action Hidden;
    public bool IsOpen => isActiveAndEnabled && overlayRect != null &&
                          overlayRect.gameObject.activeInHierarchy;

    public void Configure(Canvas canvas)
    {
        // Bootstrap may configure the same run again. Do not hide a live choice
        // while its coordinator still owns the board/progression gate.
        if (rootCanvas == canvas && overlayRect != null) return;

        Hide();
        rootCanvas = canvas;
        if (overlayRect != null && rootCanvas != null)
        {
            overlayRect.SetParent(rootCanvas.transform, false);
            StretchToParent(overlayRect);
        }
        BuildIfNeeded();
        Hide();
    }

    public bool Show(
        IReadOnlyList<RunUpgradeDefinition> choices,
        Func<RunUpgradeDefinition, bool> selectionHandler)
    {
        int count = Mathf.Min(
            cardViews.Length,
            choices != null ? choices.Count : 0
        );
        if (!isActiveAndEnabled || selectionHandler == null || count == 0)
        {
            Hide();
            return false;
        }
        for (int index = 0; index < count; index++)
        {
            if (choices[index] == null)
            {
                Hide();
                return false;
            }
        }

        BuildIfNeeded();

        if (overlayRect == null)
        {
            Hide();
            return false;
        }

        trySelect = selectionHandler;
        selectionPending = false;
        object session = new object();
        choiceSession = session;
        bool tall = false;
        for (int index = 0; index < count; index++)
            tall |= cardViews[index].NeedsExtraHeight(choices[index].Description);
        float step = CardStep + (tall ? UpgradeCardView.ExtraHeight : 0);

        for (int index = 0; index < cardViews.Length; index++)
        {
            UpgradeCardView card = cardViews[index];

            if (index < count)
            {
                RectTransform cardRect = card.transform as RectTransform;
                cardRect.anchoredPosition = new Vector2(
                    0f,
                    ((count - 1) * 0.5f - index) * step - 40f
                );
                card.FitRow(tall);
                card.Bind(choices[index], definition =>
                {
                    if (ReferenceEquals(choiceSession, session)) HandleCardSelected(definition);
                });
            }
            else
            {
                card.Bind(null, null);
            }
        }

        overlayRect.gameObject.SetActive(true);
        if (shell != null)
        {
            float height = 120f + count * step;
            if (!frame || shell.rect.height != height)
            {
                if (frame)
                {
                    frame.gameObject.SetActive(false);
                    Destroy(frame.gameObject);
                }
                shell.sizeDelta = new Vector2(ModalWidth, height);
                frame = GameUi.Rect("OfferFrame", shell, shell.sizeDelta, Vector2.zero);
                frame.SetAsFirstSibling();
                SettingsMenuArt.Frame(frame, "Choose an upgrade", height, ModalWidth).name = "UpgradeHeading";
                var pick = SettingsMenuArt.Body(frame,"UpgradeHeadingSecondLine","Pick one",69,24,23);
                pick.color = new Color32(255,211,98,255);
            }
            ((RectTransform)retryMessage.transform.parent).anchoredPosition = new Vector2(0, height / 2f - 81f);
            retryMessage.transform.parent.gameObject.SetActive(false);
        }
        overlayRect.SetAsLastSibling();
        visibleOfferCount = count;
        unsavedOffer = RunSession.Current != null && !AccountProgression.Current.RememberCardOffer(choices, count) ? choices : null;
        return true;
    }

    public void Hide()
    {
        bool hadChoice = choiceSession != null;
        choiceSession = null;
        trySelect = null;
        unsavedOffer = null;
        selectionPending = false;

        if (overlayRect != null)
        {
            overlayRect.gameObject.SetActive(false);
        }

        // State is cleared before callbacks; repeated/reentrant Hide is safe.
        if (hadChoice) Hidden?.Invoke();
    }

    private void OnDisable()
    {
        Hide();
    }

    private void Update()
    {
        // The generated overlay is a child, not this component's GameObject.
        // External removal/deactivation must not leave an invisible modal held.
        if (choiceSession != null && !IsOpen) Hide();
    }

    private void HandleCardSelected(RunUpgradeDefinition definition)
    {
        if (!IsOpen || selectionPending || definition == null || trySelect == null)
        {
            return;
        }

        object session = choiceSession;
        if (unsavedOffer != null && !AccountProgression.Current.RememberCardOffer(unsavedOffer, visibleOfferCount))
        {
            ShowRetry("Couldn’t save the offer. Tap to retry.");
            MenuSoundPlayer.Play(MenuCue.Denied);
            return;
        }
        unsavedOffer = null;
        Func<RunUpgradeDefinition, bool> handler = trySelect;
        selectionPending = true;
        SetCardsInteractable(false);

        bool accepted = handler(definition);
        MenuSoundPlayer.Play(accepted ? MenuCue.Socket : MenuCue.Denied);
        // Applying a card can synchronously hide/reset/rebind the UI. An old
        // callback must never hide or re-enable a replacement choice.
        if (!ReferenceEquals(choiceSession, session)) return;

        if (accepted)
        {
            Hide();
            return;
        }

        selectionPending = false;
        ShowRetry(AccountProgression.Current.LastError != null
            ? "Couldn’t save. Tap to retry." : "Card unavailable. Choose again.");
        SetCardsInteractable(true);
    }

    private void SetCardsInteractable(bool interactable)
    {
        for (int index = 0; index < cardViews.Length; index++)
        {
            if (cardViews[index] != null)
            {
                cardViews[index].SetInteractable(interactable);
            }
        }
    }

    private void BuildIfNeeded()
    {
        if (overlayRect != null)
        {
            return;
        }

        if (rootCanvas == null)
        {
            rootCanvas = GetComponent<Canvas>();
        }

        if (rootCanvas == null)
        {
            rootCanvas = GetComponentInParent<Canvas>();
        }

        if (rootCanvas == null)
        {
            Debug.LogError("UpgradeChoiceUI requires a Canvas.", this);
            return;
        }

        Transform existing = rootCanvas.transform.Find(OverlayName);

        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        overlayRect = GameUi.Rect(OverlayName, rootCanvas.transform, Vector2.zero, Vector2.zero);
        StretchToParent(overlayRect);
        var dimmer = overlayRect.gameObject.AddComponent<UpgradeBackdrop>();
        dimmer.color = new Color32(16, 14, 24, 146);
        // Stay on the game canvas so the settings gear can suspend a pending draft.

        float fullHeight = 120f + cardViews.Length * (CardStep + UpgradeCardView.ExtraHeight);
        var offerLayout = GlobalMenuSkin.Root(overlayRect, "OfferLayout", new Vector2(ModalWidth, fullHeight + 40), true);
        shell = GameUi.Rect("Shell", offerLayout, new Vector2(ModalWidth, fullHeight), Vector2.zero);
        var retry = GameUi.Rect("RetryNotice", shell, new Vector2(300, 24), Vector2.zero);
        var background = retry.gameObject.AddComponent<Image>();
        background.color = new Color32(28, 31, 49, 255);
        background.raycastTarget = false;
        retryMessage = Label("Message", retry, "", new Vector2(292, 22), Vector2.zero, 16);
        retry.gameObject.SetActive(false);
        for (int index = 0; index < cardViews.Length; index++) cardViews[index] = CreateCard(index);
        overlayRect.gameObject.SetActive(false);
    }

    private void ShowRetry(string message)
    {
        if (retryMessage == null) return;
        retryMessage.text = message;
        retryMessage.transform.parent.gameObject.SetActive(true);
    }

    private UpgradeCardView CreateCard(int index)
    {
        var rect = GameUi.Rect($"UpgradeCard_{index + 1}", shell,
            new Vector2(UpgradeCardView.CardWidth, UpgradeCardView.CardHeight), Vector2.zero);
        var frame = rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        MenuButtonFeedback.Attach(button);

        var portrait = Art("Artwork", rect, null, new Vector2(64, 64), new Vector2(-116, 0));
        portrait.preserveAspect = true;
        var title = Label("Title", rect, "", new Vector2(216, 27), new Vector2(37, 25), 26);
        var rarity = Label("Rarity", rect, "", new Vector2(64, 27), new Vector2(113, 25), 17);
        rarity.alignment = TextAlignmentOptions.MidlineRight;
        title.textWrappingMode = rarity.textWrappingMode = TextWrappingModes.NoWrap;
        PixelTextFitter.ApplyNativeMenu(title, 26, true);
        PixelTextFitter.ApplyNativeMenu(rarity, 17, true);
        var effect = Label("Description", rect, "", new Vector2(216, 43), new Vector2(37, -14), 19);
        effect.lineSpacing = -12;
        title.alignment = effect.alignment = TextAlignmentOptions.MidlineLeft;
        title.color = new Color32(255, 239, 211, 255);
        effect.color = new Color32(43, 32, 45, 255);
        var glint = Art("EdgeGlint", rect, "Glint", new Vector2(9, 9), new Vector2(141, 42));
        var view = rect.gameObject.AddComponent<UpgradeCardView>();
        view.Initialize(button, title, portrait, effect, glint, index, rarity);
        return view;
    }

    private static Image Art(string name, Transform parent, string spriteName, Vector2 size, Vector2 position)
    {
        var image = GameUi.Rect(name, parent, size, position).gameObject.AddComponent<Image>();
        if (spriteName != null) image.sprite = Resources.Load<Sprite>("UI/UpgradePick/" + spriteName);
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(string name, Transform parent, string value, Vector2 size, Vector2 position, int fontSize)
    {
        var text = GameUi.Label(name, parent, value, size, position, fontSize);
        PixelTextFitter.ApplyNativeMenu(text, fontSize);
        text.raycastTarget = false;
        return text;
    }

    private void OnDestroy()
    {
        Hide();
        if (overlayRect != null) Destroy(overlayRect.gameObject);
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

// The gear stays in the normal visual stack so water can tint it. Only its
// own hit rectangle passes through the dimmer. The board remains locked.
internal sealed class UpgradeBackdrop : Image
{
    public override bool IsRaycastLocationValid(Vector2 point, Camera eventCamera)
    {
        var run = RunSession.Current;
        if (run && run.TryGetComponent<RunControlsUI>(out var controls) &&
            controls.SettingsButton is Button gear && gear && gear.isActiveAndEnabled && gear.IsInteractable() &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)gear.transform,point,eventCamera))
            return false;
        return base.IsRaycastLocationValid(point,eventCamera);
    }
}
