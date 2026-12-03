namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;

/// <summary>
/// The power actions the plugin queues on a server, each its own documented endpoint below
/// <c>/servers/{serverId}/power/</c>. The values start at 1 and are never renumbered.
/// </summary>
public enum VirtFusionPowerAction
{
    /// <summary>
    /// Boot the server (<c>power/boot</c>).
    /// </summary>
    Boot = 1,

    /// <summary>
    /// Power the server off at once, without asking the guest (<c>power/poweroff</c>).
    /// </summary>
    PowerOff = 2,

    /// <summary>
    /// Restart the server (<c>power/restart</c>).
    /// </summary>
    Restart = 3,

    /// <summary>
    /// Ask the guest to shut down gracefully (<c>power/shutdown</c>).
    /// </summary>
    Shutdown = 4,
}
