namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// Turns the sizes VirtFusion reports into bytes. VirtFusion gives memory in MB and storage in GB and defines neither
/// unit further for these members; the plugin reads them as binary units (1 MB = 1,048,576 bytes, 1 GB =
/// 1,073,741,824 bytes), the units a hypervisor allocates memory and disk images in. The README lists this under the
/// assumptions to verify. Traffic has its own, documented unit (<see cref="VirtFusionTraffic.BytesPerGb"/>).
/// </summary>
public static class VirtFusionSizes
{
    /// <summary>
    /// The bytes of one MB of memory.
    /// </summary>
    public const long BytesPerMb = 1024L * 1024L;

    /// <summary>
    /// The bytes of one GB of storage.
    /// </summary>
    public const long BytesPerGb = 1024L * 1024L * 1024L;

    /// <summary>
    /// Turns a memory size into bytes.
    /// </summary>
    /// <param name="megabytes">The size in MB, or <see langword="null"/>.</param>
    /// <returns>The size in bytes, or <see langword="null"/> for an unknown or negative size.</returns>
    public static long? MemoryBytes(int? megabytes)
    {
        return megabytes is >= 0 ? megabytes.Value * BytesPerMb : null;
    }

    /// <summary>
    /// Turns a storage size into bytes.
    /// </summary>
    /// <param name="gigabytes">The size in GB, or <see langword="null"/>.</param>
    /// <returns>The size in bytes, or <see langword="null"/> for an unknown or negative size.</returns>
    public static long? StorageBytes(int? gigabytes)
    {
        return gigabytes is >= 0 ? gigabytes.Value * BytesPerGb : null;
    }
}
