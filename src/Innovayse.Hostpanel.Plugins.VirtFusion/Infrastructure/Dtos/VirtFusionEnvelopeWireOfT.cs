using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// The envelope most VirtFusion answers wrap their value in: <c>{"data": ...}</c>.
/// </summary>
/// <typeparam name="T">The shape of the value.</typeparam>
internal sealed class VirtFusionEnvelopeWire<T>
    where T : class
{
    /// <summary>
    /// Gets or sets the value, or <see langword="null"/> when the answer has none.
    /// </summary>
    [JsonPropertyName("data")]
    public T? Data { get; set; }
}
