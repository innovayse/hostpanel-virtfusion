using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A traffic block purchased for a period.
/// </summary>
internal sealed class VirtFusionTrafficBlockWire
{
    /// <summary>
    /// Gets or sets the traffic gigabytes the block adds.
    /// </summary>
    [JsonPropertyName("traffic")]
    public long Traffic { get; set; }
}
