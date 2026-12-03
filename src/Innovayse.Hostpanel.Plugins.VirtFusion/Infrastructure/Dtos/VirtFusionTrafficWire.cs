using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The value of the traffic statistics (<c>GET /servers/{serverId}/traffic</c>).
/// </summary>
internal sealed class VirtFusionTrafficWire
{
    /// <summary>
    /// Gets or sets the size of a traffic gigabyte in bytes; absent before VirtFusion 7.1.0.
    /// </summary>
    [JsonPropertyName("trafficBytesPerGb")]
    public long? TrafficBytesPerGb { get; set; }

    /// <summary>
    /// Gets or sets the monthly periods.
    /// </summary>
    [JsonPropertyName("monthly")]
    public List<VirtFusionTrafficMonthWire>? Monthly { get; set; }
}
