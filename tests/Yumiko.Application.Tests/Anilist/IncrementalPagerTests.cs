using Yumiko.Application.Anilist;
using Yumiko.Model.Entities.Anilist;

namespace Yumiko.Application.Tests.Anilist;

public class IncrementalPagerTests
{
    /// <summary>A listing of <paramref name="total"/> consecutive numbers served in AniList pages.</summary>
    private sealed class Source(int total, int perPage)
    {
        public List<int> RequestedPages { get; } = [];

        public Task<AnilistPage<int>> FetchAsync(int page, CancellationToken cancellationToken)
        {
            RequestedPages.Add(page);
            int start = (page - 1) * perPage;
            List<int> items = [.. Enumerable.Range(start, Math.Max(0, Math.Min(perPage, total - start)))];
            return Task.FromResult(new AnilistPage<int>(items, start + perPage < total));
        }
    }

    [Fact]
    public async Task FirstPage_FetchesOnlyWhatItNeeds()
    {
        Source source = new(total: 100, perPage: 50);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        PagerSlice<int> slice = await pager.GetPageAsync(0);

        Assert.Equal([0, 1, 2, 3, 4], slice.Items);
        Assert.False(slice.HasPrevious);
        Assert.True(slice.HasNext);
        Assert.Equal([1], source.RequestedPages);
    }

    [Fact]
    public async Task CrossingAnAnilistPage_FetchesTheNextOne()
    {
        Source source = new(total: 100, perPage: 6);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        PagerSlice<int> slice = await pager.GetPageAsync(1);

        Assert.Equal([5, 6, 7, 8, 9], slice.Items);
        Assert.True(slice.HasPrevious);
        Assert.Equal([1, 2], source.RequestedPages);
    }

    [Fact]
    public async Task GoingBack_DoesNotFetchAgain()
    {
        Source source = new(total: 100, perPage: 10);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        await pager.GetPageAsync(2);
        int requests = source.RequestedPages.Count;
        PagerSlice<int> slice = await pager.GetPageAsync(0);

        Assert.Equal([0, 1, 2, 3, 4], slice.Items);
        Assert.Equal(requests, source.RequestedPages.Count);
    }

    [Fact]
    public async Task LastPage_ComesShortAndHasNoNext()
    {
        Source source = new(total: 12, perPage: 50);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        PagerSlice<int> slice = await pager.GetPageAsync(2);

        Assert.Equal([10, 11], slice.Items);
        Assert.False(slice.HasNext);
    }

    [Fact]
    public async Task ExactlyFullLastPage_HasNoNext()
    {
        Source source = new(total: 10, perPage: 50);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        PagerSlice<int> slice = await pager.GetPageAsync(1);

        Assert.Equal(5, slice.Items.Count);
        Assert.False(slice.HasNext);
    }

    [Fact]
    public async Task EmptyListing_ReturnsAnEmptyPage()
    {
        Source source = new(total: 0, perPage: 50);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5);

        PagerSlice<int> slice = await pager.GetPageAsync(0);

        Assert.Empty(slice.Items);
        Assert.False(slice.HasNext);
    }

    [Fact]
    public async Task Filter_KeepsPagesFull()
    {
        Source source = new(total: 100, perPage: 10);
        IncrementalPager<int> pager = new(source.FetchAsync, pageSize: 5, filter: n => n % 2 == 0);

        PagerSlice<int> slice = await pager.GetPageAsync(1);

        Assert.Equal([10, 12, 14, 16, 18], slice.Items);
        Assert.True(slice.HasNext);
    }

    [Fact]
    public async Task InvalidArguments_Throw()
    {
        Source source = new(total: 10, perPage: 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => new IncrementalPager<int>(source.FetchAsync, pageSize: 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new IncrementalPager<int>(source.FetchAsync, 5).GetPageAsync(-1));
    }
}
