using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

/// <summary>
/// The reply bodies of the stub Control Server. Each file in <c>Samples/</c> is an example copied verbatim from the
/// VirtFusion API documentation (docs.virtfusion.com/api), named after what it answers. A test that needs a member to
/// line up with its scenario, such as the id of a server it just created, changes that one member with
/// <see cref="Edit"/> and leaves the rest of the documented body as it is.
/// </summary>
internal static class VirtFusionSamples
{
    /// <summary>A full server, <c>GET /servers/{serverId}</c>: id 69, owner 1, group 2, state <c>complete</c>, not suspended.</summary>
    public const string Server = "server";

    /// <summary>The answer of <c>POST /servers</c>: id 70, owner 1, group 1, unnamed, state <c>allocated</c>.</summary>
    public const string ServerCreated = "server-created";

    /// <summary>The answer of <c>POST /servers/{serverId}/build</c>: id 9, state <c>queued</c>, with <c>decryptedPassword</c>.</summary>
    public const string ServerBuilt = "server-built";

    /// <summary>The answer of <c>GET /servers/user/{userId}</c>: one server, id 9, named <c>server 1</c>.</summary>
    public const string UserServers = "user-servers";

    /// <summary>The answer of <c>GET /servers</c>: page 1 of 2, 27 servers in all.</summary>
    public const string ServersPage = "servers-page";

    /// <summary>The answer of <c>GET /packages</c>: packages 1, 2 and 3, all enabled.</summary>
    public const string Packages = "packages";

    /// <summary>The answer of <c>GET /media/templates</c>: template 12, one page.</summary>
    public const string Templates = "templates";

    /// <summary>The answer of <c>GET /media/templates/fromServerPackageSpec/{packageId}</c>.</summary>
    public const string PackageTemplates = "package-templates";

    /// <summary>The answer of <c>GET /servers/{serverId}/traffic</c>: two periods, decimal gigabytes.</summary>
    public const string Traffic = "traffic";

    /// <summary>The answer of <c>GET /compute/hypervisors/groups</c>: groups 1 (default), 2 and 3.</summary>
    public const string HypervisorGroups = "hypervisor-groups";

    /// <summary>The answer of <c>GET /users/{userId}</c>: user 3 with the relation string <c>acct-1</c>.</summary>
    public const string User = "user";

    /// <summary>The answer of <c>POST /users</c>: user 2, with its generated panel password.</summary>
    public const string UserCreated = "user-created";

    /// <summary>The answer of a power action: the queue reference.</summary>
    public const string Queued = "queued";

    /// <summary>The answer of <c>POST /servers/{serverId}/resetPassword</c>.</summary>
    public const string ResetPassword = "reset-password";

    /// <summary>The answer of <c>POST /users/{extRelationId}/serverAuthenticationTokens/{serverId}</c>.</summary>
    public const string AuthenticationTokens = "authentication-tokens";

    /// <summary>The answer of <c>GET /ssh_keys/user/{userId}</c>.</summary>
    public const string SshKeys = "ssh-keys";

    /// <summary>The answer of <c>POST /ssh_keys</c>.</summary>
    public const string SshKeyAdded = "ssh-key-added";

    /// <summary>The 404 body of a server endpoint.</summary>
    public const string ServerNotFound = "server-not-found";

    /// <summary>The 423 body of a delete in Do Not Disturb mode.</summary>
    public const string DoNotDisturb = "do-not-disturb";

    /// <summary>The 423 body of a server with tasks pending.</summary>
    public const string PendingTasks = "pending-tasks";

    /// <summary>The 409 body of a suspend of a suspended server.</summary>
    public const string AlreadySuspended = "server-already-suspended";

    /// <summary>The 409 body of an unsuspend of a server that is not suspended.</summary>
    public const string NotSuspended = "server-not-suspended";

    /// <summary>The 422 body of a refused server create.</summary>
    public const string CreateRejected = "create-rejected";

    /// <summary>The 404 body of a user lookup.</summary>
    public const string UserNotFound = "user-not-found";

    /// <summary>The 409 body of a user create whose email address is taken.</summary>
    public const string EmailExists = "email-exists";

    /// <summary>The 422 body of login tokens without a commercial licence.</summary>
    public const string NotCommercial = "not-commercial";

    /// <summary>The 429 body of the failed-authentication limit.</summary>
    public const string RateLimited = "rate-limited";

    /// <summary>The 422 body of a refused rename.</summary>
    public const string NameInvalid = "name-invalid";

    /// <summary>The answer of a package change.</summary>
    public const string PackageChanged = "package-changed";

    /// <summary>
    /// Reads a sample as the documentation gives it.
    /// </summary>
    /// <param name="name">The sample, one of the constants of this class.</param>
    /// <returns>The JSON text.</returns>
    public static string Text(string name)
    {
        return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", name + ".json"));
    }

    /// <summary>
    /// Reads a sample and changes members of it for a scenario.
    /// </summary>
    /// <param name="name">The sample, one of the constants of this class.</param>
    /// <param name="change">The change, made on the parsed document.</param>
    /// <returns>The changed JSON text.</returns>
    public static string Edit(string name, Action<JsonNode> change)
    {
        var document = JsonNode.Parse(Text(name))!;
        change(document);
        return document.ToJsonString();
    }

    /// <summary>
    /// Reads the server sample and gives it an id, a name and a state.
    /// </summary>
    /// <param name="name">The sample: <see cref="Server"/>, <see cref="ServerCreated"/> or <see cref="ServerBuilt"/>.</param>
    /// <param name="id">The server id.</param>
    /// <param name="serverName">The server name, or <see langword="null"/> to keep the documented one.</param>
    /// <param name="state">The state word, or <see langword="null"/> to keep the documented one.</param>
    /// <param name="suspended">Whether the server is suspended, or <see langword="null"/> to keep the documented value.</param>
    /// <returns>The JSON text.</returns>
    public static string ServerWith(string name, int id, string? serverName = null, string? state = null, bool? suspended = null)
    {
        return Edit(name, document =>
        {
            var data = document["data"]!;
            data["id"] = id;
            if (serverName is not null)
            {
                data["name"] = serverName;
            }

            if (state is not null)
            {
                data["state"] = state;
            }

            if (suspended is not null)
            {
                data["suspended"] = suspended.Value;
            }
        });
    }
}
