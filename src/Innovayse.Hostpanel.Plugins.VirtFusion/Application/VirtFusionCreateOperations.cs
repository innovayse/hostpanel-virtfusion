using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application;

/// <summary>
/// Creates a server: finds or creates the VirtFusion user of the client, creates the server in a hypervisor group,
/// names it, and builds it from a template. The create is keyed on the server name the host chose and stored before the
/// first call, looked up among the servers of the client's user, so a repeat finds the earlier attempt and never pays
/// for a second server.
/// </summary>
/// <remarks>
/// <para>
/// VirtFusion has no label, tag or external id on a server, and <c>POST /servers</c> takes no name: a server is created
/// unnamed and named by a second call. A lost answer between the two leaves an unnamed server that has not been built.
/// The next attempt adopts it instead of creating another: an unnamed server of the same user that is waiting for its
/// build, has exactly the resources of the package and sits in the same hypervisor group is the earlier attempt. Such a
/// server can only come from an unfinished create, because the name is the first thing the plugin sets.
/// </para>
/// <para>
/// The template is checked against the package before anything is created, so an image the package does not offer is
/// refused without a paid server. VirtFusion generates the root password at the build and returns it in that answer
/// only; the requested password cannot be set. A repeat after the build answers <c>AlreadyApplied</c> without a
/// password and with <see cref="VirtualServerInstance.PasswordUnknown"/> set, so the host offers a reset.
/// </para>
/// </remarks>
internal sealed class VirtFusionCreateOperations
{
    /// <summary>
    /// The prefix of the display name of an SSH key the plugin adds, followed by the service id.
    /// </summary>
    private const string SshKeyNamePrefix = "hostpanel-service-";

