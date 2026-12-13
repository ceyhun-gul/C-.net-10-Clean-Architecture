using CommerceAPI.Application.DTOs;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)

    {
        _context = context;
    }

    public Task<Product?> GetProductByIdAsync(int id)
    {
        return _context.Products.FirstOrDefaultAsync(product => product.Id == id);
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    public void Update(Product product)
    {
        _context.Products.Update(product);
    }

    public void Delete(Product product)
    {
        _context.Products.Remove(product);
    }

    public async Task<PagedResponse<ProductResponseDto>> GetAllProductsAsync(ProductFilterDto filter)
    {
        var query = _context.Products.AsNoTracking();
        if (filter.CategoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == filter.CategoryId);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(x => x.Price <= filter.MaxPrice);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(x => x.Price >= filter.MinPrice);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))

        {
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, $"%{filter.Search}%"));
        }

        var isDescending = filter.SortDirection?.ToLowerInvariant() == "desc";

        query = filter.SortBy?.ToLowerInvariant() switch

        {
            "price" => isDescending
                ? query.OrderByDescending(x => x.Price)
                : query.OrderBy(x => x.Price),

            "stock" => isDescending
                ? query.OrderByDescending(x => x.Stock)
                : query.OrderBy(x => x.Stock),
            "name" => isDescending
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name),

            "id" => isDescending
                ? query.OrderByDescending(x => x.Id)
                : query.OrderBy(x => x.Id),
            _ => query.OrderBy(x => x.Id)
        };
        var totalCount = await query.CountAsync();
        query = query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize);

        var items = await query
            .Select(product => new ProductResponseDto

            {
                Id = product.Id,

                Name = product.Name,

                Description = product.Description,

                Price = product.Price,

                Stock = product.Stock,

                CategoryId = product.CategoryId,

                CategoryName = product.Category.Name
            })
            .ToListAsync();


        var response = new PagedResponse<ProductResponseDto>()
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = totalCount,
        };
        return response;
    }

    public async Task<bool> DecreaseStockAsync(
        int productId,
        int quantity)

    {
        if (quantity <= 0)

            throw new ArgumentException(
                "Miktar sıfırdan büyük olmalıdır.");

        var affectedRows = await _context.Products
            .Where(x =>
                x.Id == productId &&
                x.Stock >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.Stock,
                    x => x.Stock - quantity));

        return affectedRows > 0;
    }

    public async Task<bool> IncreaseStockAsync(
        int productId,
        int quantity)

    {
        if (quantity <= 0)

            throw new ArgumentException(
                "Miktar pozitif olmalıdır.");

        var affectedRows = await _context.Products
            .Where(x => x.Id == productId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    x => x.Stock,
                    x => x.Stock + quantity));

        return affectedRows > 0;
    }
}