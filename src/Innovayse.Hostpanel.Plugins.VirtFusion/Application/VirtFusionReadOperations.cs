using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application;

/// <summary>
/// Usage, console, the catalogues (plans, images, locations), the server listing and the connection test. Nothing here
/// changes the Control Server, except that a console session issues single-use login tokens.
/// </summary>
internal sealed class VirtFusionReadOperations
{
    /// <summary>
    /// The clock the usage figures are read at.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Structured logger; it receives only service and server ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="time">The clock the usage figures are read at.</param>
    /// <param name="logger">Structured logger.</param>
    public VirtFusionReadOperations(TimeProvider time, ILogger logger)
    {
        _time = time;
        _logger = logger;
    }

    /// <summary>
    /// Reads what VirtFusion reports for a server: the memory and disk of its resources and the traffic of the billing
    /// period that holds now. VirtFusion's API documents no figure for processor, memory or disk in use, and no live
    /// power state, so those are <see langword="null"/>; the state is <c>Suspended</c> for a suspended server and
    /// <c>Provisioning</c> for one that has not been built.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The figures, or <c>NotFound</c>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> UsageAsync(
        IVirtFusionApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ValueFor<VirtualServerUsage>(missing);
        }

        var server = loaded.Value;
        var traffic = await api.GetTrafficAsync(server.Id, ct);
        if (traffic.Failure is { } failure)
        {
            return VirtFusionServerAccess.ValueFor<VirtualServerUsage>(failure);
        }

        var now = _time.GetUtcNow();
        var period = traffic.Value.CurrentAt(now);
        var state = server.Suspended
            ? VirtualServerPowerState.Suspended
            : server.IsAwaitingBuild ? VirtualServerPowerState.Provisioning : (VirtualServerPowerState?)null;
        return ValueResult<VirtualServerUsage, PanelRefusalReason>.Done(new VirtualServerUsage(
            state,
            null,
            null,
            VirtFusionSizes.MemoryBytes(server.MemoryMb),
            null,
            VirtFusionSizes.StorageBytes(server.StorageGb),
            period?.TotalBytes,
            period?.AllowanceBytes(traffic.Value.BytesPerGb),
            now));
    }

    /// <summary>
    /// Opens a console session: single-use login tokens that sign the server's owner into the VirtFusion client area on
    /// the server's page, where its VNC console is. VirtFusion issues these tokens only with a commercial licence, and
    /// only for a user that has a relation string; the plugin uses the one it wrote when it created the user.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The address and when it expires, <c>NotFound</c>, <c>AccessDenied</c> for a suspended server or a token without
    /// the permission, <c>NotSupported</c> without a commercial licence, or <c>Other</c> for an owner the plugin did not
    /// link.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> ConsoleAsync(
        IVirtFusionApi api,
        PanelService service,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ValueFor<VirtualServerConsole>(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return VirtFusionServerAccess.Suspended<VirtualServerConsole>();
        }

        var owner = await api.GetUserAsync(server.OwnerId, ct);
        if (owner.Failure is { } ownerFailure)
        {
            return ownerFailure == VirtFusionFailure.NotFound
                ? ValueResult<VirtualServerConsole, PanelRefusalReason>.Refused(PanelRefusalReason.Other)
                : ValueResult<VirtualServerConsole, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(ownerFailure));
        }

        var relation = VirtFusionRelations.FindOwn(owner.Value.RelationStrings);
        if (relation is null)
        {
            _logger.LogWarning(
                "VirtFusion console for service {ServiceId} refused: the owner of server {ServerId} has no relation string of this plugin.",
                service.ServiceId,
                server.Id);
            return ValueResult<VirtualServerConsole, PanelRefusalReason>.Refused(PanelRefusalReason.Other);
        }

        var link = await api.CreateLoginLinkAsync(relation, server.Id, ct);
        return link.Failure switch
        {
            null => ValueResult<VirtualServerConsole, PanelRefusalReason>.Done(
                new VirtualServerConsole(link.Value.Address.AbsoluteUri, link.Value.ExpiresAt)),
            VirtFusionFailure.Rejected => ValueResult<VirtualServerConsole, PanelRefusalReason>.NotSupported(),
            VirtFusionFailure.NotFound => ValueResult<VirtualServerConsole, PanelRefusalReason>.Refused(PanelRefusalReason.Other),
            _ => ValueResult<VirtualServerConsole, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(link.Failure.Value)),
        };
    }

    /// <summary>
    /// Lists the enabled operating system templates as images.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every enabled template once, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        IVirtFusionApi api,
        CancellationToken ct)
    {
        var templates = await api.ListTemplatesAsync(ct);
        if (templates.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerImage> images = templates.Value
            .DistinctBy(template => template.Id)
            .Select(template => new VirtualServerImage(template.ImageId, template.Name))
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>.Done(images);
    }

    /// <summary>
    /// Lists the enabled packages as plans, named by their id (package names are not unique) and shown by their name.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every enabled package once, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        IVirtFusionApi api,
        CancellationToken ct)
    {
        var packages = await api.ListPackagesAsync(ct);
        if (packages.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerPlan> plans = packages.Value
            .Where(package => package.Enabled)
            .DistinctBy(package => package.Id)
            .Select(package => new VirtualServerPlan(
                package.PlanName,
                package.CpuCores,
                VirtFusionSizes.MemoryBytes(package.MemoryMb),
                VirtFusionSizes.StorageBytes(package.StorageGb))
            {
                DisplayName = package.Name,
            })
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>.Done(plans);
    }

    /// <summary>
    /// Lists the enabled hypervisor groups as locations. VirtFusion records no country or city for a group and no
    /// package list, so those are <see langword="null"/>, which the host reads as every plan.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every enabled group once, or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        IVirtFusionApi api,
        CancellationToken ct)
    {
        var groups = await api.ListHypervisorGroupsAsync(ct);
        if (groups.Failure is { } failure)
        {
            return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(failure));
        }

        IReadOnlyList<VirtualServerLocation> locations = groups.Value
            .Where(group => group.Enabled)
            .DistinctBy(group => group.Id)
            .Select(group => new VirtualServerLocation(group.LocationId, group.Name, null, null, null))
            .ToList();
        return ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>.Done(locations);
    }

    /// <summary>
    /// Lists one page of the servers on the Control Server. The cursor is the number of the next page.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="cursor">The cursor of the previous page, or <see langword="null"/> for the first page.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal: <c>Other</c> for a cursor this plugin cannot have handed out, refused before any request.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<PanelAccountListResult> ListServersAsync(IVirtFusionApi api, string? cursor, CancellationToken ct)
    {
        if (!VirtFusionPaging.TryReadCursor(cursor, out var page))
        {
            return PanelAccountListResult.Refused(PanelRefusalReason.Other);
        }

        var listed = await api.ListServersAsync(page, ct);
        if (listed.Failure is { } failure)
        {
            return PanelAccountListResult.Refused(VirtFusionErrors.ToRefusal(failure));
        }

        IReadOnlyList<PanelAccount> accounts = listed.Value.Items
            .Select(server => new PanelAccount(
                server.Reference,
                server.Name,
                server.Suspended ? PanelAccountStatus.Suspended : PanelAccountStatus.Active,
                null,
                null))
            .ToList();
        return PanelAccountListResult.Page(accounts, VirtFusionPaging.NextCursor(listed.Value));
    }

    /// <summary>
    /// Checks that the token is accepted, then counts the servers. It never throws for a Control Server that cannot be
    /// reached: that is the answer it exists to give.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Connected</c> with the number of servers, <c>AuthenticationFailed</c> for a refused token, <c>Unreachable</c> otherwise.</returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(IVirtFusionApi api, CancellationToken ct)
    {
        try
        {
            var connected = await api.ConnectAsync(ct);
            if (connected.Failure is { } failure)
            {
                return PanelConnectionTestResult.Failed(
                    failure == VirtFusionFailure.AccessDenied
                        ? PanelConnectionOutcome.AuthenticationFailed
                        : PanelConnectionOutcome.Unreachable);
            }

            var listed = await api.ListServersAsync(VirtFusionPaging.FirstPage, ct);
            var count = listed.Failure is null ? listed.Value.Total ?? listed.Value.Items.Count : (int?)null;
            return PanelConnectionTestResult.Connected(null, count);
        }
        catch (VirtFusionApiException)
        {
            // Every transport fault, deadline and unusable answer is a VirtFusionApiException: it is the answer asked for.
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }
}
