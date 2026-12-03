namespace Innovayse.Hostpanel.Plugins.VirtFusion.Domain;

/// <summary>
/// How the plugin walks VirtFusion's numbered pages, and the cursor it hands the host for the server listing: the number
/// of the next page in decimal. VirtFusion pages by number, so a server created or deleted while a listing runs can move
/// between pages; the README states this.
/// </summary>
public static class VirtFusionPaging
{
    /// <summary>
    /// The number of the first page.
    /// </summary>
    public const int FirstPage = 1;

    /// <summary>
    /// The page size the plugin asks for, the most VirtFusion allows.
    /// </summary>
    public const int PageSize = 200;

    /// <summary>
    /// The most pages the plugin reads to collect a whole catalogue, so an answer that never reaches its last page
    /// cannot hold a worker.
    /// </summary>
    public const int MaxPages = 50;

    /// <summary>
    /// Reads a cursor the plugin handed out.
    /// </summary>
    /// <param name="cursor">The cursor, or <see langword="null"/> for the first page.</param>
    /// <param name="page">The page number.</param>
    /// <returns><see langword="true"/> for no cursor or the canonical number of a page.</returns>
    public static bool TryReadCursor(string? cursor, out int page)
    {
        if (cursor is null)
        {
            page = FirstPage;
            return true;
        }

        return VirtFusionReferences.TryParse(cursor, out page);
    }

    /// <summary>
    /// Writes the cursor of the page after a page.
    /// </summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="page">The page that was read.</param>
    /// <returns>The cursor, or <see langword="null"/> after the last page.</returns>
    public static string? NextCursor<T>(VirtFusionPage<T> page)
    {
        return page.HasNext ? VirtFusionReferences.Format(page.CurrentPage + 1) : null;
    }
}
