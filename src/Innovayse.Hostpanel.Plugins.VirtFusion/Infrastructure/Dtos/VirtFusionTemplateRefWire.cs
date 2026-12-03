using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A template of a template group; only its id is read.
/// </summary>
internal sealed class VirtFusionTemplateRefWire
{
    /// <summary>
    /// Gets or sets the template id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }
}
