using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The network of a server.
/// </summary>
internal sealed class VirtFusionNetworkWire
{
    /// <summary>
    /// Gets or sets the network interfaces.
    /// </summary>
    [JsonPropertyName("interfaces")]
    public List<VirtFusionInterfaceWire>? Interfaces { get; set; }
}
