namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The server the plugin asks VirtFusion to create (<c>POST /servers</c>). Every resource comes from the package; the
/// plugin overrides none of them.
/// </summary>
/// <param name="PackageId">The package, which is the plan the host chose.</param>
/// <param name="UserId">The VirtFusion user that owns the server.</param>
/// <param name="HypervisorGroupId">The hypervisor group the server is placed in, which is the location.</param>
/// <param name="Ipv4Addresses">How many IPv4 addresses the server gets.</param>
public sealed record VirtFusionNewServer(int PackageId, int UserId, int HypervisorGroupId, int Ipv4Addresses);
