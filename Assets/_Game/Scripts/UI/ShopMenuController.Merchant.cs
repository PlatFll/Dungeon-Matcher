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
    private MerchantSpeech speech;
    private MerchantState merchantState;
    private Sprite[] humming, goodbye;
    private Sprite narrowMouth, wideMouth;
    private Image mouth;
    private CanvasGroup shopInput;
    private Action returnHome;
    private float poseTime, untilRemark, holdAfterSpeech;
    private int nextRemark;
    private bool applicationPaused, hasFocus = true;
    private bool Typing => speech.Typing;
    private bool explainingSupplies;

    private Row LessonPotion => rows.Find(row => row.kind == ConsumableKind.HealthPotion);
    internal RectTransform PotionButton => LessonPotion.buy.image.rectTransform;

    internal RectTransform[] ExplainSupplies()
    {
        explainingSupplies = true;
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1;
        scroll.enabled = false;
        bool shortfall = account.FirstVisit == FirstVisitStep.Collection &&
            account.Owned(ConsumableKind.HealthPotion) < 9999 && account.Gold < SupplyCatalog.Price(ConsumableKind.HealthPotion);
        Speak(shortfall ? "Out of gold already?" : "One potion. One bomb!", Art("MouseHelpful"));
        return new[] { (RectTransform)mouse.transform.parent, LessonPotion.root };
    }

    internal void OfferPotion(int gift)
    {
        if (gift > 0)
        {
            spendReceipt.text = $"+{gift:N0} GOLD";
            MenuSoundPlayer.Play(MenuCue.Coin);
        }
        Speak(gift > 0 ? $"Here, take {gift:N0} gold!" : "Try a Health Potion!", Art("MouseHappy"));
    }

    internal void WishGoodLuck()
    {
        // Keep the receipt legible until the player leaves the lesson. The regular
        // shop restores its prices and actions on the next OnEnable.
        if (account.BoughtFirstPotion)
        {
            var potion = LessonPotion;
            potion.buyCaption.text = "Bought";
            if (account.Equipped(ConsumableKind.HealthPotion)) potion.equipCaption.text = "Equipped";
        }
        Speak("Have fun defending the artifact!", Art("MouseHappy"));
    }

    internal void EndExplanation(bool leave)
    {
        explainingSupplies = false;
        scroll.enabled = true;
        if (!isActiveAndEnabled) return;
        if (leave) { LeaveShop(); return; }
        Greet();
        Refresh();
    }

    internal void RevealExplanation() => speech.Reveal();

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
        speech = new MerchantSpeech(comment, mouse.gameObject, frame =>
        {
            mouth.sprite = frame == 2 ? wideMouth : narrowMouth;
            mouth.enabled = frame != 0 && mouth.sprite != null;
        });
        Greet();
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
    }

    private void Speak(string line, Sprite face = null)
    {
        merchantState = MerchantState.Speaking;
        mouse.sprite = face != null ? face : Art("MouseHappy");
        poseTime = 0;
        untilRemark = 20;
        holdAfterSpeech = 2f;
        speech.Begin(line);
    }

    private void SpeakStatus(string line)
    {
        if (comment.text != line) Speak(line, Art("MouseHelpful"));
    }

    private void LeaveShop()
    {
        if (merchantState == MerchantState.Leaving) return;
        merchantState = MerchantState.Leaving;
        shopInput.interactable = false;
        scroll.StopMovement();
        speech.Begin("See you 'round!");
        poseTime = 0;
        mouse.sprite = goodbye.Length > 0 ? goodbye[0] : Art("MouseHappy");
    }

    private void Update()
    {
        if (!initialized || applicationPaused || !hasFocus) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime,.08f);
        poseTime += dt;
        bool reduced = PresentationPreferences.ReducedMotion;
        bool wasTyping = Typing;
        speech.Tick(dt, reduced, merchantState == MerchantState.Leaving ? .025f : .052f);
        if (explainingSupplies) return;
        if (wasTyping && !Typing) holdAfterSpeech += poseTime;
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

        bool canChat = !account.HasActiveRun && account.LastError == null;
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
        }
        if (Typing) return;
        mouse.sprite = !reduced && humming.Length > 0 ? humming[(int)(poseTime / .16f) % humming.Length] : Art("MouseHappy");
    }

    private void ApplySoundSettings()
    {
        if (AudioPreferences.SfxMuted) StopMerchantAudio();
    }
    private void StopMerchantAudio()
    {
        speech?.StopAudio();
    }
    private void OnDestroy() => speech?.Dispose();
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
