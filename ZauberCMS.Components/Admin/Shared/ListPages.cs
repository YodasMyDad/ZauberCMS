namespace ZauberCMS.Components.Admin.Shared;

/// <summary>
/// What a list reads when it loads again (UI-UX guide §6.5, §9; ZA-1213, ZA-1217): a list that "Show N more" has
/// grown keeps every row it shows when a change is made anywhere, a row's panel closes or a row is deleted, so the
/// focus stays on the control that had it and a delete's next row is still drawn. A reload reads the whole pages
/// shown, from the first row shown, in one query: the list view, the dictionary, the redirects and the users list.
/// </summary>
internal static class ListPages
{
    /// <summary>
    /// How many rows a reload from the first row shown reads: the whole pages of <paramref name="pageSize"/> that
    /// hold the <paramref name="shown"/> rows (a row Show more added may have moved off its page), one page at least.
    /// </summary>
    public static int ReloadTake(int shown, int pageSize)
    {
        var size = Math.Max(1, pageSize);
        return Math.Max(1, (Math.Max(0, shown) + size - 1) / size) * size;
    }

    /// <summary>
    /// The one query of a service that pages by number (a page index from 1 and a page size, as
    /// <c>QueryUsersParameters</c>) that reads pages <paramref name="firstPage"/> to <paramref name="lastPage"/> of
    /// <paramref name="pageSize"/> rows: the page index and page size of the smallest run of whole pages that holds
    /// them all, and how many of its rows come before the first page's.
    /// </summary>
    public static (int PageIndex, int AmountPerPage, int Skip) PagesQuery(int firstPage, int lastPage, int pageSize)
    {
        var size = Math.Max(1, pageSize);
        var first = Math.Max(1, firstPage);
        var last = Math.Max(first, lastPage);
        // A run of n pages is page index k of size n * pageSize, holding pages k * n + 1 … (k + 1) * n; with n the
        // last page, pages 1 … last are always in one run
        for (var pages = last - first + 1;; pages++)
        {
            var run = (first - 1) / pages;
            if ((last - 1) / pages == run)
            {
                return (run + 1, pages * size, (first - 1 - run * pages) * size);
            }
        }
    }

    /// <summary>
    /// Returns up to <paramref name="maxButtons"/> page numbers centred around <paramref name="currentPage"/> so
    /// list pagers never overflow horizontally on large datasets (ZA-1471).
    /// </summary>
    public static IEnumerable<int> Window(int currentPage, int totalPages, int maxButtons = 7)
    {
        if (totalPages <= 0)
        {
            return [];
        }

        var count = Math.Min(Math.Max(1, maxButtons), totalPages);
        var half = count / 2;
        var first = Math.Max(1, Math.Min(currentPage - half, totalPages - count + 1));
        return Enumerable.Range(first, count);
    }
}
