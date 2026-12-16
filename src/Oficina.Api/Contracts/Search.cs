namespace Oficina.Api.Contracts;

public static class Search
{
    public const int MaxLength = 100;

    public static string? Clean(string? search)
    {
        var term = search?.Trim();
        if (string.IsNullOrEmpty(term))
            return null;
        return term.Length > MaxLength ? term[..MaxLength] : term;
    }

    public static string Contains(string term) => $"%{Escape(term)}%";

    public static string StartsWith(string term) => $"{Escape(term)}%";

    private static string Escape(string term) =>
        term.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
