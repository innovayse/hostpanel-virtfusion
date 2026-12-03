namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// The fixed parts of the address of a VirtFusion Control Server. The host name and an optional port come from the
/// server record the operator saved; everything below is VirtFusion's own.
/// </summary>
public static class VirtFusionConnectionDefaults
{
    /// <summary>
    /// The HTTPS port used when the server record names none.
    /// </summary>
    public const int Port = 443;

    /// <summary>
    /// The path of the API below the Control Server's address, without slashes at either end.
    /// </summary>
    public const string ApiRoot = "api/v1";
}
