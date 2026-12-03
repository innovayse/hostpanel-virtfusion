namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// A single-use address that signs the server's owner into the VirtFusion client area and opens the server, where the
/// console is (<c>POST /users/{extRelationId}/serverAuthenticationTokens/{serverId}</c>). The address holds the login
/// tokens, so it is a secret and <see cref="ToString"/> never shows it.
/// </summary>
/// <param name="Address">The absolute address on the Control Server.</param>
/// <param name="ExpiresAt">When the tokens expire, or <see langword="null"/> when the answer does not say.</param>
public sealed record VirtFusionConsoleLink(Uri Address, DateTimeOffset? ExpiresAt)
{
    /// <summary>
    /// Describes the link without its address.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"VirtFusionConsoleLink {{ Address = ***, ExpiresAt = {ExpiresAt:O} }}";
    }
}
