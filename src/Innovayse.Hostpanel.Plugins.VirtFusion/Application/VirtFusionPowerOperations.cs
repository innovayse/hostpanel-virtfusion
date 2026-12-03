using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application;

/// <summary>
/// Start, stop (graceful shutdown), power off, reboot, suspend and unsuspend. VirtFusion queues each action and answers at once. Its documented API
/// does not report whether a server is running (the live power state of <c>remoteState=true</c> is not described), so a
/// start or a stop cannot tell a server that is already in the wanted state: the action is queued again, which leaves
/// the server in the same state, and the answer is <c>Succeeded</c>, which the contract allows for a repeat. A
/// suspension is VirtFusion's own: it powers the server off and VirtFusion refuses every power action until the
/// suspension ends, and the plugin reads the <c>suspended</c> member first, so a repeated suspend or unsuspend is
/// <c>AlreadyApplied</c>.
/// </summary>
internal sealed class VirtFusionPowerOperations
{
    /// <summary>
    /// Structured logger; it receives only service and server ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public VirtFusionPowerOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Powers a server on.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AccessDenied</c> for a suspended server, otherwise the outcome of the boot.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    public async Task<PanelActionResult> StartAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return VirtFusionServerAccess.Suspended();
        }

        return await QueueAsync(api, service, server, VirtFusionPowerAction.Boot, ct);
    }

    /// <summary>
    /// Asks the guest of a server to shut down. A suspended server is already off, so it is <c>AlreadyApplied</c>.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a suspended server, otherwise the outcome of the shutdown.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    public Task<PanelActionResult> StopAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        return StopWithAsync(api, service, VirtFusionPowerAction.Shutdown, ct);
    }

    /// <summary>
    /// Cuts the power of a server without asking the guest. A suspended server is already off, so it is <c>AlreadyApplied</c>.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a suspended server, otherwise the outcome of the power off.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    public Task<PanelActionResult> PowerOffAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        return StopWithAsync(api, service, VirtFusionPowerAction.PowerOff, ct);
    }

    /// <summary>
    /// Brings a server to the off state with one of the two stopping actions.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="action">The stopping action: shutdown or power off.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a suspended server, otherwise the outcome of the action.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    private async Task<PanelActionResult> StopWithAsync(
        IVirtFusionApi api,
        PanelService service,
        VirtFusionPowerAction action,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return PanelActionResult.AlreadyDone();
        }

        return await QueueAsync(api, service, server, action, ct);
    }

    /// <summary>
    /// Restarts a server.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AccessDenied</c> for a suspended server, otherwise the outcome of the restart.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    public async Task<PanelActionResult> RebootAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return VirtFusionServerAccess.Suspended();
        }

        return await QueueAsync(api, service, server, VirtFusionPowerAction.Restart, ct);
    }

    /// <summary>
    /// Suspends a server with VirtFusion's own suspension, which powers it off and locks it.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a suspended server, otherwise the outcome of the suspension.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server has tasks pending.</exception>
    public async Task<PanelActionResult> SuspendAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return PanelActionResult.AlreadyDone();
        }

        var suspended = await api.SuspendServerAsync(server.Id, ct);
        switch (suspended.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion server {ServerId} of service {ServiceId} suspended.",
                    server.Id,
                    service.ServiceId);
                return PanelActionResult.Done();
            case VirtFusionFailure.Conflict:
                // 409 is VirtFusion's "already suspended": a suspension that raced this call is the wanted state.
                return PanelActionResult.AlreadyDone();
            case VirtFusionFailure.Locked:
                throw VirtFusionServerAccess.Busy("suspend");
            default:
                return VirtFusionServerAccess.ActionFor(suspended.Failure.Value);
        }
    }

    /// <summary>
    /// Ends a suspension. It does not power the server on; the host calls <see cref="StartAsync"/> for that.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> for a server that is not suspended, otherwise the outcome of the unsuspend.</returns>
    /// <exception cref="VirtFusionApiException">
    /// The answer leaves the outcome unknown, the server has tasks pending, or a suspension is still scheduled.
    /// </exception>
    public async Task<PanelActionResult> UnsuspendAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (!server.Suspended)
        {
            return PanelActionResult.AlreadyDone();
        }

        var unsuspended = await api.UnsuspendServerAsync(server.Id, ct);
        switch (unsuspended.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion server {ServerId} of service {ServiceId} unsuspended.",
                    server.Id,
                    service.ServiceId);
                return PanelActionResult.Done();
            case VirtFusionFailure.Conflict:
                return await AfterUnsuspendConflictAsync(api, server.Id, ct);
            case VirtFusionFailure.Locked:
                throw VirtFusionServerAccess.Busy("unsuspend");
            default:
                return VirtFusionServerAccess.ActionFor(unsuspended.Failure.Value);
        }
    }

    /// <summary>
    /// Decides what a 409 to an unsuspend means. VirtFusion answers it both for a server that is not suspended and for
    /// one whose suspension is still scheduled or failed; the two are told apart by reading the server again, never by
    /// the words of the answer.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="serverId">The server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>AlreadyApplied</c> when the server is no longer suspended, <c>NotFound</c> when it is gone.</returns>
    /// <exception cref="VirtFusionApiException">The server is still suspended, so the suspension has not settled yet.</exception>
    private static async Task<PanelActionResult> AfterUnsuspendConflictAsync(
        IVirtFusionApi api,
        int serverId,
        CancellationToken ct)
    {
        var reread = await api.GetServerAsync(serverId, ct);
        if (reread.Failure is { } failure)
        {
            return VirtFusionServerAccess.ActionFor(failure);
        }

        if (!reread.Value.Suspended)
        {
            return PanelActionResult.AlreadyDone();
        }

        throw new VirtFusionApiException(
            VirtFusionApiFailureKind.Unsettled,
            "unsuspend: a suspension of the server is still scheduled");
    }

    /// <summary>
    /// Queues a power action on a built server that is not suspended.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service, for the log line.</param>
    /// <param name="server">The server.</param>
    /// <param name="action">The action.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>NotFound</c> or a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built or has tasks pending.</exception>
    private async Task<PanelActionResult> QueueAsync(
        IVirtFusionApi api,
        PanelService service,
        VirtFusionServer server,
        VirtFusionPowerAction action,
        CancellationToken ct)
    {
        VirtFusionServerAccess.RequireBuilt(server);
        var queued = await api.PowerAsync(server.Id, action, ct);
        switch (queued.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion {Action} queued for server {ServerId} of service {ServiceId}.",
                    action,
                    server.Id,
                    service.ServiceId);
                return PanelActionResult.Done();
            case VirtFusionFailure.Locked:
                // The server was read as not suspended, so 423 is the queue lock VirtFusion documents for pending tasks.
                throw VirtFusionServerAccess.Busy("power action");
            default:
                return VirtFusionServerAccess.ActionFor(queued.Failure.Value);
        }
    }
}
