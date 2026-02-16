using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using O2C.Core.Dtos;
using O2C.Core.Dtos.Catalog;
using O2C.Infrastructure.Data;

namespace O2C.Api.Controllers;

[ApiController]
[Route("api/catalog")]
public class CatalogController : ControllerBase
{
    private readonly AppDbContext _db;

    public CatalogController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Browse catalog with search, facet filters, and paging.
    /// Read-only — this is the CQRS "query side" for products.
    /// </summary>
    [HttpGet("items")]
    public async Task<IActionResult> Browse([FromQuery] CatalogQuery q)
    {
        var query = _db.Products.Where(p => p.IsActive).AsQueryable();

        // text search (name or sku)
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term));
        }

        // facets
        if (!string.IsNullOrWhiteSpace(q.Category))
            query = query.Where(p => p.Category == q.Category);
        if (q.MinPrice.HasValue)
            query = query.Where(p => p.Price >= q.MinPrice.Value);
        if (q.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= q.MaxPrice.Value);
        if (q.InStock == true)
            query = query.Where(p => p.StockQty > 0);

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(p => new CatalogItemDto(
                p.Id, p.Sku, p.Name, p.Category, p.Price,
                p.StockQty, p.ImageUrl, p.StockQty > 0))
            .ToListAsync();

        return Ok(new PagedResult<CatalogItemDto>(items, total, q.Page, q.PageSize));
    }

    /// <summary>
    /// Product detail by SKU. Returns full description and stock info.
    /// </summary>
    [HttpGet("items/{sku}")]
    public async Task<IActionResult> Detail(string sku)
    {
        var product = await _db.Products
            .Where(p => p.Sku == sku && p.IsActive)
            .Select(p => new CatalogDetailDto(
                p.Id, p.Sku, p.Name, p.Description, p.Category,
                p.Price, p.StockQty, p.ImageUrl, p.StockQty > 0))
            .FirstOrDefaultAsync();

        if (product == null)
            return NotFound(new ApiError($"Product '{sku}' not found."));

        return Ok(product);
    }
}
