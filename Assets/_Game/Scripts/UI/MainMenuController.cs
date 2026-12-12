using System.Linq;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuController : MonoBehaviour
{
    private const string GameSceneName = "Game";
    private const string CharacterSelectPrefabPath =
        "UI/CharacterSelectScreen";

    [Header("Screens")]
    [SerializeField]
    private GameObject homeScreen;

    [SerializeField]
    private GameObject gemMasteryScreen;

    [Header("Navigation")]
    [SerializeField]
    private Button playButton;

    [SerializeField]
    private Button gemMasteryButton;

    private CharacterSelectMenuController
        characterSelectScreen;

    private bool isLoadingGame;
    private ShopMenuController shopScreen;
    private TMP_Text accountLabel;
    private Button endSavedRun;
    private MainMenuArtwork menuArtwork;
    private AccountProgression loadedAccount;
    private RectTransform saveNotice;
    private RectTransform openPage;

    private void Start()
    {
        if (loadedAccount != null && RunLaunchOptions.ChangeBuild) { RunLaunchOptions.ChangeBuild = false; ShowCharacterSelect(); }
    }

    private void Awake()
    {
        if (!HasRequiredReferences())
        {
            return;
        }

        OpenAccount();
    }

    private void OpenAccount()
    {
        try { loadedAccount = AccountProgression.Current; }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning("Local account unavailable: " + e.Message);
            if (saveNotice != null) return;
            homeScreen.SetActive(false);
            gemMasteryScreen.SetActive(false);
            saveNotice = GameUi.Panel("SaveUnavailable", homeScreen.transform.parent, new Vector2(440, 300));
            saveNotice.gameObject.AddComponent<GlobalMenuPixelRoot>().Initialize(saveNotice.sizeDelta, true);
            GameUi.Label("Message", saveNotice, "Your save could not be opened.\nYour progress files have been kept.\nUnlock your phone and try again.", new Vector2(390, 150), new Vector2(0, 32), 20);
            GameUi.Button("Retry", saveNotice, "Try again", new Vector2(230, 52), new Vector2(0, -85), OpenAccount);
            return;
        }
        if (saveNotice != null) Destroy(saveNotice.gameObject);
        MenuButtonFeedback.Attach(playButton);
        MenuButtonFeedback.Attach(gemMasteryButton);
        playButton.onClick.AddListener(
            PlayGame
        );

        gemMasteryButton.onClick.AddListener(
            ShowGemMastery
        );

        ConfigureHome();
        ShowHome();
    }

    private void OnDestroy()
    {
        if (loadedAccount != null) loadedAccount.Changed -= RefreshAccount;
        CharacterSelectionSettings.Changed -= RefreshAccount;
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(
                PlayGame
            );
        }

        if (gemMasteryButton != null)
        {
            gemMasteryButton.onClick.RemoveListener(
                ShowGemMastery
            );
        }
    }

    public void ShowHome()
    {
        if (homeScreen == null ||
            gemMasteryScreen == null)
        {
            return;
        }

        homeScreen.SetActive(true);
        openPage = null;
        gemMasteryScreen.SetActive(false);
        if (shopScreen != null) shopScreen.gameObject.SetActive(false);
        RefreshAccount();

        if (characterSelectScreen != null)
        {
            characterSelectScreen.gameObject.SetActive(
                false
            );
        }
    }

    public void ShowGemMastery()
    {
        ShowCharacterSelect();
        if (characterSelectScreen != null) characterSelectScreen.OpenMasteryFromHome();
    }

    private void EnterPage(RectTransform page, bool slideFromHome = false)
    {
        if (openPage == page) return;
        bool slide = slideFromHome && !openPage && homeScreen.activeSelf;
        if (openPage) openPage.gameObject.SetActive(false);
        openPage = page;
        page.gameObject.SetActive(true);
        page.SetAsLastSibling();
        if (slide) MenuScreenSlide.Play(page, true, () => homeScreen.SetActive(false));
        else homeScreen.SetActive(false);
    }

    public void ShowCharacterSelect()
    {
        if (!EnsureCharacterSelectScreen())
        {
            return;
        }

        gemMasteryScreen.SetActive(false);
        EnterPage((RectTransform)characterSelectScreen.transform);
    }

    public void PlayGame()
    {
        if (isLoadingGame)
        {
            return;
        }

        if (!PlayerDefinitionRegistry.IsAvailable(
                CharacterSelectionSettings.SelectedPlayerId
            ))
        {
            Debug.LogWarning(
                "The selected character does not have a PlayerDefinition yet.",
                this
            );

            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(
                GameSceneName
            ))
        {
            Debug.LogError(
                $"Main menu could not load scene '{GameSceneName}'. " +
                "Make sure it is enabled in Build Settings.",
                this
            );

            return;
        }

        RunLaunchOptions.ClearDevelopmentLaunch();

        LoadGame();
    }

    private void LoadGame()
    {
        if (isLoadingGame) return;
        isLoadingGame = true;

        var saved = loadedAccount.ActiveRun;
        // A durable inter-zone arrival already has its own smoke and recovery UI.
        if((saved?.checkpoint?.travel?.stage ?? 0)!=0)
            SceneManager.LoadScene(GameSceneName,LoadSceneMode.Single);
        else DungeonEntryTransition.Open(saved==null || saved.AwaitingFirstBoard, loadedAccount.NeedsDungeonLesson);
    }

    private void ConfigureHome()
    {
        // The serialized HomeContent uses a VerticalLayoutGroup. Reparent the
        // existing controls into the same explicit layout as the new navigation.
        var title = homeScreen.transform.Find("HomeContent/Title") as RectTransform;
        if (title != null)
        {
            title.SetParent(homeScreen.transform, false);
            title.anchorMin=title.anchorMax=title.pivot=new Vector2(.5f,.5f);
            title.anchoredPosition=new Vector2(0,240);title.sizeDelta=new Vector2(420,100);
            title.GetComponent<TMP_Text>().fontSize=36;
        }
        var playRect=(RectTransform)playButton.transform;
        playRect.SetParent(homeScreen.transform,false);
        playRect.anchorMin=playRect.anchorMax=new Vector2(0.5f,0.5f);playRect.anchoredPosition=new Vector2(0,40);playRect.sizeDelta=new Vector2(300,56);
        var masteryRect=(RectTransform)gemMasteryButton.transform;
        masteryRect.SetParent(homeScreen.transform,false);
        masteryRect.anchorMin=masteryRect.anchorMax=new Vector2(0.5f,0.5f);masteryRect.anchoredPosition=new Vector2(0,-170);masteryRect.sizeDelta=new Vector2(300,56);
        GameUi.Button("CharactersButton",homeScreen.transform,"Characters",new Vector2(300,56),new Vector2(0,-30),ShowCharacterSelect);
        GameUi.Button("ShopButton",homeScreen.transform,"Shop",new Vector2(300,56),new Vector2(0,-100),ShowShop);
        var artwork = homeScreen.AddComponent<MainMenuArtwork>();
        var options = GameUi.Button("MenuSettings",homeScreen.transform,"Options",new Vector2(300,56),new Vector2(0,-240),artwork.OpenSettings);
        endSavedRun=GameUi.Button("EndSavedRun",homeScreen.transform,"End saved run",new Vector2(300,44),new Vector2(0,-302),ConfirmEndSavedRun);
        accountLabel=GameUi.Label("AccountSummary",homeScreen.transform,"",new Vector2(420,76),new Vector2(0,130),21);
        if (GlobalMenuSkin.Load("Hall") != null)
        {
            menuArtwork=artwork;
            menuArtwork.Initialize(homeScreen,playButton,gemMasteryButton,accountLabel,endSavedRun,options);
        }
        else
        {
            DungeonPresentationArt.InstallMenu(homeScreen,title);
            FinalizedUiSkin.Button(playButton);
            FinalizedUiSkin.Button(gemMasteryButton);
        }
        loadedAccount.Changed += RefreshAccount;
        CharacterSelectionSettings.Changed += RefreshAccount;
    }
    private void RefreshAccount()
    {
        if(accountLabel==null)return;
        var run=AccountProgression.Current.ActiveRun;
        string id=run?.playerId ?? CharacterSelectionSettings.SelectedPlayerId;
        PlayerDefinitionRegistry.TryGetDefinition(id,out var definition);
        accountLabel.text=$"{(run!=null?"Saved: ":"")}{(definition != null ? definition.DisplayName : id)} - Level {run?.level ?? AccountProgression.Current.Level(id)}\nGold Coins: {AccountProgression.Current.Gold}";
        var resonance = run?.checkpoint?.resonance;
        string savedProgress = resonance != null && resonance.version > 0
            ? $"RESONANCE {resonance.charge}%" : "SAVED RUN";
        if (run != null) accountLabel.text += "  /  " + savedProgress;
        playButton.GetComponentInChildren<TMP_Text>().text=run==null?"Play":"Continue";
        if(endSavedRun!=null) endSavedRun.gameObject.SetActive(run!=null);
        if(menuArtwork!=null)
        {
            accountLabel.text=$"{(definition!=null?definition.DisplayName:id)}  ·  LV {run?.level??AccountProgression.Current.Level(id)}  ·  GOLD {AccountProgression.Current.Gold}";
            if(run!=null)accountLabel.text += "\n" + savedProgress;
            var label=playButton.GetComponentInChildren<TMP_Text>();
            label.text=run==null?"PLAY":"CONTINUE";
            menuArtwork.Refresh(definition,run!=null);
        }
    }
    private void ConfirmEndSavedRun()
    {
        var run = loadedAccount.ActiveRun;
        if (run == null || !InlineRunConfirmation.Accept(endSavedRun, "TAP TO END RUN", run.id)) return;
        if (loadedAccount.FinalizeRun(run.id, "End Run")) ShowHome();
        else endSavedRun.GetComponentInChildren<TMP_Text>().text = "SAVE FAILED · RETRY";
    }
    public void ShowShop()
    {
        if(shopScreen==null)
        {
            var rect=GameUi.Rect("ShopScreen",homeScreen.transform.parent,Vector2.zero,Vector2.zero);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            shopScreen=rect.gameObject.AddComponent<ShopMenuController>();shopScreen.Initialize(ShowHome);
        }
        gemMasteryScreen.SetActive(false);
        EnterPage((RectTransform)shopScreen.transform, slideFromHome: true);
    }

    private bool EnsureCharacterSelectScreen()
    {
        if (characterSelectScreen != null)
        {
            characterSelectScreen.Initialize(
                PlayGame,
                ShowHome
            );

            return true;
        }

        GameObject prefab =
            Resources.Load<GameObject>(
                CharacterSelectPrefabPath
            );

        if (prefab == null)
        {
            Debug.LogError(
                $"Could not load character select prefab at Resources/{CharacterSelectPrefabPath}.",
                this
            );

            return false;
        }

        // The wall covers the display. CharacterSafeArea fits the interactive content.
        Transform screenParent = homeScreen.GetComponentInParent<Canvas>().rootCanvas.transform;

        GameObject instance =
            Instantiate(
                prefab,
                screenParent,
                false
            );

        instance.name =
            "CharacterSelectScreen";

        characterSelectScreen =
            instance.GetComponent<CharacterSelectMenuController>();

        if (characterSelectScreen == null)
        {
            Debug.LogError(
                "Character select prefab is missing CharacterSelectMenuController.",
                this
            );

            Destroy(instance);
            return false;
        }

        characterSelectScreen.Initialize(
            PlayGame,
            ShowHome
        );

        return true;
    }

    private bool HasRequiredReferences()
    {
        bool hasAllReferences =
            homeScreen != null &&
            gemMasteryScreen != null &&
            playButton != null &&
            gemMasteryButton != null;

        if (hasAllReferences)
        {
            return true;
        }

        Debug.LogError(
            "MainMenuController requires Home/Gem Mastery screen " +
            "references plus Play and Gem Mastery buttons.",
            this
        );

        return false;
    }
}
