using CommerceAPI.Domain.Entities;
using CommerceAPI.Application.DTOs;

namespace CommerceAPI.Application.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Product?> GetProductByIdAsync(int id);

    Task AddAsync(Product product);

    void Update(Product product);

    void Delete(Product product);

    Task<PagedResponse<ProductResponseDto>> GetAllProductsAsync(
        ProductFilterDto filter
    );
}