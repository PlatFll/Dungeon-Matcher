using UnityEngine;

// Both transition canvases use the same registered flipbook and integer screen scale.
internal static class TransitionCrystalArt
{
    internal const string Cycle = "UI/DungeonEntry/CrystalCycle";
    internal const string Burst = "UI/DungeonEntry/CrystalBurst";
    internal const int Cell = 96;
    internal const int BurstCell = 144;
    internal const int OpenPose = 8;

    internal static int ScreenZoom(int width, int height)
    {
        int portraitZoom = Mathf.Max(1, Mathf.RoundToInt(width / 360f));
        int coverZoom = Mathf.Max(Mathf.CeilToInt(width / 512f), Mathf.CeilToInt(height / 1024f));
        return Mathf.Max(portraitZoom, coverZoom);
    }
}
