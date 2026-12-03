using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of a user the plugin reads. The name and the email address are not read.
/// </summary>
internal sealed class VirtFusionUserWire
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the relation strings the user is linked by.
    /// </summary>
    [JsonPropertyName("relationStrs")]
    public List<string>? RelationStrs { get; set; }
}
