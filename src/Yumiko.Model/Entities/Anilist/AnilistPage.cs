namespace Yumiko.Model.Entities.Anilist;

public sealed record AnilistPage<T>(IReadOnlyList<T> Items, bool HasNextPage);
