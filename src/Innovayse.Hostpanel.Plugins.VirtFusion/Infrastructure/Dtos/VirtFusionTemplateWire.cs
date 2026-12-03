using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of an operating system template the plugin reads.
/// </summary>
internal sealed class VirtFusionTemplateWire
{
    /// <summary>
    /// Gets or sets the template id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the template name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the variant, or <see langword="null"/>.
    /// </summary>
    [JsonPropertyName("variant")]
    public string? Variant { get; set; }
}
