namespace Bridle.Application.Common.Models;

/// <summary>
/// Clamped paging input. Every list handler builds one, so no request can ask for an unbounded page or an
/// oversized search term.
/// </summary>
public readonly record struct PageRequest(int Page, int PageSize, string? Search)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;

    public int Skip => (Page - 1) * PageSize;

    public static PageRequest Create(int? page, int? pageSize, string? search)
    {
        var clampedPage = Math.Max(1, page ?? 1);
        var clampedSize = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (term is { Length: > MaxSearchLength })
        {
            term = term[..MaxSearchLength];
        }

        return new PageRequest(clampedPage, clampedSize, term);
    }

    /// <summary>Splits <c>-createdAt</c> into <c>("createdat", true)</c>. A blank value falls back to the default key.</summary>
    public static (string Key, bool Descending) ParseSort(string? sort, string defaultKey, bool defaultDescending = false)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return (defaultKey, defaultDescending);
        }

        var value = sort.Trim();
        var descending = value.StartsWith('-');
        return (value.TrimStart('-', '+').ToLowerInvariant(), descending);
    }
}
