using CommerceAPI.Application.DTOs;
using CommerceAPI.Domain.Entities;

namespace CommerceAPI.Application.Interfaces.Services;

public interface IProductService
{
    Task<Product> CreateProductAsync(Product product);

    Task<PagedResponse<ProductResponseDto>> GetAllProductsAsync(ProductFilterDto filter);

    Task<ProductResponseDto?> GetProductByIdAsync(int id);
    
    Task<Product?> UpdateProductAsync(int id, UpdateProductDto product);

    Task<bool> DeleteProductAsync(int id);
}