using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A server of the list of a user's servers (<c>GET /servers/user/{userId}</c>).
/// </summary>
internal sealed class VirtFusionUserServerWire
{
    /// <summary>
    /// Gets or sets the server id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the server name; empty before the server is named.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the state word.
    /// </summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }

    /// <summary>
    /// Gets or sets whether the server is suspended.
    /// </summary>
    [JsonPropertyName("suspended")]
    public bool Suspended { get; set; }

    /// <summary>
    /// Gets or sets the memory, storage and CPU cores.
    /// </summary>
    [JsonPropertyName("resources")]
    public VirtFusionResourcesWire? Resources { get; set; }
}
