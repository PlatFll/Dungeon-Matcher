using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class AbilityButtonUI : MonoBehaviour
{
    private const float AbilityButtonWidth = 176f;
    private const float AbilityButtonHeight = 64f;
    private const string AbilityEnergyBarName =
        "AbilityEnergyBar";

    [Header("References")]
    [SerializeField]
    private Button abilityButton;

    [SerializeField]
    private Image abilityIcon;

    [SerializeField]
    private Image energyFill;

    [SerializeField]
    private RectTransform energyBarFillMask;

    [SerializeField]
    private PlayerAbilityController
        playerAbilityController;

    [Header("Energy Animation")]
    [SerializeField]
    [Min(0.01f)]
    private float energyFillSmoothTime = 0.18f;

    [Header("Icon Colors")]
    [SerializeField]
    private Color unavailableIconColor =
        new Color(
            0.35f,
            0.35f,
            0.35f,
            1f
        );

    [SerializeField]
    private Color readyIconColor =
        Color.white;

    private float energyBarMaximumWidth;
    private float displayedCharge;
    private float targetCharge;
    private float chargeVelocity;
    private bool hasInitializedCharge;
    private GameplayThemeDefinition appliedTheme;
    private bool sharedSkinApplied;
    private Sprite croppedSource, croppedIcon;
    private bool pixelLabSkin;
    private StoneAbilityButtonView stoneView;
    private TMPro.TMP_Text chargeCount;
    private readonly RectTransform[] chargeDividers = new RectTransform[2];
    private (RectTransform mask, Vector2 origin, Vector2 size, int capacity) dividerLayout;
    private void LateUpdate()
    {
        if(BattlePresentationSkin.HasUnifiedControls){ApplyUnifiedSkin();return;}
        if (DungeonPixelLabBattleArt.Controls is DungeonPixelLabBattleArt nativeArt) { ApplyPixelLabSkin(nativeArt); return; }
        if(sharedSkinApplied || BattlePresentationSkin.Shared("Ability")!=null)
        {
            if(!sharedSkinApplied)
            {
                sharedSkinApplied=true;
                GameplayThemeSkin.Button(abilityButton);
                var sharedFrame=transform.Find(AbilityEnergyBarName+"/EnergyFrame")?.GetComponent<Image>();
                if(sharedFrame!=null)sharedFrame.sprite=BattlePresentationSkin.Shared("Energy");
                if(energyFill!=null)energyFill.sprite=BattlePresentationSkin.Shared("EnergyFill");
                RefreshVisuals();
            }
            if(abilityIcon!=null)GameplayPixelGrid.FitImage(abilityIcon,new Vector2(148,44));
            if(BattlePresentationSkin.Reference("SharedAbility")!=null)
            {
                var r=(RectTransform)transform;r.sizeDelta=new Vector2(176,66);
                r.anchoredPosition=new Vector2(0,BattlePresentationSkin.UsesReferenceKit?0:-17);
                var energy=transform.Find(AbilityEnergyBarName) as RectTransform;
                if(energy!=null)
                {
                    energy.sizeDelta=new Vector2(147,24);energy.anchoredPosition=new Vector2(0,44);
                    var shell=energy.Find("EnergyFrame") as RectTransform;
                    if(shell!=null)shell.sizeDelta=new Vector2(147,24);
                    GameplayPixelGrid.Snap(energy);
                }
                GameplayPixelGrid.Snap(r);
            }
            return;
        }
        // The shared compact viewport keeps native controls just inside the
        // display; normal-size zone HUD positions remain unchanged.
        var legacyRect = (RectTransform)transform;
        if (legacyRect.parent is RectTransform legacyHud)
            legacyRect.anchoredPosition = new Vector2(0, legacyHud.rect.height <= 80 ? -8 : -17);
        var theme=GameplayThemeSkin.Current;
        if(theme==null || appliedTheme==theme) return;
        appliedTheme=theme;
        GameplayThemeSkin.Button(abilityButton);
        // Awake builds the native fill before RunSession selects its zone.
        // Replace only the shell after that selection; keep the charge/mask.
        var frame=transform.Find(AbilityEnergyBarName+"/EnergyFrame")?.GetComponent<Image>();
        if(frame!=null && theme.energyFrame!=null) frame.sprite=theme.energyFrame;
        RefreshVisuals();
    }

    private void ApplyUnifiedSkin()
    {
        var r=(RectTransform)transform;
        BattlePresentationSkin.PrepareSharedControl(r);
        r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=new Vector2(176,66);
        r.anchoredPosition=new Vector2(0,BattlePresentationSkin.BottomControlY((RectTransform)r.parent));GameplayPixelGrid.Snap(r);
        if(!sharedSkinApplied)
        {
            sharedSkinApplied=true;BattlePresentationSkin.Button(abilityButton,"Ability");RefreshVisuals();
        }
        var definition=playerAbilityController!=null?playerAbilityController.ActiveAbility:null;
        bool stone=definition!=null && definition.StoneEngraving!=null && BattlePresentationSkin.Shared("Ability")!=null;
        if(stone)
        {
            if(!stoneView)stoneView=gameObject.AddComponent<StoneAbilityButtonView>();
            stoneView.Present(abilityButton,playerAbilityController,definition);
            if(abilityIcon)abilityIcon.enabled=false;
        }
        else if(stoneView)stoneView.Hide();
        if(!stone && abilityIcon){abilityIcon.enabled=true;BattlePresentationSkin.PrepareSharedControl(abilityIcon.rectTransform);GameplayPixelGrid.FitImage(abilityIcon,new Vector2(148,44));}
        var bar=transform.Find(AbilityEnergyBarName) as RectTransform;
        if(!bar)return;
        bar.sizeDelta=new Vector2(147,24);bar.anchoredPosition=new Vector2(0,46);GameplayPixelGrid.Snap(bar);
        var frame=bar.Find("EnergyFrame")?.GetComponent<Image>();
        if(frame){frame.sprite=BattlePresentationSkin.Shared("Energy");frame.rectTransform.sizeDelta=new Vector2(147,24);GameplayPixelGrid.Snap(frame.rectTransform);}
        // The silver rim has a 117x8 native transparent window, centered in
        // its 147x24 canvas. The existing controller still owns charge/spending.
        energyBarMaximumWidth=117;
        var track=bar.Find("EmptyEnergyTrack") as RectTransform;
        if(track){track.sizeDelta=new Vector2(117,8);track.anchoredPosition=new Vector2(15,0);}
        if(energyBarFillMask){energyBarFillMask.anchoredPosition=new Vector2(15,0);energyBarFillMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,8);}
        if(track && track.TryGetComponent<Image>(out var trackImage))trackImage.pixelsPerUnitMultiplier=trackImage.canvas.referencePixelsPerUnit/trackImage.sprite.pixelsPerUnit;
        if(energyFill){energyFill.rectTransform.sizeDelta=new Vector2(117,8);energyFill.pixelsPerUnitMultiplier=energyFill.canvas.referencePixelsPerUnit/energyFill.sprite.pixelsPerUnit;}
        ApplyEnergyVisual(displayedCharge);
    }

    private void ApplyPixelLabSkin(DungeonPixelLabBattleArt art)
    {
        var r=(RectTransform)transform; float u=DungeonPixelLabBattleArt.Unit(GetComponentInParent<Canvas>());
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(118,44)*u;r.anchoredPosition=Vector2.zero;
        if(!pixelLabSkin)
        {
            pixelLabSkin=true;sharedSkinApplied=true;
            abilityButton.image.sprite=null;abilityButton.image.color=Color.clear;
            art.Panel(r,"Resonance","Resonance_Inset",7,10000);
            var energy=transform.Find(AbilityEnergyBarName) as RectTransform;
            foreach(Transform child in energy)child.gameObject.SetActive(false);
            art.Panel(energy,"Progress","Progress_Inset",4,10000);
            energyBarFillMask=DungeonPixelLabBattleArt.Rect("PixelLabEnergyMask",energy,4*u,4*u,90*u,6*u);
            energyBarFillMask.gameObject.AddComponent<RectMask2D>();
            energyFill=art.Image("Progress_Fill",energyBarFillMask,0,0,u);energyFill.type=UnityEngine.UI.Image.Type.Tiled;energyFill.pixelsPerUnitMultiplier=1/u;
            energyFill.rectTransform.sizeDelta=new Vector2(90,6)*u;
            RefreshVisuals();
        }
        art.Panel(r,"Resonance","Resonance_Inset",7,10000);
        var bar=(RectTransform)transform.Find(AbilityEnergyBarName);bar.sizeDelta=new Vector2(98,14)*u;bar.anchoredPosition=new Vector2(0,33)*u;
        art.Panel(bar,"Progress","Progress_Inset",4,10000);
        energyBarMaximumWidth=90*u;
        energyBarFillMask.anchoredPosition=new Vector2(4,-4)*u;
        energyBarFillMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,6*u);
        energyFill.pixelsPerUnitMultiplier=1/u;energyFill.rectTransform.sizeDelta=new Vector2(90,6)*u;
        ApplyEnergyVisual(displayedCharge);
        if(abilityIcon) GameplayPixelGrid.FitImage(abilityIcon,new Vector2(104,30)*u);
        GameplayPixelGrid.Snap(r);GameplayPixelGrid.Snap(bar);
    }

    private void Awake()
    {
        if (abilityButton == null)
        {
            abilityButton =
                GetComponent<Button>();
        }

        if (energyBarFillMask != null)
        {
            energyBarMaximumWidth =
                energyBarFillMask.rect.width;
        }

        ApplyBottomHudLayout();
        // Character icons can have larger native canvases. Refit on viewport
        // changes as well as charge changes, preserving whole source texels.
        if (abilityIcon != null && !abilityIcon.TryGetComponent<NativePixelUiSurface>(out _))
            abilityIcon.gameObject.AddComponent<NativePixelUiSurface>();
        energyBarMaximumWidth = 64f;
        BuildFinalizedEnergyBar();
    }

    private void OnEnable()
    {
        if (abilityButton != null)
        {
            abilityButton.onClick.RemoveListener(
                HandleButtonClicked
            );

            abilityButton.onClick.AddListener(
                HandleButtonClicked
            );
        }

        if (playerAbilityController != null)
        {
            playerAbilityController.StateChanged -=
                HandleAbilityStateChanged;

            playerAbilityController.StateChanged +=
                HandleAbilityStateChanged;
        }

        hasInitializedCharge = false;
        chargeVelocity = 0f;

        RefreshVisuals();
    }

    private void OnDisable()
    {
        if (abilityButton != null)
        {
            abilityButton.onClick.RemoveListener(
                HandleButtonClicked
            );
        }

        if (playerAbilityController != null)
        {
            playerAbilityController.StateChanged -=
                HandleAbilityStateChanged;
        }
    }

    private void OnValidate()
    {
        ApplyBottomHudLayout();
    }

    private void Update()
    {
        RefreshAvailability();

        if (!hasInitializedCharge)
        {
            return;
        }

        displayedCharge =
            Mathf.SmoothDamp(
                displayedCharge,
                targetCharge,
                ref chargeVelocity,
                Mathf.Max(
                    0.01f,
                    energyFillSmoothTime
                ),
                Mathf.Infinity,
                Time.unscaledDeltaTime
            );

        if (Mathf.Abs(
                displayedCharge -
                targetCharge
            ) < 0.001f)
        {
            displayedCharge =
                targetCharge;

            chargeVelocity = 0f;
        }

        ApplyEnergyVisual(
            displayedCharge
        );
    }

    private void HandleButtonClicked()
    {
        if (playerAbilityController == null)
        {
            return;
        }

        playerAbilityController.RequestActivation();

        RefreshVisuals();
    }

    private void HandleAbilityStateChanged()
    {
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        bool showCount = playerAbilityController != null && playerAbilityController.ChargeCapacity > 1;
        if (showCount && chargeCount == null)
        {
            chargeCount = GameUi.Label("StoredCharges", transform, "", new Vector2(42, 21), Vector2.zero, 17);
            var rect = chargeCount.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-9, 6);
            chargeCount.raycastTarget = false;
        }
        if (chargeCount != null)
        {
            chargeCount.gameObject.SetActive(showCount);
            if (showCount) chargeCount.text = $"{playerAbilityController.StoredCharges}/{playerAbilityController.ChargeCapacity}";
        }
        CharacterAbilityDefinition ability =
            playerAbilityController != null
                ? playerAbilityController.ActiveAbility
                : null;

        float normalizedCharge =
            playerAbilityController != null
                ? playerAbilityController
                    .ChargeNormalized
                : 0f;

        normalizedCharge =
            Mathf.Clamp01(
                normalizedCharge
            );

        if (!hasInitializedCharge)
        {
            displayedCharge =
                normalizedCharge;

            targetCharge =
                normalizedCharge;

            hasInitializedCharge = true;

            ApplyEnergyVisual(
                displayedCharge
            );
        }
        else
        {
            targetCharge =
                normalizedCharge;
        }

        if (abilityIcon != null &&
            ability != null &&
            ability.Icon != null)
        {
            abilityIcon.sprite = BattlePresentationSkin.Shared("Ability")!=null || IronveinBattleAssembly.Current ? SharedIcon(ability.Icon) :
                GameplayThemeSkin.Current?.AbilityIcon(ability.Icon) ?? ability.Icon;
            if(sharedSkinApplied && abilityIcon.TryGetComponent<NativePixelUiSurface>(out var native))native.enabled=false;
            GameplayPixelGrid.FitImage(abilityIcon, abilityIcon.rectTransform.rect.size);
        }

        RefreshAvailability();
    }

    private void RefreshAvailability()
    {
        bool canActivate =
            playerAbilityController != null &&
            playerAbilityController.CanActivate;

        if (abilityButton != null)
        {
            abilityButton.interactable = canActivate || playerAbilityController?.IsChoosingCell == true;
        }

        if (abilityIcon != null)
        {
            abilityIcon.color =
                canActivate
                    ? readyIconColor
                    : unavailableIconColor;
        }
    }

    private void ApplyEnergyVisual(
        float normalizedCharge)
    {
        normalizedCharge =
            Mathf.Clamp01(
                normalizedCharge
            );

        if (energyFill != null)
        {
            energyFill.fillAmount =
                Mathf.Round(normalizedCharge * energyBarMaximumWidth) / Mathf.Max(1, energyBarMaximumWidth);
        }

        if (energyBarFillMask == null)
        {
            return;
        }

        if (energyBarMaximumWidth <= 0f)
        {
            energyBarMaximumWidth =
                energyBarFillMask.rect.width;
        }

        energyBarFillMask
            .SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                Mathf.Round(energyBarMaximumWidth * normalizedCharge)
            );
        LayoutChargeDividers();
    }

    private void LayoutChargeDividers()
    {
        int capacity = playerAbilityController != null ? playerAbilityController.ChargeCapacity : 1;
        if (capacity == 1 && dividerLayout.capacity <= 1) return;
        Vector2 origin = energyBarFillMask.anchoredPosition;
        Vector2 size = new Vector2(energyBarMaximumWidth, energyBarFillMask.rect.height);
        var layout = (energyBarFillMask, origin, size, capacity);
        if (dividerLayout.Equals(layout)) return;
        dividerLayout = layout;

        for (int i = 0; i < chargeDividers.Length; i++)
        {
            var line = chargeDividers[i];
            if (i + 1 >= capacity)
            {
                if (line) line.gameObject.SetActive(false);
                continue;
            }
            if (!line)
            {
                line = GameUi.Rect("ChargeDivider" + (i+1), energyBarFillMask.parent, Vector2.zero, Vector2.zero);
                chargeDividers[i] = line;
                var ink = line.gameObject.AddComponent<Image>();
                ink.color = new Color32(194,193,208,255);
                ink.raycastTarget = false;
            }
            // Above the moving fill mask, so the line is visible even on an empty bar.
            line.SetSiblingIndex(energyBarFillMask.GetSiblingIndex() + i + 1);
            line.gameObject.SetActive(true);
            line.anchorMin = energyBarFillMask.anchorMin;
            line.anchorMax = energyBarFillMask.anchorMax;
            line.pivot = energyBarFillMask.pivot;
            line.sizeDelta = new Vector2(1, size.y);
            line.anchoredPosition = origin + Vector2.right * Mathf.Round((size.x*(i+1)/capacity) - .5f);
        }
    }

    private void ApplyBottomHudLayout()
    {
        ApplyAbilityButtonSize();
        RepositionAbilityEnergyBar();
    }

    private void BuildFinalizedEnergyBar()
    {
        var frame = BattlePresentationSkin.Shared("Energy") ?? GameplayThemeSkin.Current?.energyFrame ?? FinalizedUiSkin.Load("EnergyFrame");
        var track = BattlePresentationSkin.Shared("EnergyTrack") ?? FinalizedUiSkin.Load("EnergyTrack");
        var fill = BattlePresentationSkin.Shared("EnergyFill") ?? FinalizedUiSkin.Load("EnergyFill");
        if (frame == null || track == null || fill == null) return;
        if (transform.Find(AbilityEnergyBarName) is not RectTransform root) return;
        foreach (Transform child in root) child.gameObject.SetActive(false);
        if (root.TryGetComponent<Image>(out var oldImage)) oldImage.enabled = false;
        root.localRotation = Quaternion.identity; root.sizeDelta = new Vector2(144,32);
        root.anchoredPosition = new Vector2(0,50);
        energyBarMaximumWidth = 107;
        var empty = EnergyImage("EmptyEnergyTrack", root, track, new Vector2(107,8), new Vector2(-.5f,-1));
        empty.rectTransform.anchorMin = empty.rectTransform.anchorMax = new Vector2(0,.5f);
        empty.rectTransform.pivot = new Vector2(0,.5f); empty.rectTransform.anchoredPosition = new Vector2(18,-1);
        energyBarFillMask = GameUi.Rect("EnergyFillMask", root, new Vector2(107,8), Vector2.zero);
        energyBarFillMask.anchorMin = energyBarFillMask.anchorMax = new Vector2(0,.5f);
        energyBarFillMask.pivot = new Vector2(0,.5f); energyBarFillMask.anchoredPosition = new Vector2(18,-1);
        energyBarFillMask.gameObject.AddComponent<RectMask2D>();
        energyFill = EnergyImage("EnergyFill", energyBarFillMask, fill, new Vector2(107,8), Vector2.zero);
        energyFill.rectTransform.anchorMin = energyFill.rectTransform.anchorMax = new Vector2(0,.5f);
        energyFill.rectTransform.pivot = new Vector2(0,.5f);
        EnergyImage("EnergyFrame", root, frame, new Vector2(144,32), Vector2.zero).type = Image.Type.Simple;
    }

    // Existing wide ability images include their old button border. Keep their
    // interior pixels and character symbol, with the shared shell behind them.
    private Sprite SharedIcon(Sprite source)
    {
        if(source.rect.width!=176 || source.rect.height!=64)return source;
        if(croppedSource==source && croppedIcon!=null)return croppedIcon;
        if(croppedIcon!=null)Destroy(croppedIcon);
        croppedSource=source;
        var rect=source.rect;rect.x+=14;rect.y+=10;rect.width-=28;rect.height-=20;
        croppedIcon=Sprite.Create(source.texture,rect,Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
        croppedIcon.name=source.name+"_Interior";
        return croppedIcon;
    }
    private void OnDestroy(){if(croppedIcon!=null)Destroy(croppedIcon);}

    private static Image EnergyImage(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position)
    {
        var rect = GameUi.Rect(name,parent,size,position);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite; image.type = Image.Type.Tiled; image.color = Color.white; image.raycastTarget = false;
        return image;
    }

    private void ApplyAbilityButtonSize()
    {
        RectTransform buttonRect =
            transform as RectTransform;

        if (buttonRect == null)
        {
            return;
        }

        buttonRect.localScale = Vector3.one;
        buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(0.5f, 0.5f);
        // Center the combined button and bar bounds (-32..66) in the enclosure.
        buttonRect.anchoredPosition = new Vector2(0f, -17f);
        buttonRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            AbilityButtonWidth
        );

        buttonRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            AbilityButtonHeight
        );
    }

    private void RepositionAbilityEnergyBar()
    {
        Transform energyBarTransform =
            transform.Find(
                AbilityEnergyBarName
            );

        if (energyBarTransform is not RectTransform energyBarRect)
        {
            return;
        }

        if (energyBarRect.Find("EnergyFrame") != null)
        {
            energyBarRect.localRotation = Quaternion.identity;
            energyBarRect.localScale = Vector3.one;
            energyBarRect.sizeDelta = new Vector2(144,32);
            energyBarRect.anchoredPosition = new Vector2(0,50);
            return;
        }

        energyBarRect.localScale = Vector3.one;
        energyBarRect.sizeDelta = new Vector2(64f, 64f);
        foreach (RectTransform child in energyBarRect)
        {
            child.localScale = Vector3.one;
            if (child.anchorMin == child.anchorMax) child.sizeDelta = new Vector2(64f, 64f);
        }
        energyBarRect.anchorMin = energyBarRect.anchorMax = energyBarRect.pivot = new Vector2(.5f,.5f);
        energyBarRect.anchoredPosition = new Vector2(0f,64f);
        energyBarRect.localRotation = Quaternion.Euler(0,0,-90);
    }

}
