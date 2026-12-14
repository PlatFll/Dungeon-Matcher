using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum ConsumableKind { HealthPotion = 0, Bomb = 1, ShieldPotion = 2, MegaPotion = 3, ColorBomb = 4 }
public enum FirstVisitStep { None, LevelUp, Collection, BuyPotion, Farewell }

[Serializable]
public sealed class CharacterProgress
{
    public string id;
    public int level = 1;
    public List<GemMasteryReward> mastery;
}

[Serializable]
public sealed class RunRewardSummary
{
    public string runId;
    public string reason;
    public int waves;
    public int progressGold;
    public int milestoneGold;
    public int bestGold;
    public int firstClearGold;
    public int supplyValue;
    public int Total => progressGold + milestoneGold + bestGold + firstClearGold;
    public int RepeatableGold => progressGold + milestoneGold;
    public string SupplyComparison => $"Used supplies: {supplyValue} gold to replace\nAfter replacement: {Total-supplyValue} gold (no extra fee)";
    public override string ToString() => $"{waves} waves: {progressGold} gold\nMilestones: {milestoneGold}\nNew best: {bestGold}   First clear: {firstClearGold}\nTotal: {Total} gold";
}

[Serializable]
public sealed class AccountRunJournal
{
    // Unity may materialize an empty inline checkpoint when it clones the journal.
    public bool AwaitingFirstBoard => supportsContinuation && (checkpoint?.board?.cells?.Count ?? 0) == 0 &&
        completedWaves == 0 && (tape?.frames?.Count ?? 0) == 0 &&
        (tape == null || (tape.boardFeelVersion >= 0 && tape.boardFeelVersion <= 1));
    public bool supportsContinuation;
    public RunCombatSnapshot checkpoint;
    public RunReplayTape tape = new RunReplayTape();
    public List<GemMasteryReward> mastery = new List<GemMasteryReward>();
    public string id;
    public string playerId;
    public int level;
    public int completedWaves;
    public int milestoneCount;
    public bool kingCleared;
    public int potionCharges;
    public int bombCharges;
    public ConsumableKind potionKind;
    public ConsumableKind bombKind = ConsumableKind.Bomb;
    public int initialPotionCharges;
    public int initialBombCharges;
    public int draftWave;
    public List<string> draft = new List<string>();
    public bool refinementUsed;
}

[Serializable]
public sealed class AccountSave
{
    public int version = 1;
    public int gold;
    public List<CharacterProgress> characters = new List<CharacterProgress>();
    public List<GemSpecialType> unlocked = new List<GemSpecialType> { GemSpecialType.ColorCrystal };
    public int potions;
    public int bombs;
    public int shieldPotions, megaPotions, colorBombs;
    public ConsumableKind potionKind;
    public ConsumableKind bombKind = ConsumableKind.Bomb;
    public bool equipPotions;
    public bool equipBombs;
    public int bestWave;
    public bool firstKingClaimed;
    public AccountRunJournal run;
    public RunRewardSummary lastReward;
    public List<string> discoveredCards;
    public List<GemMasteryReward> inheritedMastery;
    public List<string> seenLessons = new List<string>();
}

/// <summary>Atomic account transactions: write the complete next snapshot before publishing it.</summary>
public sealed class AccountProgression
{
    // One fresh start for the guided first visit. Keep this stable across later
    // app versions so an ordinary update always resumes the same account.
    internal const string SaveSlot = "defender-v2";
    private static AccountProgression current;
    private readonly string file;
    private readonly PhoneAccountStorage protectedStorage;
    private AccountSave state;
    private AccountSave beforeReplay;
    private AccountMemorySeal memorySeal;
    private AccountMemorySeal beforeReplaySeal;
    private bool replayIntegrityFailed;
    private bool loadedFromBackup;
    public event Action Changed;
    public event Action<GemSpecialType> Unlocked;
    public string LastError { get; private set; }
    public static AccountProgression Current => current ??= OpenCurrent();

    private static AccountProgression OpenCurrent()
    {
#if UNITY_EDITOR
        if (reviewProfile != null) return new AccountProgression(reviewProfile);
#endif
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        return OpenPhoneSlot(PhoneAccountStorage.ForDevice());
#else
        return OpenLocalSlot(Application.persistentDataPath);
#endif
    }

    private static AccountProgression OpenLocalSlot(string root) =>
        new AccountProgression(Path.Combine(root, SaveSlot, "account-v1.json"));

    private static AccountProgression OpenPhoneSlot(PhoneAccountStorage storage) =>
        new AccountProgression(storage.Primary, false, storage, null);

