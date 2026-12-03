using Innovayse.Hostpanel.Plugins.VirtFusion.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// How VirtFusion answered a call that returns nothing the caller needs: it did it, or it gave a clear, final refusal.
/// </summary>
/// <param name="Failure">Why the Control Server refused, or <see langword="null"/> when the call succeeded.</param>
public sealed record VirtFusionResult(VirtFusionFailure? Failure)
{
    /// <summary>
    /// Builds the answer for a call that succeeded.
    /// </summary>
    /// <returns>A result without a failure.</returns>
    public static VirtFusionResult Accept()
    {
        return new VirtFusionResult((VirtFusionFailure?)null);
    }

    /// <summary>
    /// Builds the answer for a refused call.
    /// </summary>
    /// <param name="failure">Why the Control Server refused.</param>
    /// <returns>A result carrying the failure.</returns>
    public static VirtFusionResult Fail(VirtFusionFailure failure)
    {
        return new VirtFusionResult(failure);
    }
}
