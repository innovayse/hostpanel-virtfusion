namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// An SSH public key on a VirtFusion user's account (<c>GET /ssh_keys/user/{userId}</c>). A public key is not a secret.
/// </summary>
/// <param name="Id">The key id, greater than zero.</param>
/// <param name="PublicKey">The public key text, or empty when the answer has none.</param>
public sealed record VirtFusionSshKey(int Id, string PublicKey)
{
    /// <summary>
    /// Tells whether the key is the given public key. Surrounding white space is ignored, because a key pasted into a
    /// form often ends with a line break.
    /// </summary>
    /// <param name="publicKey">The public key text.</param>
    /// <returns><see langword="true"/> when both texts are equal apart from surrounding white space.</returns>
    public bool Holds(string publicKey)
    {
        return string.Equals(PublicKey.Trim(), publicKey.Trim(), StringComparison.Ordinal);
    }
}
