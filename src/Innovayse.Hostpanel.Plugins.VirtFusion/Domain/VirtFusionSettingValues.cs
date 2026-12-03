using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// Reads the values of the plugin settings. A value that cannot be read is reported as such, never replaced by a guess,
/// so a mistyped setting stops a create instead of building a server the operator did not ask for.
/// </summary>
public static class VirtFusionSettingValues
{
    /// <summary>
    /// The number of IPv4 addresses a new server gets when the setting is empty.
    /// </summary>
    public const int DefaultIpv4Addresses = 1;

    /// <summary>
    /// The most IPv4 addresses the setting may ask for. VirtFusion documents no maximum; the bound keeps a typing
    /// mistake from taking a whole block.
    /// </summary>
    public const int MaxIpv4Addresses = 16;

    /// <summary>
    /// Reads the number of IPv4 addresses a new server gets.
    /// </summary>
    /// <param name="value">The setting, or <see langword="null"/> or empty when it is not set.</param>
    /// <returns>
    /// The number, <see cref="DefaultIpv4Addresses"/> for an empty setting, or <see langword="null"/> when the value is
    /// not a whole number from 0 to <see cref="MaxIpv4Addresses"/>.
    /// </returns>
    public static int? Ipv4Addresses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultIpv4Addresses;
        }

        var parsed = int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var count);
        return parsed && count <= MaxIpv4Addresses ? count : null;
    }

    /// <summary>
    /// Reads the hypervisor group setting.
    /// </summary>
    /// <param name="value">The setting, or <see langword="null"/> or empty when it is not set.</param>
    /// <param name="groupId">The group id, or 0 when the setting is empty.</param>
    /// <returns>
    /// <see langword="true"/> for an empty setting or a valid id; <see langword="false"/> for anything else.
    /// </returns>
    public static bool TryReadGroup(string? value, out int groupId)
    {
        groupId = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return VirtFusionReferences.TryParse(value.Trim(), out groupId);
    }
}
