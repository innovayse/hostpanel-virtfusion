using System.Net;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Infrastructure;

/// <summary>
/// The API client and its sender: how each answer of the Control Server is classified, and what a failure reveals.
/// </summary>
public sealed class VirtFusionApiClientTests
{
    /// <summary>
    /// A successful answer never prints its body, which holds the generated root password of a build or a reset.
    /// </summary>
    [Fact]
    public void Reply_PrintsWithoutItsBody()
    {
        var reply = new VirtFusionReply(HttpStatusCode.OK, "{\"data\":{\"settings\":{\"decryptedPassword\":\"s3cret\"}}}");

        var printed = reply.ToString();

        Assert.DoesNotContain("s3cret", printed, StringComparison.Ordinal);
        Assert.Contains("200", printed, StringComparison.Ordinal);
    }

    /// <summary>
    /// The server id the tests read.
    /// </summary>
    private const int ServerId = 69;

    /// <summary>
    /// The path of the server the tests read.
    /// </summary>
    private static readonly string ServerPath = ProviderHarness.Path("servers/69");

    /// <summary>
    /// A 404 with VirtFusion's error body is a missing server.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_VendorNotFound_IsNotFound()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.NotFound, VirtFusionSamples.Text(VirtFusionSamples.ServerNotFound));

        var result = await client.GetServerAsync(ServerId, CancellationToken.None);

