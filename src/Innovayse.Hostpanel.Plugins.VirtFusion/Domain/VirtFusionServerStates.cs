namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The words of the <c>state</c> member of a server that the plugin acts on. VirtFusion does not document the full list;
/// its examples show <c>allocated</c> for a server that was created and not yet built, and <c>queued</c>,
/// <c>complete</c> and <c>failed</c> after a build was asked for. The plugin reads one word only, by its exact
/// spelling: a server is waiting for its build when its state is <c>allocated</c>. Any other word means a build was
/// asked for.
/// </summary>
public static class VirtFusionServerStates
{
    /// <summary>
    /// The state of a server that was created and has not been asked to build.
    /// </summary>
    public const string Allocated = "allocated";

    /// <summary>
    /// Tells whether a server is still waiting for its build.
    /// </summary>
    /// <param name="state">The <c>state</c> member, possibly <see langword="null"/>.</param>
    /// <returns><see langword="true"/> only for the exact word <c>allocated</c>.</returns>
    public static bool IsAwaitingBuild(string? state)
    {
        return string.Equals(state, Allocated, StringComparison.Ordinal);
    }
}
