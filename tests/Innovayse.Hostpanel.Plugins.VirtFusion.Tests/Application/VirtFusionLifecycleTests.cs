using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Application;

/// <summary>
/// Delete, rebuild, package change and root password reset.
/// </summary>
public sealed class VirtFusionLifecycleTests
{
    /// <summary>
    /// The generated password of the documented password reset answer.
    /// </summary>
    private const string ResetPassword = "l1LMzm2JGhWYdjjn8JkC";

    /// <summary>
    /// A terminate deletes the server now, with no delay.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Terminate_ExistingServer_DeletesItNow()
    {
        var harness = new ProviderHarness();
        harness.Stub.Reply(HttpMethod.Delete, ProviderHarness.Path("servers/69"), HttpStatusCode.NoContent);

        var result = await harness.Provider.TerminateServerAsync(Terminate("69"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Empty(harness.Stub.Last(HttpMethod.Delete, ProviderHarness.Path("servers/69")).Address.Query);
    }

    /// <summary>
    /// Deleting a server that is already gone is a success (<c>AlreadyApplied</c>), and so is a repeat, as the SDK
    /// contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Terminate_MissingServer_IsAlreadyApplied()
    {
        var harness = new ProviderHarness().WithoutServer(70);

        var result = await VirtualServerContract.AssertTerminateIsIdempotentAsync(harness.Provider, Terminate("70"));

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
    }

    /// <summary>
    /// A reference the plugin never issued names no server, so a terminate is <c>AlreadyApplied</c> without a call.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Terminate_ForeignReference_IsAlreadyAppliedWithoutACall()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.TerminateServerAsync(Terminate("vm-12"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// A delete VirtFusion refuses because Do Not Disturb mode is on is refused with <c>Other</c>, never reported as
    /// done.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Terminate_DoNotDisturb_IsRefused()
    {
        var harness = new ProviderHarness();
        harness.Stub.Reply(HttpMethod.Delete, ProviderHarness.Path("servers/69"), (HttpStatusCode)423, VirtFusionSamples.Text(VirtFusionSamples.DoNotDisturb));

        var result = await harness.Provider.TerminateServerAsync(Terminate("69"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
    }

    /// <summary>
    /// A rebuild of an existing server is <c>NotSupported</c>, because VirtFusion's API cannot reinstall a built server,
    /// and nothing is sent that could touch the disk.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Rebuild_ExistingServer_IsNotSupportedAndTouchesNothing()
    {
        var harness = new ProviderHarness().WithServer(69);
        var context = new VirtualServerRebuildContext(ProviderHarness.Server(), new PanelService(42, "69"), "8", ProviderHarness.SamplePassword);

        var result = await harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.All(harness.Stub.Requests, request => Assert.Equal(HttpMethod.Get, request.Method));
    }

    /// <summary>
    /// A rebuild of a server that does not exist is <c>NotFound</c>.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Rebuild_MissingServer_IsNotFound()
    {
        var harness = new ProviderHarness().WithoutServer(70);
        var context = new VirtualServerRebuildContext(ProviderHarness.Server(), new PanelService(42, "70"), "8", ProviderHarness.SamplePassword);

        var result = await harness.Provider.RebuildServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>
    /// A root password reset asks VirtFusion for the user root without email, answers the password VirtFusion will set,
    /// never sends the requested one, and prints the answer masked.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ResetRootPassword_AnswersTheGeneratedPassword()
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/69/resetPassword"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.ResetPassword));
        var context = new PanelChangePasswordContext(ProviderHarness.Server(), new PanelService(42, "69"), ProviderHarness.SamplePassword);

        var result = await harness.Provider.ResetRootPasswordAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(ResetPassword, result.Value?.GeneratedPassword);
        var request = harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers/69/resetPassword"));
        Assert.Equal("root", (string?)ProviderHarness.Body(request)["user"]);
        Assert.False((bool?)ProviderHarness.Body(request)["sendMail"]);
        Assert.DoesNotContain(ProviderHarness.SamplePassword, request.Body, StringComparison.Ordinal);
        Assert.DoesNotContain(ResetPassword, harness.LoggedText(), StringComparison.Ordinal);
        VirtualServerContract.AssertHidesSecrets(result, ResetPassword);
    }

    /// <summary>
    /// A root password reset of a suspended server is refused with <c>AccessDenied</c> and nothing is sent.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ResetRootPassword_SuspendedServer_IsRefused()
    {
        var harness = new ProviderHarness().WithServer(69, suspended: true);
        var context = new PanelChangePasswordContext(ProviderHarness.Server(), new PanelService(42, "69"), ProviderHarness.SamplePassword);

        var result = await harness.Provider.ResetRootPasswordAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/69/resetPassword")));
    }

    /// <summary>
    /// A package change moves the server to an enabled package with every resource following it, and a repeat answers a
    /// success, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ChangePlan_EnabledPackage_MovesTheServer()
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("packages"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Packages))
            .Reply(HttpMethod.Put, ProviderHarness.Path("servers/69/package/3"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.PackageChanged));
        var context = new PanelChangePackageContext(ProviderHarness.Server(), new PanelService(42, "69"), new PanelPackage("3"));

        await VirtualServerContract.AssertChangePlanIsIdempotentAsync(harness.Provider, context);

        Assert.Equal("{}", harness.Stub.Last(HttpMethod.Put, ProviderHarness.Path("servers/69/package/3")).Body);
    }

    /// <summary>
    /// A plan that is not a package id, or names a package the Control Server does not have, is <c>PackageUnknown</c>.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData("99")]
    [InlineData("large")]
    public async Task ChangePlan_UnknownPackage_IsPackageUnknown(string plan)
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("packages"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Packages));
        var context = new PanelChangePackageContext(ProviderHarness.Server(), new PanelService(42, "69"), new PanelPackage(plan));

        var result = await harness.Provider.ChangePlanAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.DoesNotContain(harness.Stub.Requests, request => request.Method == HttpMethod.Put);
    }

    /// <summary>
    /// Builds the terminate of a reference.
    /// </summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The context.</returns>
    private static PanelTerminateContext Terminate(string reference)
    {
        return new PanelTerminateContext(ProviderHarness.Server(), new PanelService(42, reference), "Cancelled by the client");
    }
}
