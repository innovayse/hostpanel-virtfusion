using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// An SSH key of a user.
/// </summary>
internal sealed class VirtFusionSshKeyWire
{
    /// <summary>
    /// Gets or sets the key id.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the public key text; absent in the answer of an add.
    /// </summary>
    [JsonPropertyName("publicKey")]
    public string? PublicKey { get; set; }
}
