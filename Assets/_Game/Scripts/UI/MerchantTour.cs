using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One input shield over the real menu pages. Older profiles that were already
// invited to the Shop keep their optional, read-only tour and their own build.
public sealed class MerchantTour : MonoBehaviour
{
    private enum Step { Home, Training, Trained, Cards, Healing, Levels, Supplies, Buying, Packed }
    private Step step;
    private AccountProgression account;
    private MainMenuController home;
    private ShopMenuController shop;
    private Func<CharacterSelectMenuController> openCharacters;
    private CharacterSelectMenuController library;
    private TutorialSpotlight shade;
    private TutorialMerchant merchant;
    private RectTransform actions, tip;
    private TMP_Text next, skip, warning, packing, heading;
    private readonly List<Rect> windows = new List<Rect>(4);
    private RectTransform[] targets;
    private float entered;
    private bool failed, actionError;
    private EventSystem inputs;
    private bool previousNavigation;
    private bool InShop => step == Step.Supplies || step == Step.Buying || step == Step.Packed;

    internal static MerchantTour BeginFirstVisit(AccountProgression owner, MainMenuController menu, MainMenuArtwork artwork)
    {
        var tour = Create(owner,menu.OpenTourCharacters,menu);
        tour.StartCoroutine(tour.Arrive(artwork));
        return tour;
    }

    internal static MerchantTour Begin(AccountProgression owner, ShopMenuController counter,
        Func<CharacterSelectMenuController> showCharacters)
    {
        var tour = Create(owner,showCharacters,null);
        tour.ShowCounter(counter);
        return tour;
    }

