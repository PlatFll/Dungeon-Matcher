using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The round shop window is registered on 80px cels. The merchant can
/// look over either end of the parchment without mirroring his hat or text.</summary>
internal sealed class TutorialMerchant
{
    public enum Mood { Happy, Helpful, Playful }
    // The 8 × 8 LibreSprite sheet is read across, starting at the top left.
    private const int Columns = 8, Speech = 16, Wave = 25, Duck = 35, Poof = 47, Lifted = 55;

    private readonly RectTransform panel, paper;
    private readonly RawImage portrait;
    private readonly TMP_Text line, prompt;
    private readonly MerchantSpeech speech;
    private int expression, mouth;
    private float age;
    private bool acting;
    private bool above;
    public bool Typing => speech.Typing;

    public TutorialMerchant(Transform parent)
    {
        panel = GameUi.Rect("MerchantGuide", parent, new Vector2(336, 108), Vector2.zero);
        paper = GameUi.Rect("Parchment", panel, new Vector2(281, 108), Vector2.zero);
        var background = paper.gameObject.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>("UI/CharacterChamber/Parchment");
        background.type = Image.Type.Sliced;
        background.raycastTarget = false;
        line = GameUi.Label("MerchantLine", paper, "", new Vector2(224,78),Vector2.zero);
        line.color = new Color32(44,23,51,255);
        line.alignment = TextAlignmentOptions.MidlineLeft;
        PixelTextFitter.ApplyNativeMenu(line, 22);
        prompt = GlobalMenuSkin.Label("MerchantPrompt", paper, "", new Vector2(224,18), Vector2.zero, 16);
        prompt.color = new Color32(120,46,72,255);
        prompt.alignment = TextAlignmentOptions.Right;
        portrait = GameUi.Rect("MousePortal", panel, new Vector2(88,88), Vector2.zero).gameObject.AddComponent<RawImage>();
        portrait.texture = Resources.Load<Texture2D>("UI/MerchantMotion/TutorialPortal");
        portrait.raycastTarget = false;
        speech = new MerchantSpeech(line, portrait.gameObject, frame => mouth = frame);
        panel.gameObject.SetActive(false);
    }

    public void Say(string message, Mood mood, string instruction, bool top)
    {
        panel.gameObject.SetActive(true);
        paper.gameObject.SetActive(true);
        if (above != top) age = 0;
        above = top;
        expression = (int)mood;
        float side = top ? -1 : 1;
        paper.anchoredPosition = new Vector2(-27 * side,0);
        line.rectTransform.anchoredPosition = new Vector2(-10 * side,9);
        prompt.rectTransform.anchoredPosition = new Vector2(-10 * side,-36);
        prompt.text = instruction;
        prompt.enabled = false;
        speech.Begin(message);
    }

    public void Tick(Rect safe, float scale)
    {
        if (!panel.gameObject.activeSelf) return;
        float dt = Mathf.Min(.08f,Time.unscaledDeltaTime);
        bool reduced = PresentationPreferences.ReducedMotion;
        age += dt;
        panel.localScale = Vector3.one * scale;
        float y = above ? safe.yMax - 75*scale : safe.yMin + 76*scale;
        panel.position = new Vector2(Mathf.Round(safe.center.x), Mathf.Round(y));
        portrait.rectTransform.anchoredPosition = new Vector2(above ? -124 : 124, 0);
        if (acting) return;
        speech.Tick(dt,reduced,.033f);
        prompt.enabled = !Typing;
        int pose = expression;
        if (!reduced && expression == (int)Mood.Helpful && age % 3.1f < .12f) pose = (int)Mood.Happy;
        bool lifted = !reduced && Typing && age % .68f < .27f;
        Frame((lifted ? Lifted : Speech) + pose * 3 + mouth);
    }

    public void Reveal() => speech.Reveal();
    public void StopAudio() => speech.StopAudio();
    public void Dispose()
    {
        speech.Dispose();
        if (panel) panel.gameObject.SetActive(false);
    }

    private void Frame(int index)
    {
        const float cell = 1f / Columns;
        portrait.uvRect = new Rect(index % Columns * cell, (Columns - 1 - index / Columns) * cell, cell, cell);
    }

    private IEnumerator Play(int first, int end)
    {
        for (int i = first; i < end; i++)
        {
            Frame(i);
            // Let him catch against the lip, then spring free. Wait for
            // the feather to disappear before collapsing the empty ring.
            float seconds = .05f;
            if (i == 7 || i == 8 || i == Duck + 3 || i == Poof - 1) seconds = .10f;
            else if (i >= Wave && i < Duck) seconds = .065f;
            yield return new WaitForSecondsRealtime(seconds);
        }
    }

    public IEnumerator Appear()
    {
        acting = true;
        panel.gameObject.SetActive(true);
        paper.gameObject.SetActive(false);
        if (!PresentationPreferences.ReducedMotion)
            yield return Play(0, Speech);
        Frame(Speech);
        acting = false;
    }

    public IEnumerator Farewell()
    {
        acting = true;
        paper.gameObject.SetActive(false);
        if (!PresentationPreferences.ReducedMotion)
            yield return Play(Wave, Lifted);
        else
        {
            Frame(Wave + 4);
            yield return new WaitForSecondsRealtime(.35f);
        }
        panel.gameObject.SetActive(false);
    }
}
