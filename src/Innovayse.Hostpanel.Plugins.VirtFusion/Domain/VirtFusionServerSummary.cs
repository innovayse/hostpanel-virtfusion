namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// A server as a list shows it: the paged server list (<c>GET /servers</c>) or the servers of a user
/// (<c>GET /servers/user/{userId}</c>). The paged list has no state and no resources, so those are
/// <see langword="null"/> there.
/// </summary>
/// <param name="Id">The server id, greater than zero.</param>
/// <param name="Name">The server name; empty for a server that was created and not yet named.</param>
/// <param name="State">The <c>state</c> word, or <see langword="null"/> when the list has none.</param>
/// <param name="Suspended">Whether the server is suspended.</param>
/// <param name="MemoryMb">The memory in MB, or <see langword="null"/>.</param>
/// <param name="StorageGb">The primary storage in GB, or <see langword="null"/>.</param>
/// <param name="CpuCores">The number of CPU cores, or <see langword="null"/>.</param>
public sealed record VirtFusionServerSummary(
    int Id,
    string Name,
    string? State,
    bool Suspended,
    int? MemoryMb,
    int? StorageGb,
    int? CpuCores)
{
    /// <summary>
    /// Gets the provisioning reference of the server.
    /// </summary>
    public string Reference => VirtFusionReferences.Format(Id);

    /// <summary>
    /// Gets whether the server was created and has not been asked to build yet.
    /// </summary>
    public bool IsAwaitingBuild => VirtFusionServerStates.IsAwaitingBuild(State);
}
