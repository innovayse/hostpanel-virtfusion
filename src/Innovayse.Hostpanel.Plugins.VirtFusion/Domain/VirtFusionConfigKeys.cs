namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The keys of the plugin settings declared in <c>plugin.json</c>, written once here so the manifest and the code
/// cannot drift apart. A key is never renamed in a release.
/// </summary>
public static class VirtFusionConfigKeys
{
    /// <summary>
    /// The id of the hypervisor group a server is created in when the host chose no location. Empty means the group the
    /// Control Server marks as its default.
    /// </summary>
    public const string HypervisorGroup = "hypervisorGroup";

    /// <summary>
    /// How many IPv4 addresses a new server gets, a whole number from 0 to <see cref="VirtFusionSettingValues.MaxIpv4Addresses"/>.
    /// Empty means <see cref="VirtFusionSettingValues.DefaultIpv4Addresses"/>.
    /// </summary>
    public const string Ipv4Addresses = "ipv4Addresses";
}
