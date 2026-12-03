using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A group of templates a package may be built with.
/// </summary>
internal sealed class VirtFusionTemplateGroupWire
{
    /// <summary>
    /// Gets or sets the templates of the group.
    /// </summary>
    [JsonPropertyName("templates")]
    public List<VirtFusionTemplateRefWire>? Templates { get; set; }
}
