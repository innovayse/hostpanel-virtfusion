using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;

/// <summary>
/// The paths of the VirtFusion API calls the plugin makes, below <c>/api/v1/</c>, as VirtFusion documents them. Ids are
/// written in invariant decimal; a relation string is escaped as one path segment.
/// </summary>
internal static class VirtFusionPaths
{
    /// <summary>
    /// The connection test.
    /// </summary>
    public const string Connect = "connect";

    /// <summary>
    /// The server collection: the paged list and the create.
    /// </summary>
    public const string Servers = "servers";

    /// <summary>
    /// The user collection, for the create.
    /// </summary>
    public const string Users = "users";

    /// <summary>
    /// The SSH key collection, for adding a key.
    /// </summary>
    public const string SshKeys = "ssh_keys";

    /// <summary>
    /// The package collection.
    /// </summary>
    public const string Packages = "packages";

    /// <summary>
    /// The operating system template collection.
    /// </summary>
    public const string Templates = "media/templates";

    /// <summary>
    /// The hypervisor group collection.
    /// </summary>
    public const string HypervisorGroups = "compute/hypervisors/groups";

    /// <summary>
    /// The action segment of a build.
    /// </summary>
    public const string Build = "build";

    /// <summary>
    /// The action segment of a rename.
    /// </summary>
    public const string Rename = "modify/name";

    /// <summary>
    /// The action segment of a suspension.
    /// </summary>
    public const string Suspend = "suspend";

    /// <summary>
    /// The action segment of the end of a suspension.
    /// </summary>
    public const string Unsuspend = "unsuspend";

    /// <summary>
    /// The action segment of a password reset.
    /// </summary>
    public const string ResetPassword = "resetPassword";

    /// <summary>
    /// The action segment of the traffic statistics.
    /// </summary>
    public const string Traffic = "traffic";

    /// <summary>
    /// The action segment of a boot.
    /// </summary>
    public const string PowerBoot = "power/boot";

    /// <summary>
    /// The action segment of a graceful shutdown.
    /// </summary>
    public const string PowerShutdown = "power/shutdown";

    /// <summary>
    /// The action segment of a power off.
    /// </summary>
    public const string PowerOff = "power/poweroff";

    /// <summary>
    /// The action segment of a restart.
    /// </summary>
    public const string PowerRestart = "power/restart";

    /// <summary>
    /// Builds the path of a server.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <returns>The path.</returns>
    public static string Server(int serverId)
    {
        return Servers + "/" + Id(serverId);
    }

    /// <summary>
    /// Builds the path of an action on a server.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="action">The action segment, one of the constants of this class.</param>
    /// <returns>The path.</returns>
    public static string ServerAction(int serverId, string action)
    {
        return Server(serverId) + "/" + action;
    }

    /// <summary>
    /// Builds the path of a package change.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="packageId">The package id.</param>
    /// <returns>The path.</returns>
    public static string ServerPackage(int serverId, int packageId)
    {
        return Server(serverId) + "/package/" + Id(packageId);
    }

    /// <summary>
    /// Builds the path of the servers of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The path.</returns>
    public static string UserServers(int userId)
    {
        return Servers + "/user/" + Id(userId);
    }

    /// <summary>
    /// Builds the path of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The path.</returns>
    public static string User(int userId)
    {
        return Users + "/" + Id(userId);
    }

    /// <summary>
    /// Builds the path of the user a relation string links.
    /// </summary>
    /// <param name="relation">The relation string.</param>
    /// <returns>The path.</returns>
    public static string UserByRelation(string relation)
    {
        return Users + "/" + Uri.EscapeDataString(relation) + "/byExtRelation";
    }

    /// <summary>
    /// Builds the path of the login tokens of a user for a server.
    /// </summary>
    /// <param name="relation">The relation string of the user.</param>
    /// <param name="serverId">The server id.</param>
    /// <returns>The path.</returns>
    public static string ServerLoginTokens(string relation, int serverId)
    {
        return Users + "/" + Uri.EscapeDataString(relation) + "/serverAuthenticationTokens/" + Id(serverId);
    }

    /// <summary>
    /// Builds the path of the SSH keys of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The path.</returns>
    public static string UserSshKeys(int userId)
    {
        return SshKeys + "/user/" + Id(userId);
    }

    /// <summary>
    /// Builds the path of the templates a package may be built with.
    /// </summary>
    /// <param name="packageId">The package id.</param>
    /// <returns>The path.</returns>
    public static string PackageTemplates(int packageId)
    {
        return Templates + "/fromServerPackageSpec/" + Id(packageId);
    }

    /// <summary>
    /// Writes an id in invariant decimal.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The id as text.</returns>
    private static string Id(int id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }
}
