namespace O2C.Core.Dtos.Catalog;

public record CatalogItemDto(
    Guid Id,
    string Sku,
    string Name,
    string Category,
    decimal Price,
    int StockQty,
    string ImageUrl,
    bool InStock
);

public record CatalogDetailDto(
    Guid Id,
    string Sku,
    string Name,
    string Description,
    string Category,
    decimal Price,
    int StockQty,
    string ImageUrl,
    bool InStock
);

public record CatalogQuery(
    string? Search,
    string? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? InStock,
    int Page = 1,
    int PageSize = 20
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
);
