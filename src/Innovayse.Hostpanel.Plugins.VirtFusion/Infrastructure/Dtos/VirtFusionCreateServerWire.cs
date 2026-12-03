using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The body of a server create (<c>POST /servers</c>).
/// </summary>
internal sealed class VirtFusionCreateServerWire
{
    /// <summary>
    /// Gets or sets the package id.
    /// </summary>
    [JsonPropertyName("packageId")]
    public int PackageId { get; set; }

    /// <summary>
    /// Gets or sets the owner's user id.
    /// </summary>
    [JsonPropertyName("userId")]
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the hypervisor group id; VirtFusion names the member <c>hypervisorId</c> and documents it as a group id.
    /// </summary>
    [JsonPropertyName("hypervisorId")]
    public int HypervisorId { get; set; }

    /// <summary>
    /// Gets or sets the number of IPv4 addresses.
    /// </summary>
    [JsonPropertyName("ipv4")]
    public int Ipv4 { get; set; }
}
