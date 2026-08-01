using Xunit;

namespace PromenadeSpeedrunMode.Tests;

public sealed class PromenadeRunActivationTests
{
    // @spec promenade-records::active-run-only
    [Theory]
    [InlineData(true, true, true, true, true)]
    [InlineData(false, true, true, true, false)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, true, false, true, false)]
    [InlineData(true, true, true, false, false)]
    public void Local_records_are_exposed_only_during_an_active_promenade_speedrun(
        bool managerAvailable,
        bool speedrunMode,
        bool currentRunAvailable,
        bool promenadeDifficulty,
        bool expected)
    {
        Assert.Equal(expected, PromenadeRunActivation.IsActive(
            managerAvailable,
            speedrunMode,
            currentRunAvailable,
            promenadeDifficulty));
    }
}
