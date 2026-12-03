namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;

/// <summary>
/// The labels of the calls, used in log lines and exception messages. A label names the call and nothing the caller
/// sent.
/// </summary>
internal static class VirtFusionOperations
{
    /// <summary>The connection test.</summary>
    public const string Connect = "connect";

    /// <summary>The paged server list.</summary>
    public const string ListServers = "list servers";

    /// <summary>The read of one server.</summary>
    public const string GetServer = "get server";

    /// <summary>The servers of a user.</summary>
    public const string ListUserServers = "list user servers";

    /// <summary>The create of a server.</summary>
    public const string CreateServer = "create server";

    /// <summary>The rename of a server.</summary>
    public const string RenameServer = "rename server";

    /// <summary>The build of a server.</summary>
    public const string BuildServer = "build server";

    /// <summary>The delete of a server.</summary>
    public const string DeleteServer = "delete server";

    /// <summary>A power action.</summary>
    public const string Power = "power action";

    /// <summary>A suspension.</summary>
    public const string Suspend = "suspend server";

    /// <summary>The end of a suspension.</summary>
    public const string Unsuspend = "unsuspend server";

    /// <summary>A root password reset.</summary>
    public const string ResetPassword = "reset root password";

    /// <summary>A package change.</summary>
    public const string ChangePackage = "change package";

    /// <summary>The traffic statistics.</summary>
    public const string Traffic = "get traffic";

    /// <summary>The user a relation string links.</summary>
    public const string FindUser = "find user";

    /// <summary>The read of one user.</summary>
    public const string GetUser = "get user";

    /// <summary>The create of a user.</summary>
    public const string CreateUser = "create user";

    /// <summary>The SSH keys of a user.</summary>
    public const string ListSshKeys = "list ssh keys";

    /// <summary>The add of an SSH key.</summary>
    public const string AddSshKey = "add ssh key";

    /// <summary>The login tokens of a console session.</summary>
    public const string LoginTokens = "create login tokens";

    /// <summary>The package list.</summary>
    public const string ListPackages = "list packages";

    /// <summary>The template list.</summary>
    public const string ListTemplates = "list templates";

    /// <summary>The templates of a package.</summary>
    public const string ListPackageTemplates = "list package templates";

    /// <summary>The hypervisor group list.</summary>
    public const string ListHypervisorGroups = "list hypervisor groups";
}
