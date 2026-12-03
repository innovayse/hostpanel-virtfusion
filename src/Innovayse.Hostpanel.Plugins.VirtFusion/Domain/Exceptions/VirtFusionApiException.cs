using System.Net;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;

/// <summary>
/// An answer or a state of VirtFusion that leaves the outcome of an operation unknown: a rate limit, a server error, a
/// status the endpoint does not document, an answer that is not the Control Server's JSON, an answer that is too large
/// or too slow, a Control Server that cannot be reached, or a server with tasks pending. The host treats the operation
/// as unfinished and retries it. The <see cref="Kind"/> says which of these it was. The message names the operation,
/// the HTTP status and a short problem, and nothing else: no response body, no address, no token and no name. The
/// exception never carries an inner exception, because the message of a transport fault holds the host and the port.
/// </summary>
public sealed class VirtFusionApiException : Exception
{
    /// <summary>
    /// Initializes the exception for a problem that has no single call or HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public VirtFusionApiException(VirtFusionApiFailureKind kind, string problem)
        : base($"VirtFusion: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for a problem with one call that has no single HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get server</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public VirtFusionApiException(VirtFusionApiFailureKind kind, string operation, string problem)
        : base($"VirtFusion {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for an answer of the Control Server.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get server</c>.</param>
    /// <param name="httpStatus">The HTTP status the Control Server answered.</param>
    /// <param name="problem">What was wrong with the answer, in words that carry no platform text and no caller value.</param>
    public VirtFusionApiException(
        VirtFusionApiFailureKind kind,
        string operation,
        HttpStatusCode httpStatus,
        string problem)
        : base($"VirtFusion {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the outcome is unknown.
    /// </summary>
    public VirtFusionApiFailureKind Kind { get; }
}
