using System.Globalization;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure;

/// <summary>
/// Turns VirtFusion's JSON shapes into Domain values. A shape that lacks what the plugin needs (an envelope without its
/// value, an id that is not greater than zero) is thrown as an unexpected answer, because acting on it would be a guess.
/// </summary>
internal static class VirtFusionWireMapper
{
    /// <summary>
    /// The interface type of the public interface of a server.
    /// </summary>
    private const string PublicInterface = "public";

    /// <summary>
    /// The format of the start and end of a traffic period.
    /// </summary>
    private const string TrafficMomentFormat = "yyyy-MM-dd HH:mm:ss";

    /// <summary>
    /// Takes the value out of an envelope.
    /// </summary>
    /// <typeparam name="T">The shape of the value.</typeparam>
    /// <param name="envelope">The envelope.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The value.</returns>
    /// <exception cref="VirtFusionApiException">The envelope has no value.</exception>
    public static T Open<T>(VirtFusionEnvelopeWire<T> envelope, string operation)
        where T : class
    {
        return envelope.Data ?? throw Missing(operation, "the answer has no data");
    }

    /// <summary>
    /// Maps a full server.
    /// </summary>
    /// <param name="wire">The server.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The server.</returns>
    /// <exception cref="VirtFusionApiException">The server has no valid id.</exception>
    public static VirtFusionServer ToServer(VirtFusionServerWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        var resources = wire.Settings?.Resources;
        return new VirtFusionServer(
            wire.Id,
            wire.Name ?? string.Empty,
            wire.OwnerId,
            wire.State,
            wire.Suspended,
            wire.Hypervisor?.GroupId,
            PublicIpv4(wire.Network),
            resources?.Memory,
            resources?.Storage,
            resources?.CpuCores);
    }

    /// <summary>
    /// Maps the answer of a build: the server and the root password VirtFusion generated.
    /// </summary>
    /// <param name="wire">The server as the build answered it.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The built server.</returns>
    /// <exception cref="VirtFusionApiException">The server has no valid id.</exception>
    public static VirtFusionBuiltServer ToBuiltServer(VirtFusionServerWire wire, string operation)
    {
        var password = wire.Settings?.DecryptedPassword;
        return new VirtFusionBuiltServer(
            ToServer(wire, operation),
            string.IsNullOrEmpty(password) ? null : new VirtFusionGeneratedPassword(password));
    }

    /// <summary>
    /// Maps a page of the short server list.
    /// </summary>
    /// <param name="wire">The page.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The page.</returns>
    /// <exception cref="VirtFusionApiException">A server has no valid id.</exception>
    public static VirtFusionPage<VirtFusionServerSummary> ToServerPage(
        VirtFusionPageWire<VirtFusionServerSummaryWire> wire,
        string operation)
    {
        var items = (wire.Data ?? [])
            .Select(server =>
            {
                RequireId(server.Id, operation);
                return new VirtFusionServerSummary(server.Id, server.Name ?? string.Empty, null, server.Suspended, null, null, null);
            })
            .ToList();
        return new VirtFusionPage<VirtFusionServerSummary>(items, wire.CurrentPage, wire.LastPage, wire.Total);
    }

    /// <summary>
    /// Maps the servers of a user.
    /// </summary>
    /// <param name="wire">The servers.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The servers.</returns>
    /// <exception cref="VirtFusionApiException">A server has no valid id.</exception>
    public static IReadOnlyList<VirtFusionServerSummary> ToUserServers(
        IEnumerable<VirtFusionUserServerWire> wire,
        string operation)
    {
        return wire
            .Select(server =>
            {
                RequireId(server.Id, operation);
                return new VirtFusionServerSummary(
                    server.Id,
                    server.Name ?? string.Empty,
                    server.State,
                    server.Suspended,
                    server.Resources?.Memory,
                    server.Resources?.Storage,
                    server.Resources?.CpuCores);
            })
            .ToList();
    }

    /// <summary>
    /// Maps a user.
    /// </summary>
    /// <param name="wire">The user.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The user.</returns>
    /// <exception cref="VirtFusionApiException">The user has no valid id.</exception>
    public static VirtFusionUser ToUser(VirtFusionUserWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        return new VirtFusionUser(wire.Id, wire.RelationStrs ?? []);
    }

    /// <summary>
    /// Maps an SSH key.
    /// </summary>
    /// <param name="wire">The key.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The key.</returns>
    /// <exception cref="VirtFusionApiException">The key has no valid id.</exception>
    public static VirtFusionSshKey ToSshKey(VirtFusionSshKeyWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        return new VirtFusionSshKey(wire.Id, wire.PublicKey ?? string.Empty);
    }

    /// <summary>
    /// Maps a package.
    /// </summary>
    /// <param name="wire">The package.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The package.</returns>
    /// <exception cref="VirtFusionApiException">The package has no valid id.</exception>
    public static VirtFusionPackage ToPackage(VirtFusionPackageWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        return new VirtFusionPackage(
            wire.Id,
            wire.Name ?? VirtFusionReferences.Format(wire.Id),
            wire.Enabled,
            wire.Memory,
            wire.PrimaryStorage,
            wire.CpuCores);
    }

    /// <summary>
    /// Maps a template; its display name is its name followed by its variant when it has one.
    /// </summary>
    /// <param name="wire">The template.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The template.</returns>
    /// <exception cref="VirtFusionApiException">The template has no valid id.</exception>
    public static VirtFusionTemplate ToTemplate(VirtFusionTemplateWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        var name = string.IsNullOrWhiteSpace(wire.Name) ? VirtFusionReferences.Format(wire.Id) : wire.Name.Trim();
        return new VirtFusionTemplate(
            wire.Id,
            string.IsNullOrWhiteSpace(wire.Variant) ? name : name + " " + wire.Variant.Trim());
    }

