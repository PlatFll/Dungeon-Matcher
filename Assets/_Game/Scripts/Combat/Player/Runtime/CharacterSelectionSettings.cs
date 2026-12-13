using System;
using UnityEngine;

public static class CharacterSelectionSettings
{
    public const string RattlebonesPlayerId = "skeleton";
    public const string BardleyPlayerId = "bardley";
    public const string GideonPlayerId = "gideon_glass";
    public const string MinotaurPlayerId = "dungeon_attender";
    public const string KoboldPlayerId = "kobold_gunner";

    private const string SelectedPlayerKey =
        "DungeonMatcher.CharacterSelection." + AccountProgression.SaveSlot + ".SelectedPlayer";

    public static event Action Changed;
    private static string temporarySelection;
    public static IDisposable UseTemporarySelection(string playerId)
    {
        if (!IsKnownCharacter(playerId)) throw new ArgumentException(nameof(playerId));
        var prior = temporarySelection; temporarySelection = playerId;
        return new TemporarySelection(() => temporarySelection = prior);
    }
    private sealed class TemporarySelection : IDisposable
    {
        private Action restore;
        public TemporarySelection(Action action) { restore = action; }
        public void Dispose() { restore?.Invoke(); restore = null; }
    }

    public static string SelectedPlayerId
    {
        get
        {
            if (temporarySelection != null) return temporarySelection;
            string storedPlayerId =
                PlayerPrefs.GetString(
                    SelectedPlayerKey,
                    RattlebonesPlayerId
                );

            return IsSelectableCharacter(storedPlayerId)
                ? storedPlayerId
                : RattlebonesPlayerId;
        }
    }

    public static bool SetSelectedPlayerId(
        string playerId)
    {
        if (!IsSelectableCharacter(playerId))
        {
            Debug.LogError(
                $"Cannot select unavailable player id '{playerId}'."
            );

            return false;
        }

        if (string.Equals(
                SelectedPlayerId,
                playerId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (temporarySelection != null)
        {
            temporarySelection = playerId; Changed?.Invoke(); return true;
        }

        if (string.Equals(
                playerId,
                RattlebonesPlayerId,
                StringComparison.Ordinal))
        {
            PlayerPrefs.DeleteKey(
                SelectedPlayerKey
            );
        }
        else
        {
            PlayerPrefs.SetString(
                SelectedPlayerKey,
                playerId
            );
        }

        PlayerPrefs.Save();
        Changed?.Invoke();

        return true;
    }

    public static bool IsSelectableCharacter(string playerId) =>
        IsKnownCharacter(playerId) && !string.Equals(playerId,GideonPlayerId,StringComparison.Ordinal);

    public static bool IsKnownCharacter(
        string playerId)
    {
        if (playerId=="grandma_werewolf" || playerId=="haunted_marionette" || playerId=="music_box_doll" || playerId=="cthulhu") return true;
        if (string.Equals(playerId, GideonPlayerId, StringComparison.Ordinal)) return true;
        if (string.Equals(playerId, MinotaurPlayerId, StringComparison.Ordinal) ||
            string.Equals(playerId, KoboldPlayerId, StringComparison.Ordinal)) return true;
        return string.Equals(
                   playerId,
                   RattlebonesPlayerId,
                   StringComparison.Ordinal
               ) ||
               string.Equals(
                   playerId,
                   BardleyPlayerId,
                   StringComparison.Ordinal
               );
    }
}
