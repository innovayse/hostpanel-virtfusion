using System.Text.Json;
using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// How the plugin reads and writes VirtFusion's JSON. Member names match exactly, as the Wire records pin them with
/// <c>JsonPropertyName</c>, and a number is read from a number only, never from text, so an answer that only looks like
/// VirtFusion's is not taken for it. A member the plugin leaves empty is not written.
/// </summary>
internal static class VirtFusionJson
{
    /// <summary>
    /// The options every read and write uses.
    /// </summary>
    public static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
