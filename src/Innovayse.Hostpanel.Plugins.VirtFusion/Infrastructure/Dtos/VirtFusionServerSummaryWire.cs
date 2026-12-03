using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A server of the paged server list (<c>GET /servers</c>, short form).
/// </summary>
internal sealed class VirtFusionServerSummaryWire
{
    /// <summary>
    /// Gets or sets the server id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the server name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets whether the server is suspended.
    /// </summary>
    [JsonPropertyName("suspended")]
    public bool Suspended { get; set; }
}
