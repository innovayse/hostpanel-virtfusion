namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The relation string that links a VirtFusion user to a Hostpanel client: <c>hostpanel-</c> followed by the client
/// reference. VirtFusion keeps relation strings unique and finds a user by one
/// (<c>GET /users/{relation}/byExtRelation?relStr=true</c>), so the client of a create always maps to the same user. The
/// prefix keeps the plugin's strings apart from those another integration wrote. The reference is limited to letters,
/// digits, hyphens and underscores, so the string is safe as a path segment and cannot become a dot segment.
/// </summary>
public static class VirtFusionRelations
{
    /// <summary>
    /// The prefix of every relation string the plugin writes.
    /// </summary>
    public const string Prefix = "hostpanel-";

    /// <summary>
    /// The longest client reference the plugin turns into a relation string, in characters.
    /// </summary>
    public const int MaxReferenceLength = 100;

    /// <summary>
    /// Builds the relation string of a client.
    /// </summary>
    /// <param name="clientReference">The host's reference of the client.</param>
    /// <returns>The relation string, or <see langword="null"/> when the reference is empty, too long or holds a character outside the allowed set.</returns>
    public static string? For(string? clientReference)
    {
        if (string.IsNullOrEmpty(clientReference)
            || clientReference.Length > MaxReferenceLength
            || !clientReference.All(IsAllowed))
        {
            return null;
        }

        return Prefix + clientReference;
    }

    /// <summary>
    /// Finds the relation string the plugin wrote among those of a user.
    /// </summary>
    /// <param name="relations">The relation strings of the user, in the order VirtFusion lists them.</param>
    /// <returns>The first string that carries the plugin's prefix and a valid reference, or <see langword="null"/>.</returns>
    public static string? FindOwn(IEnumerable<string> relations)
    {
        return relations.FirstOrDefault(
            relation => relation.StartsWith(Prefix, StringComparison.Ordinal)
                && For(relation[Prefix.Length..]) == relation);
    }

    /// <summary>
    /// Tells whether a character may appear in a client reference.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, a hyphen or an underscore.</returns>
    private static bool IsAllowed(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '-' or '_';
    }
}
