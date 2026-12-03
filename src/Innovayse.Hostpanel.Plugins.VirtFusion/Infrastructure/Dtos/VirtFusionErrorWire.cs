using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The shape of a VirtFusion error body: <c>{"msg": ...}</c> or <c>{"errors": ...}</c>. Only whether a member is present is read; its words never are.
/// </summary>
internal sealed class VirtFusionErrorWire
{
    /// <summary>
    /// Gets or sets the message of an error that has one; never read for its words.
    /// </summary>
    [JsonPropertyName("msg")]
    public string? Msg { get; set; }

    /// <summary>
    /// Gets or sets the list or map of validation errors; never read for its words.
    /// </summary>
    [JsonPropertyName("errors")]
    public System.Text.Json.JsonElement? Errors { get; set; }
}
