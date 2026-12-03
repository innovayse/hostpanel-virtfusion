namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The rule for a server name. VirtFusion documents names of 3 to 60 characters (<c>PUT /servers/{id}/modify/name</c>).
/// The plugin also refuses surrounding spaces and control characters, because the name is the key a repeated create
/// is matched on, and two names that look alike must not both be possible.
/// </summary>
public static class VirtFusionNames
{
    /// <summary>
    /// The shortest name VirtFusion accepts, in characters.
    /// </summary>
    public const int MinLength = 3;

    /// <summary>
    /// The longest name VirtFusion accepts, in characters.
    /// </summary>
    public const int MaxLength = 60;

    /// <summary>
    /// Tells whether a name can be given to a server.
    /// </summary>
    /// <param name="name">The name the host chose.</param>
    /// <returns><see langword="true"/> for a name of 3 to 60 characters without surrounding spaces or control characters.</returns>
    public static bool IsValid(string? name)
    {
        return name is { Length: >= MinLength and <= MaxLength }
            && name.Trim().Length == name.Length
            && !name.Any(char.IsControl);
    }
}