    /// <summary>
    /// Maps the template groups of a package to the ids of their templates.
    /// </summary>
    /// <param name="wire">The groups.</param>
    /// <returns>Every template id once.</returns>
    public static IReadOnlyList<int> ToTemplateIds(IEnumerable<VirtFusionTemplateGroupWire> wire)
    {
        return wire
            .SelectMany(group => group.Templates ?? [])
            .Select(template => template.Id)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Maps a hypervisor group.
    /// </summary>
    /// <param name="wire">The group.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The group.</returns>
    /// <exception cref="VirtFusionApiException">The group has no valid id.</exception>
    public static VirtFusionHypervisorGroup ToHypervisorGroup(VirtFusionHypervisorGroupWire wire, string operation)
    {
        RequireId(wire.Id, operation);
        return new VirtFusionHypervisorGroup(
            wire.Id,
            string.IsNullOrWhiteSpace(wire.Name) ? VirtFusionReferences.Format(wire.Id) : wire.Name.Trim(),
            wire.Enabled,
            wire.Default);
    }

    /// <summary>
    /// Maps the traffic statistics. A period whose start or end cannot be read is left out, so it is never taken for the
    /// current one.
    /// </summary>
    /// <param name="wire">The statistics.</param>
    /// <returns>The traffic.</returns>
    public static VirtFusionTraffic ToTraffic(VirtFusionTrafficWire wire)
    {
        var periods = new List<VirtFusionTrafficPeriod>();
        foreach (var month in wire.Monthly ?? [])
        {
            if (TryReadMoment(month.Start, out var start) && TryReadMoment(month.End, out var end))
            {
                periods.Add(new VirtFusionTrafficPeriod(
                    start,
                    end,
                    month.Total,
                    month.Limit,
                    (month.Blocks ?? []).Sum(block => block.Traffic)));
            }
        }

        var bytesPerGb = wire.TrafficBytesPerGb is > 0 ? wire.TrafficBytesPerGb.Value : VirtFusionTraffic.DefaultBytesPerGb;
        return new VirtFusionTraffic(bytesPerGb, periods);
    }

    /// <summary>
    /// Maps the answer of a password reset.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The password that will be set.</returns>
    /// <exception cref="VirtFusionApiException">The answer has no password.</exception>
    public static VirtFusionGeneratedPassword ToPassword(VirtFusionPasswordResetWire wire, string operation)
    {
        return string.IsNullOrEmpty(wire.ExpectedPassword)
            ? throw Missing(operation, "the answer has no password")
            : new VirtFusionGeneratedPassword(wire.ExpectedPassword);
    }

    /// <summary>
    /// Maps the answer of a login token request to the address that signs the user in.
    /// </summary>
    /// <param name="wire">The answer.</param>
    /// <param name="endpoint">The Control Server the address must be on.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <returns>The link.</returns>
    /// <exception cref="VirtFusionApiException">The answer has no path on this Control Server.</exception>
    public static VirtFusionConsoleLink ToConsoleLink(
        VirtFusionLoginTokensWire wire,
        VirtFusionEndpoint endpoint,
        string operation)
    {
        var address = endpoint.ResolvePanelPath(wire.Authentication?.EndpointComplete)
            ?? throw Missing(operation, "the answer has no login address on the Control Server");
        DateTimeOffset? expires = DateTimeOffset.TryParse(
            wire.Authentication?.Expiry?.Expires,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var moment)
            ? moment
            : null;
        return new VirtFusionConsoleLink(address, expires);
    }

    /// <summary>
    /// Finds the address a client reaches a server on: the first enabled IPv4 address, by order, of the first enabled
    /// public interface, by order.
    /// </summary>
    /// <param name="network">The network of the server, or <see langword="null"/>.</param>
    /// <returns>The address, or <see langword="null"/> when the server has none.</returns>
    private static string? PublicIpv4(VirtFusionNetworkWire? network)
    {
        return (network?.Interfaces ?? [])
            .Where(face => face.Enabled && string.Equals(face.Type, PublicInterface, StringComparison.Ordinal))
            .OrderBy(face => face.Order ?? int.MaxValue)
            .SelectMany(face => (face.Ipv4 ?? [])
                .Where(address => address.Enabled && !string.IsNullOrWhiteSpace(address.Address))
                .OrderBy(address => address.Order ?? int.MaxValue))
            .Select(address => address.Address)
            .FirstOrDefault();
    }

    /// <summary>
    /// Reads the start or end of a traffic period, which VirtFusion writes in UTC without a zone.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="moment">The moment, UTC.</param>
    /// <returns><see langword="true"/> when the text has the documented format.</returns>
    private static bool TryReadMoment(string? text, out DateTimeOffset moment)
    {
        return DateTimeOffset.TryParseExact(
            text,
            TrafficMomentFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out moment);
    }

    /// <summary>
    /// Makes sure an id is greater than zero.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <param name="operation">The label of the call, for the exception.</param>
    /// <exception cref="VirtFusionApiException">The id is zero or negative.</exception>
    private static void RequireId(int id, string operation)
    {
        if (id <= 0)
        {
            throw Missing(operation, "the answer has an item without a valid id");
        }
    }

    /// <summary>
    /// Builds the exception for an answer that lacks what the plugin needs.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="problem">The short problem.</param>
    /// <returns>The exception.</returns>
    private static VirtFusionApiException Missing(string operation, string problem)
    {
        return new VirtFusionApiException(VirtFusionApiFailureKind.Unexpected, operation, problem);
    }
}
