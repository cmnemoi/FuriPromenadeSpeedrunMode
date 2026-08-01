using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class PromenadeSafeModePolicyTests
{
    // @spec promenade-records::safe-mode-disabled
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    public void Safe_mode_is_forced_inactive_only_during_promenade_speedruns(
        bool requestedActive,
        bool promenadeSpeedrunActive,
        bool expected)
    {
        Assert.Equal(expected, PromenadeSafeModePolicy.FilterSafeModeActive(
            requestedActive,
            promenadeSpeedrunActive));
    }

    // @spec promenade-records::safe-mode-disabled
    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, true)]
    public void Direct_player_god_mode_activation_is_blocked_during_promenade_speedruns(
        bool requestedGodMode,
        bool playerPawn,
        bool promenadeSpeedrunActive,
        bool expected)
    {
        Assert.Equal(expected, PromenadeSafeModePolicy.FilterGodMode(
            requestedGodMode,
            playerPawn,
            promenadeSpeedrunActive));
    }

    // @spec promenade-records::safe-mode-disabled
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Safe_mode_option_is_hidden_only_during_promenade_speedruns(
        bool promenadeSpeedrunActive,
        bool expected)
    {
        Assert.Equal(expected, PromenadeSafeModePolicy.ShouldShowOption(promenadeSpeedrunActive));
    }
}
