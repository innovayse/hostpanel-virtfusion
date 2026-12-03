namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// A root password VirtFusion generated: the one a build answers, or the one a password reset will set. It is a
/// secret, so <see cref="ToString"/> never shows it.
/// </summary>
/// <param name="Value">The password.</param>
public sealed record VirtFusionGeneratedPassword(string Value)
{
    /// <summary>
    /// Describes the password without showing it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return "VirtFusionGeneratedPassword { Value = *** }";
    }
}
