using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// Decides what an error answer of VirtFusion means. The decision uses the HTTP status and whether the body has the
/// shape of a VirtFusion error (an object with a <c>msg</c> text or an <c>errors</c> member), never the words in it: the
/// words can echo what the caller sent, and a refusal read from them could be forged by choosing a server name. The shape
/// is what tells an answer of the Control Server from the page of a proxy in front of it. The one exception is HTTP 401,
/// which VirtFusion documents as an answer without a body. An answer that is not one of the clear, final refusals below
/// is not classified, and the caller throws, so the host retries.
/// </summary>
public static class VirtFusionErrors
{
    /// <summary>
    /// Decides whether an error answer is one of the clear, final refusals.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <param name="hasVendorBody">Whether the body has the shape of a VirtFusion error.</param>
    /// <returns>The failure, or <see langword="null"/> when the answer is transient or unknown and the caller must throw.</returns>
    public static VirtFusionFailure? Classify(HttpStatusCode httpStatus, bool hasVendorBody)
    {
        if (httpStatus == HttpStatusCode.Unauthorized)
        {
            return VirtFusionFailure.AccessDenied;
        }

        if (!hasVendorBody)
        {
            return null;
        }

        return httpStatus switch
        {
            HttpStatusCode.Forbidden => VirtFusionFailure.AccessDenied,
            HttpStatusCode.NotFound => VirtFusionFailure.NotFound,
            HttpStatusCode.Conflict => VirtFusionFailure.Conflict,
            HttpStatusCode.UnprocessableEntity => VirtFusionFailure.Rejected,
            HttpStatusCode.Locked => VirtFusionFailure.Locked,
            _ => null,
        };
    }

    /// <summary>
    /// Turns a failure that an operation has no answer of its own for into the reason the host shows.
    /// </summary>
    /// <param name="failure">The failure.</param>
    /// <returns>
    /// <see cref="PanelRefusalReason.AccessDenied"/> for a refused token, <see cref="PanelRefusalReason.Other"/> for a
    /// validation refusal.
    /// </returns>
    /// <exception cref="VirtFusionApiException">
    /// <paramref name="failure"/> is one the operation should have answered itself (a missing resource, a conflict or a
    /// lock): anywhere else it is an answer the plugin cannot act on, so the outcome is unknown.
    /// </exception>
    public static PanelRefusalReason ToRefusal(VirtFusionFailure failure)
    {
        return failure switch
        {
            VirtFusionFailure.AccessDenied => PanelRefusalReason.AccessDenied,
            VirtFusionFailure.Rejected => PanelRefusalReason.Other,
            _ => throw new VirtFusionApiException(
                VirtFusionApiFailureKind.Unexpected,
                "the Control Server answered a status this call does not expect"),
        };
    }

    /// <summary>
    /// Decides why an error answer that is not a clear refusal leaves the outcome unknown.
    /// </summary>
    /// <param name="httpStatus">The HTTP status of the answer.</param>
    /// <returns>
    /// <see cref="VirtFusionApiFailureKind.RateLimited"/> for 429, <see cref="VirtFusionApiFailureKind.ServerError"/> for
    /// 500 and above, otherwise <see cref="VirtFusionApiFailureKind.Unexpected"/>.
    /// </returns>
    public static VirtFusionApiFailureKind KindOf(HttpStatusCode httpStatus)
    {
        return httpStatus switch
        {
            HttpStatusCode.TooManyRequests => VirtFusionApiFailureKind.RateLimited,
            >= HttpStatusCode.InternalServerError => VirtFusionApiFailureKind.ServerError,
            _ => VirtFusionApiFailureKind.Unexpected,
        };
    }
}
