using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The value of the answer of a password reset.
/// </summary>
internal sealed class VirtFusionPasswordResetWire
{
    /// <summary>
    /// Gets or sets the id of the queued task.
    /// </summary>
    [JsonPropertyName("queueId")]
    public int? QueueId { get; set; }

    /// <summary>
    /// Gets or sets the password that will be set; a secret.
    /// </summary>
    [JsonPropertyName("expectedPassword")]
    public string? ExpectedPassword { get; set; }

    /// <summary>
    /// Describes the record without its members, which hold a secret or personal data.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "VirtFusionPasswordResetWire { *** }";
    }
}
