namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The traffic statistics of a server (<c>GET /servers/{serverId}/traffic</c>).
/// </summary>
/// <param name="BytesPerGb">
/// The size of a traffic gigabyte in bytes, 1,000,000,000 or 1,073,741,824 as the operator chose; the allowances are
/// counted in it.
/// </param>
/// <param name="Periods">The monthly periods, in VirtFusion's order.</param>
public sealed record VirtFusionTraffic(long BytesPerGb, IReadOnlyList<VirtFusionTrafficPeriod> Periods)
{
    /// <summary>
    /// The size of a traffic gigabyte when the answer does not say: decimal, VirtFusion's documented default.
    /// </summary>
    public const long DefaultBytesPerGb = 1_000_000_000;

    /// <summary>
    /// Finds the period a moment lies in.
    /// </summary>
    /// <param name="moment">The moment, usually now.</param>
    /// <returns>The period, or <see langword="null"/> when none holds the moment.</returns>
    public VirtFusionTrafficPeriod? CurrentAt(DateTimeOffset moment)
    {
        return Periods.FirstOrDefault(period => period.Contains(moment));
    }
}
