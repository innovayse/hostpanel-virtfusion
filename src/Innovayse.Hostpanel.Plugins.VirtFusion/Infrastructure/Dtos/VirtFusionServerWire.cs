using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of a full server (<c>GET /servers/{serverId}</c>, and the answers of create and build) the plugin reads.
/// </summary>
internal sealed class VirtFusionServerWire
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
    /// Gets or sets the id of the user that owns the server.
    /// </summary>
    [JsonPropertyName("ownerId")]
    public int OwnerId { get; set; }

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
    /// Gets or sets the hypervisor the server runs on.
    /// </summary>
    [JsonPropertyName("hypervisor")]
    public VirtFusionHypervisorRefWire? Hypervisor { get; set; }

    /// <summary>
    /// Gets or sets the settings, with the resources and, in a build answer, the generated password.
    /// </summary>
    [JsonPropertyName("settings")]
    public VirtFusionServerSettingsWire? Settings { get; set; }

    /// <summary>
    /// Gets or sets the network interfaces.
    /// </summary>
    [JsonPropertyName("network")]
    public VirtFusionNetworkWire? Network { get; set; }
}
