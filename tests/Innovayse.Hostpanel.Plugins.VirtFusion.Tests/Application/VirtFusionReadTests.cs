using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Application;

/// <summary>
/// Usage, the console session, the catalogues, the server listing and the connection test.
/// </summary>
public sealed class VirtFusionReadTests
{
    /// <summary>
    /// The first login token of the documented token answer.
    /// </summary>
    private const string LoginToken = "oIGBk2qEYTXKMGbaDVbpRFqwQC57Rzl5zWKhwQkgDbRBeXSTH865Bvv0Fm8oY6b0xYpH22xbLAKarOAy28PnToxRu5InfmkIHmo0";

    /// <summary>
    /// Usage reports the memory and disk of the server's resources and the traffic of the period that holds now, with
    /// the purchased blocks added to the allowance in VirtFusion's own gigabyte; figures VirtFusion does not report stay
    /// empty.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Usage_ReportsResourcesAndTheCurrentTrafficPeriod()
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("servers/69/traffic"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Traffic));

        var result = await harness.Provider.GetServerUsageAsync(ProviderHarness.On(69), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var usage = Assert.IsType<VirtualServerUsage>(result.Value);
        Assert.Null(usage.State);
        Assert.Null(usage.CpuPercent);
        Assert.Null(usage.MemoryUsedBytes);
        Assert.Null(usage.DiskUsedBytes);
        Assert.Equal(1024L * 1024 * 1024, usage.MemoryLimitBytes);
        Assert.Equal(11L * 1024 * 1024 * 1024, usage.DiskLimitBytes);
        Assert.Equal(1_848_380_758L, usage.BandwidthUsedBytes);
        Assert.Equal((20_000L + 100L) * 1_000_000_000L, usage.BandwidthLimitBytes);
        Assert.Equal(ProviderHarness.Now, usage.ReadAt);
    }

    /// <summary>
    /// Usage of a suspended server reports the suspended state.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Usage_SuspendedServer_ReportsSuspended()
    {
        var harness = new ProviderHarness().WithServer(69, suspended: true);
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("servers/69/traffic"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Traffic));

        var result = await harness.Provider.GetServerUsageAsync(ProviderHarness.On(69), CancellationToken.None);

        Assert.Equal(VirtualServerPowerState.Suspended, result.Value?.State);
    }

    /// <summary>
    /// A console session asks VirtFusion for login tokens of the owner, found by the relation string the plugin wrote,
    /// and answers the single-use address on the Control Server with its expiry, printed masked.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Console_LinkedOwner_AnswersTheLoginAddress()
    {
        var harness = WithOwner(ProviderHarness.Relation);
        harness.Stub.Reply(
            HttpMethod.Post,
            ProviderHarness.Path("users/" + ProviderHarness.Relation + "/serverAuthenticationTokens/69"),
            HttpStatusCode.OK,
            VirtFusionSamples.Text(VirtFusionSamples.AuthenticationTokens));

        var result = await harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(69), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var console = Assert.IsType<VirtualServerConsole>(result.Value);
        var address = new Uri(console.Url);
        Assert.Equal("https", address.Scheme);
        Assert.Equal(ProviderHarness.Host, address.Host);
        Assert.Equal("/token_authenticate/", address.AbsolutePath);
        Assert.Equal(DateTimeOffset.Parse("2025-01-20T12:52:59.761522Z", CultureInfo.InvariantCulture), console.ExpiresAt);
        Assert.Contains("relStr=true", harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("users/" + ProviderHarness.Relation + "/serverAuthenticationTokens/69")).Address.Query, StringComparison.Ordinal);
        Assert.DoesNotContain(LoginToken, harness.LoggedText(), StringComparison.Ordinal);
        VirtualServerContract.AssertHidesSecrets(result, console.Url, LoginToken);
    }

    /// <summary>
    /// Without a commercial licence VirtFusion refuses login tokens with 422; the console is then <c>NotSupported</c>.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Console_NonCommercialLicence_IsNotSupported()
    {
        var harness = WithOwner(ProviderHarness.Relation);
        harness.Stub.Reply(
            HttpMethod.Post,
            ProviderHarness.Path("users/" + ProviderHarness.Relation + "/serverAuthenticationTokens/69"),
            HttpStatusCode.UnprocessableEntity,
            VirtFusionSamples.Text(VirtFusionSamples.NotCommercial));

        var result = await harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(69), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
    }

    /// <summary>
    /// The owner of the documented user sample is linked only by another integration's relation string, so no login is
    /// asked for and the console is refused with <c>Other</c>.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Console_OwnerNotLinkedByThePlugin_IsRefused()
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("users/1"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.User));

        var result = await harness.Provider.CreateConsoleSessionAsync(ProviderHarness.On(69), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.DoesNotContain(harness.Stub.Requests, request => request.Method == HttpMethod.Post);
    }

    /// <summary>
    /// The catalogues list every enabled package as a plan named by its id, shown by the package name, with its sizes, every enabled template as an
    /// image, and every enabled hypervisor group as a location, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Catalogues_AreWellFormed()
    {
        var harness = new ProviderHarness().WithCatalogue();
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("media/templates"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Templates));
        var context = new VirtualServerCatalogContext(ProviderHarness.Server());

        await VirtualServerContract.AssertCatalogIsWellFormedAsync(harness.Provider, context);
        var plans = await harness.Provider.ListPlansAsync(context, CancellationToken.None);
        var images = await harness.Provider.ListImagesAsync(context, CancellationToken.None);
        var locations = await harness.Provider.ListLocationsAsync(context, CancellationToken.None);

        Assert.Equal(new[] { "1", "2", "3" }, plans.Value?.Select(plan => plan.Name).ToArray());
        Assert.Equal(new[] { "Test", "Test Only", "BASIC" }, plans.Value?.Select(plan => plan.DisplayName).ToArray());
        var first = plans.Value?[0];
        Assert.Equal(1, first?.CpuCores);
        Assert.Equal(1024L * 1024 * 1024, first?.MemoryBytes);
        Assert.Equal(10L * 1024 * 1024 * 1024, first?.DiskBytes);
        Assert.Equal(new VirtualServerImage("12", "AlmaLinux 9"), Assert.Single(images.Value ?? []));
        Assert.Equal(new[] { "1", "2", "3" }, locations.Value?.Select(location => location.Id).ToArray());
        Assert.Contains("enabled=true", harness.Stub.Last(HttpMethod.Get, ProviderHarness.Path("media/templates")).Address.Query, StringComparison.Ordinal);
    }

    /// <summary>
    /// The listing follows the page numbers to the last page and answers every server once, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ListServers_FollowsThePagesToTheEnd()
    {
        var harness = new ProviderHarness();
        harness.Stub.Reply(
                HttpMethod.Get,
                ProviderHarness.Path("servers?results=200&page=1"),
                HttpStatusCode.OK,
                VirtFusionSamples.Text(VirtFusionSamples.ServersPage))
            .Reply(
                HttpMethod.Get,
                ProviderHarness.Path("servers?results=200&page=2"),
                HttpStatusCode.OK,
                SecondPage());

        var servers = await VirtualServerContract.AssertListServersIsCompleteAsync(harness.Provider, ProviderHarness.Server());

        Assert.Equal(servers.Count, servers.Select(server => server.ProvisioningRef).Distinct().Count());
        Assert.Contains(servers, server => server.ProvisioningRef == "5" && server.Domain == "Avaricious Trade");
    }

    /// <summary>
    /// A cursor this plugin cannot have handed out is refused before any request.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ListServers_ForeignCursor_IsRefused()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.ListServersAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), "abc"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Empty(harness.Stub.Requests);
    }

    /// <summary>
    /// The connection test checks the token on <c>/connect</c> and counts the servers.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task TestConnection_AcceptedToken_IsConnectedWithTheServerCount()
    {
        var harness = new ProviderHarness();
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("connect"), HttpStatusCode.OK, "[]")
            .Reply(HttpMethod.Get, ProviderHarness.Path("servers"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.ServersPage));

        var result = await VirtualServerContract.AssertTestConnectionAnswersAsync(
            harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()));

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal(27, result.AccountCount);
    }

    /// <summary>
    /// A refused token is <c>AuthenticationFailed</c>, and a Control Server that cannot be reached is <c>Unreachable</c>,
    /// both without an exception.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task TestConnection_Failures_AreAnsweredNotThrown()
    {
        var refused = new ProviderHarness();
        refused.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("connect"), HttpStatusCode.Unauthorized);
        var unreachable = new ProviderHarness();
        unreachable.Stub.Drop(HttpMethod.Get, ProviderHarness.Path("connect"));
        var context = new PanelTestConnectionContext(ProviderHarness.Server());

        var denied = await refused.Provider.TestServerConnectionAsync(context, CancellationToken.None);
        var down = await unreachable.Provider.TestServerConnectionAsync(context, CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, denied.Outcome);
        Assert.Equal(PanelConnectionOutcome.Unreachable, down.Outcome);
    }

    /// <summary>
    /// Every operation on a server the Control Server does not hold answers as the SDK contract requires: <c>NotFound</c>,
    /// and <c>AlreadyApplied</c> for the terminate.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task UnknownServer_AnswersNotFoundEverywhere()
    {
        var harness = new ProviderHarness().WithoutServer(999999);

        await VirtualServerContract.AssertUnknownServerIsNotFoundAsync(
            harness.Provider,
            ProviderHarness.On(999999),
            new PanelPackage("1"),
            "8");
    }

    /// <summary>
    /// Every request goes to the Control Server of the saved record over HTTPS with the token as a bearer header, on a
    /// client the transport created for that server record.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task Requests_UseThePerServerClientAndTheBearerToken()
    {
        var harness = new ProviderHarness().WithServer(69);

        await harness.Provider.RebuildServerAsync(
            new VirtualServerRebuildContext(ProviderHarness.Server(), new PanelService(42, "69"), "8", ProviderHarness.SamplePassword),
            CancellationToken.None);

        var request = Assert.Single(harness.Stub.Requests);
        Assert.Equal("https://panel.example.test/api/v1/servers/69", request.Address.ToString());
        Assert.Equal("Bearer " + ProviderHarness.Token, request.Headers["Authorization"]);
        Assert.Equal(0, harness.Transport.PlainClients);
        Assert.Equal(ProviderHarness.Host, Assert.Single(harness.Transport.ServerClients).Hostname);
    }

    /// <summary>
    /// Builds the second page of the documented server list: the documented first page renumbered as page 2, every server
    /// id moved up by 1000 so no server repeats. The documented example repeats a member of one server, which a strict
    /// JSON document model refuses, so the text is changed instead of parsed.
    /// </summary>
    /// <returns>The JSON text.</returns>
    private static string SecondPage()
    {
        var text = VirtFusionSamples.Text(VirtFusionSamples.ServersPage)
            .Replace("\"current_page\": 1", "\"current_page\": 2", StringComparison.Ordinal);
        return Regex.Replace(
            text,
            "\"id\": (\\d+)",
            match => "\"id\": " + (1000 + int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Builds a harness with server 69, whose owner 1 carries the given relation string.
    /// </summary>
    /// <param name="relation">The relation string of the owner.</param>
    /// <returns>The harness.</returns>
    private static ProviderHarness WithOwner(string relation)
    {
        var harness = new ProviderHarness().WithServer(69);
        harness.Stub.Reply(
            HttpMethod.Get,
            ProviderHarness.Path("users/1"),
            HttpStatusCode.OK,
            VirtFusionSamples.Edit(VirtFusionSamples.User, document => document["data"]!["relationStrs"]![0] = relation));
        return harness;
    }
}
