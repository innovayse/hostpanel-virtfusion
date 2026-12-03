using System.Net;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.VirtualServers;
using Innovayse.Hostpanel.Plugins.VirtFusion.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: the stub Control
/// Server behind a fake transport, a recording logger and a clock the test controls. It is the one place a provider is
/// built in the tests, and it also builds the contexts the tests send and queues the replies of the common routes.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>
    /// The host name of the saved server; a reserved test name, never resolved.
    /// </summary>
    public const string Host = "panel.example.test";

    /// <summary>
    /// The API token of the saved server; synthetic.
    /// </summary>
    public const string Token = "vf-sample-token-5f1c0e7a";

    /// <summary>
    /// The root password every sample create asks for; synthetic. VirtFusion cannot set it and the plugin never sends it.
    /// </summary>
    public const string SamplePassword = "Sample-pass-9154";

    /// <summary>
    /// The server name the sample create asks for.
    /// </summary>
    public const string SampleName = "web-0142";

    /// <summary>
    /// The client reference of the sample client.
    /// </summary>
    public const string ClientReference = "client-1";

    /// <summary>
    /// The relation string the plugin writes for the sample client.
    /// </summary>
    public const string Relation = "hostpanel-client-1";

    /// <summary>
    /// The email address of the sample client; synthetic, and personal data the plugin must not log.
    /// </summary>
    public const string ClientEmail = "owner@example.test";

    /// <summary>
    /// The path prefix of every API call.
    /// </summary>
    public const string Api = "/api/v1/";

    /// <summary>
    /// The moment the clock starts at: inside the second traffic period of the documented traffic sample.
    /// </summary>
    public static readonly DateTimeOffset Now = new(2025, 1, 20, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Initializes the harness with no plugin settings.
    /// </summary>
    public ProviderHarness()
        : this(new Dictionary<string, string?>())
    {
    }

    /// <summary>
    /// Initializes the harness.
    /// </summary>
    /// <param name="settings">The plugin settings by key, as the operator saved them.</param>
    public ProviderHarness(IReadOnlyDictionary<string, string?> settings)
    {
        Stub = new StubHttpServer();
        Transport = new FakePanelTransport(Stub);
        Log = new RecordingLogger<VirtFusionProvisioningProvider>();
        Clock = new FakeTimeProvider(Now);
        var configuration = settings.ToDictionary(
            pair => "integration:" + VirtFusionProvisioningProvider.PluginId + ":" + pair.Key,
            pair => pair.Value);
        Provider = new VirtFusionProvisioningProvider(
            new ConfigurationBuilder().AddInMemoryCollection(configuration).Build(),
            Log,
            Transport,
            Clock);
    }

    /// <summary>
    /// Gets the stub Control Server.
    /// </summary>
    public StubHttpServer Stub { get; }

    /// <summary>
    /// Gets the fake transport.
    /// </summary>
    public FakePanelTransport Transport { get; }

    /// <summary>
    /// Gets the logger the provider writes to.
    /// </summary>
    public RecordingLogger<VirtFusionProvisioningProvider> Log { get; }

    /// <summary>
    /// Gets the clock.
    /// </summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>
    /// Gets the provider under test.
    /// </summary>
    public VirtFusionProvisioningProvider Provider { get; }

    /// <summary>
    /// Builds the saved server record of the stub, reached over HTTPS on the default port.
    /// </summary>
    /// <param name="token">The token to use.</param>
    /// <param name="useSsl">The server's SSL setting.</param>
    /// <param name="host">The host name.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? token = Token, bool useSsl = true, string host = Host)
    {
        return new PanelServerConnection(7, "virtfusion-one", host, null, null, useSsl, null, null, token);
    }

    /// <summary>
    /// Builds the context of an operation on one server.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext On(int serverId)
    {
        return new PanelAccountContext(Server(), new PanelService(42, serverId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Builds a create for the sample client.
    /// </summary>
    /// <param name="name">The server name the host chose.</param>
    /// <param name="plan">The plan: a package id.</param>
    /// <param name="image">The image: a template id.</param>
    /// <param name="sshKey">An SSH public key, or <see langword="null"/> for none.</param>
    /// <param name="location">The location: a hypervisor group id, or <see langword="null"/> for the default.</param>
    /// <returns>The context.</returns>
    public static VirtualServerCreateContext Create(
        string name = SampleName,
        string plan = "1",
        string image = "8",
        string? sshKey = null,
        string? location = null)
    {
        return new VirtualServerCreateContext(
            Server(),
            new PanelService(42, null),
            new PanelClientRef(ClientReference, ClientEmail, "Sample Client"),
            new PanelPackage(plan),
            image,
            name,
            SamplePassword,
            sshKey)
        {
            LocationId = location,
        };
    }

    /// <summary>
    /// Builds the full path of an API call.
    /// </summary>
    /// <param name="path">The path below <c>/api/v1/</c>.</param>
    /// <returns>The path.</returns>
    public static string Path(string path)
    {
        return Api + path;
    }

    /// <summary>
    /// Queues the catalogue replies a create reads: packages, the templates of package 1 and the hypervisor groups.
    /// </summary>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness WithCatalogue()
    {
        Stub.Reply(HttpMethod.Get, Path("packages"), HttpStatusCode.OK, VirtFusionSamples.Text(VirtFusionSamples.Packages))
            .Reply(
                HttpMethod.Get,
                Path("media/templates/fromServerPackageSpec/1"),
                HttpStatusCode.OK,
                VirtFusionSamples.Text(VirtFusionSamples.PackageTemplates))
            .Reply(
                HttpMethod.Get,
                Path("compute/hypervisors/groups"),
                HttpStatusCode.OK,
                VirtFusionSamples.Text(VirtFusionSamples.HypervisorGroups));
        return this;
    }

    /// <summary>
    /// Queues the replies of a create for a client that has no VirtFusion user yet: the lookup answers 404 once, the user
    /// is created as user 2, the server is created as server 70, renamed and built.
    /// </summary>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness WithNewClientCreate()
    {
        WithCatalogue();
        Stub.Reply(HttpMethod.Get, Path("users/" + Relation + "/byExtRelation"), HttpStatusCode.NotFound, VirtFusionSamples.Text(VirtFusionSamples.UserNotFound))
            .Reply(HttpMethod.Post, Path("users"), HttpStatusCode.Created, VirtFusionSamples.Text(VirtFusionSamples.UserCreated))
            .Reply(HttpMethod.Post, Path("servers"), HttpStatusCode.Created, VirtFusionSamples.Text(VirtFusionSamples.ServerCreated))
            .Reply(HttpMethod.Put, Path("servers/70/modify/name"), HttpStatusCode.Created)
            .Reply(
                HttpMethod.Post,
                Path("servers/70/build"),
                HttpStatusCode.OK,
                VirtFusionSamples.ServerWith(VirtFusionSamples.ServerBuilt, 70, SampleName));
        return this;
    }

    /// <summary>
    /// Queues the replies a repeated create reads once the client's user exists: the lookup answers user 2, whose one
    /// server is server 70 under the sample name in the given state, and the server itself.
    /// </summary>
    /// <param name="state">The state of server 70.</param>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness WithEarlierServer(string state)
    {
        Stub.Reply(
                HttpMethod.Get,
                Path("users/" + Relation + "/byExtRelation"),
                HttpStatusCode.OK,
                VirtFusionSamples.Edit(VirtFusionSamples.User, document => document["data"]!["id"] = 2))
            .Reply(
                HttpMethod.Get,
                Path("servers/user/2"),
                HttpStatusCode.OK,
                VirtFusionSamples.Edit(VirtFusionSamples.UserServers, document =>
                {
                    var server = document["data"]![0]!;
                    server["id"] = 70;
                    server["name"] = SampleName;
                    server["state"] = state;
                }))
            .Reply(
                HttpMethod.Get,
                Path("servers/70"),
                HttpStatusCode.OK,
                VirtFusionSamples.ServerWith(VirtFusionSamples.Server, 70, SampleName, state));
        return this;
    }

    /// <summary>
    /// Queues a full server for a server id.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="suspended">Whether the server is suspended.</param>
    /// <param name="state">The state word, or <see langword="null"/> for the documented <c>complete</c>.</param>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness WithServer(int serverId, bool suspended = false, string? state = null)
    {
        Stub.Reply(
            HttpMethod.Get,
            Path("servers/" + serverId),
            HttpStatusCode.OK,
            VirtFusionSamples.ServerWith(VirtFusionSamples.Server, serverId, null, state, suspended));
        return this;
    }

    /// <summary>
    /// Queues the 404 of a server the Control Server does not hold.
    /// </summary>
    /// <param name="serverId">The server id.</param>
    /// <returns>The harness, for chaining.</returns>
    public ProviderHarness WithoutServer(int serverId)
    {
        Stub.Reply(HttpMethod.Get, Path("servers/" + serverId), HttpStatusCode.NotFound, VirtFusionSamples.Text(VirtFusionSamples.ServerNotFound))
            .Reply(HttpMethod.Delete, Path("servers/" + serverId), HttpStatusCode.NotFound, VirtFusionSamples.Text(VirtFusionSamples.ServerNotFound));
        return this;
    }

    /// <summary>
    /// Collects every text the plugin produced that a secret must not reach: the log lines.
    /// </summary>
    /// <returns>The log lines joined.</returns>
    public string LoggedText()
    {
        return string.Join("\n", Log.Lines);
    }

    /// <summary>
    /// Parses the body of a recorded request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The parsed body.</returns>
    public static JsonNode Body(RecordedRequest request)
    {
        return JsonNode.Parse(request.Body)!;
    }
}
