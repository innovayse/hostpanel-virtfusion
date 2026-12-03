namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;

/// <summary>
/// The names and fixed values of the query arguments the plugin sends.
/// </summary>
internal static class VirtFusionQuery
{
    /// <summary>
    /// The page size of a paged list.
    /// </summary>
    public const string Results = "results";

    /// <summary>
    /// The page number of a paged list.
    /// </summary>
    public const string Page = "page";

    /// <summary>
    /// The filter of the template list on enabled templates.
    /// </summary>
    public const string Enabled = "enabled";

    /// <summary>
    /// The switch that matches a user path value against relation strings.
    /// </summary>
    public const string RelationString = "relStr";

    /// <summary>
    /// The value of a boolean argument that is on.
    /// </summary>
    public const string True = "true";
}
