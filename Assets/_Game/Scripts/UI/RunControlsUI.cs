using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class RunControlsUI : MonoBehaviour
{
    private RunSession session;
    private Canvas canvas;
    private GameplayPixelLayoutController layout;
    private RectTransform TopHud
    {
        get
        {
            if (!layout) layout = FindFirstObjectByType<GameplayPixelLayoutController>();
            return layout ? layout.TopHud : null;
        }
    }
    private Canvas settingsCanvas;
    private RectTransform safeRoot, overlay, panel;
    private readonly Button[] slots = new Button[2];
    private readonly Image[] icons = new Image[2], cooldownFills = new Image[2];
    private readonly TMP_Text[] charges = new TMP_Text[2];
    private TMP_Text hint, music, sfx, saveError;
    private RectTransform hintBacking;
    private TMP_Text motion, vibration;
    private WaveTrackerUI plaque;
    private CrystalResonanceHud scoreHud;
    private Button confirmBomb;
    private RectTransform abilityRect;
    private readonly System.Collections.Generic.Dictionary<Button, EnemySlotUI> enemyInspectButtons = new System.Collections.Generic.Dictionary<Button, EnemySlotUI>();
    private IDisposable inputBlock;
    private bool paused, victoryShown;
    private bool restoringOverlay;
    private bool recoveryFailed;
    private bool settingsAfterEntry;
    private string lesson;
    private long lessonEnemyId;
    private float lessonUntil;
    private float priorTimeScale;
    private static Sprite cooldownSprite;
    private Sprite colorBombStill;
    public bool IsModalOpen => overlay!=null;
    public Canvas GameplayCanvas => canvas;
    public Button SettingsButton { get; private set; }
    internal RectTransform SupplyRect(int index) => (RectTransform)slots[index].transform;
    public void RestoreTimeAfterTransition(float scale) { if(paused) priorTimeScale=scale; }

    private void Start()
    {
        session=GetComponent<RunSession>();
        var ability=FindFirstObjectByType<AbilityButtonUI>();
        if(ability==null)return;
        abilityRect=ability.transform as RectTransform;
        canvas=ability.GetComponentInParent<Canvas>().rootCanvas;
        foreach(var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            if(rect.name=="SafeArea" || rect.name=="SafeAreaRoot") { safeRoot=rect;break; }
        if(safeRoot==null) safeRoot=ability.transform.parent.parent as RectTransform;
        for(int i=0;i<2;i++)
        {
            var kind = i == 0 ? session.PotionKind : session.BombKind;
            slots[i]=GameUi.Button(kind.ToString(),ability.transform.parent,"",new Vector2(64,64),new Vector2(i==0?-136:136,-17),()=>
            { if(SupplyCatalog.IsPotion(kind)) session.TryUsePotion();else session.ToggleBombTargeting(); });
            slots[i].image.sprite=Resources.Load<Sprite>("UI/Consumables/Slot");
            slots[i].image.color=Color.white;
            slots[i].image.type=Image.Type.Simple;
            var tile = Resources.Load<Sprite>("UI/Consumables/SlotHighlighted");
            if (tile != null)
            {
                slots[i].transition=Selectable.Transition.SpriteSwap;
                slots[i].image.CrossFadeColor(Color.white,0,true,true);
                slots[i].spriteState=new SpriteState {
                    highlightedSprite=tile, selectedSprite=tile,
                    pressedSprite=Resources.Load<Sprite>("UI/Consumables/SlotPressed"),
                    disabledSprite=Resources.Load<Sprite>("UI/Consumables/SlotDisabled") };
            }
            else { slots[i].transition=Selectable.Transition.ColorTint; slots[i].spriteState=default; }
            GameplayThemeSkin.Supply(slots[i]);
            if(BattlePresentationSkin.Folder!=null && BattlePresentationSkin.Reference("SharedPotionHolder")!=null)
            {
                ((RectTransform)slots[i].transform).sizeDelta=new Vector2(70,63);
                slots[i].GetComponent<NativePixelUiSurface>()?.SetRequestedSize(new Vector2(70,63));
            }
            var rect=GameUi.Rect("Icon",slots[i].transform,new Vector2(48,48),Vector2.zero);
            icons[i]=rect.gameObject.AddComponent<Image>();
            if (kind == ConsumableKind.ColorBomb)
            {
                colorBombStill = Resources.Load<Sprite>("VFX/BombRefinement/Idles/Star/Star_00");
                icons[i].sprite = colorBombStill;
            }
            else
            {
                icons[i].sprite = Resources.Load<Sprite>("UI/MerchantStall/" + kind);
            }
            icons[i].preserveAspect=true;icons[i].raycastTarget=false;
            if(BattlePresentationSkin.Folder!=null && BattlePresentationSkin.Reference("SharedPotionHolder")!=null)rect.gameObject.AddComponent<NativePixelUiSurface>();
            var shade=GameUi.Rect("Cooldown",slots[i].transform,new Vector2(52,52),Vector2.zero);
            cooldownFills[i]=shade.gameObject.AddComponent<Image>();
            cooldownFills[i].sprite=TextureSprite();cooldownFills[i].type=Image.Type.Filled;
            cooldownFills[i].fillMethod=Image.FillMethod.Vertical;cooldownFills[i].fillOrigin=0;
            cooldownFills[i].color=new Color(0.05f,0.02f,0.09f,0.75f);cooldownFills[i].raycastTarget=false;
            var countBacking=GameUi.Rect("CountBacking",slots[i].transform,new Vector2(22,16),new Vector2(23,-24));
            countBacking.gameObject.AddComponent<Image>().color=GameUi.Face;
            countBacking.GetComponent<Image>().raycastTarget=false;
            charges[i]=GameUi.Label("Charges",countBacking,"",new Vector2(22,16),Vector2.zero,12);
        }
        hintBacking = GameUi.Rect("HintBacking", ability.transform.parent, Vector2.zero, Vector2.zero);
        var shadeBehindText = hintBacking.gameObject.AddComponent<Image>();
        shadeBehindText.color = new Color32(20, 21, 34, 215);
        shadeBehindText.raycastTarget = false;
        hintBacking.gameObject.SetActive(false);
        hint=GameUi.Label("ConsumableHint",ability.transform.parent,"",new Vector2(400,28),Vector2.zero,12);
        if (BattlePresentationSkin.HasUnifiedControls) hint.textWrappingMode = TextWrappingModes.NoWrap;
        plaque = FindFirstObjectByType<WaveTrackerUI>();
        if (plaque && session.Zone?.Definition)
            plaque.gameObject.AddComponent<ZoneHudBadges>().Initialize(session.Zone, this);
        confirmBomb=GameUi.Button("ConfirmBomb",safeRoot,"Use Bomb",new Vector2(150,40),new Vector2(0,-100),()=>session.ConfirmBomb());
        gameObject.AddComponent<BombTargetPreview>();
        var settings=GameUi.Button("Settings",safeRoot,"",new Vector2(48,48),Vector2.zero,OpenSettings);
        SettingsButton=settings;
        settingsCanvas=settings.gameObject.AddComponent<Canvas>();
        settings.gameObject.AddComponent<GraphicRaycaster>();
        FinalizedUiSkin.Button(settings, gear:true);
        GameplayThemeSkin.Button(settings,settings:true);
        if(!BattlePresentationSkin.HasUnifiedControls && !BattlePresentationSkin.UsesReferenceKit && !IronveinBattleAssembly.Current)GlobalMenuSkin.Gear(settings);
        if(BattlePresentationSkin.Folder!=null && BattlePresentationSkin.Reference("SharedSettings") is Sprite referenceGear)
        {
            settings.image.sprite=referenceGear;settings.transition=Selectable.Transition.ColorTint;settings.spriteState=default;
        }
        var settingsRect=(RectTransform)settings.transform;settingsRect.anchorMin=settingsRect.anchorMax=settingsRect.pivot=new Vector2(1,1);
        settingsRect.anchoredPosition=new Vector2(-20,BattlePresentationSkin.Folder!=null?-24:-18);
        // Enemy inspection remains available by tapping an enemy. There is no
        // separate Guide control in any zone, including legacy art fallbacks.
        SettingsMenuArt.ApplyButton(confirmBomb,"Play");
        if(BattlePresentationSkin.HasUnifiedControls)
        {
            var top = TopHud;
            BattlePresentationSkin.Button(settings,"Settings");
            BattlePresentationSkin.PlaceTopControl(settingsRect,"Settings",top);
        }
        else if(DungeonPixelLabBattleArt.Controls is DungeonPixelLabBattleArt nativeArt)
        {
            var top = TopHud;
            settings.transform.SetParent(top,false);
            nativeArt.SkinControl(settingsRect,"Settings",top);
        }
        else if(BattlePresentationSkin.UsesReferenceKit)
        {
            var top = TopHud;
            settingsRect.SetParent(top,false);
            if(settings.TryGetComponent<NativePixelUiSurface>(out var native))native.enabled=false;
            settings.gameObject.AddComponent<ReferenceKitSurface>().Initialize(new Rect(414,30,45,40),new Vector2(470,BattlePresentationSkin.ReferenceTopHeight));
        }
        foreach (var slot in FindObjectsByType<EnemySlotUI>(FindObjectsSortMode.None))
        {
            if (slot.EnemySpawnAnchor == null) continue;
            var selectedSlot = slot;
            // Spawn anchors contain actors only: summon availability checks their
            // child count while waiting for death presentation to finish.
            var inspect=GameUi.Button("InspectEnemy",slot.transform,"",new Vector2(100,120),Vector2.zero,
                ()=>InspectOrTarget(selectedSlot.CurrentEnemy));
            inspect.image.color=Color.clear;
            inspect.transition=Selectable.Transition.None;
            enemyInspectButtons.Add(inspect,slot);
        }
        var saveRetry=GameUi.Button("RetrySave",safeRoot,"Retry save",new Vector2(180,40),new Vector2(0,280),()=>session.RetrySave());
        SettingsMenuArt.ApplyButton(saveRetry);
        saveError=saveRetry.GetComponentInChildren<TMP_Text>();
        saveRetry.gameObject.SetActive(false);
    }
    private static Sprite TextureSprite()
    {
        if(cooldownSprite!=null)return cooldownSprite;
        var texture=new Texture2D(1,1){name="ConsumableCooldown",filterMode=FilterMode.Point};
        texture.SetPixel(0,0,Color.white);texture.Apply();
        return cooldownSprite=Sprite.Create(texture,new Rect(0,0,1,1),new Vector2(.5f,.5f));
    }
    private void Update()
    {
        if(session==null || slots[0]==null)return;
        if (settingsAfterEntry && !DungeonEntryTransition.IsActive)
        {
            settingsAfterEntry = false;
            OpenSettings();
        }
        if (colorBombStill != null)
            icons[1].sprite = BombIdleArt.Frame(GemSpecialType.ColorCrystal, Time.timeSinceLevelLoad, colorBombStill);
        // A healthy inter-zone restore already has an opaque animated curtain.
        // Keep the recovery dialog available immediately if restoration fails.
        var travel = ZoneTransitionView.Active;
        // Normally the rising water passes over the gear. During travel it must accept taps above the smoke.
        bool aboveSmoke = travel && travel.IsPlaying;
        if (settingsCanvas.overrideSorting != aboveSmoke)
        {
            settingsCanvas.overrideSorting = aboveSmoke;
            if (aboveSmoke) settingsCanvas.sortingOrder = canvas.sortingOrder + 210;
        }
        if(session.Continuation!=null && session.Continuation.IsRestoring && overlay==null &&
            (travel == null || travel.Phase != "Covered" || !string.IsNullOrEmpty(session.Continuation.Error)))
        {
            // Replay can advance the clock. Block taps quietly until its saved inputs have settled.
            CreateOverlay();
            overlay.GetComponent<Image>().color=Color.clear;
            restoringOverlay=true;
        }
        if(restoringOverlay && !recoveryFailed && !string.IsNullOrEmpty(session.Continuation.Error))
        {
            recoveryFailed=true;
            BuildDetail("Could not continue", "Your run is saved. Return to the menu and try again.", null,
                "RecoveryMenu", "RETURN TO MENU", ()=>UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu"));
        }
        foreach (var entry in enemyInspectButtons)
            if (entry.Key != null && entry.Value != null)
            {
                entry.Key.transform.position = entry.Value.EnemySpawnAnchor.position;
                entry.Key.gameObject.SetActive(entry.Value.IsOccupied);
            }
        for(int i=0;i<2;i++)
        {
            var kind = i == 0 ? session.PotionKind : session.BombKind;int count=session.Charges(kind);float cooldown=session.Cooldown(kind);
            if(BattlePresentationSkin.HasUnifiedControls)BattlePresentationSkin.PlaceSupply(slots[i],icons[i],i);
            else if(DungeonPixelLabBattleArt.Controls is DungeonPixelLabBattleArt nativeArt)
            {
                float u=DungeonPixelLabBattleArt.Unit(canvas);var r=(RectTransform)slots[i].transform;
                r.sizeDelta=new Vector2(47,43)*u;r.anchoredPosition=new Vector2(i==0?-87.5f:88.5f,0)*u;
                string family=nativeArt.UsesHybrid?"Control":"Resonance";
                string inset=nativeArt.UsesHybrid?"Control_Inset":"Supply_Inset";
                if(!r.Find("PixelLab"+family+"Frame"))
                { slots[i].image.sprite=null;slots[i].image.color=Color.clear; }
                nativeArt.Panel(r,family,inset,nativeArt.UsesHybrid?6:7,10000);
                if(icons[i].TryGetComponent<NativePixelUiSurface>(out var nativeIcon))nativeIcon.enabled=false;
                GameplayPixelGrid.Snap(r);GameplayPixelGrid.FitImage(icons[i],new Vector2(28,28)*u);
            }
            else if(BattlePresentationSkin.UsesReferenceKit)
            {
                var slotRect=(RectTransform)slots[i].transform;
                slotRect.anchoredPosition=new Vector2(i==0?-132:132,0);
                GameplayPixelGrid.Snap(slotRect);
            }
            else
            {
                var slotRect = (RectTransform)slots[i].transform;
                slotRect.anchoredPosition = new Vector2(i == 0 ? -136 : 136,
                    ((RectTransform)slotRect.parent).rect.height <= 80 ? -8 : -17);
            }
            slots[i].interactable=session.CanUse(kind)||(i==1&&session.Board.IsSelectingTarget);
            // An empty slot is already muted by its disabled silver frame. A
            // second dark cooldown curtain made both icons almost disappear.
            icons[i].color = count > 0 ? Color.white : new Color(.76f,.76f,.82f,.63f);
            cooldownFills[i].fillAmount = count > 0
                ? cooldown / (CombatMoveClock.MoveEffects ? 2 : BalanceV1.Current.consumableCooldown) : 0;
            if (count == 0) cooldown = 0; // Nothing will become usable when the timer expires.
            charges[i].text=cooldown>0?$"{count} | {Mathf.CeilToInt(cooldown)}{(CombatMoveClock.MoveEffects ? "m" : "s")}":count.ToString();
            Vector2 countSize=new Vector2(cooldown>0?60:22,16);
            charges[i].rectTransform.sizeDelta=countSize;
            ((RectTransform)charges[i].transform.parent).sizeDelta=countSize;
            float holderScale=BattlePresentationSkin.HasUnifiedControls?BattlePresentationSkin.SupplyControlScale((RectTransform)slots[i].transform.parent):1;
            ((RectTransform)charges[i].transform.parent).anchoredPosition=new Vector2(cooldown>0?0:23,-24)*holderScale;
        }
        hint.rectTransform.anchoredPosition=new Vector2(0,-((RectTransform)hint.transform.parent).rect.height*.5f+31);
        hint.rectTransform.sizeDelta=new Vector2(Mathf.Min(430,((RectTransform)hint.transform.parent).rect.width-12),session.Board.IsSelectingTarget ? 36 : 28);
        if (!BattlePresentationSkin.HasUnifiedControls) hint.fontSize = session.Board.IsSelectingTarget ? 16 : 9;
        // The compact strip has room for native controls and their energy bar,
        // but not the optional lesson caption over the buttons. Enemy inspection stays available.
        hint.gameObject.SetActive(BattlePresentationSkin.HasUnifiedControls ? ((RectTransform)hint.transform.parent).rect.height>110 : DungeonPixelLabBattleArt.Controls != null || ((RectTransform)hint.transform.parent).rect.height > 80);
        var aim = session.Player.GetComponent<PlayerAbilityController>();
        bool choosingAbility = aim && (aim.IsChoosingEnemy || aim.IsChoosingCell);
        bool compactIronvein = !BattlePresentationSkin.HasUnifiedControls && IronveinBattleAssembly.Current &&
            UnityEngine.Device.Screen.width < 448 && DungeonPixelLabBattleArt.Controls != null;
        if (hint.isActiveAndEnabled && !compactIronvein && !session.Board.IsSelectingTarget && !choosingAbility)
            UpdateLesson();
        hint.text = !session.Board.IsSelectingTarget ? lesson ?? ""
            : session.HasBombPreview ? (session.BombKind == ConsumableKind.ColorBomb
                ? "Clear color? Tap bomb to cancel."
                : "Bombs chain. Tap bomb to cancel.")
            : session.BombKind == ConsumableKind.ColorBomb ? "Pick a color. Tap bomb to cancel."
            : "Tap a gem. Tap bomb to cancel.";
        confirmBomb.gameObject.SetActive(session.HasBombPreview && session.Board.IsSelectingTarget);
        if (confirmBomb.gameObject.activeSelf)
        {
            confirmBomb.transform.position = abilityRect.position;
            confirmBomb.interactable=session.CanUse(session.BombKind);
        }
        if(BattlePresentationSkin.HasUnifiedControls)
        {
            var top = TopHud;
            BattlePresentationSkin.PlaceTopControl((RectTransform)SettingsButton.transform,"Settings",top);
            foreach(var c in charges)GameplayPixelGrid.Snap((RectTransform)c.transform.parent);
        }
        else if(DungeonPixelLabBattleArt.Controls is DungeonPixelLabBattleArt controlArt)
        {
            var top = TopHud;
            controlArt.PlaceControl((RectTransform)SettingsButton.transform,"Settings",top);
            float u=DungeonPixelLabBattleArt.Unit(canvas);
            hint.rectTransform.sizeDelta=new Vector2(Mathf.Min(430,((RectTransform)hint.transform.parent).rect.width-12),28);
            foreach(var c in charges) {var r=(RectTransform)c.transform.parent;r.anchoredPosition=new Vector2(15,-16)*u;GameplayPixelGrid.Snap(r);r.SetAsLastSibling();}
            var hud=(RectTransform)hint.transform.parent;
            if(compactIronvein)
            {
                // Keep the compact caption below the native controls, not across their icons.
                hint.text=session.Board.IsSelectingTarget?"PREVIEW, THEN CONFIRM.":"THINKING IS SAFE. TAP AN ENEMY TO INSPECT.";
                hint.rectTransform.sizeDelta=new Vector2(hud.rect.width-12,16*u);
                PixelTextFitter.Apply(hint,8*u);
                hint.rectTransform.anchoredPosition=new Vector2(0,-hud.rect.height*.5f+8*u);
            }
            if(controlArt.forestAssembly && hud.rect.height<=100)
            {
                // Compact phones retain the same buttons; fit the caption below them.
                hint.fontSize=6;hint.rectTransform.sizeDelta=new Vector2(hud.rect.width-12,16);
                hint.rectTransform.anchoredPosition=new Vector2(0,-hud.rect.height*.5f+8);
            }
        }
        if (choosingAbility)
        {
            if (!BattlePresentationSkin.HasUnifiedControls) hint.fontSize = 16;
            hint.text = aim.IsChoosingEnemy ? "Tap a foe. Tap skill to cancel." : "Tap a gem. Tap skill to cancel.";
        }
        FitHintBacking();
        bool aiming = choosingAbility || session.Board.IsSelectingTarget;
        if (aiming && !scoreHud && plaque) scoreHud = plaque.GetComponent<CrystalResonanceHud>();
        if (scoreHud)
        {
            string prompt = null;
            if (aiming && !hint.isActiveAndEnabled)
                prompt = choosingAbility ? (aim.IsChoosingEnemy ? "TAP A FOE" : "TAP A GEM")
                    : session.HasBombPreview ? "USE BOMB?"
                    : session.BombKind == ConsumableKind.ColorBomb ? "PICK COLOR" : "AIM BOMB";
            scoreHud.SetAimPrompt(prompt);
        }
        if(saveError!=null)saveError.transform.parent.gameObject.SetActive(session.NeedsSaveRetry);
        if(session.IsVictory&&!session.Board.IsBusy&&!victoryShown){victoryShown=true;OpenVictory();}
    }
    // Bright scenery (especially snow) can erase the ends of a white caption.
    // Fit just the visible line, including the first frame after a target change.
    private void FitHintBacking()
    {
        bool visible = hint.isActiveAndEnabled && !string.IsNullOrWhiteSpace(hint.text);
        hintBacking.gameObject.SetActive(visible);
        if (!visible) return;

        PixelTextFitter.Apply(hint);
        var rect = hint.rectTransform;
        hintBacking.anchoredPosition = rect.anchoredPosition;
        hintBacking.sizeDelta = new Vector2(
            Mathf.Min(rect.rect.width + 6, Mathf.Ceil(hint.preferredWidth) + 12),
            Mathf.Min(rect.rect.height, Mathf.Ceil(hint.preferredHeight) + 2));
    }

    public void OpenSettings()
    {
        // A background pause must not open a second modal underneath the
        // tutorial's spotlights. A highlighted cell could hit Suspend on return.
        if(DungeonTutorial.Current || session==null || session.IsFinished || overlay!=null)return;
        // Backgrounding already saved the run. Pausing the opening gem drop
        // here would leave Resume underneath the gate waiting for that drop.
        if (DungeonEntryTransition.IsActive)
        {
            settingsAfterEntry = true;
            return;
        }
        session.CancelTargeting();BuildOverlay("Settings");Pause();
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, true);
        if(SettingsMenuArt.Available)
        {
            overlay.GetComponent<Image>().color=new Color(0,0,0,.65f);
            var stage=GlobalMenuSkin.Root(overlay,"NativeSettingsStage",new Vector2(360,640));
            GlobalMenuSkin.Place(panel,stage,new Vector2(304,532),Vector2.zero);
            SettingsMenuArt.Panel(panel,true);
            SettingsMenuArt.Action(panel,"Resume","RESUME","Resume",296,Close);
            SettingsMenuArt.Action(panel,"Suspend","SUSPEND TO MENU","Suspend",352,Suspend);
            SettingsMenuArt.Action(panel,"Retry","END RUN AND RETRY","Retry",404,()=>ConfirmExit("Game"));
            SettingsMenuArt.Action(panel,"Quit","END RUN","EndRun",456,()=>ConfirmExit("MainMenu"));
            return;
        }
        panel.sizeDelta=new Vector2(420,690);
        panel.Find("Title").GetComponent<RectTransform>().anchoredPosition=new Vector2(0,292);
        GameUi.Button("Resume",panel,"Resume",new Vector2(320,44),new Vector2(0,195),Close);
        GameUi.Button("Suspend",panel,"Suspend to Menu",new Vector2(320,44),new Vector2(0,137),Suspend);
        GameUi.Button("Retry",panel,"End run and retry",new Vector2(320,44),new Vector2(0,79),()=>ConfirmExit("Game"));
        GameUi.Button("Quit",panel,"End run",new Vector2(320,44),new Vector2(0,21),()=>ConfirmExit("MainMenu"));
        var m=GameUi.Button("Music",panel,"",new Vector2(320,44),new Vector2(0,-60),()=>{AudioPreferences.SetMusicMuted(!AudioPreferences.MusicMuted);RefreshAudio();});music=m.GetComponentInChildren<TMP_Text>();
        var s=GameUi.Button("SFX",panel,"",new Vector2(320,44),new Vector2(0,-118),()=>{AudioPreferences.SetSfxMuted(!AudioPreferences.SfxMuted);RefreshAudio();});sfx=s.GetComponentInChildren<TMP_Text>();RefreshAudio();
        var mtn=GameUi.Button("ReducedMotion",panel,"",new Vector2(320,44),new Vector2(0,-176),()=>{PresentationPreferences.SetReducedMotion(!PresentationPreferences.ReducedMotion);RefreshAudio();});motion=mtn.GetComponentInChildren<TMP_Text>();RefreshAudio();
        var vib=GameUi.Button("Vibration",panel,"",new Vector2(320,44),new Vector2(0,-234),()=>{AudioPreferences.SetVibrationMuted(!AudioPreferences.VibrationMuted);RefreshAudio();});vibration=vib.GetComponentInChildren<TMP_Text>();RefreshAudio();
        GameUi.Label("SuspendHint",panel,"Suspend keeps your board and build.\nNo combat time passes while you are away.",new Vector2(360,52),new Vector2(0,-300),17);
    }
    private void UpdateLesson()
    {
        if (DungeonTutorial.Current) return;
        if(session.Continuation.IsRestoring || session.IsFinished || Time.timeScale<=0) return;
        if (Time.time < lessonUntil)
        {
            // The target may leave before the eight-second caption ends.
            // Keep the original spacing even when the player reads it early.
            if (lessonEnemyId == 0) return;
            foreach (var actor in session.Waves.ActiveEnemies)
                if (actor && !actor.IsDefeated && actor.PersistentId == lessonEnemyId) return;
            lesson = null;
            lessonEnemyId = 0;
            return;
        }
        lesson=null;
        var account=AccountProgression.Current;
        if(!account.HasSeenLesson("combat-clocks") && !account.HasSeenLesson(DungeonTutorial.LessonId))
        { ShowLesson("combat-clocks",CombatMoveClock.MoveBasics
            ? "Hits count moves. Tap a foe for info."
            : "Hits count seconds. Tricks count moves."); return; }
        foreach(var enemy in session.Waves.ActiveEnemies)
        {
            if(!enemy || enemy.IsDefeated || !enemy.HasSpecialAbility) continue;
            string key="mechanic-"+enemy.Definition.SpecialAbilityKind;
            if(!account.HasSeenLesson(key))
            { ShowLesson(key,$"Tap {enemy.Definition.DisplayName} for info",enemy.PersistentId); return; }
        }
    }
    private void ShowLesson(string key,string text, long enemyId = 0)
    {
        if(AccountProgression.Current.RememberLesson(key)) { lesson=text; lessonEnemyId=enemyId; lessonUntil=Time.time+8; }
    }
    private void InspectOrTarget(EnemyActor enemy)
    {
        if (enemy==null) return;
        var ability=session.Player.GetComponent<PlayerAbilityController>();
        if (ability.IsChoosingEnemy) { ability.SelectEnemy(enemy); return; }
        OpenEnemyDetail(enemy);
    }

    public void OpenEnemyDetail(EnemyActor enemy)
    {
        if (enemy == null || enemy.IsDefeated || !BeginDetail()) return;
        if (lessonEnemyId == enemy.PersistentId && lessonEnemyId != 0) { lesson = null; lessonEnemyId = 0; }
        var puppet = session.Player.GetComponent<MarionetteRuntime>();
        bool canCut = enemy.GetComponent<PuppetTether>()?.Moves > 0 && puppet?.CanCut == true;
        BuildDetail(enemy.Definition.DisplayName, CombatGuide.Enemy(enemy), enemy.Definition.FallbackVisualSprite,
            extra: canCut ? (UnityEngine.Events.UnityAction)(() =>
            {
                int slot = session.Waves.ContinuationSlot(enemy);
                Close();
                puppet.TryCut(slot);
            }) : null);
    }

    public void OpenStatusDetail(CombatStatusDisplay status)
    {
        if (BeginDetail()) BuildDetail(status.Name, status.Description, CombatStatusStrip.Icon(status.Icon));
    }

    public void OpenZoneDetail(string title, string description, Sprite sprite)
    {
        if (BeginDetail()) BuildDetail(title, description, sprite);
    }

    private bool BeginDetail()
    {
        if (!session || session.IsFinished || overlay || ZoneTransitionView.Active || session.Continuation.IsRestoring) return false;
        session.CancelTargeting();
        CreateOverlay();
        Pause();
        return true;
    }

    private void BuildDetail(string title, string description, Sprite sprite, string backName = "CloseDetail",
        string backLabel = "BACK", UnityEngine.Events.UnityAction back = null, UnityEngine.Events.UnityAction extra = null)
    {
        const float width = 304;
        const float bodyWidth = 250;
        // Full-body sprites include animation margins. Leave them more space
        // than a status glyph without enlarging icons or shrinking long descriptions.
        float iconSize = sprite ? Mathf.Clamp(Mathf.Max(sprite.rect.width, sprite.rect.height),56,92) : 0;
        float bodyTop = sprite ? 90 + iconSize : 84;
        overlay.GetComponent<Image>().color = new Color(0, 0, 0, .65f);
        var stage = GlobalMenuSkin.Root(overlay, "InspectionStage", new Vector2(328, 584), true);
        panel = GameUi.Rect("Panel", stage, new Vector2(width, 300), Vector2.zero);
        var body = GlobalMenuSkin.Label("DetailText", panel, description, new Vector2(bodyWidth, 250), Vector2.zero, 24);
        body.textWrappingMode = TextWrappingModes.Normal;
        PixelTextFitter.ApplyNativeMenu(body, 24);
        float textHeight = Mathf.Ceil(body.GetPreferredValues(description, bodyWidth, Mathf.Infinity).y) + 8;
        const float backInset = 72;
        const float actionGap = 52;
        float height = bodyTop + textHeight + 12 + backInset + (extra != null ? actionGap : 0);
        SettingsMenuArt.Frame(panel, title, height);
        if (sprite)
        {
            var icon = GameUi.Rect("DetailIcon", panel, Vector2.one * iconSize, Vector2.up * (height / 2 - 78 - iconSize * .5f)).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }
        body.transform.SetAsLastSibling();
        body.rectTransform.sizeDelta = new Vector2(bodyWidth, textHeight);
        body.rectTransform.anchoredPosition = Vector2.up * (height / 2 - bodyTop - textHeight / 2);
        if (extra != null) SettingsMenuArt.Action(panel, "CutStrings", "CUT THE STRINGS", "EndRun", height - backInset - actionGap, extra);
        SettingsMenuArt.Action(panel, backName, backLabel, "Back", height - backInset, back ?? Close);
    }

    private void BuildOverlay(string title)
    {
        CreateOverlay();
        panel=GameUi.Panel("Panel",overlay,new Vector2(380,420));
        GameUi.Label("Title",panel,title,new Vector2(340,54),new Vector2(0,163),28);
    }

    private void CreateOverlay()
    {
        overlay=GameUi.Rect("RunSettingsOverlay",canvas.transform,Vector2.zero,Vector2.zero);
        overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
        GameUi.SortCombatModal(overlay, canvas);
        var dim=overlay.gameObject.AddComponent<Image>();dim.color=new Color(0,0,0,0.8f);
    }
    private void Pause()
    {
        if(paused)return;
        inputBlock=session.Board.AcquireExternalInputBlock();priorTimeScale=Time.timeScale;Time.timeScale=0;paused=true;
    }
    private void RestorePause()
    {
        inputBlock?.Dispose();inputBlock=null;
        if(paused&&Time.timeScale==0)Time.timeScale=priorTimeScale;
        paused=false;
    }
    private void RefreshAudio(){if(music!=null)music.text="Music: "+(AudioPreferences.MusicMuted?"Muted":"On");if(sfx!=null)sfx.text="SFX: "+(AudioPreferences.SfxMuted?"Muted":"On");if(motion!=null)motion.text="Reduced motion: "+(PresentationPreferences.ReducedMotion?"On":"Off");if(vibration!=null)vibration.text="Vibration: "+(AudioPreferences.VibrationMuted?"Off":"On");}
    private void ConfirmExit(string scene)
    {
        bool retry = scene == "Game";
        var button = panel.Find(retry ? "Retry" : "Quit").GetComponent<Button>();
        if (InlineRunConfirmation.Accept(button, retry ? "TAP TO RETRY" : "TAP TO END RUN", session.RunId)) Exit(scene);
    }
    private void OpenVictory()
    {
        Close();
        CreateOverlay();
        Pause();
        var stage = GlobalMenuSkin.Root(overlay,"VictoryStage",new Vector2(360,640));
        panel = GameUi.Rect("Panel",stage,new Vector2(304,388),Vector2.zero);
        SettingsMenuArt.Frame(panel,"Artifact defended!",388);
        var reward = session.RewardFinalized ? AccountProgression.Current.LastReward : AccountProgression.Current.PreviewReward("Victory");
        SettingsMenuArt.Body(panel,"Reward",reward?.ToString() ?? "Saving reward...",88,130);
        SettingsMenuArt.Action(panel,"Retry","Retry","Retry",244,()=>Exit("Game"),false);
        SettingsMenuArt.Action(panel,"Menu","Quit to menu","Back",302,()=>Exit("MainMenu"),true);
    }
    private void Exit(string scene)
    {
        RestorePause();
        if(session.ExitTo(scene))return;
        Pause();
        SaveFailed();
    }
    private void Suspend()
    {
        RestorePause();
        bool success=session.SuspendToMenu();
        if(success) return;
        Pause();
        SaveFailed();
    }
    private void SaveFailed()
    {
        if (!panel || panel.Find("SaveFailed")) return;
        var error = SettingsMenuArt.Body(panel,"SaveFailed","Save failed. Check storage and retry.",panel.rect.height + 4,28,17);
        error.color = new Color32(255,205,115,255);
    }
    public void Close()
    {
        if(overlay!=null)Destroy(overlay.gameObject);
        overlay=null;restoringOverlay=false;recoveryFailed=false;
        RestorePause();
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, false);
    }
    private void OnDestroy(){Close();}
}
