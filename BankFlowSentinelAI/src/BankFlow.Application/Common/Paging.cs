namespace BankFlow.Application.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new([.. Items.Select(map)], Page, PageSize, TotalCount);
}

/// <summary>Page coordinates clamped to safe bounds, so no caller can request an unbounded list.</summary>
public readonly record struct PageRequest
{
    public const int MaxPageSize = 100;

    public int Page { get; }
    public int PageSize { get; }
    public int Skip => (Page - 1) * PageSize;

    public PageRequest(int page, int pageSize)
    {
        Page = Math.Clamp(page, 1, 100_000);
        PageSize = Math.Clamp(pageSize, 1, MaxPageSize);
    }
}
