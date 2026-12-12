using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class CharacterSelectMenuController
{
    private enum MenuPage { Characters, Cards, Gems }
    private MenuPage currentPage;
    private RunUpgradeDefinition[] catalog;
    private RectTransform libraryScenery, viewport, entries, emptyJournal;
    private ScrollRect journalScroll;
    private Scrollbar scrollBar;
    private Button sort;
    private static Sprite JournalIcon => Resources.Load<Sprite>("UI/UpgradePick/Portraits/CardArt_chord-book");
    private const string JournalIntro = "Upgrades you’ve seen on your runs. Their bonuses last until the run ends.";
    private TMP_Text discovery, sortLabel, journalNote;
    private RunUpgradeDefinition inspectedCard;
    private Image inspectedRow;
    private bool alphabetical, masteryBackToRoster;

    private void BuildLibrary()
    {
        catalog = Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog").Upgrades
            .Where(card => card != null).ToArray();
        libraryScenery = Box("LibraryArch", page, 0, 0, 360, 118);
        for (int side = 0; side < 2; side++)
        {
            var bay = Box("TorchBay", libraryScenery, side * 180, 0, 180, 116);
            bay.gameObject.AddComponent<RectMask2D>();
            var wall = Picture("ChamberMasonry", bay, Art("Chamber"), side * 180, -38, 240, 192);
            if (side == 1) wall.rectTransform.localScale = new Vector3(-1, 1, 1);
        }
        Picture("Lintel", libraryScenery, ShopArt("Footer"), 0, 114, 360, 5).type = Image.Type.Tiled;
        cardPage = Box("CardLibrary", page, 0, 79, 360, 506);
        var counter = Picture("DiscoveryCounter", cardPage, SettingsMenuArt.Slate, 12, 0, 164, 36);
        discovery = Text("Discovered", counter.transform, "", 8, 6, 148, 24, 20);
        sort = Control("SortCards", cardPage, SettingsMenuArt.Slate, 184, 0, 164, 36, () =>
        {
            alphabetical = !alphabetical;
            RefreshJournal();
        }, MenuCue.Page);
        sortLabel = Text("Sort", sort.transform, "", 7, 6, 150, 24, 21);
        var paper = Picture("JournalIntroduction", cardPage, SettingsMenuArt.Slate, 9, 50, 342, 63);
        Heading(paper.transform, "RUN UPGRADE CARDS", 74, -8, 194);
        journalNote = Text("HowCardsWork", paper.transform, JournalIntro,
            19, 23, 304, 34, 20, TextAlignmentOptions.Midline, true);
        journalNote.color = Cream;

        viewport = Box("JournalViewport", cardPage, 9, 119, 330, 383);
        var touch = viewport.gameObject.AddComponent<Image>();
        touch.color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        entries = Box("DiscoveredCards", viewport, 0, 0, 330, 0);
        journalScroll = viewport.gameObject.AddComponent<ScrollRect>();
        journalScroll.viewport = viewport;
        journalScroll.content = entries;
        journalScroll.horizontal = false;
        journalScroll.movementType = ScrollRect.MovementType.Clamped;
        journalScroll.scrollSensitivity = 35;
        var track = Picture("JournalRail", cardPage, ShopArt("Rail"), 342, 120, 10, 381);
        track.raycastTarget = true;
        var thumb = Picture("Thumb", track.transform, ShopArt("Thumb"), 0, 0, 10, 25);
        thumb.raycastTarget = true;
        thumb.rectTransform.offsetMin = thumb.rectTransform.offsetMax = Vector2.zero;
        scrollBar = track.gameObject.AddComponent<Scrollbar>();
        scrollBar.handleRect = thumb.rectTransform;
        scrollBar.targetGraphic = thumb;
        scrollBar.direction = Scrollbar.Direction.BottomToTop;
        journalScroll.verticalScrollbar = scrollBar;

        // An empty journal can teach the first offer without revealing a card.
        emptyJournal = Picture("EmptyJournal", viewport, SettingsMenuArt.Slate, 20, 38, 302, 178).rectTransform;
        Picture("CardEmblem", emptyJournal, JournalIcon, 105, 3, 92, 82, true);
        var diamond = Resources.Load<Sprite>("UI/Transition/DiamondClaimed");
        Picture("LeftNotch", emptyJournal, diamond, 84, 35, 18, 18, true);
        Picture("RightNotch", emptyJournal, diamond, 200, 35, 18, 18, true);
        int first = CrystalResonanceTuning.Current.milestones[0];
        Text("FirstDiscovery", emptyJournal, $"Reach {first} Resonance", 17, 77, 268, 28, 25).color = new Color32(255,215,116,255);
        Text("FirstChoice", emptyJournal, "See three cards. Choose one. All three go in your journal.",
            22, 106, 258, 56, 22, TextAlignmentOptions.Midline, true);
    }

    private void Heading(Transform parent, string caption, float x, float y, float width)
    {
        var plaque = Picture("Heading", parent, SettingsMenuArt.Slate, x, y, width, 29);
        Text("Caption", plaque.transform, caption, 9, 4, width - 18, 21, 21);
    }

    private void GoBack()
    {
        if (currentPage == MenuPage.Gems && masteryBackToRoster) ShowPage(MenuPage.Characters);
        else backRequested?.Invoke();
    }

    public void OpenMasteryFromHome()
    {
        masteryBackToRoster = false;
        ShowPage(MenuPage.Gems);
    }

    internal RectTransform[] ShowJournalLesson()
    {
        masteryBackToRoster = false;
        ShowPage(MenuPage.Cards);
        return new[] { discovery.transform.parent as RectTransform, journalNote.transform.parent as RectTransform,
            emptyJournal.gameObject.activeSelf ? emptyJournal : entries.GetChild(0) as RectTransform };
    }

    internal RectTransform[] ShowMasteryLesson(bool levels)
    {
        if (currentPage != MenuPage.Gems) OpenMasteryFromHome();
        return levels
            ? new[] { (RectTransform)rewardRows[2].transform, (RectTransform)rewardRows[3].transform }
            : new[] { shapePanel, (RectTransform)rewardRows[1].transform };
    }

    private void ShowPage(MenuPage target)
    {
        currentPage = target;
        bool rosterOpen = target == MenuPage.Characters;
        chamber.gameObject.SetActive(rosterOpen);
        figures.gameObject.SetActive(rosterOpen);
        details.gameObject.SetActive(rosterOpen);
        collection.gameObject.SetActive(rosterOpen);
        libraryScenery.gameObject.SetActive(!rosterOpen);
        cardPage.gameObject.SetActive(target == MenuPage.Cards);
        masteryPage.gameObject.SetActive(target == MenuPage.Gems);
        titleLabel.text = rosterOpen ? "CHARACTERS" : target == MenuPage.Cards ? "CARDS" : "GEM MASTERY";
        const float width = 168;
        header.rectTransform.anchoredPosition = new Vector2((360 - width) * .5f,-16);
        header.rectTransform.sizeDelta = new Vector2(width,38);
        titleLabel.rectTransform.sizeDelta = new Vector2(width - 24,30);
        titleLabel.rectTransform.anchoredPosition = new Vector2(12,-4);
        HighlightTile(cardsTab.image, target == MenuPage.Cards);
        HighlightTile(charactersTab.image, rosterOpen);
        HighlightTile(gemsTab.image, target == MenuPage.Gems);
        if (target == MenuPage.Cards) RefreshJournal();
        if (target == MenuPage.Gems) RefreshMastery();
    }

    private void RefreshJournal()
    {
        inspectedRow = null;
        foreach (Transform row in entries)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        var available = catalog.Where(card => string.IsNullOrEmpty(card.RequiredPlayerId) ||
            CharacterSelectionSettings.IsSelectableCharacter(card.RequiredPlayerId) || account.HasDiscoveredCard(card.UpgradeId)).ToArray();
        var seen = available.Where(card => account.HasDiscoveredCard(card.UpgradeId));
        var sorted = alphabetical ? seen.OrderBy(card => card.DisplayTitle, StringComparer.Ordinal) :
            seen.OrderBy(card => card.Rarity);
        int count = 0;
        foreach (var card in sorted) BuildEntry(card, count++);
        entries.sizeDelta = new Vector2(330, Mathf.Max(0, count * 82 - 6));
        discovery.text = $"{count} / {available.Length} DISCOVERED";
        sort.interactable = count > 1;
        sortLabel.text = alphabetical ? "SORT: NAME" : "SORT: RARITY";
        emptyJournal.gameObject.SetActive(count == 0);
        journalScroll.StopMovement();
        journalScroll.verticalNormalizedPosition = 1;
        UpdateRail();
    }

    private void BuildEntry(RunUpgradeDefinition card, int index)
    {
        var row = Picture(card.UpgradeId, entries, SettingsMenuArt.Slate, 0, index * 82, 330, 76);
        row.pixelsPerUnitMultiplier *= 1.3f;
        row.raycastTarget = true;
        var inspect = row.gameObject.AddComponent<Button>();
        inspect.targetGraphic = row;
        inspect.navigation = new Navigation { mode = Navigation.Mode.None };
        MenuButtonFeedback.Attach(inspect, MenuCue.Page);
        inspect.onClick.AddListener(() => InspectJournalCard(card, row));
        if (inspectedCard == card)
        {
            row.color = new Color32(255,229,145,255);
            inspectedRow = row;
        }
        Color accent = UpgradeCardView.RarityColor(card.Rarity);
        var socket = Picture("Socket", row.transform, SettingsMenuArt.Slate, 9, 8, 61, 60);
        socket.color = accent;
        if (card.Artwork == null && card.MechanicGrants.Any(grant => grant.Mechanic == RunUpgradeMechanic.CascadeCatalyst))
        {
            var gem = boardGems[(int)GemType.Sapphire];
            Picture("Artwork", socket.transform, gem, 20, 7, 21, 21, true);
            Picture("CascadeLeft", socket.transform, gem, 9, 30, 20, 20, true);
            Picture("CascadeRight", socket.transform, gem, 32, 30, 20, 20, true);
        }
        else
        {
            var art = Picture("Artwork", socket.transform, CardArt(card), 10, 10, 41, 40, true);
            if (card.Artwork == null && art.sprite == RewardSprite(card.RequiredSpecial))
                FillBombSocket(art, card.RequiredSpecial);
        }
        Text("CardTitle", row.transform, card.DisplayTitle.ToUpperInvariant(), 76, 8, 157, 23, 24, TextAlignmentOptions.MidlineLeft);
        Text("Description", row.transform, card.JournalDescription, 76, 31, 241, 38, 20, TextAlignmentOptions.MidlineLeft, true);
        var badge = Picture("RarityBadge", row.transform, SettingsMenuArt.Slate, 237, 8, 82, 22);
        badge.color = accent;
        Text("Rarity", badge.transform, card.Rarity.ToString().ToUpperInvariant(), 4, 2, 74, 18, 16).color = accent;
    }

    private void InspectJournalCard(RunUpgradeDefinition card, Image row)
    {
        if (inspectedRow != null) inspectedRow.color = Color.white;
        bool close = inspectedCard == card;
        inspectedCard = close ? null : card;
        inspectedRow = close ? null : row;
        if (!close) row.color = new Color32(255,229,145,255);
        journalNote.text = close ? JournalIntro :
            $"{card.DisplayTitle} · {card.Theme}\n{(card.MaxStacks == 1 ? "One copy per run" : $"Stacks up to {card.MaxStacks} times per run")}";
    }

    private Sprite CardArt(RunUpgradeDefinition card)
    {
        if (card.Artwork != null) return card.Artwork;
        var owner = roster.FirstOrDefault(entry => entry.definition.PlayerId == card.RequiredPlayerId);
        if (owner?.definition.ActiveAbility != null) return owner.definition.ActiveAbility.ReadyStoneEngraving ?? owner.definition.ActiveAbility.Icon;
        var reward = RewardSprite(card.RequiredSpecial);
        if (reward != null) return reward;
        if (card.MechanicGrants.Count > 0)
        {
            switch (card.MechanicGrants[0].Mechanic)
            {
                case RunUpgradeMechanic.BossHunter: return GlobalMenuSkin.Load("CrownedSkull");
                case RunUpgradeMechanic.Executioner: return GlobalMenuSkin.Load("Skull");
                case RunUpgradeMechanic.Bombsmith: return BombIdleArt.DirectionalStill(GemSpecialType.RowBomb);
                case RunUpgradeMechanic.ChainReaction: return ShopArt("Bomb");
                case RunUpgradeMechanic.PreparedCasting: return Art("Energy");
                case RunUpgradeMechanic.OpeningVolley: return BombIdleArt.DirectionalStill(GemSpecialType.ColumnBomb);
            }
        }
        if (card.Modifiers.Count > 0)
        {
            switch (card.Modifiers[0].Stat)
            {
                case RunUpgradeStat.MaximumHealth: return Art("Heart");
                case RunUpgradeStat.Healing: return ShopArt("HealthPotion");
                case RunUpgradeStat.MaximumShield:
                case RunUpgradeStat.ShieldGranted: return Art("Shield");
                case RunUpgradeStat.AbilityEnergyCost:
                case RunUpgradeStat.AbilityEnergyGain: return Art("Energy");
            }
        }
        return card.Theme switch
        {
            RunUpgradeTheme.Survival => Art("Shield"),
            RunUpgradeTheme.Ability => Art("Energy"),
            _ => boardGems[(int)GemType.Ruby]
        };
    }

    private void LayoutLibrary(float extra)
    {
        viewport.sizeDelta = new Vector2(330, 383 + extra);
        emptyJournal.anchoredPosition = new Vector2(20, -Mathf.Round(38 + extra * .22f));
        ((RectTransform)scrollBar.transform).sizeDelta = new Vector2(10, 381 + extra);
        LayoutMastery(extra);
        UpdateRail();
    }

    private void UpdateRail()
    {
        scrollBar.gameObject.SetActive(entries.rect.height > viewport.rect.height);
    }
}