    private static MerchantTour Create(AccountProgression owner, Func<CharacterSelectMenuController> showCharacters,
        MainMenuController menu)
    {
        var layer = new GameObject("MerchantTour", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = layer.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var tour = layer.AddComponent<MerchantTour>();
        tour.account = owner;
        tour.home = menu;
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
        inputs = EventSystem.current;
        if (inputs)
        {
            previousNavigation = inputs.sendNavigationEvents;
            inputs.sendNavigationEvents = false;
            inputs.SetSelectedGameObject(null);
        }
        var rect = GameUi.Rect("TourFocus",transform,Vector2.zero,Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        shade = rect.gameObject.AddComponent<TutorialSpotlight>();
        shade.Tapped = _ =>
        {
            if (InShop) shop.RevealExplanation();
            else merchant?.Reveal();
        };
        actions = GameUi.Rect("TourActions",rect,new Vector2(316,48),Vector2.zero);
        if (!home)
        {
            skip = Control(actions,"SkipTour","Slate",100,-108,Skip);
            skip.text = "Skip";
        }
        next = Control(actions,"NextTour","Play",206,home ? 0 : 55,Advance);
        warning = GlobalMenuSkin.Label("TourWarning",actions,"Couldn't save. Please try again.",new Vector2(320,22),new Vector2(0,38),18);
        warning.gameObject.SetActive(false);
        tip = GameUi.Rect("SupplyTip",actions,new Vector2(304,168),new Vector2(0,132));
        heading = SettingsMenuArt.Frame(tip,"Your pack",168);
        packing = GameUi.Label("PackingTip",tip,"",new Vector2(256,80),new Vector2(0,-25));
        PixelTextFitter.ApplyNativeMenu(packing,22);
        actions.gameObject.SetActive(false);
    }

    private IEnumerator Arrive(MainMenuArtwork artwork)
    {
        // Keep Home visible but untappable while the already-saved gold counts in.
        shade.canvasRenderer.cullTransparentMesh = false;
        shade.canvasRenderer.SetAlpha(0);
        if (artwork && account.FirstVisit == FirstVisitStep.LevelUp)
            yield return artwork.CountGift(account.Gold,account.FirstUpgradeGift);
        shade.canvasRenderer.SetAlpha(1);
        if (account.FirstVisit == FirstVisitStep.BuyPotion || account.FirstVisit == FirstVisitStep.Farewell)
            ShowCounter(home.OpenTourShop());
        else ShowTraining();
    }

    private void ShowTraining()
    {
        library = openCharacters();
        if (!library) { Close(); return; }
        merchant = new TutorialMerchant(shade.transform);
        tip.gameObject.SetActive(false);
        if (home && account.FirstVisit == FirstVisitStep.Collection) { Trained(); return; }
        step = Step.Training;
        targets = library.ShowLevelLesson(out string lesson);
        merchant.Say(lesson,TutorialMerchant.Mood.Helpful,home ? "TAP LEVEL UP" : "1 / 4",false);
        next.text = "Show cards";
        if (home) shade.AllowedButton = library.UpgradeButton;
    }

    private void Trained()
    {
        step = Step.Trained;
        actionError = false;
        entered = Time.unscaledTime;
        shade.AllowedButton = null;
        targets = library.ShowTrainedStats(out string lesson);
        merchant.Say(lesson,TutorialMerchant.Mood.Happy,"1 / 4",false);
        next.text = "Show cards";
    }

    private void ShowCounter(ShopMenuController counter)
    {
        merchant?.Dispose();
        merchant = null;
        shop = counter;
        step = Step.Supplies;
        entered = Time.unscaledTime;
        targets = shop.ExplainSupplies();
        tip.gameObject.SetActive(true);
        packing.text = account.HasActiveRun
            ? "Finish your run to shop. Equip a potion and a bomb for your next trip. Bring up to three of each!"
            : "Spend gold from runs here. Equip one potion and one bomb. Bring up to three of each!";
        next.text = home ? "Next" : "Characters";
        if (home && account.FirstVisit != FirstVisitStep.Collection) OfferPotion();
    }

    private void OfferPotion()
    {
        int before = account.Gold;
        if (account.FirstVisit == FirstVisitStep.Collection && !account.OfferFirstPotion())
        {
            packing.text = "Couldn't save the gold. Check your storage, then try again.";
            next.text = "Retry";
            return;
        }
        if (account.FirstVisit == FirstVisitStep.Farewell) { Packed(); return; }
        step = Step.Buying;
        heading.text = "Health Potion";
        int cost = SupplyCatalog.Price(ConsumableKind.HealthPotion);
        packing.text = $"Tap Buy to spend {cost:N0} gold on one Health Potion. " +
            (account.Equipped(account.SelectedPotion) ? "I'll leave your gear as it is." : "I'll pack it for your first run!");
        shop.OfferPotion(account.Gold - before);
        shade.AllowedButton = shop.PotionButton;
        next.transform.parent.gameObject.SetActive(false);
    }

    private void Packed()
    {
        step = Step.Packed;
        entered = Time.unscaledTime;
        shade.AllowedButton = null;
        shop.WishGoodLuck();
        heading.text = "All set!";
        packing.text = !account.BoughtFirstPotion ? "Your Health Potions are fully stocked. Bring up to three on your next run!" :
            account.Equipped(ConsumableKind.HealthPotion)
            ? "Your Health Potion is equipped. Tap it in battle when you're hurt!"
            : "Your supplies are safe here. Equip a Health Potion before a run to bring it into battle.";
        next.transform.parent.gameObject.SetActive(true);
        next.text = "Back to menu";
    }

    private void Advance()
    {
        if (Time.unscaledTime - entered < .2f) return;
        entered = Time.unscaledTime;
        if (failed || step == Step.Packed) { Finish(); return; }
        switch (step)
        {
            case Step.Supplies:
                if (home) OfferPotion();
                else ShowTraining();
                break;
            case Step.Training:
            case Step.Trained:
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
                    ? "You earned the Healing Bomb! After our tour, you can equip it to any five-gem shape."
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
                next.text = home ? "Visit shop" : "Pick a shape";
                break;
            case Step.Levels:
                if (home) ShowCounter(home.OpenTourShop());
                else Finish();
                break;
        }
    }

    private void Skip()
    {
        if (failed) Close();
        else Finish();
    }

    private void Finish()
    {
        if (account.RememberLesson(AccountProgression.ShopLessonId)) { Close(); return; }
        failed = true;
        if (home) packing.text = "Couldn't save. Check your storage, then try again.";
        else
        {
            warning.gameObject.SetActive(true);
            skip.text = "Leave";
        }
        next.text = "Retry";
    }

    private void Close()
    {
        if (shop) shop.EndExplanation(home != null);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        if (step == Step.Home) return;
        if (InShop ? !shop || !shop.isActiveAndEnabled : !library || !library.isActiveAndEnabled)
        {
            Close();
            return;
        }
        if (InShop && MenuScreenSlide.ScreenOffset(shop.transform) != 0) return;
        if (home && step == Step.Training && account.FirstVisit == FirstVisitStep.Collection) Trained();
        if (step == Step.Buying && account.FirstVisit == FirstVisitStep.Farewell) Packed();
        bool training = home && step == Step.Training;
        if (!actionError && account.LastError != null && (training || step == Step.Buying))
        {
            actionError = true;
            if (training)
                merchant.Say("Couldn't save the upgrade. Your gold is safe! Check storage and tap Level Up again.",
                    TutorialMerchant.Mood.Helpful,"TRY AGAIN",false);
            else packing.text = "Couldn't save the purchase. Your gold is safe! Check storage and tap Buy again.";
        }
        if (!training && !actions.gameObject.activeSelf) actions.gameObject.SetActive(true);
        var safe = GlobalMenuPixelRoot.SafeArea;
        float unit = Mathf.Min(safe.width / 360f, safe.height / 640f);
        actions.localScale = Vector3.one * unit;
        actions.position = new Vector2(Mathf.Round(safe.center.x),Mathf.Round(safe.yMin + 39 * unit));
        if (!training) safe.yMin += (failed ? 95 : 64) * unit;
        merchant?.Tick(safe,unit);
        windows.Clear();
        foreach (var target in targets)
        {
            if (!target || target == shade.AllowedButton || !target.gameObject.activeInHierarchy) continue;
            windows.Add(GameplayPixelLayoutController.ScreenRect(target));
        }
        if (shade.AllowedButton) windows.Add(GameplayPixelLayoutController.ScreenRect(shade.AllowedButton));
        int outline = shade.AllowedButton || step == Step.Trained ? windows.Count - 1 :
            InShop || step == Step.Training ? 1 : 0;
        shade.SetFocus(windows,outline,unit,default,default);
    }

    private void OnApplicationPause(bool paused) { if (paused) merchant?.StopAudio(); }
    private void OnApplicationFocus(bool focused) { if (!focused) merchant?.StopAudio(); }
    private void OnDestroy()
    {
        merchant?.Dispose();
        if (inputs) inputs.sendNavigationEvents = previousNavigation;
    }
}
