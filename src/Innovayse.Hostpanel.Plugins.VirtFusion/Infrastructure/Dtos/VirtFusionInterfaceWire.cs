using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A network interface of a server.
/// </summary>
internal sealed class VirtFusionInterfaceWire
{
    /// <summary>
    /// Gets or sets the kind of interface, <c>public</c> for the public one.
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>
    /// Gets or sets whether the interface is enabled.
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the position of the interface.
    /// </summary>
    [JsonPropertyName("order")]
    public int? Order { get; set; }

    /// <summary>
    /// Gets or sets the IPv4 addresses of the interface.
    /// </summary>
    [JsonPropertyName("ipv4")]
    public List<VirtFusionIpv4Wire>? Ipv4 { get; set; }
}
