using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// Reads and writes the numeric ids VirtFusion uses for servers, packages, templates and hypervisor groups. The
/// provisioning reference of a server is its id written in decimal. Only the canonical form is accepted: digits only,
/// no sign, no leading zero, no space, and greater than zero, so one server has exactly one reference.
/// </summary>
public static class VirtFusionReferences
{
    /// <summary>
    /// Writes an id the way the plugin hands it to the host.
    /// </summary>
    /// <param name="id">The id, greater than zero.</param>
    /// <returns>The id in decimal.</returns>
    public static string Format(int id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads an id in its canonical form.
    /// </summary>
    /// <param name="value">The text, possibly <see langword="null"/>.</param>
    /// <param name="id">The id, or 0 when the text is not one.</param>
    /// <returns><see langword="true"/> when the text is the canonical form of an id greater than zero.</returns>
    public static bool TryParse(string? value, out int id)
    {
        id = 0;
        if (string.IsNullOrEmpty(value)
            || !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            || parsed <= 0
            || Format(parsed) != value)
        {
            return false;
        }

        id = parsed;
        return true;
    }
}
