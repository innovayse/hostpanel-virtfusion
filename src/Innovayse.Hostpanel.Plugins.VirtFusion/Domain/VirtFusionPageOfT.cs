namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// One page of a paged VirtFusion list. VirtFusion pages by number, starting at 1, and reports the last page.
/// </summary>
/// <typeparam name="T">The kind of item.</typeparam>
/// <param name="Items">The items of the page, in VirtFusion's order.</param>
/// <param name="CurrentPage">The number of the page.</param>
/// <param name="LastPage">The number of the last page.</param>
/// <param name="Total">The number of items on all pages, or <see langword="null"/> when the answer does not say.</param>
public sealed record VirtFusionPage<T>(IReadOnlyList<T> Items, int CurrentPage, int LastPage, int? Total)
{
    /// <summary>
    /// Gets whether a page follows this one.
    /// </summary>
    public bool HasNext => CurrentPage < LastPage;
}
