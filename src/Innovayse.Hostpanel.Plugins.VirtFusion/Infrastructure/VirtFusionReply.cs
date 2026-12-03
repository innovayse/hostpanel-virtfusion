using System.Net;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// The successful answer to a call, read completely within the limits. The body of a build or a password reset holds
/// the generated root password, so <see cref="ToString"/> never shows the body.
/// </summary>
/// <param name="Status">The HTTP status, always a success.</param>
/// <param name="Text">The body; empty for an answer without one.</param>
internal sealed record VirtFusionReply(HttpStatusCode Status, string Text)
{
    /// <summary>
    /// Describes the answer without its body.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"VirtFusionReply {{ Status = {(int)Status}, Text = *** }}";
    }
}
