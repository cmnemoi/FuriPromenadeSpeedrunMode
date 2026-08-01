namespace PromenadeSpeedrunMode;

internal static class PromenadeRunActivation
{
    // @spec promenade-records::active-run-only
    internal static bool IsActive(
        bool gameManagerAvailable,
        bool speedrunMode,
        bool currentRunAvailable,
        bool promenadeDifficulty)
    {
        return gameManagerAvailable && speedrunMode && currentRunAvailable && promenadeDifficulty;
    }
}
