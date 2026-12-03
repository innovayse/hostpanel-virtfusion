using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The body of a user create (<c>POST /users</c>).
/// </summary>
internal sealed class VirtFusionCreateUserWire
{
    /// <summary>
    /// Gets or sets the full name; personal data.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address; personal data.
    /// </summary>
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the relation string.
    /// </summary>
    [JsonPropertyName("relStr")]
    public string RelStr { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether VirtFusion emails the credentials to the user; the plugin sends <see langword="false"/>.
    /// </summary>
    [JsonPropertyName("sendMail")]
    public bool SendMail { get; set; }

    /// <summary>
    /// Describes the record without its members, which hold a secret or personal data.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "VirtFusionCreateUserWire { *** }";
    }
}
