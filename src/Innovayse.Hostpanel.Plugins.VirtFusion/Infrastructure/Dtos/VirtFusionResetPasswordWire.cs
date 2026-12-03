using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The body of a password reset (<c>POST /servers/{serverId}/resetPassword</c>).
/// </summary>
internal sealed class VirtFusionResetPasswordWire
{
    /// <summary>
    /// Gets or sets the operating system user, <c>root</c>.
    /// </summary>
    [JsonPropertyName("user")]
    public string User { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether VirtFusion emails the password to the owner; the plugin sends <see langword="false"/>.
    /// </summary>
    [JsonPropertyName("sendMail")]
    public bool SendMail { get; set; }
}
