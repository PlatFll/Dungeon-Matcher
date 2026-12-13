using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A single input shield over the real pages. Actions beneath each spotlight
// stay read-only, even when the player can afford the upgrade being shown.
public sealed class MerchantTour : MonoBehaviour
{
    private enum Step { Supplies, Training, Cards, Healing, Levels }
    private Step step;
    private AccountProgression account;
    private ShopMenuController shop;
    private Func<CharacterSelectMenuController> openCharacters;
    private CharacterSelectMenuController library;
    private TutorialSpotlight shade;
    private TutorialMerchant merchant;
    private RectTransform actions, tip;
    private TMP_Text next, skip, warning;
    private readonly List<Rect> windows = new List<Rect>(4);
    private RectTransform[] targets;
    private float entered;
    private bool failed;

    internal static MerchantTour Begin(AccountProgression owner, ShopMenuController counter,
        Func<CharacterSelectMenuController> showCharacters)
    {
        var layer = new GameObject("MerchantTour", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = layer.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var tour = layer.AddComponent<MerchantTour>();
        tour.account = owner;
        tour.shop = counter;
        tour.openCharacters = showCharacters;
        tour.Prepare();
        return tour;
    }

    private static TMP_Text Control(RectTransform parent, string name, string face, int width, int x, UnityEngine.Events.UnityAction action)
    {
        var button = GameUi.Button(name, parent, "", new Vector2(width,48), new Vector2(x,0), action);
        SettingsMenuArt.ApplyButton(button,face);
        var label = button.GetComponentInChildren<TMP_Text>();
        GlobalMenuSkin.StyleText(label,22);
        return label;
    }

    private void Prepare()
    {
        var rect = GameUi.Rect("TourFocus",transform,Vector2.zero,Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        shade = rect.gameObject.AddComponent<TutorialSpotlight>();
        shade.Tapped = _ =>
        {
            if (step == Step.Supplies) shop.RevealExplanation();
            else merchant.Reveal();
        };
        actions = GameUi.Rect("TourActions",rect,new Vector2(316,48),Vector2.zero);
        skip = Control(actions,"SkipTour","Slate",100,-108,Skip);
        skip.text = "Skip";
        next = Control(actions,"NextTour","Play",206,55,Advance);
        next.text = "Characters";
        warning = GlobalMenuSkin.Label("TourWarning",actions,"Couldn't save. Retry or leave.",new Vector2(320,22),new Vector2(0,38),18);
        warning.gameObject.SetActive(false);

        tip = GameUi.Rect("SupplyTip",actions,new Vector2(304,168),new Vector2(0,132));
        SettingsMenuArt.Frame(tip,"Your pack",168);
        var line = GameUi.Label("PackingTip",tip,!account.HasActiveRun
            ? "Spend gold from runs here. Equip one potion and one bomb. Bring up to three of each!"
            : "Finish your run to shop. Equip a potion and a bomb for your next trip. Bring up to three of each!",
            new Vector2(256,80),new Vector2(0,-25));
        PixelTextFitter.ApplyNativeMenu(line,22);
        entered = Time.unscaledTime;
        targets = shop.ExplainSupplies();
        actions.gameObject.SetActive(false);
    }

    private void Advance()
    {
        if (Time.unscaledTime - entered < .2f) return;
        entered = Time.unscaledTime;
        if (failed || step == Step.Levels) { Finish(); return; }
        switch (step)
        {
            case Step.Supplies:
                library = openCharacters();
                if (!library) { Close(); return; }
                step = Step.Training;
                tip.gameObject.SetActive(false);
                targets = library.ShowLevelLesson(out string lesson);
                merchant = new TutorialMerchant(shade.transform);
                merchant.Say(lesson,TutorialMerchant.Mood.Helpful,"1 / 4",false);
                next.text = "Show cards";
                break;
            case Step.Training:
                step = Step.Cards;
                targets = library.ShowJournalLesson();
                merchant.Say("Cards you see on a run go in this book. Pick one at each diamond. Its boost lasts that run!",
                    TutorialMerchant.Mood.Helpful,"2 / 4",false);
                next.text = "Gem Mastery";
                break;
            case Step.Cards:
                step = Step.Healing;
                targets = library.ShowMasteryLesson(false);
                merchant.Say(account.ShowHealingNotice
                    ? "You earned the Healing Bomb! Pick any five-gem shape, then tap Healing Bomb to equip it."
                    : "Pick any five-gem shape, then tap a bomb to equip it. Each defender has a build!",
                    TutorialMerchant.Mood.Happy,"3 / 4",true);
                next.text = "Unlocks";
                break;
            case Step.Healing:
                step = Step.Levels;
                targets = library.ShowMasteryLesson(true);
                int poison = BalanceV1.Current.UnlockLevel(GemSpecialType.PoisonBomb);
                int shield = BalanceV1.Current.UnlockLevel(GemSpecialType.ShieldBomb);
                merchant.Say($"Get any defender to level {poison} for Poison and {shield} for Shield. Shared unlocks, separate builds!",
                    TutorialMerchant.Mood.Playful,"4 / 4",true);
                next.text = "Pick a shape";
                break;
        }
    }

    private void Skip()
    {
        if (failed) { Close(); return; }
        Finish();
    }

    private void Finish()
    {
        if (account.RememberLesson(AccountProgression.ShopLessonId)) { Close(); return; }
        failed = true;
        warning.gameObject.SetActive(true);
        skip.text = "Leave";
        next.text = "Retry";
    }

    private void Close()
    {
        if (shop) shop.EndExplanation();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        if (!shop || (step == Step.Supplies ? !shop.isActiveAndEnabled : !library || !library.isActiveAndEnabled))
        {
            Close();
            return;
        }
        if (MenuScreenSlide.ScreenOffset(shop.transform) != 0) return;
        if (!actions.gameObject.activeSelf) actions.gameObject.SetActive(true);
        var safe = GlobalMenuPixelRoot.SafeArea;
        float unit = Mathf.Min(safe.width / 360f, safe.height / 640f);
        actions.localScale = Vector3.one * unit;
        actions.position = new Vector2(Mathf.Round(safe.center.x),Mathf.Round(safe.yMin + 39 * unit));
        safe.yMin += (failed ? 95 : 64) * unit;
        merchant?.Tick(safe,unit);
        windows.Clear();
        foreach (var target in targets)
        {
            if (!target || !target.gameObject.activeInHierarchy) continue;
            windows.Add(GameplayPixelLayoutController.ScreenRect(target));
        }
        shade.SetFocus(windows,step == Step.Supplies || step == Step.Training ? 1 : 0,unit,default,default);
    }

    private void OnApplicationPause(bool paused) { if (paused) merchant?.StopAudio(); }
    private void OnApplicationFocus(bool focused) { if (!focused) merchant?.StopAudio(); }
    private void OnDestroy() => merchant?.Dispose();
}