    public int Gold => state.gold;
    public int BestWave => state.bestWave;
    public bool HasClearedKing => state.firstKingClaimed;
    public RunRewardSummary LastReward => Clone(state.lastReward);
    public bool HasSeenLesson(string id) => state.seenLessons != null && state.seenLessons.Contains(id);
    public bool NeedsDungeonLesson => state.run == null && state.lastReward == null && state.bestWave == 0 &&
        !HasSeenLesson(DungeonTutorial.LessonId) && !HasSeenLesson("combat-clocks");
    public const string ShopLessonId = "merchant-counter-v1";
    private const string HealingEquipped = "healing-bomb-equipped-v1";
    public bool HasShopLesson => HasSeenLesson(DungeonTutorial.LessonId) && !HasSeenLesson(ShopLessonId);
    public bool ShowHealingNotice => HasSeenLesson(DungeonTutorial.LessonId) &&
        IsUnlocked(GemSpecialType.HealingBomb) && !HasSeenLesson(HealingEquipped);

    // Only actual first-game completion starts the funded visit. Older lesson
    // receipts and profiles used to preview menus never imply a new reward.
    private const string FirstVisitStarted = "first-defender-v1";
    private const string PotionOffered = "first-potion-offered-v1";
    private const string PotionBought = "first-potion-bought-v1";
    internal bool BoughtFirstPotion => HasSeenLesson(PotionBought);
    public FirstVisitStep FirstVisit
    {
        get
        {
            if (HasActiveRun || !HasShopLesson || !HasSeenLesson(FirstVisitStarted)) return FirstVisitStep.None;
            if (HasSeenLesson(PotionOffered))
                return BoughtFirstPotion || state.potions >= 9999 ? FirstVisitStep.Farewell : FirstVisitStep.BuyPotion;
            return Level(CharacterSelectionSettings.RattlebonesPlayerId) == 1
                ? FirstVisitStep.LevelUp : FirstVisitStep.Collection;
        }
    }

    // Presentation only. A cold start shows the saved balance without replaying the count.
    public int FirstUpgradeGift { get; private set; }

    public bool CompleteDungeonLesson()
    {
        if (HasSeenLesson(DungeonTutorial.LessonId)) return true;
        if (!NeedsDungeonLesson) return false;
        return RecordLesson(DungeonTutorial.LessonId, !HasSeenLesson(ShopLessonId));
    }

    public bool RememberLesson(string id) => RecordLesson(id, false);

    private bool RecordLesson(string id, bool startVisit)
    {
        if (HasSeenLesson(id)) return true;
        bool award = id == DungeonTutorial.LessonId && !IsUnlocked(GemSpecialType.HealingBomb);
        int gift = startVisit && Level(CharacterSelectionSettings.RattlebonesPlayerId) == 1
            ? Math.Max(0, BalanceV1.Current.UpgradeCost(1) - Gold) : 0;
        if (!Commit(next =>
        {
            next.seenLessons ??= new List<string>();
            next.seenLessons.Add(id);
            if (award) next.unlocked.Add(GemSpecialType.HealingBomb);
            if (startVisit)
            {
                next.seenLessons.Add(FirstVisitStarted);
                next.gold += gift;
            }
        })) return false;
        if (startVisit) FirstUpgradeGift = gift;
        if (award) Unlocked?.Invoke(GemSpecialType.HealingBomb);
        return true;
    }

    public bool OfferFirstPotion()
    {
        if (FirstVisit != FirstVisitStep.Collection) return false;
        int price = SupplyCatalog.Price(ConsumableKind.HealthPotion);
        return Commit(next =>
        {
            next.seenLessons.Add(PotionOffered);
            if (next.potions < 9999) next.gold = Math.Max(next.gold, price);
        });
    }

    // The journal is a defensive deep copy. UI availability checks, including
    // the merchant’s per-frame chatter gate, only need its presence.
    public bool HasActiveRun => state.run != null;
    public AccountRunJournal ActiveRun => Clone(state.run);
    public int HighestLevel
    {
        get { int highest = 1; foreach (var item in state.characters) highest = Math.Max(highest, item.level); return highest; }
    }

    // A distinct file permits disposable automated/Play Mode profiles without touching real preferences.
    public AccountProgression(string saveFile, bool migrateLegacy = false)
        : this(saveFile, migrateLegacy, null, null) { }

