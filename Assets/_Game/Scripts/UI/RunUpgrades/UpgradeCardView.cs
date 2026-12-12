using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UpgradeCardView : MonoBehaviour
{
    public const float CardWidth = 316f;
    public const float CardHeight = 92f;
    public const float ExtraHeight = 24f;

    private Image glint;
    private int slot;
    private bool tall;
    private Button button;
    private TMP_Text titleText, rarityText;
    private Image artworkImage;
    private TMP_Text descriptionText;
    private RunUpgradeDefinition definition;
    private Action<RunUpgradeDefinition> selected;

    public void Initialize(
        Button cardButton,
        TMP_Text title,
        Image artwork,
        TMP_Text description,
        Image edgeGlint = null,
        int rowIndex = 0,
        TMP_Text rarity = null)
    {
        glint = edgeGlint;
        slot = rowIndex;
        button = cardButton;
        titleText = title;
        rarityText = rarity;
        artworkImage = artwork;
        descriptionText = description;
    }

    public void Bind(
        RunUpgradeDefinition upgrade,
        Action<RunUpgradeDefinition> onSelected)
    {
        definition = upgrade;
        selected = onSelected;

        if (titleText != null)
        {
            titleText.text = upgrade != null
                ? upgrade.DisplayTitle
                : string.Empty;
        }

        if (descriptionText != null)
        {
            descriptionText.text = upgrade != null
                ? upgrade.Description
                : string.Empty;
        }

        if (artworkImage != null)
        {
            artworkImage.sprite = upgrade != null
                ? upgrade.Artwork
                : null;
            artworkImage.enabled = upgrade != null && upgrade.Artwork != null;
        }

        if (upgrade != null && rarityText && titleText)
        {
            int owned = RunUpgradeRuntime.Current?.GetStackCount(upgrade) ?? 0;
            string tier = upgrade.Rarity.ToString().ToUpperInvariant();
            rarityText.text = owned > 0 ? $"{tier}  x{owned} > x{owned + 1}" : tier;
            rarityText.color = RarityColor(upgrade.Rarity);
            // Share the header between the name and its receipt. Never place
            // text over the portrait, including on a four-line card.
            float right = 8 + tier.Length * 7 + (owned > 0 ? 52 : 0);
            float y = 25 + (tall ? ExtraHeight / 2 : 0);
            rarityText.rectTransform.sizeDelta = new Vector2(right, 27);
            rarityText.rectTransform.anchoredPosition = new Vector2(145 - right / 2, y);
            titleText.rectTransform.sizeDelta = new Vector2(210 - right, 27);
            titleText.rectTransform.anchoredPosition = new Vector2(34 - right / 2, y);
        }

        ApplyRarityTheme(upgrade);

        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
            button.onClick.AddListener(HandleClicked);
            button.interactable = upgrade != null;
        }

        gameObject.SetActive(upgrade != null);
    }

    public bool NeedsExtraHeight(string text)
    {
        if (descriptionText == null) return false;
        // Measure the actual bitmap face at its native em. Four-line effects
        // get more paper; short offers keep the compact composition.
        float previous = descriptionText.fontSize;
        descriptionText.fontSize = 16f;
        float height = descriptionText.GetPreferredValues(text, 216f, Mathf.Infinity).y;
        descriptionText.fontSize = previous;
        return height > 43f;
    }

    public void FitRow(bool extended)
    {
        tall = extended;
        float extra = tall ? ExtraHeight : 0f;
        ((RectTransform)transform).sizeDelta = new Vector2(CardWidth, CardHeight + extra);
        if (titleText != null) titleText.rectTransform.anchoredPosition = new Vector2(37, 25 + extra / 2);
        if (descriptionText != null) descriptionText.rectTransform.sizeDelta = new Vector2(216, 43 + extra);
        if (glint != null) glint.rectTransform.anchoredPosition = new Vector2(141, 42 + extra / 2);
    }

    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable && definition != null;
        }
    }

    public static Color32 RarityColor(RunUpgradeRarity tier) => tier switch
    {
        RunUpgradeRarity.Uncommon => new Color32(177, 232, 169, 255),
        RunUpgradeRarity.Rare => new Color32(158, 212, 255, 255),
        RunUpgradeRarity.Epic => new Color32(235, 175, 255, 255),
        _ => new Color32(255, 239, 210, 255)
    };

    private void ApplyRarityTheme(RunUpgradeDefinition upgrade)
    {
        if (glint != null) glint.enabled = false;
        if (upgrade == null || button == null || !(button.targetGraphic is Image frame)) return;
        frame.sprite = Resources.Load<Sprite>("UI/UpgradePick/" + upgrade.Rarity + (tall ? "Tall" : ""));
        frame.color = Color.white;
    }

    private void Update()
    {
        if (glint == null || definition == null) return;
        bool motion = !PresentationPreferences.ReducedMotion && Time.timeScale > 0;
        var tier = definition.Rarity;
        if (!motion || tier == RunUpgradeRarity.Common)
        {
            glint.enabled = false;
            return;
        }
        // Give each row its own beat, leaving the text and illustration still.
        float period = tier == RunUpgradeRarity.Epic ? 3.8f : tier == RunUpgradeRarity.Rare ? 5.2f : 6.6f;
        float phase = (Time.unscaledTime + slot * 1.3f) % period;
        glint.enabled = phase < .32f;
        if (!glint.enabled) return;
        float alpha = Mathf.Sin(Mathf.PI * phase / .32f);
        glint.color = new Color(1, 1, 1, alpha * (tier == RunUpgradeRarity.Uncommon ? .35f : .95f));
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
        }
    }

    private void HandleClicked()
    {
        if (definition != null && button != null && button.interactable)
        {
            selected?.Invoke(definition);
        }
    }
}
