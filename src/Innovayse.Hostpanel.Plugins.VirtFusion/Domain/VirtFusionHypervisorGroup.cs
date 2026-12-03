namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// A hypervisor group (<c>GET /compute/hypervisors/groups</c>), which the plugin offers as a location. A create places
/// the server in a group and VirtFusion picks the hypervisor inside it.
/// </summary>
/// <param name="Id">The group id, greater than zero.</param>
/// <param name="Name">The name the operator gave the group.</param>
/// <param name="Enabled">Whether the group is enabled.</param>
/// <param name="IsDefault">Whether the Control Server marks the group as its default.</param>
public sealed record VirtFusionHypervisorGroup(int Id, string Name, bool Enabled, bool IsDefault)
{
    /// <summary>
    /// Gets the location id the host keeps for the group.
    /// </summary>
    public string LocationId => VirtFusionReferences.Format(Id);
}
