using Yumiko.Model.Entities.Anilist;

namespace Yumiko.Application.Anilist;

public sealed record PagerSlice<T>(IReadOnlyList<T> Items, int Index, bool HasPrevious, bool HasNext);

/// <summary>
/// Serves fixed size pages over an AniList listing, fetching the AniList pages only when a page needs
/// them. The filter drops items after fetching, so a page always comes full while the listing lasts.
/// </summary>
public sealed class IncrementalPager<T>
{
    private readonly Func<int, CancellationToken, Task<AnilistPage<T>>> _fetchPage;
    private readonly int _pageSize;
    private readonly Func<T, bool>? _filter;
    private readonly List<T> _items = [];
    private int _fetchedPages;
    private bool _exhausted;

    public IncrementalPager(Func<int, CancellationToken, Task<AnilistPage<T>>> fetchPage, int pageSize, Func<T, bool>? filter = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        _fetchPage = fetchPage;
        _pageSize = pageSize;
        _filter = filter;
    }

    public async Task<PagerSlice<T>> GetPageAsync(int index, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);

        int end = (index + 1) * _pageSize;

        // One item past the page is enough to know whether there is a next one.
        while (_items.Count <= end && !_exhausted)
        {
            AnilistPage<T> page = await _fetchPage(++_fetchedPages, cancellationToken);
            _items.AddRange(_filter is null ? page.Items : page.Items.Where(_filter));
            _exhausted = !page.HasNextPage || page.Items.Count == 0;
        }

        int start = Math.Min(index * _pageSize, _items.Count);
        List<T> items = _items.GetRange(start, Math.Min(_pageSize, _items.Count - start));

        return new PagerSlice<T>(items, index, index > 0, _items.Count > end);
    }
}