    private AccountProgression(string saveFile, bool migrateLegacy, PhoneAccountStorage storage, string legacy)
    {
        file = saveFile;
        protectedStorage = storage;
        bool enrolling = storage != null && !storage.Enrolled;
        string source = enrolling ? legacy : file;
        var reader = enrolling ? null : storage;
        // No import source on first enrollment of the new slot. An enrolled
        // phone must still verify its primary or backup, even after an error.
        state = enrolling && legacy == null ? new AccountSave() : Load(source, reader, enrolling);
        if (state == null)
        {
            state = Load(source + ".bak", reader, enrolling);
            loadedFromBackup = state != null && !enrolling;
        }
        if (state == null)
        {
            if (reader != null || File.Exists(source) || File.Exists(source + ".bak"))
                throw new IOException("Account save and backup could not be read; originals were preserved.");
            state = new AccountSave();

        }
        if (state.version != 1) throw new IOException("This account was saved by an unsupported game version.");
        if (migrateLegacy && state.inheritedMastery?.Count != 4)
        {
            state.unlocked ??= new List<GemSpecialType>();
            MigrateLegacySelections(state, PlayerPrefs.HasKey, key => PlayerPrefs.GetInt(key));
            state.inheritedMastery = new List<GemMasteryReward>();
            foreach (GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
            {
                var reward = (GemMasteryReward)PlayerPrefs.GetInt("DungeonMatcher.GemMastery.v1." + shape, 0);
                state.inheritedMastery.Add(GemMasteryRuntimeResolver.IsRewardImplemented(reward) ? reward : GemMasteryReward.ColorCrystal);
            }
        }
        Normalize(state);
        if (storage != null)
        {
            string json = JsonUtility.ToJson(state);
            if (enrolling) storage.Enroll(json);
            memorySeal = new AccountMemorySeal(json);
        }
        // Older saves have rewards/charges but no combat state. Settle that
        // legacy journal once; current runs survive process interruption.
        if (state.run != null && !state.run.supportsContinuation) FinalizeRun(state.run.id, "Interrupted (legacy run)");
    }

#if UNITY_EDITOR
    public static AccountProgression OpenCurrentSlotFixture(string root, Func<byte[], bool, byte[]> sign = null) =>
        sign == null ? OpenLocalSlot(root) : OpenPhoneSlot(PhoneAccountStorage.ForCurrentSlot(root, sign));

    public static AccountProgression OpenPhoneFixture(string root, string legacy, Func<byte[], bool, byte[]> sign)
    {
        var storage = new PhoneAccountStorage(root, sign);
        return new AccountProgression(storage.Primary, false, storage, legacy);
    }

    // Exercise the real first read and a later retry without touching player data.
    private static string reviewProfile;
    public static IDisposable OpenDisposableProfileOnDemand(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(nameof(path));
        var prior = reviewProfile;
        var restore = PushProfile(null);
        reviewProfile = path;
        return new RestoreProfile(() => { reviewProfile = prior; restore.Dispose(); });
    }

    public static IDisposable UseDisposableProfile(string path) => UseDisposableProfile(new AccountProgression(path));

    public static IDisposable UseDisposableProfile(AccountProgression account) => PushProfile(account);
#endif

    // A lesson can exercise the normal run journal, but has no backing file,
    // inventory or permanent rewards. Only the original profile records completion.
    private AccountProgression()
    {
        state = new AccountSave();
        Normalize(state);
    }

    internal static IDisposable BeginDungeonLesson() => PushProfile(new AccountProgression());

    private static IDisposable PushProfile(AccountProgression account)
    {
        var prior = current;
        current = account;
        return new RestoreProfile(() => current = prior);
    }

    private sealed class RestoreProfile : IDisposable
    {
        private Action restore;
        public RestoreProfile(Action restore) { this.restore = restore; }
        public void Dispose() { restore?.Invoke(); restore = null; }
    }

    public bool HasDiscoveredCard(string id) => state.discoveredCards.Contains(id);

    public bool RememberCardOffer(IReadOnlyList<RunUpgradeDefinition> offers, int count)
    {
        if (state.run == null) return true;
        var additions = new List<string>();
        for (int i = 0; i < count; i++)
        {
            string id = offers[i].UpgradeId;
            if (!string.IsNullOrEmpty(id) && !HasDiscoveredCard(id) && !additions.Contains(id)) additions.Add(id);
        }
        return additions.Count == 0 || Commit(next => next.discoveredCards.AddRange(additions));
    }

    internal GemMasteryLoadout CharacterMastery(string id)
    {
        var values = state.characters.Find(character => character.id == id)?.mastery;
        if (values?.Count != 4) values = state.inheritedMastery;
        if (values?.Count != 4) return GemMasteryLoadout.Default;
        GemMasteryReward Valid(int index) => IsUnlocked(values[index]) ? values[index] : GemMasteryReward.ColorCrystal;
        return new GemMasteryLoadout(Valid(0), Valid(1), Valid(2), Valid(3));
    }

    internal bool SaveMastery(string id, GemMasteryLoadout build)
    {
        if (!CharacterSelectionSettings.IsSelectableCharacter(id) || !IsUnlocked(build.StraightFive) ||
            !IsUnlocked(build.LShape) || !IsUnlocked(build.TShape) || !IsUnlocked(build.CrossShape)) return false;
        return Commit(next =>
        {
            var entry = next.characters.Find(character => character.id == id);
            if (entry == null) { entry = new CharacterProgress { id = id }; next.characters.Add(entry); }
            entry.mastery = new List<GemMasteryReward> { build.StraightFive, build.LShape, build.TShape, build.CrossShape };
            if (entry.mastery.Contains(GemMasteryReward.HealBomb) && !next.seenLessons.Contains(HealingEquipped))
                next.seenLessons.Add(HealingEquipped);
        });
    }

    public int Level(string id)
    {
        var entry = state.characters.Find(p => p.id == id);
        return entry != null ? entry.level : 1;
    }

    private static ref int Stock(AccountSave save, ConsumableKind kind)
    {
        switch (kind)
        {
            case ConsumableKind.HealthPotion: return ref save.potions;
            case ConsumableKind.ShieldPotion: return ref save.shieldPotions;
            case ConsumableKind.MegaPotion: return ref save.megaPotions;
            case ConsumableKind.Bomb: return ref save.bombs;
            case ConsumableKind.ColorBomb: return ref save.colorBombs;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    public int Owned(ConsumableKind kind) => Stock(state, kind);
    public bool Equipped(ConsumableKind kind) => SupplyCatalog.IsPotion(kind)
        ? state.equipPotions && state.potionKind == kind
        : state.equipBombs && state.bombKind == kind;
    public ConsumableKind SelectedPotion => state.potionKind;
    public ConsumableKind SelectedBomb => state.bombKind;
    public ConsumableKind RunPotion => state.run?.potionKind ?? ConsumableKind.HealthPotion;
    public ConsumableKind RunBomb => state.run?.bombKind ?? ConsumableKind.Bomb;
    public bool IsUnlocked(GemSpecialType type) => type == GemSpecialType.ColorCrystal ||
        type == GemSpecialType.RowBomb || type == GemSpecialType.ColumnBomb || state.unlocked.Contains(type);
    public bool IsUnlocked(GemMasteryReward reward) => GemMasteryRuntimeResolver.TryGetSpecialType(reward, out var type) && IsUnlocked(type);
    public int Charges(string runId, ConsumableKind kind) => state.run == null || state.run.id != runId ? 0 :
        kind == RunPotion ? state.run.potionCharges : kind == RunBomb ? state.run.bombCharges : 0;

    public bool TryLevelUp(string id)
    {
        if (!CharacterSelectionSettings.IsKnownCharacter(id) || state.run != null) return false;
        int level = Level(id), price = BalanceV1.Current.UpgradeCost(level);
        if (level >= BalanceV1.Current.levelCap || Gold < price) return false;
        if (FirstVisit != FirstVisitStep.None &&
            (FirstVisit != FirstVisitStep.LevelUp || id != CharacterSelectionSettings.RattlebonesPlayerId)) return false;
        var previous = new HashSet<GemSpecialType>(state.unlocked);
        if (!Commit(next =>
        {
            var entry = next.characters.Find(p => p.id == id);
            if (entry == null) { entry = new CharacterProgress { id = id }; next.characters.Add(entry); }
            entry.level++;
            next.gold -= price;
            UnlockMilestones(next);
        })) return false;
        foreach (var type in state.unlocked) if (!previous.Contains(type)) Unlocked?.Invoke(type);
        return true;
    }

    public bool TryResetLevel(string id)
    {
        if (!CharacterSelectionSettings.IsKnownCharacter(id) || state.run != null || Level(id) <= 1) return false;
        if (FirstVisit != FirstVisitStep.None) return false;
        // Earned account unlocks and paid upgrade costs are retained. A saved
        // run keeps its original level snapshot until explicitly finished.
        return Commit(next => next.characters.Find(p => p.id == id).level = 1);
    }

    public bool TryPurchase(ConsumableKind kind)
    {
        if (!Enum.IsDefined(typeof(ConsumableKind), kind)) return false;
        int price = SupplyCatalog.Price(kind);
        if (state.run != null || price < 1 || Gold < price || Owned(kind) >= 9999) return false;
        var visit = FirstVisit;
        if (visit != FirstVisitStep.None && (visit != FirstVisitStep.BuyPotion || kind != ConsumableKind.HealthPotion))
            return false;
        return Commit(next =>
        {
            next.gold -= price;
            Stock(next, kind)++;
            if (visit != FirstVisitStep.BuyPotion) return;
            next.seenLessons.Add(PotionBought);
            if (!next.equipPotions)
            {
                next.potionKind = kind;
                next.equipPotions = true;
            }
        });
    }

    public bool SetEquipped(ConsumableKind kind, bool equipped)
    {
        if (!Enum.IsDefined(typeof(ConsumableKind), kind)) return false;
        if (state.run != null || (equipped && Owned(kind) < 1)) return false;
        if (!equipped && !Equipped(kind)) return true;
        return Commit(next =>
        {
            if (SupplyCatalog.IsPotion(kind))
            {
                next.potionKind = kind;
                next.equipPotions = equipped;
            }
            else
            {
                next.bombKind = kind;
                next.equipBombs = equipped;
            }
        });
    }

    public string BeginRun(string playerId)
    {
        if (state.run != null || !CharacterSelectionSettings.IsKnownCharacter(playerId)) return null;
        string id = Guid.NewGuid().ToString("N");
        int cap = Math.Min(3, Math.Max(0, BalanceV1.Current.maximumRunCharges));
        int potions = state.equipPotions ? Math.Min(cap, Owned(state.potionKind)) : 0;
        int bombs = state.equipBombs ? Math.Min(cap, Owned(state.bombKind)) : 0;
        var build = GemMasterySettings.ForCharacter(this, playerId);
        return Commit(next => next.run = new AccountRunJournal
        {
            id = id, playerId = playerId, level = Level(playerId),
            supportsContinuation=true,
            mastery=new List<GemMasteryReward> { build.StraightFive, build.LShape, build.TShape, build.CrossShape },
            potionKind = next.potionKind, bombKind = next.bombKind,
            potionCharges = potions, initialPotionCharges = potions,
            bombCharges = bombs, initialBombCharges = bombs
        }) ? id : null;
    }

    public bool RecordWave(string runId, int wave, bool milestone, bool king)
    {
        if (state.run == null || state.run.id != runId || wave != state.run.completedWaves + 1) return false;
        return Commit(next => { next.run.completedWaves = wave; if (milestone) next.run.milestoneCount++; next.run.kingCleared |= king; });
    }

    public bool StoreDraft(string runId, int wave, List<string> cards, bool refined)
    {
        if (state.run == null || state.run.id != runId || cards == null || cards.Count == 0 ||
            (refined && state.run.refinementUsed)) return false;
        return Commit(next => { next.run.draftWave = wave; next.run.draft = new List<string>(cards); next.run.refinementUsed |= refined; });
    }

    public bool StoreCheckpoint(string runId, RunCombatSnapshot checkpoint)
    {
        if(state.run==null || state.run.id!=runId || checkpoint==null) return false;
        return Commit(next=>
        {
            // The scene retains its own capture. The durable account must never
            // share a mutable board, status list or reward journal with the scene.
            next.run.checkpoint=Clone(checkpoint);
            next.run.checkpoint.completedWaves=next.run.completedWaves;
            next.run.checkpoint.milestones=next.run.milestoneCount;
            next.run.checkpoint.kingCleared=next.run.kingCleared;
            next.run.checkpoint.potionCharges=next.run.potionCharges;
            next.run.checkpoint.bombCharges=next.run.bombCharges;
            next.run.tape=new RunReplayTape();
            next.run.draftWave=checkpoint.draftWave; next.run.draft=new List<string>(checkpoint.draft);
            next.run.refinementUsed=checkpoint.refinementUsed;
        });
    }
    public bool StoreReplayTape(string runId,RunReplayTape tape, bool cancelLastAbility = false)
    {
        if(state.run==null || state.run.id!=runId || state.run.checkpoint==null) return false;
        var update = cancelLastAbility ? RunReplayTape.UpdateKind.CancelAbility : RunReplayTape.UpdateKind.SaveFrames;
        if (!TapeMatchesCharges(tape, null) || !tape.Follows(state.run.tape, update)) return false;
        return Commit(next=>next.run.tape=Clone(tape));
    }
    public bool AcceptRecordedAction(string runId,RunReplayTape tape,ConsumableKind? supply)
    {
        if(state.run==null || state.run.id!=runId || state.run.checkpoint==null) return false;
        var frames = tape?.frames;
        if (frames == null || frames.Count == 0) return false;
        var actions = frames[frames.Count - 1]?.actions;
        if (actions == null || actions.Count == 0 || actions[actions.Count - 1] == null) return false;
        var kind = actions[actions.Count - 1].kind;
        ConsumableKind? expected = kind == RunActionKind.Potion ? RunPotion :
            kind == RunActionKind.Bomb ? RunBomb : (ConsumableKind?)null;
        if (supply != expected || !TapeMatchesCharges(tape, supply) ||
            !tape.Follows(state.run.tape, RunReplayTape.UpdateKind.AcceptInput)) return false;
        if(supply.HasValue && (Charges(runId,supply.Value)<=0 || Owned(supply.Value)<=0)) return false;
        return Commit(next=>
        {
            next.run.tape=Clone(tape);
            if (supply.HasValue) Spend(next, supply.Value);
        });
    }
    private bool TapeMatchesCharges(RunReplayTape tape, ConsumableKind? pending)
    {
        if (tape?.frames == null) return false;
        var run = state.run;
        int potions = run.checkpoint.potionCharges - run.potionCharges + (pending == RunPotion ? 1 : 0);
        int bombs = run.checkpoint.bombCharges - run.bombCharges + (pending == RunBomb ? 1 : 0);
        foreach (var frame in tape.frames)
        {
            if (frame?.actions == null || float.IsNaN(frame.delta) || float.IsInfinity(frame.delta) || frame.delta < 0) return false;
            foreach (var action in frame.actions)
            {
                if (action == null || (uint)action.kind > (uint)RunActionKind.CutTether) return false;
                if (action.kind == RunActionKind.Potion) potions--;
                if (action.kind == RunActionKind.Bomb) bombs--;
            }
        }
        return potions == 0 && bombs == 0;
    }

    public void BeginContinuationReplay()
    {
        if(beforeReplay!=null || state.run?.checkpoint==null) throw new InvalidOperationException("Cannot start continuation recovery.");
        if (memorySeal != null && !VerifyAccount(JsonUtility.ToJson(state))) throw new InvalidOperationException(LastError);
        var saved = state.run.checkpoint;
        if (!TapeMatchesCharges(state.run.tape, null)) throw new InvalidOperationException("Saved item uses do not match the run's charges.");
        beforeReplaySeal = memorySeal;
        replayIntegrityFailed = false;
        beforeReplay=state; state=Clone(state);
        // Rebuild pre-action stock in memory. Durable inventory is replaced only
        // after the same accepted actions run through their gameplay owners.
        Stock(state, RunPotion)+=saved.potionCharges-state.run.potionCharges;
        Stock(state, RunBomb)+=saved.bombCharges-state.run.bombCharges;
        state.run.potionCharges=saved.potionCharges; state.run.bombCharges=saved.bombCharges;
        state.run.completedWaves=saved.completedWaves; state.run.milestoneCount=saved.milestones;
        state.run.kingCleared=saved.kingCleared; state.run.draftWave=saved.draftWave;
        state.run.draft=new List<string>(saved.draft); state.run.refinementUsed=saved.refinementUsed;
        if (beforeReplaySeal != null) memorySeal = new AccountMemorySeal(JsonUtility.ToJson(state));
    }
    public bool EndContinuationReplay(bool commit)
    {
        if(beforeReplay==null) return false;
        bool verified = !commit || (!replayIntegrityFailed && (memorySeal == null || VerifyAccount(JsonUtility.ToJson(state))));
        if (commit && verified)
        {
            foreach (ConsumableKind kind in Enum.GetValues(typeof(ConsumableKind)))
                if (Stock(state, kind) != Stock(beforeReplay, kind)) { verified = false; break; }
        }
        var recovered=state; state=beforeReplay; beforeReplay=null;
        memorySeal?.Dispose();
        memorySeal=beforeReplaySeal; beforeReplaySeal=null;
        if (!verified) { LastError="The replay did not match the saved account. Your saved run was kept."; return false; }
        if(!commit) { PublishChanged(); return true; }
        return Commit(next=>
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(recovered),next);
            if(recovered.run==null) next.run=null;
            if(recovered.lastReward==null) next.lastReward=null;
        });
    }

    public bool ClearDraft(string runId)
    {
        if(state.run==null || state.run.id!=runId) return false;
        return Commit(next=> { next.run.draftWave=0; next.run.draft.Clear(); });
    }

    public bool TrySpendCharge(string runId, ConsumableKind kind)
    {
        if (!Enum.IsDefined(typeof(ConsumableKind), kind)) return false;
        if (Charges(runId, kind) <= 0 || Owned(kind) <= 0) return false;
        return Commit(next => Spend(next, kind));
    }

    private static void Spend(AccountSave next, ConsumableKind kind)
    {
        int remaining = --Stock(next, kind);
        if (SupplyCatalog.IsPotion(kind))
        {
            next.run.potionCharges--;
            if (remaining == 0) next.equipPotions = false;
        }
        else
        {
            next.run.bombCharges--;
            if (remaining == 0) next.equipBombs = false;
        }
    }

    public RunRewardSummary PreviewReward(string reason)
    {
        if (memorySeal != null && !VerifyAccount(JsonUtility.ToJson(state))) return null;
        if (state.run == null) return LastReward;
        var r = state.run;
        var balance = BalanceV1.Current;
        var summary = new RunRewardSummary { runId = r.id, reason = reason, waves = r.completedWaves };
        for (int wave = 1; wave <= r.completedWaves; wave++) summary.progressGold += balance.WaveGold(wave);
        summary.milestoneGold = r.milestoneCount * balance.milestoneGold + (r.kingCleared ? balance.kingGold : 0);
        summary.bestGold = Math.Max(0, r.completedWaves - state.bestWave) * balance.bestWaveGold;
        summary.firstClearGold = r.kingCleared && !state.firstKingClaimed ? balance.firstKingGold : 0;
        summary.supplyValue = Math.Max(0,r.initialPotionCharges-r.potionCharges)*SupplyCatalog.Price(r.potionKind) +
            Math.Max(0,r.initialBombCharges-r.bombCharges)*SupplyCatalog.Price(r.bombKind);
        return summary;
    }

    public bool FinalizeRun(string runId, string reason)
    {
        if (state.run == null || state.run.id != runId) return false;
        var summary = PreviewReward(reason);
        if (summary == null) return false;
        return Commit(next =>
        {
            next.gold = (int)Math.Min(int.MaxValue, (long)next.gold + summary.Total);
            next.bestWave = Math.Max(next.bestWave, next.run.completedWaves);
            next.firstKingClaimed |= next.run.kingCleared;
            next.lastReward = summary;
            next.run = null;
        });
    }

    private bool Commit(Action<AccountSave> change)
    {
        string currentJson = JsonUtility.ToJson(state);
        if (!VerifyAccount(currentJson)) return false;
        var next = Clone(state, currentJson);
        change(next);
        string protectedJson = memorySeal != null ? JsonUtility.ToJson(next) : null;
        if (beforeReplay!=null || file == null)
        {
            memorySeal?.Accept(protectedJson);
            state = next; PublishChanged(); return true;
        }
        string stage = "staging";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            string temporary = file + ".tmp";
            if (protectedStorage != null)
                protectedStorage.Write(temporary, protectedJson, false);
            else
            {
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(JsonUtility.ToJson(next, true)); writer.Flush(); stream.Flush(true);
                }
            }
            stage = "replacement";
            if (File.Exists(file)) ReplaceSaveFile(temporary, ref stage);
            else File.Move(temporary, file);
            loadedFromBackup = false;
            memorySeal?.Accept(protectedJson);
            state = next;
            LastError = null;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            LastError = "Could not save account. No account changes were committed.";
            Debug.LogError($"{LastError} [{stage} {exception.GetType().Name} 0x{exception.HResult:X8}] {exception.Message}");
            return false;
        }
        PublishChanged();
        return true;
    }

    private void ReplaceSaveFile(string temporary, ref string stage)
    {
        // A Windows reader can hold the prior backup name through rotation.
        // Use the same flushed transaction for bounded retries. Commit in memory
        // only once the primary has been replaced.
        // A recovered wallet must not rotate its damaged primary over its last good backup.
        string previous = loadedFromBackup
            ? file + ".unreadable-" + Guid.NewGuid().ToString("N")
            : file + ".bak";
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        string stagedBackup = previous + ".tmp";
        bool copyFlushed = false, backupReady = false;
#endif
        for (int attempt = 0; ; attempt++)
        {
            try
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                // Rotate the two names separately. Replacing an existing file
                // allows delete-sharing readers to finish with their old handle.
                // A three-name replace can leave the old backup delete-pending.
                if (!backupReady)
                {
                    if (!copyFlushed)
                    {
                        stage = "backup copy";
                        using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                        using (var output = new FileStream(stagedBackup, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            input.CopyTo(output);
                            output.Flush(true);
                        }
                        // A reader can briefly delay the rename. Retry just that
                        // operation without opening and rewriting the staged copy.
                        copyFlushed = true;
                    }
                    stage = "backup replacement";
                    if (File.Exists(previous)) File.Replace(stagedBackup, previous, null);
                    else File.Move(stagedBackup, previous);
                    backupReady = true;
                }
                stage = "primary replacement";
                File.Replace(temporary, file, null);
#else
                File.Replace(temporary, file, previous);
#endif
                return;
            }
            catch (Exception exception) when (attempt < 3 && IsTemporaryReplaceLock(exception)
                && File.Exists(temporary) && File.Exists(file))
            { System.Threading.Thread.Sleep(20 * (attempt + 1)); }
        }
    }

    private static bool IsTemporaryReplaceLock(Exception exception)
    {
        if (!(exception is IOException || exception is UnauthorizedAccessException)) return false;
        if (Application.platform != RuntimePlatform.WindowsEditor &&
            Application.platform != RuntimePlatform.WindowsPlayer) return false;
        int code = exception.HResult & 0xffff;
        // A transient rename conflict can report access denied (5).
        // A persistent lock or an ambiguous outcome must still fail closed.
        return code == 5 || code == 32 || code == 33 || code == 1175;
    }

    private void PublishChanged()
    {
        // Presentation callbacks cannot turn a durable success into a rejected use.
        if (Changed != null) foreach (Action callback in Changed.GetInvocationList())
            try { callback(); } catch (Exception exception) { Debug.LogException(exception); }
    }

    private bool VerifyAccount(string json)
    {
        if (memorySeal == null || memorySeal.Matches(json)) return true;
        if (beforeReplay != null) replayIntegrityFailed = true;
        string verified = memorySeal.VerifiedCopy();
        if (verified != null)
        {
            state = JsonUtility.FromJson<AccountSave>(verified);
            if (string.IsNullOrEmpty(state.run?.id)) state.run = null;
            if (string.IsNullOrEmpty(state.lastReward?.runId)) state.lastReward = null;
            // Unity can expand null nested objects on JSON round trips.
            memorySeal.Accept(JsonUtility.ToJson(state));
        }
        LastError = verified == null ? "Reopen the game to reload your saved account." :
            "Account values changed unexpectedly. Your previous progress was restored. Try again.";
        return false;
    }

    private static T Clone<T>(T value, string json = null) where T : class
    {
        if (value == null) return null;
        var copy = JsonUtility.FromJson<T>(json ?? JsonUtility.ToJson(value));
        // Unity serializes null inline classes as empty value objects. Preserve
        // the absent-journal meaning both in transaction snapshots and on load.
        if (value is AccountSave original && copy is AccountSave account)
        {
            if (original.run == null) account.run = null;
            if (original.lastReward == null) account.lastReward = null;
        }
        return copy;
    }
    private static AccountSave Load(string path, PhoneAccountStorage storage, bool importingPhoneSave)
    {
        string json;
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                if (importingPhoneSave && stream.Length > PhoneAccountStorage.MaxFileBytes) return null;
                if (storage != null) json = storage.Read(stream);
                else { using var reader = new StreamReader(stream); json = reader.ReadToEnd(); }
                break;
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (IOException exception) when (attempt < 3 && IsTemporaryReplaceLock(exception))
            { System.Threading.Thread.Sleep(20 * (attempt + 1)); }
        }
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<AccountSave>(json); }
        catch (ArgumentException) { return null; }
    }
    private static void Normalize(AccountSave save)
    {
        if (save.discoveredCards == null)
        {
            save.discoveredCards = new List<string>();
            // Older accounts have no offer history. Applied cards in a surviving run are verifiable discoveries.
            if (save.run?.checkpoint?.cards != null)
                foreach (var owned in save.run.checkpoint.cards)
                    if (owned != null && !string.IsNullOrEmpty(owned.id) && !save.discoveredCards.Contains(owned.id))
                        save.discoveredCards.Add(owned.id);
        }
        save.characters ??= new List<CharacterProgress>();
        save.seenLessons ??= new List<string>();
        save.unlocked ??= new List<GemSpecialType>();
        save.gold = Math.Max(0, save.gold);
        save.potions = Mathf.Clamp(save.potions, 0, 9999);
        save.bombs = Mathf.Clamp(save.bombs, 0, 9999);
        save.characters.RemoveAll(p => p == null || !CharacterSelectionSettings.IsKnownCharacter(p.id));
        var known = new HashSet<string>();
        save.characters.RemoveAll(p => !known.Add(p.id));
        save.unlocked.RemoveAll(t => BalanceV1.Current.UnlockLevel(t) == int.MaxValue);
        save.bestWave = Math.Max(0, save.bestWave);
        if (save.run != null && string.IsNullOrEmpty(save.run.id)) save.run = null;
        if (save.lastReward != null && string.IsNullOrEmpty(save.lastReward.runId)) save.lastReward = null;
        save.potionKind = SupplyCatalog.PotionOrDefault(save.potionKind);
        save.bombKind = SupplyCatalog.BombOrDefault(save.bombKind);
        save.shieldPotions = Mathf.Clamp(save.shieldPotions, 0, 9999);
        save.megaPotions = Mathf.Clamp(save.megaPotions, 0, 9999);
        save.colorBombs = Mathf.Clamp(save.colorBombs, 0, 9999);
        if (Stock(save, save.potionKind) == 0) save.equipPotions = false;
        if (Stock(save, save.bombKind) == 0) save.equipBombs = false;
        if (save.run != null)
        {
            save.run.level = Mathf.Clamp(save.run.level, 1, BalanceV1.Current.levelCap);
            save.run.potionKind = SupplyCatalog.PotionOrDefault(save.run.potionKind);
            save.run.bombKind = SupplyCatalog.BombOrDefault(save.run.bombKind);
            save.run.completedWaves = Mathf.Clamp(save.run.completedWaves, 0, 10000);
            save.run.milestoneCount = Mathf.Clamp(save.run.milestoneCount, 0, save.run.completedWaves);
            save.run.potionCharges = Mathf.Clamp(save.run.potionCharges, 0, Math.Min(3, Stock(save, save.run.potionKind)));
            save.run.bombCharges = Mathf.Clamp(save.run.bombCharges, 0, Math.Min(3, Stock(save, save.run.bombKind)));
            save.run.initialPotionCharges = Mathf.Clamp(save.run.initialPotionCharges, save.run.potionCharges, 3);
            save.run.initialBombCharges = Mathf.Clamp(save.run.initialBombCharges, save.run.bombCharges, 3);
        }
        foreach (var p in save.characters) p.level = Mathf.Clamp(p.level, 1, BalanceV1.Current.levelCap);
        // First-play was added after existing players had already begun runs.
        // Those players bypass the Dungeon lesson, so they must not be locked out forever.
        if ((save.seenLessons.Contains(DungeonTutorial.LessonId) || save.seenLessons.Contains("combat-clocks") ||
            save.lastReward != null || save.run != null || save.bestWave > 0) &&
            !save.unlocked.Contains(GemSpecialType.HealingBomb))
            save.unlocked.Add(GemSpecialType.HealingBomb);
        if (!save.seenLessons.Contains(HealingEquipped) &&
            (save.inheritedMastery?.Contains(GemMasteryReward.HealBomb) == true ||
             save.characters.Exists(p => p.mastery?.Contains(GemMasteryReward.HealBomb) == true)))
            save.seenLessons.Add(HealingEquipped);
        UnlockMilestones(save);
    }
    private static void UnlockMilestones(AccountSave save)
    {
        int highest = 1;
        foreach (var p in save.characters) highest = Math.Max(highest, p.level);
        foreach (GemSpecialType type in Enum.GetValues(typeof(GemSpecialType)))
        {
            int required = BalanceV1.Current.UnlockLevel(type);
            if (required != BalanceV1.TutorialReward && required <= highest && !save.unlocked.Contains(type))
                save.unlocked.Add(type);
        }
    }
    private static void MigrateLegacySelections(AccountSave save,Func<string,bool> hasKey,Func<string,int> readValue)
    {
        // Explicit saved selections are evidence of ownership. Do not erase or rewrite legacy keys.
        foreach (GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
        {
            string key = "DungeonMatcher.GemMastery.v1." + shape;
            if (hasKey(key) && GemMasteryRuntimeResolver.TryGetSpecialType((GemMasteryReward)readValue(key), out var type)
                && !save.unlocked.Contains(type)) save.unlocked.Add(type);
        }
    }
}
