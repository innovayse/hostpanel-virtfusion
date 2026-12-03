namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The parts of a VirtFusion server (<c>GET /servers/{serverId}</c>, and the answers of create and build) that the
/// plugin acts on.
/// </summary>
/// <param name="Id">The server id, greater than zero; its decimal form is the provisioning reference.</param>
/// <param name="Name">The server name; empty for a server that was created and not yet named.</param>
/// <param name="OwnerId">The id of the VirtFusion user that owns the server.</param>
/// <param name="State">The <c>state</c> word, see <see cref="VirtFusionServerStates"/>.</param>
/// <param name="Suspended">Whether the server is suspended.</param>
/// <param name="HypervisorGroupId">The hypervisor group of the server's hypervisor, or <see langword="null"/> when the answer has none.</param>
/// <param name="Ipv4Address">The first enabled IPv4 address of the first enabled public interface, or <see langword="null"/>.</param>
/// <param name="MemoryMb">The memory of the server in MB, or <see langword="null"/>.</param>
/// <param name="StorageGb">The primary storage of the server in GB, or <see langword="null"/>.</param>
/// <param name="CpuCores">The number of CPU cores, or <see langword="null"/>.</param>
public sealed record VirtFusionServer(
    int Id,
    string Name,
    int OwnerId,
    string? State,
    bool Suspended,
    int? HypervisorGroupId,
    string? Ipv4Address,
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
