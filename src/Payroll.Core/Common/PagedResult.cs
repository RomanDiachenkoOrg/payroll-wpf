namespace Payroll.Core.Common;

public sealed class PagedResult<T>
{
    public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    public IReadOnlyList<T> Items { get; }

    public int TotalCount { get; }

    /// <summary>1-based page number.</summary>
    public int Page { get; }

    public int PageSize { get; }

    public static PagedResult<T> Empty(int pageSize) => new(Array.Empty<T>(), 0, 1, pageSize);
}
