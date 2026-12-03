namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;

/// <summary>
/// How much of an answer the plugin reads and for how long. An answer that is larger than the size limit, or that is not
/// complete when the deadline passes, is thrown, so a Control Server or a proxy that is slow or endless cannot hold a
/// worker.
/// </summary>
/// <param name="Deadline">The longest a call may take from sending the request to reading the last byte of the answer.</param>
/// <param name="MaxBodyBytes">The most bytes of an answer the plugin reads.</param>
internal sealed record VirtFusionLimits(TimeSpan Deadline, int MaxBodyBytes)
{
    /// <summary>
    /// The seconds a call may take.
    /// </summary>
    private const int DeadlineSeconds = 30;

    /// <summary>
    /// The size of an answer the plugin reads at most, in bytes (8 MiB): a page of 200 full servers carries a screen
    /// capture each.
    /// </summary>
    private const int BodyBytes = 8 * 1024 * 1024;

    /// <summary>
    /// Gets the limits a provider uses.
    /// </summary>
    public static VirtFusionLimits Default { get; } = new(TimeSpan.FromSeconds(DeadlineSeconds), BodyBytes);
}
