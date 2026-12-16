namespace Oficina.Api.Contracts;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public record PageQuery(int Page = 1, int PageSize = 20, string? Search = null)
{
    public const int MaxPage = 10_000;

    public int SafePage => Math.Clamp(Page, 1, MaxPage);
    public int SafePageSize => Math.Clamp(PageSize, 1, 100);
    public int Skip => (SafePage - 1) * SafePageSize;
}
