using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The body of a build (<c>POST /servers/{serverId}/build</c>).
/// </summary>
internal sealed class VirtFusionBuildWire
{
    /// <summary>
    /// Gets or sets the template id.
    /// </summary>
    [JsonPropertyName("operatingSystemId")]
    public int OperatingSystemId { get; set; }

    /// <summary>
    /// Gets or sets the server name.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SSH key ids, or <see langword="null"/> to send none.
    /// </summary>
    [JsonPropertyName("sshKeys")]
    public List<int>? SshKeys { get; set; }

    /// <summary>
    /// Gets or sets whether VirtFusion emails the login details to the owner; the plugin sends <see langword="false"/>.
    /// </summary>
    [JsonPropertyName("email")]
    public bool Email { get; set; }
}
