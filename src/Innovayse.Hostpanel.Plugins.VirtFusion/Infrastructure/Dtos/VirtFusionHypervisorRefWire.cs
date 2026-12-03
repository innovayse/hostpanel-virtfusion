using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of the hypervisor of a server the plugin reads.
/// </summary>
internal sealed class VirtFusionHypervisorRefWire
{
    /// <summary>
    /// Gets or sets the hypervisor group of the hypervisor.
    /// </summary>
    [JsonPropertyName("groupId")]
    public int? GroupId { get; set; }
}
