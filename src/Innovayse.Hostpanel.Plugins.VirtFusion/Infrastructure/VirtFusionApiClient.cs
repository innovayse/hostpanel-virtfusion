using System.Globalization;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// Calls one VirtFusion Control Server over the client the host's transport provides. Reads are GET; every change is a
/// POST, PUT or DELETE, with a JSON body where VirtFusion takes one, so no secret is ever in an address. A clear, final
/// refusal is a failed result, and any other unexpected answer is thrown (see <see cref="VirtFusionSender"/>).
/// </summary>
internal sealed class VirtFusionApiClient : IVirtFusionApi
{
    /// <summary>
    /// The operating system user whose password a reset changes.
    /// </summary>
    private const string RootUser = "root";

    /// <summary>
    /// Sends the calls.
    /// </summary>
    private readonly VirtFusionSender _sender;

    /// <summary>
    /// Initializes the client.
    /// </summary>
    /// <param name="http">The client created by the host's transport for this operation.</param>
    /// <param name="endpoint">Where the Control Server answers and the token to sign with.</param>
    /// <param name="time">The clock the deadline of a call is measured on.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="limits">How much of an answer is read and for how long.</param>
    public VirtFusionApiClient(
        HttpClient http,
        VirtFusionEndpoint endpoint,
        TimeProvider time,
        ILogger logger,
        VirtFusionLimits limits)
    {
        _sender = new VirtFusionSender(http, endpoint, logger, limits, time);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> ConnectAsync(CancellationToken ct)
    {
        return _sender.SendAsync(VirtFusionCall.Get(VirtFusionOperations.Connect, VirtFusionPaths.Connect, []), ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionPage<VirtFusionServerSummary>>> ListServersAsync(
        int page,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListServers;
        var reply = await _sender.SendAsync<VirtFusionPageWire<VirtFusionServerSummaryWire>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.Servers, PageQuery(page)),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionPage<VirtFusionServerSummary>>.Fail(failure)
            : VirtFusionResult<VirtFusionPage<VirtFusionServerSummary>>.Accept(
                VirtFusionWireMapper.ToServerPage(reply.Value, operation));
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionServer>> GetServerAsync(int serverId, CancellationToken ct)
    {
        const string operation = VirtFusionOperations.GetServer;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionServerWire>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.Server(serverId), []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionServer>.Fail(failure)
            : VirtFusionResult<VirtFusionServer>.Accept(
                VirtFusionWireMapper.ToServer(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<IReadOnlyList<VirtFusionServerSummary>>> ListUserServersAsync(
        int userId,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListUserServers;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<List<VirtFusionUserServerWire>>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.UserServers(userId), []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<IReadOnlyList<VirtFusionServerSummary>>.Fail(failure)
            : VirtFusionResult<IReadOnlyList<VirtFusionServerSummary>>.Accept(
                VirtFusionWireMapper.ToUserServers(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionServer>> CreateServerAsync(
        VirtFusionNewServer server,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.CreateServer;
        var body = new VirtFusionCreateServerWire
        {
            PackageId = server.PackageId,
            UserId = server.UserId,
            HypervisorId = server.HypervisorGroupId,
            Ipv4 = server.Ipv4Addresses,
        };
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionServerWire>>(
            VirtFusionCall.Post(operation, VirtFusionPaths.Servers, [], body),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionServer>.Fail(failure)
            : VirtFusionResult<VirtFusionServer>.Accept(
                VirtFusionWireMapper.ToServer(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> RenameServerAsync(int serverId, string name, CancellationToken ct)
    {
        return _sender.SendAsync(
            VirtFusionCall.Put(
                VirtFusionOperations.RenameServer,
                VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.Rename),
                new VirtFusionRenameWire { Name = name }),
            ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionBuiltServer>> BuildServerAsync(
        int serverId,
        int templateId,
        string name,
        IReadOnlyList<int> sshKeyIds,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.BuildServer;
        var body = new VirtFusionBuildWire
        {
            OperatingSystemId = templateId,
            Name = name,
            SshKeys = sshKeyIds.Count == 0 ? null : sshKeyIds.ToList(),
            Email = false,
        };
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionServerWire>>(
            VirtFusionCall.Post(operation, VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.Build), [], body),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionBuiltServer>.Fail(failure)
            : VirtFusionResult<VirtFusionBuiltServer>.Accept(
                VirtFusionWireMapper.ToBuiltServer(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> DeleteServerAsync(int serverId, CancellationToken ct)
    {
        return _sender.SendAsync(
            VirtFusionCall.Delete(VirtFusionOperations.DeleteServer, VirtFusionPaths.Server(serverId)),
            ct);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> PowerAsync(int serverId, VirtFusionPowerAction action, CancellationToken ct)
    {
        var segment = action switch
        {
            VirtFusionPowerAction.Boot => VirtFusionPaths.PowerBoot,
            VirtFusionPowerAction.Shutdown => VirtFusionPaths.PowerShutdown,
            VirtFusionPowerAction.PowerOff => VirtFusionPaths.PowerOff,
            VirtFusionPowerAction.Restart => VirtFusionPaths.PowerRestart,
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown power action."),
        };
        return _sender.SendAsync(
            VirtFusionCall.Post(VirtFusionOperations.Power, VirtFusionPaths.ServerAction(serverId, segment)),
            ct);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> SuspendServerAsync(int serverId, CancellationToken ct)
    {
        return _sender.SendAsync(
            VirtFusionCall.Post(VirtFusionOperations.Suspend, VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.Suspend)),
            ct);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> UnsuspendServerAsync(int serverId, CancellationToken ct)
    {
        return _sender.SendAsync(
            VirtFusionCall.Post(VirtFusionOperations.Unsuspend, VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.Unsuspend)),
            ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionGeneratedPassword>> ResetRootPasswordAsync(
        int serverId,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ResetPassword;
        var body = new VirtFusionResetPasswordWire { User = RootUser, SendMail = false };
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionPasswordResetWire>>(
            VirtFusionCall.Post(operation, VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.ResetPassword), [], body),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionGeneratedPassword>.Fail(failure)
            : VirtFusionResult<VirtFusionGeneratedPassword>.Accept(
                VirtFusionWireMapper.ToPassword(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult> ChangePackageAsync(int serverId, int packageId, CancellationToken ct)
    {
        return _sender.SendAsync(
            VirtFusionCall.Put(
                VirtFusionOperations.ChangePackage,
                VirtFusionPaths.ServerPackage(serverId, packageId),
                new VirtFusionChangePackageWire()),
            ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionTraffic>> GetTrafficAsync(int serverId, CancellationToken ct)
    {
        const string operation = VirtFusionOperations.Traffic;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionTrafficWire>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.ServerAction(serverId, VirtFusionPaths.Traffic), []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionTraffic>.Fail(failure)
            : VirtFusionResult<VirtFusionTraffic>.Accept(
                VirtFusionWireMapper.ToTraffic(VirtFusionWireMapper.Open(reply.Value, operation)));
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult<VirtFusionUser>> FindUserAsync(string relation, CancellationToken ct)
    {
        return ReadUserAsync(
            VirtFusionCall.Get(
                VirtFusionOperations.FindUser,
                VirtFusionPaths.UserByRelation(relation),
                [Pair(VirtFusionQuery.RelationString, VirtFusionQuery.True)]),
            ct);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult<VirtFusionUser>> GetUserAsync(int userId, CancellationToken ct)
    {
        return ReadUserAsync(VirtFusionCall.Get(VirtFusionOperations.GetUser, VirtFusionPaths.User(userId), []), ct);
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult<VirtFusionUser>> CreateUserAsync(VirtFusionNewUser user, CancellationToken ct)
    {
        var body = new VirtFusionCreateUserWire
        {
            Name = user.Name,
            Email = user.Email,
            RelStr = user.RelationString,
            SendMail = false,
        };
        return ReadUserAsync(VirtFusionCall.Post(VirtFusionOperations.CreateUser, VirtFusionPaths.Users, [], body), ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<IReadOnlyList<VirtFusionSshKey>>> ListSshKeysAsync(int userId, CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListSshKeys;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<List<VirtFusionSshKeyWire>>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.UserSshKeys(userId), []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<IReadOnlyList<VirtFusionSshKey>>.Fail(failure)
            : VirtFusionResult<IReadOnlyList<VirtFusionSshKey>>.Accept(
                VirtFusionWireMapper.Open(reply.Value, operation)
                    .Select(key => VirtFusionWireMapper.ToSshKey(key, operation))
                    .ToList());
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionSshKey>> AddSshKeyAsync(
        int userId,
        string name,
        string publicKey,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.AddSshKey;
        var body = new VirtFusionAddSshKeyWire { UserId = userId, Name = name, PublicKey = publicKey };
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionSshKeyWire>>(
            VirtFusionCall.Post(operation, VirtFusionPaths.SshKeys, [], body),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionSshKey>.Fail(failure)
            : VirtFusionResult<VirtFusionSshKey>.Accept(
                VirtFusionWireMapper.ToSshKey(VirtFusionWireMapper.Open(reply.Value, operation), operation));
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<VirtFusionConsoleLink>> CreateLoginLinkAsync(
        string relation,
        int serverId,
        CancellationToken ct)
    {
        const string operation = VirtFusionOperations.LoginTokens;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionLoginTokensWire>>(
            VirtFusionCall.Post(
                operation,
                VirtFusionPaths.ServerLoginTokens(relation, serverId),
                [Pair(VirtFusionQuery.RelationString, VirtFusionQuery.True)],
                new VirtFusionLoginTokensBodyWire()),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionConsoleLink>.Fail(failure)
            : VirtFusionResult<VirtFusionConsoleLink>.Accept(
                VirtFusionWireMapper.ToConsoleLink(
                    VirtFusionWireMapper.Open(reply.Value, operation),
                    _sender.Endpoint,
                    operation));
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<IReadOnlyList<VirtFusionPackage>>> ListPackagesAsync(CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListPackages;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<List<VirtFusionPackageWire>>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.Packages, []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<IReadOnlyList<VirtFusionPackage>>.Fail(failure)
            : VirtFusionResult<IReadOnlyList<VirtFusionPackage>>.Accept(
                VirtFusionWireMapper.Open(reply.Value, operation)
                    .Select(package => VirtFusionWireMapper.ToPackage(package, operation))
                    .ToList());
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult<IReadOnlyList<VirtFusionTemplate>>> ListTemplatesAsync(CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListTemplates;
        return ReadAllPagesAsync<VirtFusionTemplateWire, VirtFusionTemplate>(
            operation,
            VirtFusionPaths.Templates,
            [Pair(VirtFusionQuery.Enabled, VirtFusionQuery.True)],
            template => VirtFusionWireMapper.ToTemplate(template, operation),
            ct);
    }

    /// <inheritdoc/>
    public async Task<VirtFusionResult<IReadOnlyList<int>>> ListPackageTemplateIdsAsync(int packageId, CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListPackageTemplates;
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<List<VirtFusionTemplateGroupWire>>>(
            VirtFusionCall.Get(operation, VirtFusionPaths.PackageTemplates(packageId), []),
            ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<IReadOnlyList<int>>.Fail(failure)
            : VirtFusionResult<IReadOnlyList<int>>.Accept(
                VirtFusionWireMapper.ToTemplateIds(VirtFusionWireMapper.Open(reply.Value, operation)));
    }

    /// <inheritdoc/>
    public Task<VirtFusionResult<IReadOnlyList<VirtFusionHypervisorGroup>>> ListHypervisorGroupsAsync(CancellationToken ct)
    {
        const string operation = VirtFusionOperations.ListHypervisorGroups;
        return ReadAllPagesAsync<VirtFusionHypervisorGroupWire, VirtFusionHypervisorGroup>(
            operation,
            VirtFusionPaths.HypervisorGroups,
            [],
            group => VirtFusionWireMapper.ToHypervisorGroup(group, operation),
            ct);
    }

    /// <summary>
    /// Builds one query argument.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The argument.</returns>
    private static KeyValuePair<string, string> Pair(string name, string value)
    {
        return new KeyValuePair<string, string>(name, value);
    }

    /// <summary>
    /// Builds the arguments of one page of a paged list, at the largest page size.
    /// </summary>
    /// <param name="page">The page number.</param>
    /// <returns>The arguments.</returns>
    private static IReadOnlyList<KeyValuePair<string, string>> PageQuery(int page)
    {
        return
        [
            Pair(VirtFusionQuery.Results, VirtFusionPaging.PageSize.ToString(CultureInfo.InvariantCulture)),
            Pair(VirtFusionQuery.Page, page.ToString(CultureInfo.InvariantCulture)),
        ];
    }

    /// <summary>
    /// Sends a call that answers one user.
    /// </summary>
    /// <param name="call">The call.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    private async Task<VirtFusionResult<VirtFusionUser>> ReadUserAsync(VirtFusionCall call, CancellationToken ct)
    {
        var reply = await _sender.SendAsync<VirtFusionEnvelopeWire<VirtFusionUserWire>>(call, ct);
        return reply.Failure is { } failure
            ? VirtFusionResult<VirtFusionUser>.Fail(failure)
            : VirtFusionResult<VirtFusionUser>.Accept(
                VirtFusionWireMapper.ToUser(VirtFusionWireMapper.Open(reply.Value, call.Operation), call.Operation));
    }

    /// <summary>
    /// Reads every page of a paged list, up to <see cref="VirtFusionPaging.MaxPages"/>.
    /// </summary>
    /// <typeparam name="TWire">The shape of an item.</typeparam>
    /// <typeparam name="TItem">The Domain value of an item.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path of the list.</param>
    /// <param name="filter">The query arguments besides the page.</param>
    /// <param name="map">Maps one item.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every item, or the refusal of the first page that was refused.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the pages do not end within the bound.</exception>
    private async Task<VirtFusionResult<IReadOnlyList<TItem>>> ReadAllPagesAsync<TWire, TItem>(
        string operation,
        string path,
        IReadOnlyList<KeyValuePair<string, string>> filter,
        Func<TWire, TItem> map,
        CancellationToken ct)
        where TWire : class
    {
        var items = new List<TItem>();
        for (var page = VirtFusionPaging.FirstPage; page <= VirtFusionPaging.MaxPages; page++)
        {
            var reply = await _sender.SendAsync<VirtFusionPageWire<TWire>>(
                VirtFusionCall.Get(operation, path, [.. filter, .. PageQuery(page)]),
                ct);
            if (reply.Failure is { } failure)
            {
                return VirtFusionResult<IReadOnlyList<TItem>>.Fail(failure);
            }

            items.AddRange((reply.Value.Data ?? []).Select(map));
            if (reply.Value.CurrentPage >= reply.Value.LastPage)
            {
                return VirtFusionResult<IReadOnlyList<TItem>>.Accept(items);
            }
        }

        throw new VirtFusionApiException(
            VirtFusionApiFailureKind.Unexpected,
            operation,
            "the list does not end within the pages the plugin reads");
    }
}
