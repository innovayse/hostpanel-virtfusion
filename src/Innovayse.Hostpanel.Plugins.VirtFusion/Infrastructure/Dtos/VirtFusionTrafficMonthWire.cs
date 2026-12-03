using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// One monthly traffic period.
/// </summary>
internal sealed class VirtFusionTrafficMonthWire
{
    /// <summary>
    /// Gets or sets the first second of the period, UTC, as <c>yyyy-MM-dd HH:mm:ss</c>.
    /// </summary>
    [JsonPropertyName("start")]
    public string? Start { get; set; }

    /// <summary>
    /// Gets or sets the last second of the period, UTC, as <c>yyyy-MM-dd HH:mm:ss</c>.
    /// </summary>
    [JsonPropertyName("end")]
    public string? End { get; set; }

    /// <summary>
    /// Gets or sets the bytes received and transmitted.
    /// </summary>
    [JsonPropertyName("total")]
    public long Total { get; set; }

    /// <summary>
    /// Gets or sets the allowance in traffic gigabytes; 0 means unlimited.
    /// </summary>
    [JsonPropertyName("limit")]
    public long Limit { get; set; }

    /// <summary>
    /// Gets or sets the traffic blocks purchased for the period.
    /// </summary>
    [JsonPropertyName("blocks")]
    public List<VirtFusionTrafficBlockWire>? Blocks { get; set; }
}
