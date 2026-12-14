namespace EnterpriseManagement.Application.Common.Models;

/// <summary>
/// Standardized pagination, search, and sorting query parameters.
/// </summary>
public sealed class PaginationFilter
{
    private const int DefaultPageNumber = 1;
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    private int _pageNumber = DefaultPageNumber;
    private int _pageSize = DefaultPageSize;

    public int PageNumber
    {
        get => _pageNumber;
        init => _pageNumber = value < 1 ? DefaultPageNumber : value;
    }

    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => value,
        };
    }

    public string? SearchTerm { get; init; }

    public string? SortBy { get; init; }

    public bool SortDescending { get; init; }
}
