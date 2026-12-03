using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// An IPv4 address of a network interface.
/// </summary>
internal sealed class VirtFusionIpv4Wire
{
    /// <summary>
    /// Gets or sets the address.
    /// </summary>
    [JsonPropertyName("address")]
    public string? Address { get; set; }

    /// <summary>
    /// Gets or sets whether the address is enabled.
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the position of the address.
    /// </summary>
    [JsonPropertyName("order")]
    public int? Order { get; set; }
}
