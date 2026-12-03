using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The members of the settings of a server the plugin reads.
/// </summary>
internal sealed class VirtFusionServerSettingsWire
{
    /// <summary>
    /// Gets or sets the memory, storage and CPU cores of the server.
    /// </summary>
    [JsonPropertyName("resources")]
    public VirtFusionResourcesWire? Resources { get; set; }

    /// <summary>
    /// Gets or sets the generated root password, present in the answer of a build; a secret.
    /// </summary>
    [JsonPropertyName("decryptedPassword")]
    public string? DecryptedPassword { get; set; }

    /// <summary>
    /// Describes the record without its members, which hold a secret or personal data.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "VirtFusionServerSettingsWire { *** }";
    }
}
