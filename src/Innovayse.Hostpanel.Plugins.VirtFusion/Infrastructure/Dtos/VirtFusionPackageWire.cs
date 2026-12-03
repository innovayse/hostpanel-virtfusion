using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of a package the plugin reads.
/// </summary>
internal sealed class VirtFusionPackageWire
{
    /// <summary>
    /// Gets or sets the package id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the package name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets whether the package is enabled.
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the memory in MB.
    /// </summary>
    [JsonPropertyName("memory")]
    public int? Memory { get; set; }

    /// <summary>
    /// Gets or sets the primary storage in GB.
    /// </summary>
    [JsonPropertyName("primaryStorage")]
    public int? PrimaryStorage { get; set; }

    /// <summary>
    /// Gets or sets the number of CPU cores.
    /// </summary>
    [JsonPropertyName("cpuCores")]
    public int? CpuCores { get; set; }
}
