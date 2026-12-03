namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// One monthly traffic period of a server (<c>GET /servers/{serverId}/traffic</c>). A period is the server's own billing
/// month, which begins on the day the server was created, not a calendar month.
/// </summary>
/// <param name="Start">The first second of the period, UTC.</param>
/// <param name="End">The last second of the period, UTC.</param>
/// <param name="TotalBytes">The bytes received and transmitted in the period.</param>
/// <param name="LimitGb">The allowance in traffic gigabytes; 0 means unlimited.</param>
/// <param name="BlocksGb">The traffic gigabytes the purchased blocks of the period add to the allowance.</param>
public sealed record VirtFusionTrafficPeriod(
    DateTimeOffset Start,
    DateTimeOffset End,
    long TotalBytes,
    long LimitGb,
    long BlocksGb)
{
    /// <summary>
    /// Tells whether a moment lies in the period.
    /// </summary>
    /// <param name="moment">The moment.</param>
    /// <returns><see langword="true"/> from the first to the last second of the period, both included.</returns>
    public bool Contains(DateTimeOffset moment)
    {
        return moment >= Start && moment <= End;
    }

    /// <summary>
    /// Works out the allowance in effect, blocks included, in bytes.
    /// </summary>
    /// <param name="bytesPerGb">The size of a traffic gigabyte, in bytes.</param>
    /// <returns>The allowance in bytes, or <see langword="null"/> when the allowance is unlimited.</returns>
    /// <exception cref="OverflowException">The allowance does not fit a 64 bit count of bytes.</exception>
    public long? AllowanceBytes(long bytesPerGb)
    {
        return LimitGb == 0 ? null : checked((LimitGb + BlocksGb) * bytesPerGb);
    }
}
