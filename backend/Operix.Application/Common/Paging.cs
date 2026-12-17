namespace Operix.Application.Common;

public static class Paging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Normalize(int page, int pageSize) => (
        Math.Max(page, 1),
        pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize));

    public static int TotalPages(int total, int pageSize) => (int)Math.Ceiling(total / (double)pageSize);
}
