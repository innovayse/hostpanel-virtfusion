using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The resources of a server.
/// </summary>
internal sealed class VirtFusionResourcesWire
{
    /// <summary>
    /// Gets or sets the memory in MB.
    /// </summary>
    [JsonPropertyName("memory")]
    public int? Memory { get; set; }

    /// <summary>
    /// Gets or sets the primary storage in GB.
    /// </summary>
    [JsonPropertyName("storage")]
    public int? Storage { get; set; }

    /// <summary>
    /// Gets or sets the number of CPU cores.
    /// </summary>
    [JsonPropertyName("cpuCores")]
    public int? CpuCores { get; set; }
}
