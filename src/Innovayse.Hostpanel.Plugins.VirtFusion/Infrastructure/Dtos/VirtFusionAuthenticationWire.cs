using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The tokens of a login token request.
/// </summary>
internal sealed class VirtFusionAuthenticationWire
{
    /// <summary>
    /// Gets or sets the path and query on the Control Server that signs the user in; a secret.
    /// </summary>
    [JsonPropertyName("endpoint_complete")]
    public string? EndpointComplete { get; set; }

    /// <summary>
    /// Gets or sets when the tokens expire.
    /// </summary>
    [JsonPropertyName("expiry")]
    public VirtFusionExpiryWire? Expiry { get; set; }

    /// <summary>
    /// Describes the record without its members, which hold a secret or personal data.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "VirtFusionAuthenticationWire { *** }";
    }
}