        Assert.Equal(VirtFusionFailure.NotFound, result.Failure);
    }

    /// <summary>
    /// A 404 whose body is not VirtFusion's (the page of a proxy) is thrown, never taken for a missing server, so a
    /// terminate can never report a server as gone because a proxy answered.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_ProxyNotFound_Throws()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.NotFound, "<html><body>Not Found</body></html>");

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(() => client.GetServerAsync(ServerId, CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unexpected, exception.Kind);
    }

    /// <summary>
    /// A 401, which VirtFusion documents without a body, is a refused token.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_Unauthorized_IsAccessDenied()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.Unauthorized);

        var result = await client.GetServerAsync(ServerId, CancellationToken.None);

        Assert.Equal(VirtFusionFailure.AccessDenied, result.Failure);
    }

    /// <summary>
    /// A rate limit, a server error and a maintenance answer are thrown with their kind, and the message carries neither
    /// the body nor the token.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="kind">The expected kind.</param>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Theory]
    [InlineData(429, VirtFusionApiFailureKind.RateLimited)]
    [InlineData(500, VirtFusionApiFailureKind.ServerError)]
    [InlineData(503, VirtFusionApiFailureKind.ServerError)]
    [InlineData(400, VirtFusionApiFailureKind.Unexpected)]
    public async Task GetServer_TransientOrUnknownStatus_Throws(int status, VirtFusionApiFailureKind kind)
    {
        var (stub, client, log) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, (HttpStatusCode)status, VirtFusionSamples.Text(VirtFusionSamples.RateLimited));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(() => client.GetServerAsync(ServerId, CancellationToken.None));

        Assert.Equal(kind, exception.Kind);
        Assert.DoesNotContain("authentication attempts", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.Token, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("authentication attempts", string.Join("\n", log.Lines), StringComparison.Ordinal);
    }

    /// <summary>
    /// A redirect is thrown, never followed with the token.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_Redirect_Throws()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.Found);

        await Assert.ThrowsAsync<VirtFusionApiException>(() => client.GetServerAsync(ServerId, CancellationToken.None));

        Assert.Single(stub.Requests);
    }

    /// <summary>
    /// An answer that finally came from another address is thrown.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_AnswerFromAnotherHost_Throws()
    {
        var (stub, client, _) = Build();
        stub.Redirected(
            HttpMethod.Get,
            ServerPath,
            new Uri("https://elsewhere.example.test/api/v1/servers/69"),
            VirtFusionSamples.Text(VirtFusionSamples.Server));

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(() => client.GetServerAsync(ServerId, CancellationToken.None));

        Assert.DoesNotContain("elsewhere", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A success whose body is not the expected JSON is thrown.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_BodyNotJson_Throws()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.OK, "<html>maintenance</html>");

        var exception = await Assert.ThrowsAsync<VirtFusionApiException>(() => client.GetServerAsync(ServerId, CancellationToken.None));

        Assert.Equal(VirtFusionApiFailureKind.Unexpected, exception.Kind);
    }

    /// <summary>
    /// The documented server reads as its id, owner, state, group, first public address and resources.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task GetServer_DocumentedServer_IsMapped()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Get, ServerPath, HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Server));

        var result = await client.GetServerAsync(ServerId, CancellationToken.None);

        var server = result.Value;
        Assert.Equal(69, server.Id);
        Assert.Equal("Elliptical Way", server.Name);
        Assert.Equal(1, server.OwnerId);
        Assert.Equal("complete", server.State);
        Assert.False(server.Suspended);
        Assert.Equal(2, server.HypervisorGroupId);
        Assert.Equal("192.168.4.32", server.Ipv4Address);
        Assert.Equal(1024, server.MemoryMb);
        Assert.Equal(11, server.StorageGb);
        Assert.Equal(2, server.CpuCores);
    }

    /// <summary>
    /// The build answer carries the generated password, which the mapped value prints masked.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task BuildServer_DocumentedAnswer_CarriesThePasswordMasked()
    {
        var (stub, client, _) = Build();
        stub.Reply(HttpMethod.Post, ProviderHarness.Path("servers/9/build"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.ServerBuilt));

        var result = await client.BuildServerAsync(9, 1, "server 1", [], CancellationToken.None);

        Assert.Equal("uv1dmfUUaENhNpbrGUwD", result.Value.Password?.Value);
        Assert.DoesNotContain("uv1dmfUUaENhNpbrGUwD", result.Value.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The pages of a catalogue are read until the last one.
    /// </summary>
    /// <returns>A task that completes when the assertions ran.</returns>
    [Fact]
    public async Task ListHypervisorGroups_ReadsEveryPage()
    {
        var (stub, client, _) = Build();
        var first = VirtFusionSamples.Text(VirtFusionSamples.HypervisorGroups).Replace("\"last_page\": 1", "\"last_page\": 2", StringComparison.Ordinal);
        var second = VirtFusionSamples.Text(VirtFusionSamples.HypervisorGroups)
            .Replace("\"current_page\": 1", "\"current_page\": 2", StringComparison.Ordinal)
            .Replace("\"last_page\": 1", "\"last_page\": 2", StringComparison.Ordinal)
            .Replace("\"id\": ", "\"id\": 1", StringComparison.Ordinal);
        stub.Reply(HttpMethod.Get, ProviderHarness.Path("compute/hypervisors/groups?results=200&page=1"), HttpStatusCode.OK, first)
            .Reply(HttpMethod.Get, ProviderHarness.Path("compute/hypervisors/groups?results=200&page=2"), HttpStatusCode.OK, second);

        var result = await client.ListHypervisorGroupsAsync(CancellationToken.None);

        Assert.Equal(6, result.Value.Count);
        Assert.Equal(2, stub.Requests.Count);
    }

    /// <summary>
    /// Builds a client on the stub Control Server.
    /// </summary>
    /// <returns>The stub, the client and the logger.</returns>
    private static (StubHttpServer Stub, VirtFusionApiClient Client, RecordingLogger<VirtFusionApiClientTests> Log) Build()
    {
        var stub = new StubHttpServer();
        var log = new RecordingLogger<VirtFusionApiClientTests>();
        var endpoint = VirtFusionEndpoint.TryCreate(ProviderHarness.Server())
            ?? throw new InvalidOperationException("The sample server record must be usable.");
        var client = new VirtFusionApiClient(
            new HttpClient(stub, disposeHandler: false),
            endpoint,
            new FakeTimeProvider(ProviderHarness.Now),
            log,
            VirtFusionLimits.Default);
        return (stub, client, log);
    }
}
