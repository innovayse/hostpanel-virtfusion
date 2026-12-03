using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Infrastructure;

/// <summary>
/// The endpoint: which server records can be called, where requests go and that the token never shows.
/// </summary>
public sealed class VirtFusionEndpointTests
{
    /// <summary>
    /// A record with SSL, a host name and a token gets an HTTPS endpoint on the default port, and calls go below
    /// <c>/api/v1/</c> with their arguments escaped.
    /// </summary>
    [Fact]
    public void TryCreate_ValidRecord_ResolvesBelowTheApiRoot()
    {
        var endpoint = VirtFusionEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        var address = endpoint.Resolve("servers", [new("results", "200"), new("page", "1")]);
        Assert.Equal("https://panel.example.test/api/v1/servers?results=200&page=1", address.ToString());
    }

    /// <summary>
    /// A record with a port keeps it.
    /// </summary>
    [Fact]
    public void TryCreate_RecordWithAPort_KeepsThePort()
    {
        var server = ProviderHarness.Server() with { Port = 8443 };

        var endpoint = VirtFusionEndpoint.TryCreate(server);

        Assert.Equal(8443, endpoint?.BaseAddress.Port);
    }

    /// <summary>
    /// A record without SSL, without a token, with a token that would break a header, or with a host name that is not one
    /// gets no endpoint, so nothing is sent.
    /// </summary>
    /// <param name="useSsl">The SSL setting.</param>
    /// <param name="token">The token.</param>
    /// <param name="host">The host name.</param>
    [Theory]
    [InlineData(false, ProviderHarness.Token, ProviderHarness.Host)]
    [InlineData(true, null, ProviderHarness.Host)]
    [InlineData(true, "", ProviderHarness.Host)]
    [InlineData(true, "a b", ProviderHarness.Host)]
    [InlineData(true, "a\nb", ProviderHarness.Host)]
    [InlineData(true, ProviderHarness.Token, "panel.example.test/evil")]
    [InlineData(true, ProviderHarness.Token, "user@panel.example.test")]
    public void TryCreate_UnusableRecord_IsNull(bool useSsl, string? token, string host)
    {
        Assert.Null(VirtFusionEndpoint.TryCreate(ProviderHarness.Server(token, useSsl, host)));
    }

    /// <summary>
    /// The description of an endpoint never shows the token.
    /// </summary>
    [Fact]
    public void ToString_HidesTheToken()
    {
        var endpoint = VirtFusionEndpoint.TryCreate(ProviderHarness.Server());

        Assert.DoesNotContain(ProviderHarness.Token, endpoint?.ToString(), StringComparison.Ordinal);
        Assert.Equal("Bearer", endpoint?.Authorization().Scheme);
    }

    /// <summary>
    /// A path VirtFusion answers is accepted only as a path on this Control Server; anything that could send a client
    /// elsewhere is refused.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="accepted">Whether it is accepted.</param>
    [Theory]
    [InlineData("/token_authenticate/?1=a&2=b", true)]
    [InlineData("//evil.example.test/token_authenticate", false)]
    [InlineData("https://evil.example.test/token_authenticate", false)]
    [InlineData("/\\evil.example.test", false)]
    [InlineData("token_authenticate", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ResolvePanelPath_AcceptsOnlyAPathOnTheControlServer(string? path, bool accepted)
    {
        var endpoint = VirtFusionEndpoint.TryCreate(ProviderHarness.Server());

        var address = endpoint?.ResolvePanelPath(path);

        Assert.Equal(accepted, address is not null);
        if (address is not null)
        {
            Assert.Equal(ProviderHarness.Host, address.Host);
        }
    }

    /// <summary>
    /// The relation string is one escaped path segment.
    /// </summary>
    [Fact]
    public void Paths_EscapeTheRelationString()
    {
        Assert.Equal("users/hostpanel-a%20b/byExtRelation", VirtFusionPaths.UserByRelation("hostpanel-a b"));
    }

    /// <summary>
    /// A record built only from the SDK's own type, the way the host passes it, is usable.
    /// </summary>
    [Fact]
    public void TryCreate_HostRecord_IsUsable()
    {
        var server = new PanelServerConnection(1, "vf", "203.0.113.10", null, 443, true, null, null, ProviderHarness.Token);

        Assert.Equal("https://203.0.113.10/", VirtFusionEndpoint.TryCreate(server)?.BaseAddress.ToString());
    }
}
