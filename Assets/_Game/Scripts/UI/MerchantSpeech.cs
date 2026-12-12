using System;
using TMPro;
using UnityEngine;

/// <summary>Shared shop and tutorial lettering, voice and registered mouth cues.</summary>
internal sealed class MerchantSpeech : IDisposable
{
    private const float LetterPulse = .13f;
    private readonly TMP_Text comment;
    private readonly Action<int> mouth;
    private readonly AudioSource voice;
    private float[] appearedAt = new float[64];
    private int visible, lineLength;
    private float speechTime, nextLetterAt, settleUntil;
    private bool meshSettling;
    public bool Typing => visible < lineLength;

    public MerchantSpeech(TMP_Text text, GameObject speaker, Action<int> setMouth)
    {
        comment = text;
        mouth = setMouth;
        voice = speaker.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0;
        voice.volume = .25f;
        voice.clip = Resources.Load<AudioClip>("UI/MerchantMotion/MerchantLetter");
        comment.useMaxVisibleDescender = false;
        comment.OnPreRenderText += AnimateSpeechLetters;
    }

    public void Dispose()
    {
        if (comment) comment.OnPreRenderText -= AnimateSpeechLetters;
        StopAudio();
    }

    public void StopAudio()
    {
        if (voice) voice.Stop();
    }

    public void Reveal()
    {
        visible = lineLength;
        meshSettling = false;
        mouth(0);
        StopAudio();
        comment.maxVisibleCharacters = visible;
        comment.ForceMeshUpdate();
    }

    public void Begin(string line)
    {
        StopAudio();
        mouth(0);
        visible = lineLength = 0;
        speechTime = nextLetterAt = settleUntil = 0;
        meshSettling = false;
        comment.text = line;
        comment.maxVisibleCharacters = 0;
        comment.ForceMeshUpdate(true);
        lineLength = comment.textInfo.characterCount;
        if (appearedAt.Length < lineLength) Array.Resize(ref appearedAt, lineLength);
    }

    public void Tick(float dt, bool reduced, float beat)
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
                voice.pitch = .98f + (glyph % 3) * .019f;
                voice.Play();
            }
            mouth(voiced && Typing ? 2 - (visible & 1) : 0);
            nextLetterAt = speechTime + (voiced ? beat : beat * 2.8f);
            comment.maxVisibleCharacters = visible;
            settleUntil = speechTime + LetterPulse;
            meshSettling = !reduced;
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
}
