using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Application;

/// <summary>
/// The create: the user of the client, the server, its name and its build, the refusals that come before anything is
/// paid for, and the retries that must never create a second server.
/// </summary>
public sealed class VirtFusionCreateTests
{
    /// <summary>
    /// The generated root password of the documented build answer.
    /// </summary>
    private const string BuiltPassword = "uv1dmfUUaENhNpbrGUwD";

    /// <summary>
    /// A create for a new client creates the user, the server in the default group, names it and builds it, and answers
    /// the server id, its public address and the password VirtFusion generated.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_NewClient_CreatesNamesAndBuildsTheServer()
    {
        var harness = new ProviderHarness().WithNewClientCreate();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.NotNull(result.Value);
        Assert.Equal("70", result.Value.ProvisioningRef);
        Assert.Equal("192.168.4.21", result.Value.IpAddress);
        Assert.Equal(BuiltPassword, result.Value.GeneratedPassword);
        Assert.False(result.Value.PasswordUnknown);

        var user = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("users")));
        Assert.Equal(ProviderHarness.Relation, (string?)user["relStr"]);
        Assert.False((bool?)user["sendMail"]);

        var server = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers")));
        Assert.Equal(1, (int?)server["packageId"]);
        Assert.Equal(2, (int?)server["userId"]);
        Assert.Equal(1, (int?)server["hypervisorId"]);
        Assert.Equal(1, (int?)server["ipv4"]);

        var name = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Put, ProviderHarness.Path("servers/70/modify/name")));
        Assert.Equal(ProviderHarness.SampleName, (string?)name["name"]);

        var build = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers/70/build")));
        Assert.Equal(8, (int?)build["operatingSystemId"]);
        Assert.False((bool?)build["email"]);
        Assert.Null(build["sshKeys"]);
    }

    /// <summary>
    /// The requested root password, the token, the client's email address and the generated password never reach a log
    /// line or a request other than where they belong, and the result prints the generated password masked.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_KeepsSecretsOutOfLogsRequestsAndPrintedResults()
    {
        var harness = new ProviderHarness().WithNewClientCreate();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var logged = harness.LoggedText();
        Assert.DoesNotContain(ProviderHarness.SamplePassword, logged, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.Token, logged, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.ClientEmail, logged, StringComparison.Ordinal);
        Assert.DoesNotContain(BuiltPassword, logged, StringComparison.Ordinal);
        Assert.All(harness.Stub.Requests, request =>
        {
            Assert.DoesNotContain(ProviderHarness.SamplePassword, request.Body, StringComparison.Ordinal);
            Assert.DoesNotContain(ProviderHarness.Token, request.Address.ToString(), StringComparison.Ordinal);
            Assert.Equal("Bearer " + ProviderHarness.Token, request.Headers["Authorization"]);
        });
        Assert.NotNull(result.Value);
        VirtualServerContract.AssertHidesSecrets(result.Value, BuiltPassword);
    }

    /// <summary>
    /// A retry after a lost answer finds the server under its name among the client's servers and answers it
    /// <c>AlreadyApplied</c> with the same reference, without creating a second server, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RepeatedAfterALostAnswer_NeverCreatesASecondServer()
    {
        var harness = new ProviderHarness().WithNewClientCreate().WithEarlierServer("queued");

        await VirtualServerContract.AssertCreateIsIdempotentAsync(harness.Provider, ProviderHarness.Create());

        Assert.Equal(1, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
        Assert.Equal(1, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/70/build")));
    }

    /// <summary>
    /// A repeat after the build answers the earlier server without a password and with the password marked unknown, so
    /// the host offers a reset, as the SDK contract checks.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RepeatAfterTheBuild_ReportsTheLostPassword()
    {
        var harness = new ProviderHarness().WithCatalogue().WithEarlierServer("complete");

        var instance = await VirtualServerContract.AssertLostPasswordIsReportedAsync(harness.Provider, ProviderHarness.Create());

        Assert.Equal("70", instance.ProvisioningRef);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
    }

    /// <summary>
    /// A repeat that finds the named server still waiting for its build (the build call was lost before it arrived)
    /// builds it and answers <c>AlreadyApplied</c> with the generated password.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RepeatBeforeTheBuild_BuildsTheEarlierServer()
    {
        var harness = new ProviderHarness().WithEarlierServer("allocated");
        harness.Stub.Reply(
            HttpMethod.Post,
            ProviderHarness.Path("servers/70/build"),
            HttpStatusCode.OK,
            VirtFusionSamples.ServerWith(VirtFusionSamples.ServerBuilt, 70, ProviderHarness.SampleName));

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(BuiltPassword, result.Value?.GeneratedPassword);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
    }

    /// <summary>
    /// A create whose answer was lost after the server was created but before it was named adopts that unnamed server on
    /// the retry instead of paying for a second one.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RetryAfterALostRename_AdoptsTheUnnamedServer()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Clear(HttpMethod.Put, ProviderHarness.Path("servers/70/modify/name"))
            .Drop(HttpMethod.Put, ProviderHarness.Path("servers/70/modify/name"))
            .Reply(HttpMethod.Put, ProviderHarness.Path("servers/70/modify/name"), HttpStatusCode.Created);

        await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        harness.Stub.Clear(HttpMethod.Get, ProviderHarness.Path("users/" + ProviderHarness.Relation + "/byExtRelation"))
            .Reply(
                HttpMethod.Get,
                ProviderHarness.Path("users/" + ProviderHarness.Relation + "/byExtRelation"),
                HttpStatusCode.OK,
                VirtFusionSamples.Edit(VirtFusionSamples.User, document => document["data"]!["id"] = 2))
            .Reply(
                HttpMethod.Get,
                ProviderHarness.Path("servers/user/2"),
                HttpStatusCode.OK,
                VirtFusionSamples.Edit(VirtFusionSamples.UserServers, document =>
                {
                    var server = document["data"]![0]!;
                    server["id"] = 70;
                    server["name"] = string.Empty;
                    server["state"] = "allocated";
                    server["resources"]!["memory"] = 1024;
                    server["resources"]!["storage"] = 10;
                    server["resources"]!["cpuCores"] = 1;
                }))
            .Reply(
                HttpMethod.Get,
                ProviderHarness.Path("servers/70"),
                HttpStatusCode.OK,
                VirtFusionSamples.Text(VirtFusionSamples.ServerCreated));

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal("70", result.Value?.ProvisioningRef);
        Assert.Equal(1, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
    }

    /// <summary>
    /// A create VirtFusion refuses with 422 (its documented validation answer, which is also how a group without room
    /// can only show) is refused with <c>Other</c>, never answered active, and nothing is named or built.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RefusedByTheControlServer_IsRefusedAndNothingIsBuilt()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Clear(HttpMethod.Post, ProviderHarness.Path("servers"))
            .Reply(HttpMethod.Post, ProviderHarness.Path("servers"), HttpStatusCode.UnprocessableEntity, VirtFusionSamples.Text(VirtFusionSamples.CreateRejected));

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Put, ProviderHarness.Path("servers/70/modify/name")));
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers/70/build")));
        Assert.DoesNotContain("Invalid or disabled firewall ruleset", harness.LoggedText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// A Control Server that cannot be reached during the create makes the call throw, so the host keeps the service
    /// pending and retries; it is never answered as created, and the exception names neither the host nor the token.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_Unreachable_ThrowsSoTheServiceStaysPending()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Clear(HttpMethod.Post, ProviderHarness.Path("servers"))
            .Drop(HttpMethod.Post, ProviderHarness.Path("servers"));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unreachable, exception.Kind);
        Assert.DoesNotContain(ProviderHarness.Host, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.Token, exception.Message, StringComparison.Ordinal);
        Assert.Null(exception.InnerException);
    }

    /// <summary>
    /// A rate limit (429) during the create is thrown, never turned into an outcome.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_RateLimited_Throws()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Clear(HttpMethod.Post, ProviderHarness.Path("servers"))
            .Reply(HttpMethod.Post, ProviderHarness.Path("servers"), HttpStatusCode.TooManyRequests, VirtFusionSamples.Text(VirtFusionSamples.RateLimited));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(
            () => harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.RateLimited, exception.Kind);
    }

    /// <summary>
    /// A plan that is not a package, an image the package does not offer and a name VirtFusion would refuse are refused
    /// before any server is created.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <param name="image">The image.</param>
    /// <param name="name">The server name.</param>
    /// <param name="reason">The expected refusal.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData("99", "8", ProviderHarness.SampleName, PanelRefusalReason.PackageUnknown)]
    [InlineData("small", "8", ProviderHarness.SampleName, PanelRefusalReason.PackageUnknown)]
    [InlineData("1", "12345", ProviderHarness.SampleName, PanelRefusalReason.ImageUnknown)]
    [InlineData("1", "debian", ProviderHarness.SampleName, PanelRefusalReason.ImageUnknown)]
    [InlineData("1", "8", "ab", PanelRefusalReason.NameInvalid)]
    [InlineData("1", "8", " web-0142", PanelRefusalReason.NameInvalid)]
    public async Task CreateServer_InvalidRequest_IsRefusedBeforeAnythingIsCreated(
        string plan,
        string image,
        string name,
        PanelRefusalReason reason)
    {
        var harness = new ProviderHarness().WithNewClientCreate();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(name, plan, image), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("users")));
    }

    /// <summary>
    /// A location the host chose is used as the hypervisor group; one that is not an enabled group is refused with
    /// <c>Other</c>, as the SDK asks.
    /// </summary>
    /// <param name="location">The location.</param>
    /// <param name="created">Whether the server is created.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData("3", true)]
    [InlineData("42", false)]
    [InlineData("eu-west", false)]
    public async Task CreateServer_Location_IsTheHypervisorGroup(string location, bool created)
    {
        var harness = new ProviderHarness().WithNewClientCreate();

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(location: location), CancellationToken.None);

        if (created)
        {
            Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
            var body = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers")));
            Assert.Equal(3, (int?)body["hypervisorId"]);
        }
        else
        {
            Assert.Equal(PanelRefusalReason.Other, result.Reason);
            Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
        }
    }

    /// <summary>
    /// The hypervisor group and the IPv4 count of the settings are used when the host chose no location.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_Settings_ChooseTheGroupAndTheAddressCount()
    {
        var harness = new ProviderHarness(new Dictionary<string, string?> { ["hypervisorGroup"] = "2", ["ipv4Addresses"] = "2" })
            .WithNewClientCreate();

        await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        var body = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers")));
        Assert.Equal(2, (int?)body["hypervisorId"]);
        Assert.Equal(2, (int?)body["ipv4"]);
    }

    /// <summary>
    /// An email address that already belongs to a VirtFusion user the plugin did not link is refused with <c>Other</c>,
    /// and the address is not logged.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_EmailTakenByAnUnlinkedUser_IsRefused()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Clear(HttpMethod.Post, ProviderHarness.Path("users"))
            .Reply(HttpMethod.Post, ProviderHarness.Path("users"), HttpStatusCode.Conflict, VirtFusionSamples.Text(VirtFusionSamples.EmailExists));

        var result = await harness.Provider.CreateServerAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(0, harness.Stub.Count(HttpMethod.Post, ProviderHarness.Path("servers")));
        Assert.DoesNotContain(ProviderHarness.ClientEmail, harness.LoggedText(), StringComparison.Ordinal);
    }

    /// <summary>
    /// An SSH key is added to the user's account once and its id is sent with the build; a key the account already holds
    /// is reused.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task CreateServer_WithAnSshKey_AddsItAndSendsItsId()
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        harness.Stub.Reply(HttpMethod.Get, ProviderHarness.Path("ssh_keys/user/2"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.SshKeys))
            .Reply(HttpMethod.Post, ProviderHarness.Path("ssh_keys"), HttpStatusCode.Created, VirtFusionSamples.Text(VirtFusionSamples.SshKeyAdded));

        await harness.Provider.CreateServerAsync(
            ProviderHarness.Create(sshKey: "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAISampleKeyOnly sample"),
            CancellationToken.None);

        var build = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("servers/70/build")));
        Assert.Equal(2, (int?)build["sshKeys"]![0]);
        var key = ProviderHarness.Body(harness.Stub.Last(HttpMethod.Post, ProviderHarness.Path("ssh_keys")));
        Assert.Equal(2, (int?)key["userId"]);
        Assert.Equal("hostpanel-service-42", (string?)key["name"]);
    }

    /// <summary>
    /// A server record saved without SSL, or without a token, sends nothing and is refused with <c>AccessDenied</c>.
    /// </summary>
    /// <param name="useSsl">The SSL setting.</param>
    /// <param name="token">The token.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData(false, ProviderHarness.Token)]
    [InlineData(true, null)]
    [InlineData(true, "token with space")]
    public async Task CreateServer_UnusableServerRecord_SendsNothing(bool useSsl, string? token)
    {
        var harness = new ProviderHarness().WithNewClientCreate();
        var context = ProviderHarness.Create() with { Server = ProviderHarness.Server(token, useSsl) };

        var result = await harness.Provider.CreateServerAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Stub.Requests);
    }
}
