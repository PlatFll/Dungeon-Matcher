using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The round shop window is registered on 80px cels. The merchant can
/// look over either end of the parchment without mirroring his hat or text.</summary>
internal sealed class TutorialMerchant
{
    public enum Mood { Happy, Helpful, Playful }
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
        Frame((lifted ? 35 : 8) + pose * 3 + mouth);
    }

    public void Reveal() => speech.Reveal();
    public void StopAudio() => speech.StopAudio();
    public void Dispose() => speech.Dispose();

    private void Frame(int index) => portrait.uvRect = new Rect(index / 44f,0,1f / 44f,1);

    public IEnumerator Appear()
    {
        acting = true;
        panel.gameObject.SetActive(true);
        paper.gameObject.SetActive(false);
        if (!PresentationPreferences.ReducedMotion)
            for (int i=0; i<8; i++) { Frame(i); yield return new WaitForSecondsRealtime(.05f); }
        Frame(8);
        acting = false;
    }

    public IEnumerator Farewell()
    {
        acting = true;
        paper.gameObject.SetActive(false);
        if (!PresentationPreferences.ReducedMotion)
        {
            for (int i=17; i<27; i++) { Frame(i); yield return new WaitForSecondsRealtime(.065f); }
            for (int i=7; i>=0; i--) { Frame(i); yield return new WaitForSecondsRealtime(.045f); }
            for (int i=27; i<35; i++) { Frame(i); yield return new WaitForSecondsRealtime(.05f); }
        }
        else { Frame(21); yield return new WaitForSecondsRealtime(.35f); }
        panel.gameObject.SetActive(false);
    }
}
