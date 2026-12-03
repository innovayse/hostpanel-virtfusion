using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Domain;

/// <summary>
/// Sizes, traffic periods, server states and the package match used to adopt an unnamed server.
/// </summary>
public sealed class VirtFusionResourcesTests
{
    /// <summary>
    /// Memory in MB and storage in GB are binary units; unknown or negative sizes stay unknown.
    /// </summary>
    [Fact]
    public void Sizes_AreBinaryUnits()
    {
        Assert.Equal(1_073_741_824L, VirtFusionSizes.MemoryBytes(1024));
        Assert.Equal(10_737_418_240L, VirtFusionSizes.StorageBytes(10));
        Assert.Null(VirtFusionSizes.MemoryBytes(null));
        Assert.Null(VirtFusionSizes.StorageBytes(-1));
    }

    /// <summary>
    /// The allowance of a period adds its blocks in the period's gigabyte, and a limit of 0 is unlimited.
    /// </summary>
    [Fact]
    public void TrafficPeriod_Allowance_AddsBlocksAndKnowsUnlimited()
    {
        var start = new DateTimeOffset(2025, 1, 6, 0, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2025, 2, 5, 23, 59, 59, TimeSpan.Zero);

        Assert.Equal(20_100L * 1_073_741_824L, new VirtFusionTrafficPeriod(start, end, 0, 20_000, 100).AllowanceBytes(1_073_741_824L));
        Assert.Null(new VirtFusionTrafficPeriod(start, end, 0, 0, 100).AllowanceBytes(1_000_000_000L));
    }

    /// <summary>
    /// The current period is the one whose first and last second hold the moment, both ends included.
    /// </summary>
    [Fact]
    public void Traffic_CurrentAt_FindsThePeriodOfTheMoment()
    {
        var january = new VirtFusionTrafficPeriod(
            new DateTimeOffset(2025, 1, 6, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2025, 2, 5, 23, 59, 59, TimeSpan.Zero),
            5,
            0,
            0);
        var traffic = new VirtFusionTraffic(VirtFusionTraffic.DefaultBytesPerGb, [january]);

        Assert.Same(january, traffic.CurrentAt(january.Start));
        Assert.Same(january, traffic.CurrentAt(january.End));
        Assert.Null(traffic.CurrentAt(january.End.AddSeconds(1)));
    }

    /// <summary>
    /// Only the exact word <c>allocated</c> marks a server that waits for its build.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="awaiting">Whether the server waits for its build.</param>
    [Theory]
    [InlineData("allocated", true)]
    [InlineData("Allocated", false)]
    [InlineData("queued", false)]
    [InlineData("complete", false)]
    [InlineData(null, false)]
    public void ServerStates_AwaitingBuildIsExact(string? state, bool awaiting)
    {
        Assert.Equal(awaiting, VirtFusionServerStates.IsAwaitingBuild(state));
    }

    /// <summary>
    /// A server fits a package only when memory, storage and CPU cores are all known and equal.
    /// </summary>
    [Fact]
    public void Package_Fits_RequiresEveryResource()
    {
        var package = new VirtFusionPackage(1, "Test", true, 1024, 10, 1);

        Assert.True(package.Fits(new VirtFusionServerSummary(70, string.Empty, "allocated", false, 1024, 10, 1)));
        Assert.False(package.Fits(new VirtFusionServerSummary(70, string.Empty, "allocated", false, 1024, 20, 1)));
        Assert.False(package.Fits(new VirtFusionServerSummary(70, string.Empty, "allocated", false, null, 10, 1)));
        Assert.False(new VirtFusionPackage(2, "Open", true, null, 10, 1).Fits(new VirtFusionServerSummary(70, string.Empty, "allocated", false, null, 10, 1)));
    }

    /// <summary>
    /// An SSH key is the same key apart from surrounding white space.
    /// </summary>
    [Fact]
    public void SshKey_Holds_IgnoresSurroundingWhiteSpace()
    {
        var key = new VirtFusionSshKey(1, "ssh-ed25519 AAAA sample\n");

        Assert.True(key.Holds("ssh-ed25519 AAAA sample"));
        Assert.False(key.Holds("ssh-ed25519 BBBB sample"));
    }
}
