using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// When login tokens expire.
/// </summary>
internal sealed class VirtFusionExpiryWire
{
    /// <summary>
    /// Gets or sets the moment, as ISO 8601 text.
    /// </summary>
    [JsonPropertyName("expires")]
    public string? Expires { get; set; }
}
