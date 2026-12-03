using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The value of the answer of a login token request.
/// </summary>
internal sealed class VirtFusionLoginTokensWire
{
    /// <summary>
    /// Gets or sets the tokens and where to use them.
    /// </summary>
    [JsonPropertyName("authentication")]
    public VirtFusionAuthenticationWire? Authentication { get; set; }
}
