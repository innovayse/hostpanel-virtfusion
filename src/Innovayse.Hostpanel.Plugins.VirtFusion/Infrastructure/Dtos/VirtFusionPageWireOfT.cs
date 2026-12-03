using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.VirtFusion.Infrastructure.Dtos;

/// <summary>
/// A page of a paged VirtFusion list.
/// </summary>
/// <typeparam name="T">The shape of an item.</typeparam>
internal sealed class VirtFusionPageWire<T>
    where T : class
{
    /// <summary>
    /// Gets or sets the number of the page, from 1.
    /// </summary>
    [JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }

    /// <summary>
    /// Gets or sets the number of the last page.
    /// </summary>
    [JsonPropertyName("last_page")]
    public int LastPage { get; set; }

    /// <summary>
    /// Gets or sets the number of items on all pages.
    /// </summary>
    [JsonPropertyName("total")]
    public int? Total { get; set; }

    /// <summary>
    /// Gets or sets the items of the page.
    /// </summary>
    [JsonPropertyName("data")]
    public List<T>? Data { get; set; }
}
