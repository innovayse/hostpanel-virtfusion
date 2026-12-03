using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The body of a rename (<c>PUT /servers/{serverId}/modify/name</c>).
/// </summary>
internal sealed class VirtFusionRenameWire
{
    /// <summary>
    /// Gets or sets the new name.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}
