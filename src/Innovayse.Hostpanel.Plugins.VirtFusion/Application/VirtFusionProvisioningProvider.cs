using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Results;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Application;

/// <summary>
/// VirtFusion as a Hostpanel virtual server plugin (<see cref="IVirtualServerPlugin"/>, with the server listing of
/// <see cref="IVirtualServerListPlugin"/>, the location catalogue of <see cref="IVirtualServerLocationPlugin"/> and the hard
/// power off of <see cref="IVirtualServerPowerOffPlugin"/>). One
/// instance serves every VirtFusion Control Server: each call carries its server record, whose host name is the Control
/// Server's address and whose API token is the bearer token, and the plugin keeps no state between calls. The
/// provisioning reference of a virtual server is its VirtFusion server id. A plan is a package id, an image is an
/// operating system template id and a location is a hypervisor group id.
/// </summary>
/// <remarks>
/// A create is keyed on the server name the host chose, among the servers of the VirtFusion user linked to the client
/// (see <see cref="VirtFusionCreateOperations"/>). Power actions, suspension, password reset and package change are
/// queued by VirtFusion and answered at once. A rebuild answers <see cref="PanelOperationOutcome.NotSupported"/>:
/// VirtFusion's API cannot reinstall a built server. An answer that is not a clear, final refusal (a rate limit, a
/// server error, a status the endpoint does not document, a Control Server that cannot be reached, a server with tasks
/// pending) is thrown, so the host retries and never reports an unfinished create as active. VirtFusion's own sentences
/// are never read, returned or logged.
/// </remarks>
public sealed class VirtFusionProvisioningProvider
    : ProvisioningProviderBase, IVirtualServerListPlugin, IVirtualServerLocationPlugin, IVirtualServerPowerOffPlugin
{
    /// <summary>
    /// The plugin id as declared in plugin.json.
    /// </summary>
    public const string PluginId = "virtfusion";

    /// <summary>
    /// The host's transport, the only way the plugin reaches the Control Server.
    /// </summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The clock the deadline of a call and the usage figures are measured on.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// Create.
    /// </summary>
    private readonly VirtFusionCreateOperations _create;

    /// <summary>
    /// Start, stop, reboot, suspend and unsuspend.
    /// </summary>
    private readonly VirtFusionPowerOperations _power;

    /// <summary>
    /// Terminate, rebuild, change plan and password reset.
    /// </summary>
    private readonly VirtFusionLifecycleOperations _lifecycle;

    /// <summary>
    /// Usage, console, catalogues, listing and connection test.
    /// </summary>
    private readonly VirtFusionReadOperations _reads;

    /// <summary>
    /// Initializes the provider; called by the plugin activator through its one public constructor.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin; it holds no server data.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every request is sent on.</param>
    public VirtFusionProvisioningProvider(
        IConfiguration configuration,
        ILogger<VirtFusionProvisioningProvider> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, TimeProvider.System)
    {
    }

    /// <summary>
    /// Test seam: initializes the provider with a clock the test controls. Internal, so the activator never sees it.
    /// </summary>
    /// <param name="configuration">The configuration the host composed for this plugin.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport.</param>
    /// <param name="time">The clock the deadline of a call and the usage figures are measured on.</param>
    internal VirtFusionProvisioningProvider(
        IConfiguration configuration,
        ILogger<VirtFusionProvisioningProvider> logger,
        IPanelTransport transport,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _time = time;
        _create = new VirtFusionCreateOperations(logger);
        _power = new VirtFusionPowerOperations(logger);
        _lifecycle = new VirtFusionLifecycleOperations(logger);
        _reads = new VirtFusionReadOperations(time, logger);
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerInstance, PanelRefusalReason>> CreateServerAsync(
        VirtualServerCreateContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<VirtualServerInstance>(),
            api => _create.CreateAsync(
                api,
                context,
                GetConfig(VirtFusionConfigKeys.HypervisorGroup),
                GetConfig(VirtFusionConfigKeys.Ipv4Addresses),
                ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StartServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.StartAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> StopServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.StopAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> PowerOffServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.PowerOffAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> RebootServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.RebootAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> SuspendServerAsync(PanelSuspendContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.SuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> UnsuspendServerAsync(PanelAccountContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _power.UnsuspendAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> TerminateServerAsync(PanelTerminateContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _lifecycle.TerminateAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> RebuildServerAsync(
        VirtualServerRebuildContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.RebuildAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> ChangePlanAsync(PanelChangePackageContext context, CancellationToken ct)
    {
        return OnServerAsync(context.Server, DeniedAction(), api => _lifecycle.ChangePlanAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerRootPassword, PanelRefusalReason>> ResetRootPasswordAsync(
        PanelChangePasswordContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<VirtualServerRootPassword>(),
            api => _lifecycle.ResetRootPasswordAsync(api, context, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerConsole, PanelRefusalReason>> CreateConsoleSessionAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<VirtualServerConsole>(),
            api => _reads.ConsoleAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<VirtualServerUsage, PanelRefusalReason>> GetServerUsageAsync(
        PanelAccountContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<VirtualServerUsage>(),
            api => _reads.UsageAsync(api, context.Service, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerImage>, PanelRefusalReason>> ListImagesAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerImage>>(),
            api => _reads.ListImagesAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerPlan>, PanelRefusalReason>> ListPlansAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerPlan>>(),
            api => _reads.ListPlansAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<VirtualServerLocation>, PanelRefusalReason>> ListLocationsAsync(
        VirtualServerCatalogContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            Denied<IReadOnlyList<VirtualServerLocation>>(),
            api => _reads.ListLocationsAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestServerConnectionAsync(
        PanelTestConnectionContext context,
        CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured),
            api => _reads.TestConnectionAsync(api, ct));
    }

    /// <inheritdoc/>
    public Task<PanelAccountListResult> ListServersAsync(PanelListAccountsContext context, CancellationToken ct)
    {
        return OnServerAsync(
            context.Server,
            PanelAccountListResult.Refused(PanelRefusalReason.AccessDenied),
            api => _reads.ListServersAsync(api, context.Cursor, ct));
    }

    /// <summary>
    /// Builds the answer of an operation that returns no value when the saved server cannot be called.
    /// </summary>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static PanelActionResult DeniedAction()
    {
        return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Builds the answer of an operation that returns a value when the saved server cannot be called.
    /// </summary>
    /// <typeparam name="T">The kind of value the operation answers.</typeparam>
    /// <returns>A refusal with <see cref="PanelRefusalReason.AccessDenied"/>.</returns>
    private static ValueResult<T, PanelRefusalReason> Denied<T>()
        where T : class
    {
        return ValueResult<T, PanelRefusalReason>.Refused(PanelRefusalReason.AccessDenied);
    }

    /// <summary>
    /// Runs an operation against the Control Server a saved server record points to.
    /// </summary>
    /// <typeparam name="TResult">The kind of answer the operation gives.</typeparam>
    /// <param name="server">The server record the host saved.</param>
    /// <param name="unusable">
    /// The answer when the record cannot be called: no token, a token that cannot travel in a header, no SSL, or a host
    /// name that is not one. Nothing is sent then.
    /// </param>
    /// <param name="run">The operation.</param>
    /// <returns>The answer of the operation, or <paramref name="unusable"/>.</returns>
    private Task<TResult> OnServerAsync<TResult>(
        PanelServerConnection server,
        TResult unusable,
        Func<IVirtFusionApi, Task<TResult>> run)
    {
        var endpoint = VirtFusionEndpoint.TryCreate(server);
        if (endpoint is null)
        {
            return Task.FromResult(unusable);
        }

        // The per-server client keeps certificate validation on; it accepts a self-signed certificate only when the
        // operator turned that on for this one server in the host.
        var http = _transport.CreateClient(server);
        return run(new VirtFusionApiClient(http, endpoint, _time, Logger, VirtFusionLimits.Default));
    }
}
