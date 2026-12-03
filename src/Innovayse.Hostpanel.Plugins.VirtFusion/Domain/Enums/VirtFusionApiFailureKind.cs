namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;

/// <summary>
/// Why an operation on VirtFusion ended with an unknown outcome and was thrown as a
/// <see cref="Exceptions.VirtFusionApiException"/>. A caller decides what to do from the kind, never from the message.
/// The values start at 1 and are never renumbered.
/// </summary>
public enum VirtFusionApiFailureKind
{
    /// <summary>
    /// An answer the plugin cannot act on: a status the endpoint does not document, a redirect, a body that is not the
    /// expected JSON or is too large, or an answer from another address.
    /// </summary>
    Unexpected = 1,

    /// <summary>
    /// The Control Server answered HTTP 429: the token used up its requests for the minute, or the calling address
    /// failed authentication too often.
    /// </summary>
    RateLimited = 2,

    /// <summary>
    /// The Control Server answered HTTP 500 or above, which includes 503 for a hypervisor in maintenance mode.
    /// </summary>
    ServerError = 3,

    /// <summary>
    /// The Control Server could not be reached, the TLS handshake failed, or the connection broke before the answer was
    /// complete.
    /// </summary>
    Unreachable = 4,

    /// <summary>
    /// The Control Server did not answer within the deadline of one call.
    /// </summary>
    TimedOut = 5,

    /// <summary>
    /// The server has tasks pending in its queue, or is being built, so the operation cannot run yet. The host retries
    /// it later.
    /// </summary>
    Unsettled = 6,
}
