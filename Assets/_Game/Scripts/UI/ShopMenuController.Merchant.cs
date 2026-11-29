using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShopMenuController
{
    private enum MerchantState { Browsing, Speaking, Leaving }

    private static readonly string[] ImpatientRemarks = {
        "Well... are you gonna buy something or not?",
        "Just counting my coins for me, are you?",
        "I can put a price tag on the view."
    };
    private const float LetterPulse = .13f;
    private MerchantState merchantState;
    private Sprite[] humming, goodbye;
    private Sprite narrowMouth, wideMouth;
    private Image mouth;
    private AudioSource hum, voice;
    private CanvasGroup shopInput;
    private Action returnHome;
    private float poseTime, untilRemark, untilHum, holdAfterSpeech;
    private int nextRemark;
    private bool applicationPaused, hasFocus = true;
    private float[] appearedAt = new float[64];
    private int visible, lineLength;
    private float speechTime, nextLetterAt, settleUntil;
    private bool meshSettling;
    private bool Typing => visible < lineLength;

    private void PrepareMerchant(Action back)
    {
        returnHome = back;
        shopInput = page.gameObject.AddComponent<CanvasGroup>();
        humming = LoadPoses("Humming");
        goodbye = LoadPoses("Goodbye");
        mouth = Box("SpeakingMouth",mouse.transform,0,0,0,0).gameObject.AddComponent<Image>();
        Stretch(mouth.rectTransform);
        mouth.rectTransform.pivot = mouse.rectTransform.pivot;
        mouth.preserveAspect = true;
        mouth.raycastTarget = false;
        mouth.enabled = false;
        narrowMouth = Resources.Load<Sprite>("UI/MerchantMotion/MouthNarrow");
        wideMouth = Resources.Load<Sprite>("UI/MerchantMotion/MouthWide");
        hum = MerchantSound("MerchantHum", .23f);
        voice = MerchantSound("MerchantLetter", .24f);
        comment.useMaxVisibleDescender = false;
        if (isActiveAndEnabled) comment.OnPreRenderText += AnimateSpeechLetters;
        Greet();
    }

    private AudioSource MerchantSound(string name, float volume)
    {
        var source = mouse.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.volume = volume;
        source.clip = Resources.Load<AudioClip>("UI/MerchantMotion/" + name);
        return source;
    }

    private static Sprite[] LoadPoses(string name)
    {
        var frames = Resources.LoadAll<Sprite>("UI/MerchantMotion/" + name);
        Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        return frames;
    }

    private void Greet()
    {
        shopInput.interactable = true;
        Speak("Have a look around!");
        holdAfterSpeech = 0;
        untilHum = .3f;
    }

    private void Speak(string line, Sprite face = null)
    {
        merchantState = MerchantState.Speaking;
        mouse.sprite = face != null ? face : Art("MouseHappy");
        poseTime = 0;
        untilHum = 1.4f;
        untilRemark = 20;
        holdAfterSpeech = 2f;
        BeginLine(line);
    }

    private void SpeakStatus(string line)
    {
        if (comment.text != line) Speak(line, Art("MouseHelpful"));
    }

    private void BeginLine(string line)
    {
        StopMerchantAudio();
        mouth.enabled = false;
        visible = lineLength = 0;
        speechTime = nextLetterAt = settleUntil = 0;
        meshSettling = false;
        comment.text = line;
        comment.maxVisibleCharacters = 0;
        comment.ForceMeshUpdate(true);
        lineLength = comment.textInfo.characterCount;
        if (appearedAt.Length < lineLength) Array.Resize(ref appearedAt, lineLength);
    }

    private void StepSpeech(float dt, bool reduced)
    {
        if (!Typing && !meshSettling) return;
        speechTime += dt;
        if (Typing && speechTime >= nextLetterAt)
        {
            // Whitespace has no voice. Never stack a backlog of sounds after a long frame.
            char glyph;
            do
            {
                glyph = comment.textInfo.characterInfo[visible].character;
                appearedAt[visible++] = speechTime;
            } while (char.IsWhiteSpace(glyph) && Typing);

            bool voiced = char.IsLetterOrDigit(glyph);
            if (voiced && !AudioPreferences.SfxMuted && voice.clip != null)
            {
                voice.pitch = .94f + ((glyph + visible) % 6) * .028f;
                voice.Play();
            }
            mouth.sprite = (visible & 1) == 0 ? wideMouth : narrowMouth;
            mouth.enabled = voiced && Typing && mouth.sprite != null;
            float beat = merchantState == MerchantState.Leaving ? .025f : .052f;
            nextLetterAt = speechTime + (voiced ? beat : beat * 2.8f);
            comment.maxVisibleCharacters = visible;
            settleUntil = speechTime + LetterPulse;
            meshSettling = !reduced;
            if (!Typing) holdAfterSpeech += poseTime;
        }
        if (meshSettling)
        {
            // TMP builds fresh geometry, including after the bubble wraps or resizes.
            comment.ForceMeshUpdate();
            meshSettling = !reduced && speechTime < settleUntil;
        }
    }

    private void AnimateSpeechLetters(TMP_TextInfo info)
    {
        if (!meshSettling || PresentationPreferences.ReducedMotion) return;
        for (int i = Mathf.Min(visible, info.characterCount) - 1; i >= 0; i--)
        {
            float t = (speechTime - appearedAt[i]) / LetterPulse;
            if (t >= 1) break;
            var ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            var vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
            int start = ch.vertexIndex;
            var center = (vertices[start] + vertices[start + 2]) * .5f;
            float scale = t < .45f ? Mathf.Lerp(.84f,1.10f,t/.45f) : Mathf.Lerp(1.10f,1,(t-.45f)/.55f);
            for (int corner = start; corner < start + 4; corner++)
                vertices[corner] = center + (vertices[corner] - center) * scale;
        }
    }

    private void LeaveShop()
    {
        if (merchantState == MerchantState.Leaving) return;
        merchantState = MerchantState.Leaving;
        shopInput.interactable = false;
        scroll.StopMovement();
        BeginLine("See you 'round!");
        poseTime = 0;
        mouse.sprite = goodbye.Length > 0 ? goodbye[0] : Art("MouseHappy");
    }

    private void Update()
    {
        if (!initialized || applicationPaused || !hasFocus) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime,.08f);
        poseTime += dt;
        bool reduced = PresentationPreferences.ReducedMotion;
        StepSpeech(dt, reduced);
        if (merchantState == MerchantState.Leaving)
        {
            // Finish the farewell while the waving face is still above the counter.
            if (Typing) poseTime = Mathf.Min(poseTime, .4f);
            if (goodbye.Length > 0)
                mouse.sprite = goodbye[reduced ? Mathf.Min(4, goodbye.Length - 1) :
                    Mathf.Min((int)(poseTime / .05f), goodbye.Length - 1)];
            if (!Typing && poseTime >= (reduced ? .28f : 1f)) returnHome?.Invoke();
            return;
        }

        bool canChat = account.ActiveRun == null && account.LastError == null;
        untilRemark -= dt;
        if (canChat && untilRemark <= 0)
        {
            Speak(ImpatientRemarks[nextRemark]);
            nextRemark = (nextRemark + 1) % ImpatientRemarks.Length;
            untilRemark = 30;
        }
        if (merchantState == MerchantState.Speaking)
        {
            if (Typing || poseTime < holdAfterSpeech) return;
            merchantState = MerchantState.Browsing;
            poseTime = 0;
            if (canChat && comment.text != "Have a look around!") BeginLine("Hmm, hm-hmm...");
        }
        if (Typing) return;
        mouse.sprite = !reduced && humming.Length > 0 ? humming[(int)(poseTime / .16f) % humming.Length] : Art("MouseHappy");
        untilHum -= dt;
        if (untilHum <= 0)
        {
            if (!AudioPreferences.SfxMuted && hum.clip != null) hum.Play();
            untilHum = 8.4f;
        }
    }

    private void ApplySoundSettings()
    {
        if (AudioPreferences.SfxMuted) StopMerchantAudio();
    }
    private void StopMerchantAudio()
    {
        if (hum != null) hum.Stop();
        if (voice != null) voice.Stop();
    }
    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused) StopMerchantAudio();
    }
    private void OnApplicationFocus(bool focused)
    {
        hasFocus = focused;
        if (!focused) StopMerchantAudio();
    }
}
