namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// A VirtFusion server package (<c>GET /packages</c>), which the plugin offers as a plan. The plan name the host keeps is
/// the package id in decimal, because an id never changes when an operator renames the package and two packages may
/// share a name.
/// </summary>
/// <param name="Id">The package id, greater than zero.</param>
/// <param name="Name">The name the operator gave the package.</param>
/// <param name="Enabled">Whether the package may be used for new servers.</param>
/// <param name="MemoryMb">The memory in MB, or <see langword="null"/>.</param>
/// <param name="StorageGb">The primary storage in GB, or <see langword="null"/>.</param>
/// <param name="CpuCores">The number of CPU cores, or <see langword="null"/>.</param>
public sealed record VirtFusionPackage(
    int Id,
    string Name,
    bool Enabled,
    int? MemoryMb,
    int? StorageGb,
    int? CpuCores)
{
    /// <summary>
    /// Gets the plan name the host keeps for the package.
    /// </summary>
    public string PlanName => VirtFusionReferences.Format(Id);

    /// <summary>
    /// Tells whether a server has exactly the resources of the package. VirtFusion does not report the package a server
    /// was created from, so this is how the plugin recognises a server its own earlier create left unnamed.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns><see langword="true"/> when memory, storage and CPU cores are all known and all equal.</returns>
    public bool Fits(VirtFusionServerSummary server)
    {
        return MemoryMb is not null
            && StorageGb is not null
            && CpuCores is not null
            && server.MemoryMb == MemoryMb
            && server.StorageGb == StorageGb
            && server.CpuCores == CpuCores;
    }
}
