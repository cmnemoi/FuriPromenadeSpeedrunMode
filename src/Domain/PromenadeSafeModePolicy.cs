namespace PromenadeSpeedrunMode;

internal static class PromenadeSafeModePolicy
{
    // @spec promenade-records::safe-mode-disabled
    internal static bool FilterSafeModeActive(bool requestedActive, bool promenadeSpeedrunActive)
    {
        return requestedActive && !promenadeSpeedrunActive;
    }

    // @spec promenade-records::safe-mode-disabled
    internal static bool FilterGodMode(bool requestedGodMode, bool playerPawn, bool promenadeSpeedrunActive)
    {
        return requestedGodMode && (!playerPawn || !promenadeSpeedrunActive);
    }

    // @spec promenade-records::safe-mode-disabled
    internal static bool ShouldShowOption(bool promenadeSpeedrunActive)
    {
        return !promenadeSpeedrunActive;
    }
}
