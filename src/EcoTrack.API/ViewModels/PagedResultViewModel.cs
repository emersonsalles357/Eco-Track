using System.ComponentModel.DataAnnotations;

namespace EcoTrack.API.ViewModels;

public class PagedResultViewModel<T>
{
    public IReadOnlyCollection<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalItems / (double)PageSize) : 0;
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;

    public static PagedResultViewModel<T> Create(
        IReadOnlyCollection<T> items,
        int page,
        int pageSize,
        int totalItems)
    {
        return new PagedResultViewModel<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }
}

public class PaginationQueryViewModel
{
    public const int MaxPage = 100_000;
    public const int MaxPageSize = 100;

    [Range(1, MaxPage, ErrorMessage = "O parâmetro 'page' deve estar entre 1 e 100000.")]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize, ErrorMessage = "O parâmetro 'pageSize' deve estar entre 1 e 100.")]
    public int PageSize { get; set; } = 10;

    public int Skip => (int)Math.Min((long)Math.Max(0, Page - 1) * Math.Max(1, PageSize), int.MaxValue);
}