    /// <summary>
    /// Structured logger; it receives only service, server, user and package ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public VirtFusionCreateOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Creates a server, or answers the one an earlier attempt created.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The client, the plan (a package id), the image (a template id), the name and the location.</param>
    /// <param name="groupSetting">The hypervisor group setting, or <see langword="null"/> when it is not set.</param>
    /// <param name="ipv4Setting">The IPv4 address count setting, or <see langword="null"/> when it is not set.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The server (<c>Succeeded</c>, or <c>AlreadyApplied</c> for an earlier attempt), or a refusal:
    /// <c>NameInvalid</c>, <c>PackageUnknown</c>, <c>ImageUnknown</c>, <c>AccessDenied</c>, or <c>Other</c> for a location
    /// that is not listed, a client that cannot be linked to a VirtFusion user, a setting that cannot be read, or a
    /// request VirtFusion rejects.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        string? groupSetting,
        string? ipv4Setting,
        CancellationToken ct)
    {
        if (!VirtFusionNames.IsValid(context.Name))
        {
            return Refused(PanelRefusalReason.NameInvalid);
        }

        if (!VirtFusionReferences.TryParse(context.Plan.Name, out var packageId))
        {
            return Refused(PanelRefusalReason.PackageUnknown);
        }

        if (!VirtFusionReferences.TryParse(context.ImageId, out var templateId))
        {
            return Refused(PanelRefusalReason.ImageUnknown);
        }

        var relation = VirtFusionRelations.For(context.Client.ClientReference);
        var ipv4 = VirtFusionSettingValues.Ipv4Addresses(ipv4Setting);
        if (relation is null || ipv4 is null)
        {
            _logger.LogWarning(
                "VirtFusion create for service {ServiceId} refused: the client reference or the IPv4 setting cannot be used.",
                context.Service.ServiceId);
            return Refused(PanelRefusalReason.Other);
        }

        var found = await api.FindUserAsync(relation, ct);
        if (found.Failure is { } lookupFailure && lookupFailure != VirtFusionFailure.NotFound)
        {
            return Refused(VirtFusionErrors.ToRefusal(lookupFailure));
        }

        var owner = found.Failure is null ? found.Value : null;
        IReadOnlyList<VirtFusionServerSummary> owned = [];
        if (owner is not null)
        {
            var listed = await api.ListUserServersAsync(owner.Id, ct);
            if (listed.Failure is { } listFailure)
            {
                return Refused(VirtFusionErrors.ToRefusal(listFailure));
            }

            owned = listed.Value;
            var named = owned.Where(server => string.Equals(server.Name, context.Name, StringComparison.Ordinal)).ToList();
            if (named.Count > 1)
            {
                _logger.LogWarning(
                    "VirtFusion create for service {ServiceId} refused: the user {UserId} holds the name on several servers.",
                    context.Service.ServiceId,
                    owner.Id);
                return Refused(PanelRefusalReason.NameInvalid);
            }

            if (named.Count == 1)
            {
                return await ResumeAsync(api, context, owner, named[0], templateId, ct);
            }
        }

        return await CreateNewAsync(api, context, owner, owned, packageId, templateId, relation, ipv4.Value, groupSetting, ct);
    }

    /// <summary>
    /// Builds the refusal of a create.
    /// </summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<VirtualServerInstance, PanelRefusalReason> Refused(PanelRefusalReason reason)
    {
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.Refused(reason);
    }

    /// <summary>
    /// Checks the catalogue, creates or adopts the server, names it and builds it.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create.</param>
    /// <param name="owner">The client's VirtFusion user, or <see langword="null"/> when the client has none yet.</param>
    /// <param name="owned">The servers the user owns; empty when there is no user.</param>
    /// <param name="packageId">The package id of the plan.</param>
    /// <param name="templateId">The template id of the image.</param>
    /// <param name="relation">The client's relation string.</param>
    /// <param name="ipv4">How many IPv4 addresses the server gets.</param>
    /// <param name="groupSetting">The hypervisor group setting.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateNewAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        VirtFusionUser? owner,
        IReadOnlyList<VirtFusionServerSummary> owned,
        int packageId,
        int templateId,
        string relation,
        int ipv4,
        string? groupSetting,
        CancellationToken ct)
    {
        var packages = await api.ListPackagesAsync(ct);
        if (packages.Failure is { } packagesFailure)
        {
            return Refused(VirtFusionErrors.ToRefusal(packagesFailure));
        }

        var package = packages.Value.FirstOrDefault(candidate => candidate.Id == packageId && candidate.Enabled);
        if (package is null)
        {
            return Refused(PanelRefusalReason.PackageUnknown);
        }

        var templates = await api.ListPackageTemplateIdsAsync(packageId, ct);
        if (templates.Failure is { } templatesFailure)
        {
            return templatesFailure == VirtFusionFailure.NotFound
                ? Refused(PanelRefusalReason.PackageUnknown)
                : Refused(VirtFusionErrors.ToRefusal(templatesFailure));
        }

        if (!templates.Value.Contains(templateId))
        {
            return Refused(PanelRefusalReason.ImageUnknown);
        }

        var group = await ResolveGroupAsync(api, context, groupSetting, ct);
        if (group.Value is not { } chosen)
        {
            return Refused(group.Reason ?? PanelRefusalReason.Other);
        }

        if (owner is null)
        {
            var created = await CreateOwnerAsync(api, context, relation, ct);
            if (created.Value is not { } linked)
            {
                return Refused(created.Reason ?? PanelRefusalReason.Other);
            }

            owner = linked;
        }

        var groupId = chosen.Id;
        var adopted = await AdoptAsync(api, context, owned, package, groupId, ct);
        int serverId;
        if (adopted is { } earlier)
        {
            serverId = earlier;
        }
        else
        {
            var made = await api.CreateServerAsync(
                new VirtFusionNewServer(packageId, owner.Id, groupId, ipv4),
                ct);
            switch (made.Failure)
            {
                case null:
                    serverId = made.Value.Id;
                    _logger.LogInformation(
                        "VirtFusion server {ServerId} created for service {ServiceId} on package {PackageId}.",
                        serverId,
                        context.Service.ServiceId,
                        packageId);
                    break;
                case VirtFusionFailure.Conflict:
                    // VirtFusion documents 409 as "could not be confirmed, rolled back": nothing exists, a retry is safe.
                    throw new VirtFusionApiException(
                        VirtFusionApiFailureKind.Unsettled,
                        "create server: the Control Server rolled the creation back");
                case VirtFusionFailure.Rejected:
                    _logger.LogWarning(
                        "VirtFusion refused to create a server for service {ServiceId} on package {PackageId} (HTTP 422).",
                        context.Service.ServiceId,
                        packageId);
                    return Refused(PanelRefusalReason.Other);
                default:
                    return Refused(VirtFusionErrors.ToRefusal(made.Failure.Value));
            }
        }

        var renamed = await api.RenameServerAsync(serverId, context.Name, ct);
        if (renamed.Failure is { } renameFailure)
        {
            return renameFailure == VirtFusionFailure.Rejected
                ? Refused(PanelRefusalReason.NameInvalid)
                : Refused(VirtFusionErrors.ToRefusal(renameFailure));
        }

        return await BuildAsync(api, context, owner, serverId, templateId, false, ct);
    }

    /// <summary>
    /// Continues an earlier attempt the name was found on: it builds a server that is still waiting for its build, and
    /// answers a server that was already built without its password.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create.</param>
    /// <param name="owner">The client's VirtFusion user.</param>
    /// <param name="earlier">The server that holds the name.</param>
    /// <param name="templateId">The template id of the image.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> with the server, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> ResumeAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        VirtFusionUser owner,
        VirtFusionServerSummary earlier,
        int templateId,
        CancellationToken ct)
    {
        _logger.LogInformation(
            "VirtFusion create for service {ServiceId} found its earlier server {ServerId}.",
            context.Service.ServiceId,
            earlier.Id);
        if (earlier.IsAwaitingBuild)
        {
            return await BuildAsync(api, context, owner, earlier.Id, templateId, true, ct);
        }

        return await AnswerBuiltAsync(api, earlier.Id, ct);
    }

    /// <summary>
    /// Answers a server whose build was already asked for: its reference and address, no password, and the mark that the
    /// password is unknown.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> with the server.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server vanished.</exception>
    private static async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> AnswerBuiltAsync(
        IVirtFusionApi api,
        int serverId,
        CancellationToken ct)
    {
        var server = await api.GetServerAsync(serverId, ct);
        if (server.Failure is { } failure)
        {
            return Refused(VirtFusionErrors.ToRefusal(failure));
        }

        var instance = new VirtualServerInstance(server.Value.Reference, server.Value.Ipv4Address, null, null)
        {
            PasswordUnknown = true,
        };
        return ValueResult<VirtualServerInstance, PanelRefusalReason>.AlreadyDone(instance);
    }

    /// <summary>
    /// Installs the SSH key, if any, and builds the server.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create.</param>
    /// <param name="owner">The client's VirtFusion user.</param>
    /// <param name="serverId">The server id.</param>
    /// <param name="templateId">The template id.</param>
    /// <param name="earlierAttempt">Whether the server comes from an earlier attempt, which makes the answer <c>AlreadyApplied</c>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server with its generated root password, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is busy.</exception>
    private async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> BuildAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        VirtFusionUser owner,
        int serverId,
        int templateId,
        bool earlierAttempt,
        CancellationToken ct)
    {
        IReadOnlyList<int> keyIds = [];
        if (!string.IsNullOrWhiteSpace(context.SshPublicKey))
        {
            var key = await EnsureSshKeyAsync(api, context, owner, context.SshPublicKey, ct);
            if (key.Failure is { } keyFailure)
            {
                return Refused(VirtFusionErrors.ToRefusal(keyFailure));
            }

            keyIds = [key.Value.Id];
        }

        var built = await api.BuildServerAsync(serverId, templateId, context.Name, keyIds, ct);
        switch (built.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion build queued for server {ServerId} of service {ServiceId}.",
                    serverId,
                    context.Service.ServiceId);
                var server = built.Value.Server;
                var password = built.Value.Password?.Value;
                var instance = new VirtualServerInstance(server.Reference, server.Ipv4Address, null, password)
                {
                    PasswordUnknown = password is null,
                };
                return earlierAttempt
                    ? ValueResult<VirtualServerInstance, PanelRefusalReason>.AlreadyDone(instance)
                    : ValueResult<VirtualServerInstance, PanelRefusalReason>.Done(instance);
            case VirtFusionFailure.Locked:
                return await AfterBuildLockAsync(api, serverId, ct);
            case VirtFusionFailure.Rejected:
                _logger.LogWarning(
                    "VirtFusion refused to build server {ServerId} of service {ServiceId} (HTTP 422).",
                    serverId,
                    context.Service.ServiceId);
                return Refused(PanelRefusalReason.Other);
            default:
                return Refused(VirtFusionErrors.ToRefusal(built.Failure.Value));
        }
    }

    /// <summary>
    /// Decides what a 423 to a build means: a build that an earlier, lost call already started, or a server that is
    /// busy. The two are told apart by reading the server again, never by the words of the answer.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> without a password when the build was already asked for.</returns>
    /// <exception cref="VirtFusionApiException">The server is still waiting for its build, so it is busy; the host retries.</exception>
    private static async Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> AfterBuildLockAsync(
        IVirtFusionApi api,
        int serverId,
        CancellationToken ct)
    {
        var server = await api.GetServerAsync(serverId, ct);
        if (server.Failure is null && server.Value.IsAwaitingBuild)
        {
            throw VirtFusionServerAccess.Busy("build");
        }

        return await AnswerBuiltAsync(api, serverId, ct);
    }

    /// <summary>
    /// Finds the hypervisor group the server is placed in: the location the host chose, else the group of the setting,
    /// else the group VirtFusion marks as its default. The group must be listed and enabled.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create, with the location the host chose.</param>
    /// <param name="groupSetting">The hypervisor group setting.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The group, or a refusal: <c>Other</c> when no enabled group matches (logged), <c>AccessDenied</c> when the token
    /// may not read the groups.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<ValueResult<VirtFusionHypervisorGroup, PanelRefusalReason>> ResolveGroupAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        string? groupSetting,
        CancellationToken ct)
    {
        var groups = await api.ListHypervisorGroupsAsync(ct);
        if (groups.Failure is { } failure)
        {
            return ValueResult<VirtFusionHypervisorGroup, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(failure));
        }

        var enabled = groups.Value.Where(group => group.Enabled).ToList();
        int wanted;
        if (context.LocationId is { } location)
        {
            if (!VirtFusionReferences.TryParse(location.Trim(), out wanted))
            {
                wanted = 0;
            }
        }
        else if (!VirtFusionSettingValues.TryReadGroup(groupSetting, out wanted))
        {
            wanted = 0;
        }
        else if (wanted == 0)
        {
            wanted = enabled.FirstOrDefault(group => group.IsDefault)?.Id ?? 0;
        }

        var match = enabled.FirstOrDefault(group => group.Id == wanted);
        if (match is null)
        {
            _logger.LogWarning(
                "VirtFusion create for service {ServiceId} refused: no enabled hypervisor group matches the location or the setting.",
                context.Service.ServiceId);
            return ValueResult<VirtFusionHypervisorGroup, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        return ValueResult<VirtFusionHypervisorGroup, PanelRefusalReason>.Done(match);
    }

    /// <summary>
    /// Creates the VirtFusion user of a client, linked by its relation string. VirtFusion requires a name and an email
    /// address and keeps the address unique; a client whose address already belongs to a user that is not linked is
    /// refused, and the operator links that user by adding the relation string to it.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create, with the client.</param>
    /// <param name="relation">The client's relation string.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<ValueResult<VirtFusionUser, PanelRefusalReason>> CreateOwnerAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        string relation,
        CancellationToken ct)
    {
        var client = context.Client;
        if (string.IsNullOrWhiteSpace(client.Email))
        {
            _logger.LogWarning(
                "VirtFusion create for service {ServiceId} refused: the client has no email address for a VirtFusion user.",
                context.Service.ServiceId);
            return ValueResult<VirtFusionUser, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        var name = string.IsNullOrWhiteSpace(client.Name) ? client.ClientReference : client.Name.Trim();
        var created = await api.CreateUserAsync(new VirtFusionNewUser(name, client.Email.Trim(), relation), ct);
        switch (created.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion user {UserId} created for service {ServiceId}.",
                    created.Value.Id,
                    context.Service.ServiceId);
                return ValueResult<VirtFusionUser, PanelRefusalReason>.Done(created.Value);
            case VirtFusionFailure.Conflict:
            case VirtFusionFailure.Rejected:
                // A user created by a concurrent create of the same client is linked by now; any other conflict is an
                // address that belongs to a user the plugin does not know.
                var linked = await api.FindUserAsync(relation, ct);
                if (linked.Failure is null)
                {
                    return ValueResult<VirtFusionUser, PanelRefusalReason>.Done(linked.Value);
                }

                _logger.LogWarning(
                    "VirtFusion create for service {ServiceId} refused: VirtFusion did not accept a user for the client (HTTP 409 or 422); link the existing user by its relation string.",
                    context.Service.ServiceId);
                return ValueResult<VirtFusionUser, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
            default:
                return ValueResult<VirtFusionUser, PanelRefusalReason>.Refused(
                    VirtFusionErrors.ToRefusal(created.Failure.Value));
        }
    }

    /// <summary>
    /// Adopts an unnamed server an earlier, unfinished create of the same client left behind.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create.</param>
    /// <param name="owned">The servers the user owns.</param>
    /// <param name="package">The package of the plan.</param>
    /// <param name="groupId">The hypervisor group the server must be in.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The id of the server to adopt, or <see langword="null"/> when there is none.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<int?> AdoptAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        IReadOnlyList<VirtFusionServerSummary> owned,
        VirtFusionPackage package,
        int groupId,
        CancellationToken ct)
    {
        var candidates = owned
            .Where(server => server.Name.Length == 0 && server.IsAwaitingBuild && package.Fits(server))
            .OrderBy(server => server.Id);
        foreach (var candidate in candidates)
        {
            var server = await api.GetServerAsync(candidate.Id, ct);
            if (server.Failure is null
                && server.Value.Name.Length == 0
                && server.Value.IsAwaitingBuild
                && !server.Value.Suspended
                && server.Value.HypervisorGroupId == groupId)
            {
                _logger.LogInformation(
                    "VirtFusion create for service {ServiceId} adopts the unnamed server {ServerId} of an unfinished attempt.",
                    context.Service.ServiceId,
                    candidate.Id);
                return candidate.Id;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the SSH key on the user's account, or adds it.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The create, for the key's display name.</param>
    /// <param name="owner">The client's VirtFusion user.</param>
    /// <param name="publicKey">The public key text.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The key, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private static async Task<VirtFusionResult<VirtFusionSshKey>> EnsureSshKeyAsync(
        IVirtFusionApi api,
        VirtualServerCreateContext context,
        VirtFusionUser owner,
        string publicKey,
        CancellationToken ct)
    {
        var keys = await api.ListSshKeysAsync(owner.Id, ct);
        if (keys.Failure is { } failure)
        {
            return VirtFusionResult<VirtFusionSshKey>.Fail(failure);
        }

        var existing = keys.Value.FirstOrDefault(key => key.Holds(publicKey));
        if (existing is not null)
        {
            return VirtFusionResult<VirtFusionSshKey>.Accept(existing);
        }

        var name = SshKeyNamePrefix + VirtFusionReferences.Format(context.Service.ServiceId);
        return await api.AddSshKeyAsync(owner.Id, name, publicKey.Trim(), ct);
    }
}
