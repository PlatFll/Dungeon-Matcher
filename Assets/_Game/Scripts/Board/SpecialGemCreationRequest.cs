public readonly struct SpecialGemCreationRequest
{
    public Gem GemToPreserve { get; }

    public GemSpecialType SpecialType { get; }

    public int GroupSize { get; }

    public bool IsValid =>
        GemToPreserve != null &&
        SpecialType != GemSpecialType.None;

    public SpecialGemCreationRequest(
        Gem gemToPreserve,
        GemSpecialType specialType, int groupSize = 0)
    {
        GemToPreserve =
            gemToPreserve;

        GroupSize = groupSize;
        SpecialType =
            specialType;
    }
}