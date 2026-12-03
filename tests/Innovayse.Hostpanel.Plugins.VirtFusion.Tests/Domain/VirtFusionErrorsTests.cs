using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;
using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Tests.Domain;

/// <summary>
/// The classification of VirtFusion's error answers.
/// </summary>
public sealed class VirtFusionErrorsTests
{
    /// <summary>
    /// The documented refusals with VirtFusion's error body are clear, final failures.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="failure">The expected failure.</param>
    [Theory]
    [InlineData(403, VirtFusionFailure.AccessDenied)]
    [InlineData(404, VirtFusionFailure.NotFound)]
    [InlineData(409, VirtFusionFailure.Conflict)]
    [InlineData(422, VirtFusionFailure.Rejected)]
    [InlineData(423, VirtFusionFailure.Locked)]
    public void Classify_DocumentedRefusalWithVendorBody_IsAFailure(int status, VirtFusionFailure failure)
    {
        Assert.Equal(failure, VirtFusionErrors.Classify((HttpStatusCode)status, true));
    }

    /// <summary>
    /// The same statuses without VirtFusion's error body (a proxy page) are not classified, so the caller throws.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    [Theory]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(409)]
    [InlineData(422)]
    [InlineData(423)]
    public void Classify_WithoutVendorBody_IsUnknown(int status)
    {
        Assert.Null(VirtFusionErrors.Classify((HttpStatusCode)status, false));
    }

    /// <summary>
    /// A 401, which VirtFusion documents without a body, is a refused token either way.
    /// </summary>
    /// <param name="hasBody">Whether the body has VirtFusion's error shape.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Classify_Unauthorized_IsAccessDenied(bool hasBody)
    {
        Assert.Equal(VirtFusionFailure.AccessDenied, VirtFusionErrors.Classify(HttpStatusCode.Unauthorized, hasBody));
    }

    /// <summary>
    /// Rate limits and server errors are never classified as refusals.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="kind">The expected kind of the exception.</param>
    [Theory]
    [InlineData(429, VirtFusionApiFailureKind.RateLimited)]
    [InlineData(500, VirtFusionApiFailureKind.ServerError)]
    [InlineData(503, VirtFusionApiFailureKind.ServerError)]
    [InlineData(400, VirtFusionApiFailureKind.Unexpected)]
    public void Classify_TransientStatus_IsUnknownWithItsKind(int status, VirtFusionApiFailureKind kind)
    {
        Assert.Null(VirtFusionErrors.Classify((HttpStatusCode)status, true));
        Assert.Equal(kind, VirtFusionErrors.KindOf((HttpStatusCode)status));
    }

    /// <summary>
    /// A refused token and a validation refusal map to reasons; anything else is not a refusal and throws.
    /// </summary>
    [Fact]
    public void ToRefusal_MapsOnlyRefusals()
    {
        Assert.Equal(PanelRefusalReason.AccessDenied, VirtFusionErrors.ToRefusal(VirtFusionFailure.AccessDenied));
        Assert.Equal(PanelRefusalReason.Other, VirtFusionErrors.ToRefusal(VirtFusionFailure.Rejected));
        Assert.Throws<VirtFusionApiException>(() => VirtFusionErrors.ToRefusal(VirtFusionFailure.NotFound));
        Assert.Throws<VirtFusionApiException>(() => VirtFusionErrors.ToRefusal(VirtFusionFailure.Locked));
    }
}
