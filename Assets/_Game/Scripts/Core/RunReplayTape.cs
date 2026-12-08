using System;
using System.Collections.Generic;

public enum RunActionKind { Swap, Ability, Potion, Bomb, ChooseCard, RefineDraft, CutTether }
[Serializable] public sealed class RunRecordedAction
{
    public RunActionKind kind;
    public int x, y, targetX, targetY;
    public string card;
    public RunUpgradeTheme theme;

    internal bool SameInput(RunRecordedAction other) => other != null && kind == other.kind &&
        x == other.x && y == other.y && targetX == other.targetX && targetY == other.targetY &&
        theme == other.theme && string.Equals(card ?? "", other.card ?? "", StringComparison.Ordinal);
}
[Serializable] public sealed class RunReplayFrame
{
    public float delta;
    public List<RunRecordedAction> actions = new List<RunRecordedAction>();
}
[Serializable] public sealed class RunReplayTape
{
    // Zero is the original timing, including old JSON with this field absent.
    public int boardFeelVersion;
    // Older journals used left-to-right arrivals and neutral Dungeon damage.
    public int zoneRulesVersion;
    public List<RunReplayFrame> frames = new List<RunReplayFrame>();

    internal enum UpdateKind { SaveFrames, AcceptInput, CancelAbility }

    // Between checkpoints an input is appended exactly once. Frame-only saves
    // cannot introduce, move or edit inputs that bypassed the normal game owners.
    internal bool Follows(RunReplayTape prior, UpdateKind update)
    {
        if (frames == null || prior?.frames == null || frames.Count < prior.frames.Count) return false;
        if (zoneRulesVersion < 0 || zoneRulesVersion > 1 ||
            (prior.frames.Count > 0 && zoneRulesVersion != prior.zoneRulesVersion) ||
            boardFeelVersion < 0 || boardFeelVersion > 1 ||
            (prior.frames.Count > 0 && boardFeelVersion != prior.boardFeelVersion)) return false;
        if (update == UpdateKind.AcceptInput && frames.Count == 0) return false;
        if (update == UpdateKind.CancelAbility && prior.frames.Count == 0) return false;
        for (int i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            if (frame?.actions == null) return false;
            var old = i < prior.frames.Count ? prior.frames[i] : null;
            if (i < prior.frames.Count && (old?.actions == null || frame.delta != old.delta)) return false;
            int preserved = old?.actions.Count ?? 0;
            if (update == UpdateKind.CancelAbility && i == prior.frames.Count - 1)
            {
                if (preserved == 0 || old.actions[preserved-1]?.kind != RunActionKind.Ability) return false;
                preserved--;
            }
            int added = update == UpdateKind.AcceptInput && i == frames.Count - 1 ? 1 : 0;
            if (frame.actions.Count != preserved + added) return false;
            for (int j = 0; j < preserved; j++)
                if (frame.actions[j] == null || !frame.actions[j].SameInput(old.actions[j])) return false;
        }
        return true;
    }
}
