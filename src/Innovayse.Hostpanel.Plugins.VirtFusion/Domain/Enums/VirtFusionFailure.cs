namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;

/// <summary>
/// The final answers of VirtFusion that the plugin turns into an outcome instead of an exception. Each one is decided
/// from the HTTP status and from the shape of the error body (<c>msg</c> or <c>errors</c>), never from its words. Every
/// other answer (a rate limit, a server error, a status the endpoint does not document, an answer that is not
/// VirtFusion's own) leaves the result unknown and is thrown. The values start at 1 and are never renumbered.
/// </summary>
public enum VirtFusionFailure
{
    /// <summary>
    /// The Control Server has no such resource: HTTP 404 with a VirtFusion error body.
    /// </summary>
    NotFound = 1,

    /// <summary>
    /// The token is missing, invalid or expired (HTTP 401, which VirtFusion documents without a body), or it lacks the
    /// permission the endpoint needs (HTTP 403 with a VirtFusion error body).
    /// </summary>
    AccessDenied = 2,

    /// <summary>
    /// HTTP 409 with a VirtFusion error body: the resource is already in a state that conflicts with the request, for
    /// example a server that is already suspended, or a user whose email address is taken.
    /// </summary>
    Conflict = 3,

    /// <summary>
    /// HTTP 422 with a VirtFusion error body: the request failed validation, or the licence of the Control Server does
    /// not include the method.
    /// </summary>
    Rejected = 4,

    /// <summary>
    /// HTTP 423 with a VirtFusion error body: the server is suspended, protected, has tasks pending in its queue, or is
    /// in Do Not Disturb mode, depending on the endpoint.
    /// </summary>
    Locked = 5,
}
