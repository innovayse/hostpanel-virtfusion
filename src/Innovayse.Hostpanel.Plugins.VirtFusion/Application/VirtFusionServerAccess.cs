using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application;

/// <summary>
/// What every operation on an existing server shares: reading the server the host's reference names, turning a failure
/// into an outcome, and refusing to act on a server that is still waiting for its build.
/// </summary>
internal static class VirtFusionServerAccess
{
    /// <summary>
    /// Reads the server a service refers to.
    /// </summary>
    /// <param name="api">The client of the Control Server.</param>
    /// <param name="service">The service; its reference is the server id in decimal.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The server, or <see cref="VirtFusionFailure.NotFound"/> when the reference is not one the plugin issued or the
    /// Control Server holds no such server.
    /// </returns>
    /// <exception cref="VirtFusionApiException">The answer leaves the outcome unknown.</exception>
    public static Task<VirtFusionResult<VirtFusionServer>> LoadAsync(
        IVirtFusionApi api,
        PanelService service,
        CancellationToken ct)
    {
        return VirtFusionReferences.TryParse(service.ProvisioningRef, out var id)
            ? api.GetServerAsync(id, ct)
            : Task.FromResult(VirtFusionResult<VirtFusionServer>.Fail(VirtFusionFailure.NotFound));
    }

    /// <summary>
    /// Turns a failure into the answer of an operation that returns no value.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c> for a missing server, otherwise a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The failure is one the operation should have answered itself.</exception>
    public static PanelActionResult ActionFor(VirtFusionFailure failure)
    {
        return failure == VirtFusionFailure.NotFound
            ? PanelActionResult.NotFound()
            : PanelActionResult.Refused(VirtFusionErrors.ToRefusal(failure));
    }

    /// <summary>
    /// Turns a failure into the answer of an operation that returns a value.
    /// </summary>
    /// <typeparam name="T">The kind of value.</typeparam>
    /// <param name="failure">The failure.</param>
    /// <returns><c>NotFound</c> for a missing server, otherwise a refusal.</returns>
    /// <exception cref="VirtFusionApiException">The failure is one the operation should have answered itself.</exception>
    public static ValueResult<T, PanelRefusalReason> ValueFor<T>(VirtFusionFailure failure)
        where T : class
    {
        return failure == VirtFusionFailure.NotFound
            ? ValueResult<T, PanelRefusalReason>.NotFound()
            : ValueResult<T, PanelRefusalReason>.Refused(VirtFusionErrors.ToRefusal(failure));
    }

    /// <summary>
    /// Builds the refusal of an operation that returns no value for a suspended server, which the client may neither
    /// start nor change.
    /// </summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    public static PanelActionResult Suspended()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the refusal of an operation that returns a value for a suspended server.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    public static ValueResult<T, PanelRefusalReason> Suspended<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the exception for a server that has tasks pending in its queue (VirtFusion's HTTP 423 on a server that is
    /// not suspended). The host retries the operation once the queue has run.
    /// </summary>
    /// <param name="operation">What the plugin was doing, in words that carry no caller value.</param>
    /// <returns>The exception to throw.</returns>
    public static VirtFusionApiException Busy(string operation)
    {
        return new VirtFusionApiException(
            VirtFusionApiFailureKind.Unsettled,
            operation + ": the server has tasks pending in its queue");
    }

    /// <summary>
    /// Makes sure a server has been asked to build, the only condition a power action, a password reset or a plan
    /// change can act on.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <exception cref="VirtFusionApiException">The server was created and has not been built; the create that made it has not finished.</exception>
    public static void RequireBuilt(VirtFusionServer server)
    {
        if (server.IsAwaitingBuild)
        {
            throw new VirtFusionApiException(
                VirtFusionApiFailureKind.Unsettled,
                "the server has not been built yet");
        }
    }
}
