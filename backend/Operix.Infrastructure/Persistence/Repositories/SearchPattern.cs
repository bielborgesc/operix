namespace Operix.Infrastructure.Persistence.Repositories;

/// <summary>
/// Builds ILIKE patterns that treat the user's text literally (% and _ are not wildcards).
/// Names and descriptions are compared through unaccent() on both sides, so "jose" finds "José".
/// </summary>
internal static class SearchPattern
{
    public const string Escape = "\\";

    public static string Contains(string search) => $"%{Literal(search)}%";

    /// <summary>The whole text, matched literally (ILIKE without wildcards).</summary>
    public static string Literal(string text) => text.Trim()
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_");
}
