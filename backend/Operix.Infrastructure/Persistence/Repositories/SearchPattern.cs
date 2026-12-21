namespace Operix.Infrastructure.Persistence.Repositories;

/// <summary>
/// Builds ILIKE patterns that treat the user's text literally (% and _ are not wildcards).
/// Names and descriptions are compared through unaccent() on both sides, so "jose" finds "José".
/// </summary>
internal static class SearchPattern
{
    public const string Escape = "\\";

    public static string Contains(string search)
    {
        var escaped = search.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{escaped}%";
    }
}
