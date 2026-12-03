using System.Net.Http.Headers;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;

/// <summary>
/// Where a VirtFusion Control Server answers and the API token the plugin signs its requests with. The address is the
/// host name and optional port of the server record the operator saved, always over HTTPS: a record saved without SSL
/// gets no endpoint, so the token can never travel in clear text. The token goes only in the authorization header, never
/// in an address, and never appears in <see cref="ToString"/>.
/// </summary>
public sealed class VirtFusionEndpoint
{
    /// <summary>
    /// The scheme of the authorization header.
    /// </summary>
    private const string BearerScheme = "Bearer";

    /// <summary>
    /// The separator between two query arguments.
    /// </summary>
    private const string ArgumentSeparator = "&";

    /// <summary>
    /// The separator between the name and the value of a query argument.
    /// </summary>
    private const string ValueSeparator = "=";

    /// <summary>
    /// The API token, kept private so only the header builder can read it.
    /// </summary>
    private readonly string _token;

    /// <summary>
    /// Initializes the endpoint.
    /// </summary>
    /// <param name="baseAddress">The Control Server's address: HTTPS, host and port, no path.</param>
    /// <param name="token">The API token.</param>
    private VirtFusionEndpoint(Uri baseAddress, string token)
    {
        BaseAddress = baseAddress;
        _token = token;
    }

    /// <summary>
    /// Gets the Control Server's address: HTTPS, the host and the port, no path.
    /// </summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// Builds the endpoint of a server the host saved.
    /// </summary>
    /// <param name="server">The server: host name, optional port, the SSL setting and the API token.</param>
    /// <returns>
    /// The endpoint, or <see langword="null"/> when there is no token, the token holds a space or a control character,
    /// the server is not saved with SSL, or the host name or the port is not valid.
    /// </returns>
    public static VirtFusionEndpoint? TryCreate(PanelServerConnection server)
    {
        if (!server.UseSsl || string.IsNullOrWhiteSpace(server.ApiToken) || server.ApiToken.Any(IsUnsafeInHeader))
        {
            return null;
        }

        try
        {
            return new VirtFusionEndpoint(
                PanelServerAddress.BaseUri(server, VirtFusionConnectionDefaults.Port),
                server.ApiToken);
        }
        catch (ArgumentException)
        {
            // The SDK refuses a host name or a port that is not one; the record is then unusable, not a fault.
            return null;
        }
    }

    /// <summary>
    /// Builds the address of an API call.
    /// </summary>
    /// <param name="path">The path below <c>/api/v1/</c>, with every caller value already escaped.</param>
    /// <param name="query">The query arguments, holding every name and value in clear text.</param>
    /// <returns>The absolute address with the arguments escaped.</returns>
    public Uri Resolve(string path, IEnumerable<KeyValuePair<string, string>> query)
    {
        var text = string.Join(
            ArgumentSeparator,
            query.Select(pair => Uri.EscapeDataString(pair.Key) + ValueSeparator + Uri.EscapeDataString(pair.Value)));
        var relative = "/" + VirtFusionConnectionDefaults.ApiRoot + "/" + path + (text.Length == 0 ? string.Empty : "?" + text);
        return new Uri(BaseAddress, relative);
    }

    /// <summary>
    /// Builds an address on the Control Server from a path VirtFusion answered, such as the login address of a console
    /// session. Only a path on this Control Server is accepted, so an answer can never send a client elsewhere.
    /// </summary>
    /// <param name="pathAndQuery">The path and query, which must start with one slash.</param>
    /// <returns>The absolute address, or <see langword="null"/> when the text is not a path on this Control Server.</returns>
    public Uri? ResolvePanelPath(string? pathAndQuery)
    {
        if (string.IsNullOrEmpty(pathAndQuery)
            || pathAndQuery[0] != '/'
            || pathAndQuery.StartsWith("//", StringComparison.Ordinal)
            || pathAndQuery.Contains('\\', StringComparison.Ordinal)
            || pathAndQuery.Any(char.IsControl))
        {
            return null;
        }

        var address = new Uri(BaseAddress, pathAndQuery);
        var sameServer = address.Scheme == BaseAddress.Scheme
            && string.Equals(address.Host, BaseAddress.Host, StringComparison.OrdinalIgnoreCase)
            && address.Port == BaseAddress.Port;
        return sameServer ? address : null;
    }

    /// <summary>
    /// Builds the authorization header of a request.
    /// </summary>
    /// <returns>The bearer header; its value is a secret.</returns>
    public AuthenticationHeaderValue Authorization()
    {
        return new AuthenticationHeaderValue(BearerScheme, _token);
    }

    /// <summary>
    /// Describes the endpoint without its token, so a log line or a failed assertion cannot leak it.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"VirtFusionEndpoint {{ BaseAddress = {BaseAddress}, Token = *** }}";
    }

    /// <summary>
    /// Tells whether a character of a token would break a header: a space or a control character.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a space or a control character.</returns>
    private static bool IsUnsafeInHeader(char character)
    {
        return char.IsWhiteSpace(character) || char.IsControl(character);
    }
}
