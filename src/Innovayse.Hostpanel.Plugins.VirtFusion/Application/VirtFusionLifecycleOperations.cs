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
/// Terminate, rebuild, change plan and root password reset.
/// </summary>
/// <remarks>
/// VirtFusion's API has no reinstall: <c>POST /servers/{serverId}/build</c> refuses a server that is already built
/// (HTTP 423, "already built, building, or not commissioned"), and no other endpoint installs a template on a built
/// server. A rebuild of a server that exists therefore answers <see cref="PanelOperationOutcome.NotSupported"/>. A
/// root password reset is VirtFusion's own: VirtFusion chooses the password and answers it, so the requested one is not
/// set and the generated one is returned.
/// </remarks>
internal sealed class VirtFusionLifecycleOperations
{
    /// <summary>
    /// Structured logger; it receives only service, server and package ids.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes the operations.
    /// </summary>
    /// <param name="logger">Structured logger.</param>
    public VirtFusionLifecycleOperations(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Deletes a server for good. A server that is already gone, or a reference the plugin never issued, is
    /// <c>AlreadyApplied</c>, because the wanted state, no server, is reached.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service and its server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>AlreadyApplied</c>, or <c>Refused</c> with <see cref="PanelRefusalReason.Other"/> while Do
    /// Not Disturb mode protects the server.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<PanelActionResult> TerminateAsync(IVirtFusionApi api, PanelService service, CancellationToken ct)
    {
        if (!VirtFusionReferences.TryParse(service.ProvisioningRef, out var serverId))
        {
            return PanelActionResult.AlreadyDone();
        }

        var deleted = await api.DeleteServerAsync(serverId, ct);
        switch (deleted.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion server {ServerId} of service {ServiceId} deleted.",
                    serverId,
                    service.ServiceId);
                return PanelActionResult.Done();
            case VirtFusionFailure.NotFound:
                return PanelActionResult.AlreadyDone();
            case VirtFusionFailure.Locked:
                // VirtFusion documents 423 on a delete for Do Not Disturb mode only: an operator lock, not a queue.
                _logger.LogWarning(
                    "VirtFusion refused to delete server {ServerId} of service {ServiceId}: Do Not Disturb mode is on.",
                    serverId,
                    service.ServiceId);
                return PanelActionResult.Refused(PanelRefusalReason.Other);
            default:
                return PanelActionResult.Refused(VirtFusionErrors.ToRefusal(deleted.Failure.Value));
        }
    }

    /// <summary>
    /// Answers a rebuild. VirtFusion cannot reinstall a built server through its API, so a server that exists is
    /// <c>NotSupported</c> and the disk is never touched.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The server and the image the host asked for.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>NotFound</c> for a server that does not exist, otherwise <c>NotSupported</c>.</returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildAsync(
        IVirtFusionApi api,
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, context.Service, ct);
        return loaded.Failure is { } failure
            ? VirtFusionServerAccess.ValueFor<VirtualServerRootPassword>(failure)
            : ValueResult<VirtualServerRootPassword, PanelRefusalReason>.NotSupported();
    }

    /// <summary>
    /// Moves a server to another package, every resource following the package. VirtFusion does not report the package a
    /// server is on, so a server already on the package is moved again; VirtFusion then changes nothing and the answer is
    /// <c>Succeeded</c>.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The server and the new plan, whose name is the package id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c>, <c>NotFound</c>, <c>PackageUnknown</c> for a plan that is not an enabled package, or
    /// <c>AccessDenied</c> for a suspended server.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, or the server is not built.</exception>
    public async Task<PanelActionResult> ChangePlanAsync(
        IVirtFusionApi api,
        PanelChangePackageContext context,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ActionFor(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return VirtFusionServerAccess.Suspended();
        }

        VirtFusionServerAccess.RequireBuilt(server);
        if (!VirtFusionReferences.TryParse(context.Package.Name, out var packageId))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var packages = await api.ListPackagesAsync(ct);
        if (packages.Failure is { } refused)
        {
            return PanelActionResult.Refused(VirtFusionErrors.ToRefusal(refused));
        }

        if (!packages.Value.Any(package => package.Id == packageId && package.Enabled))
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var changed = await api.ChangePackageAsync(server.Id, packageId, ct);
        switch (changed.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion server {ServerId} of service {ServiceId} moved to package {PackageId}.",
                    server.Id,
                    context.Service.ServiceId,
                    packageId);
                return PanelActionResult.Done();
            case VirtFusionFailure.Locked:
                // VirtFusion documents 423 on a package change for a suspended server only.
                return VirtFusionServerAccess.Suspended();
            default:
                return VirtFusionServerAccess.ActionFor(changed.Failure.Value);
        }
    }

    /// <summary>
    /// Resets the root password. VirtFusion generates the new password and the plugin returns it; the password the host
    /// asked for is never sent. The owner is not emailed.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="context">The server; the requested password is not used.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// <c>Succeeded</c> with the generated password, <c>NotFound</c>, <c>AccessDenied</c> for a suspended server, or
    /// <c>Other</c> when VirtFusion rejects the request.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown, the server is not built, or it has tasks pending.</exception>
    public async Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        IVirtFusionApi api,
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        var loaded = await VirtFusionServerAccess.LoadAsync(api, context.Service, ct);
        if (loaded.Failure is { } missing)
        {
            return VirtFusionServerAccess.ValueFor<VirtualServerRootPassword>(missing);
        }

        var server = loaded.Value;
        if (server.Suspended)
        {
            return VirtFusionServerAccess.Suspended<VirtualServerRootPassword>();
        }

        VirtFusionServerAccess.RequireBuilt(server);
        var reset = await api.ResetRootPasswordAsync(server.Id, ct);
        switch (reset.Failure)
        {
            case null:
                _logger.LogInformation(
                    "VirtFusion root password reset queued for server {ServerId} of service {ServiceId}.",
                    server.Id,
                    context.Service.ServiceId);
                return ValueResult<VirtualServerRootPassword, PanelRefusalReason>.Done(
                    new VirtualServerRootPassword(reset.Value.Value));
            case VirtFusionFailure.Locked:
                throw VirtFusionServerAccess.Busy("root password reset");
            default:
                return VirtFusionServerAccess.ValueFor<VirtualServerRootPassword>(reset.Failure.Value);
        }
    }
}
