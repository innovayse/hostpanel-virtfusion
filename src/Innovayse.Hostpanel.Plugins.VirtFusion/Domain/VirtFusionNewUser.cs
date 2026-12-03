namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The user the plugin creates for a client that has none yet (<c>POST /users</c>). The name and the email address are
/// personal data, so <see cref="ToString"/> leaves them out.
/// </summary>
/// <param name="Name">The full name of the client; VirtFusion requires one.</param>
/// <param name="Email">The email address of the client; VirtFusion requires one and keeps it unique.</param>
/// <param name="RelationString">The relation string that links the user to the client, see <see cref="VirtFusionRelations"/>.</param>
public sealed record VirtFusionNewUser(string Name, string Email, string RelationString)
{
    /// <summary>
    /// Describes the user without its personal data.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"VirtFusionNewUser {{ RelationString = {RelationString}, Name = ***, Email = *** }}";
    }
}
