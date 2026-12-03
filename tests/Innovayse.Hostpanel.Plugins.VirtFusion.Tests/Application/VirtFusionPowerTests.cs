using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Application;

/// <summary>
/// Start, stop, restart, power off, suspend and unsuspend against the documented power and suspension endpoints.
/// </summary>
public sealed class VirtFusionPowerTests
{
    /// <summary>
    /// The server every test acts on, the id of the documented server sample.
    /// </summary>
    private const int ServerId = 69;

    /// <summary>
    /// Start, stop (graceful shutdown), power off and reboot each queue their own documented action on a running server and answer <c>Succeeded</c>.
    /// </summary>
    /// <param name="operation">The operation: start, stop, poweroff or reboot.</param>
    /// <param name="segment">The power endpoint the operation must call.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData("start", "boot")]
    [InlineData("stop", "shutdown")]
    [InlineData("poweroff", "poweroff")]
    [InlineData("reboot", "restart")]
    public async Task PowerAction_RunningServer_QueuesTheDocumentedAction(string operation, string segment)
    {
        var harness = new ProviderHarness().WithServer(ServerId);
        var path = ProviderHarness.Path("servers/69/power/" + segment);
        harness.Stub.Reply(HttpMethod.Post, path, HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Queued));

        var result = await Run(harness, operation);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(1, harness.Stub.Count(HttpMethod.Post, path));
    }

    /// <summary>
    /// Start, stop and power off are safe to repeat: each repeat answers a success and leaves the server in the same
    /// state, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task StartStopAndPowerOff_Repeated_AreIdempotent()
    {
        var harness = new ProviderHarness().WithServer(ServerId);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/power/boot"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Queued))
            .Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/power/shutdown"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Queued))
            .Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/power/poweroff"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Queued));

        await VirtualServerContract.AssertStartIsIdempotentAsync(harness.Provider, ProviderHarness.On(ServerId));
        await VirtualServerContract.AssertStopIsIdempotentAsync(harness.Provider, ProviderHarness.On(ServerId));
        await VirtualServerContract.AssertPowerOffIsIdempotentAsync(harness.Provider, ProviderHarness.On(ServerId));
    }

    /// <summary>
    /// A suspended server is not started or restarted: the answer is <c>AccessDenied</c> and nothing is queued, as the SDK
    /// contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task StartAndReboot_SuspendedServer_AreRefused()
    {
        var harness = new ProviderHarness().WithServer(ServerId, suspended: true);

        await VirtualServerContract.AssertSuspendedServerIsNotStartedAsync(harness.Provider, ProviderHarness.On(ServerId));
        var reboot = await harness.Provider.RebootServerAsync(ProviderHarness.On(ServerId), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, reboot.Reason);
        Assert.DoesNotContain(harness.Stub.Requests, request => request.Method == HttpMethod.Post);
    }

    /// <summary>
    /// A stop or a power off of a suspended server, which VirtFusion keeps powered off, is <c>AlreadyApplied</c> without
    /// a call.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task StopAndPowerOff_SuspendedServer_AreAlreadyApplied()
    {
        var harness = new ProviderHarness().WithServer(ServerId, suspended: true);

        var stop = await harness.Provider.StopServerAsync(ProviderHarness.On(ServerId), CancellationToken.None);
        var powerOff = await harness.Provider.PowerOffServerAsync(ProviderHarness.On(ServerId), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, stop.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, powerOff.Outcome);
        Assert.DoesNotContain(harness.Stub.Requests, request => request.Method == HttpMethod.Post);
    }

    /// <summary>
    /// A power action VirtFusion locks because tasks are pending is thrown as unsettled, so the host retries it later.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Start_PendingTasks_ThrowsUnsettled()
    {
        var harness = new ProviderHarness().WithServer(ServerId);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/power/boot"), (HttpStatusCode)423, VirtFusionSamples.Text(VirtFusionSamples.PendingTasks));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.StartServerAsync(ProviderHarness.On(ServerId), CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unsettled, exception.Kind);
    }

    /// <summary>
    /// A server that was created and never built is not powered: the call is thrown as unsettled and nothing is queued.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Start_ServerNotBuilt_ThrowsUnsettled()
    {
        var harness = new ProviderHarness().WithServer(ServerId, state: "allocated");

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.StartServerAsync(ProviderHarness.On(ServerId), CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unsettled, exception.Kind);
        Assert.DoesNotContain(harness.Stub.Requests, request => request.Method == HttpMethod.Post);
    }

    /// <summary>
    /// A suspend queues VirtFusion's own suspension without sending any reason, and a repeat on the suspended server is
    /// <c>AlreadyApplied</c> without a call.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Suspend_QueuesTheSuspensionAndARepeatIsAlreadyApplied()
    {
        var harness = new ProviderHarness().WithServer(ServerId);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/suspend"), HttpStatusCode.NoContent);
        var context = new PanelSuspendContext(ProviderHarness.Server(), new PanelService(42, "69"), "Unpaid invoice 1042");

        var first = await harness.Provider.SuspendServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Empty(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers/69/suspend")).Body);

        var suspended = new ProviderHarness().WithServer(ServerId, suspended: true);
        await VirtualServerContract.AssertSuspendIsIdempotentAsync(suspended.Provider, context);
        Assert.Equal(0, suspended.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/69/suspend")));
    }

    /// <summary>
    /// A suspend VirtFusion answers with 409, its "already suspended", is <c>AlreadyApplied</c>.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Suspend_ConflictBecauseAlreadySuspended_IsAlreadyApplied()
    {
        var harness = new ProviderHarness().WithServer(ServerId);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/suspend"), HttpStatusCode.Conflict, VirtFusionSamples.Text(VirtFusionSamples.AlreadySuspended));
        var context = new PanelSuspendContext(ProviderHarness.Server(), new PanelService(42, "69"), "Unpaid invoice 1042");

        var result = await harness.Provider.SuspendServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
    }

    /// <summary>
    /// An unsuspend queues the end of the suspension and does not power the server on; a server that is not suspended is
    /// <c>AlreadyApplied</c> without a call.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Unsuspend_EndsTheSuspensionOnlyWhenSuspended()
    {
        var harness = new ProviderHarness().WithServer(ServerId, suspended: true);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/unsuspend"), HttpStatusCode.NoContent);

        var result = await harness.Provider.UnsuspendServerAsync(ProviderHarness.On(ServerId), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/69/power/boot")));

        var active = new ProviderHarness().WithServer(ServerId);
        await VirtualServerContract.AssertUnsuspendIsIdempotentAsync(active.Provider, ProviderHarness.On(ServerId));
        Assert.Equal(0, active.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/69/unsuspend")));
    }

    /// <summary>
    /// An unsuspend answered with 409 while the server still reads as suspended means a suspension is still scheduled:
    /// it is thrown as unsettled, never answered as done.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Unsuspend_ConflictWhileStillSuspended_ThrowsUnsettled()
    {
        var harness = new ProviderHarness().WithServer(ServerId, suspended: true);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/unsuspend"), HttpStatusCode.Conflict, VirtFusionSamples.Text(VirtFusionSamples.NotSuspended));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.UnsuspendServerAsync(ProviderHarness.On(ServerId), CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unsettled, exception.Kind);
    }

    /// <summary>
    /// Runs one power operation by name.
    /// </summary>
    /// <param name="harness">The harness.</param>
    /// <param name="operation">start, stop, poweroff or reboot.</param>
    /// <returns>The answer.</returns>
    private static Task<PanelActionResult> Run(ProviderHarness harness, string operation)
    {
        var context = ProviderHarness.On(ServerId);
        return operation switch
        {
            "start" => harness.Provider.StartServerAsync(context, CancellationToken.None),
            "stop" => harness.Provider.StopServerAsync(context, CancellationToken.None),
            "poweroff" => harness.Provider.PowerOffServerAsync(context, CancellationToken.None),
            "reboot" => harness.Provider.RebootServerAsync(context, CancellationToken.None),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown operation."),
        };
    }
}
