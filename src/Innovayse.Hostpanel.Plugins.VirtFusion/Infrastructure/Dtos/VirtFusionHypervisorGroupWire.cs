using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of a hypervisor group the plugin reads.
/// </summary>
internal sealed class VirtFusionHypervisorGroupWire
{
    /// <summary>
    /// Gets or sets the group id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the group name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets whether the group is enabled.
    /// </summary>
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets whether the group is the default of the Control Server.
    /// </summary>
    [JsonPropertyName("default")]
    public bool Default { get; set; }
}
