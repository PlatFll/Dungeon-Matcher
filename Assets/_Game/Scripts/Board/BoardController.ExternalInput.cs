using System;
using System.Collections.Generic;

public partial class BoardController
{
    private sealed class ExternalInputBlockToken : IDisposable
    {
        private BoardController board;
        public bool HoldsResolution { get; }

        public ExternalInputBlockToken(BoardController owner, bool holdsResolution)
        {
            board = owner;
            HoldsResolution = holdsResolution;
        }

        public void Dispose()
        {
            if (board == null)
            {
                return;
            }

            board.ReleaseExternalInputBlock(this);
            board = null;
        }
    }

    private readonly HashSet<ExternalInputBlockToken>
        externalInputBlocks = new HashSet<ExternalInputBlockToken>();

    public bool IsExternalInputBlocked => externalInputBlocks.Count > 0;

    private int pendingCombatEffects;
    public IDisposable AcquireExternalInputBlock() => BlockInput(false);
    // Earned combat hits must settle before another turn, formation or checkpoint.
    public IDisposable HoldCombatResolution() => BlockInput(true);

    private IDisposable BlockInput(bool holdResolution)
    {
        ExternalInputBlockToken token =
            new ExternalInputBlockToken(this, holdResolution);

        externalInputBlocks.Add(token);
        if (holdResolution) pendingCombatEffects++;
        ClearPointerFeedback();
        pointerStartGem = null;
        ClearSelection();

        return token;
    }

    private void ReleaseExternalInputBlock(ExternalInputBlockToken token)
    {
        if (externalInputBlocks.Remove(token) && token.HoldsResolution) pendingCombatEffects--;
    }
}
