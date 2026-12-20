using CommerceAPI.Application.Constants;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Application.DTOs;
using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;


public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    private readonly IUnitOfWork _unitOfWork;

    private readonly ILogger<ProductService> _logger;

    private readonly ICacheService _cacheService;

    private readonly IDistributedLockService _distributedLockService;

    public ProductService(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        ILogger<ProductService> logger,
        ICacheService cacheService,
        IDistributedLockService distributedLockService)

    {
        _productRepository = productRepository;

        _unitOfWork = unitOfWork;

        _logger = logger;

        _cacheService = cacheService;

        _distributedLockService = distributedLockService;
    }


    private async Task<ProductResponseDto?> GetProductFromDatabaseAsync(int id)
    {
        _logger.LogInformation(
            "Fetching product from PostgreSQL. ProductId: {ProductId}",
            id);

        var product = await _productRepository
            .GetProductByIdAsync(id);

        if (product is null)
            return null;

        return new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty
        };
    }

    public async Task<Product> CreateProductAsync(Product product)
    {
        await _productRepository.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();
        await _cacheService.RemoveAsync(
            CacheKeys.ProductNotFound(product.Id));
        _logger.LogInformation(
            "Product created successfully. ProductId: {ProductId}",
            product.Id
        );
        return product;
    }

    public async Task<PagedResponse<ProductResponseDto>> GetAllProductsAsync(ProductFilterDto filter)
    {
        return await _productRepository.GetAllProductsAsync(filter);
    }

    public async Task<ProductResponseDto?> GetProductByIdAsync(int id)
    {
        if (id <= 0)
            return null;

        var cacheKey = CacheKeys.Product(id);
        var notFoundKey = CacheKeys.ProductNotFound(id);
        var lockKey = CacheKeys.ProductLock(id);

        var cachedProduct = await _cacheService
            .GetAsync<ProductResponseDto>(cacheKey);

        if (cachedProduct is not null)
            return cachedProduct;

        if (await _cacheService.ExistsAsync(notFoundKey))
            return null;

        var token = Guid.NewGuid().ToString("N");

        var lockAcquired = await _distributedLockService
            .AcquireAsync(
                lockKey,
                token,
                TimeSpan.FromSeconds(10));

        if (!lockAcquired)
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                await Task.Delay(200);

                cachedProduct = await _cacheService
                    .GetAsync<ProductResponseDto>(cacheKey);

                if (cachedProduct is not null)
                    return cachedProduct;

                if (await _cacheService.ExistsAsync(notFoundKey))
                    return null;
            }

            // Cache doldurulamadıysa PostgreSQL üzerinden devam et.
            return await GetProductFromDatabaseAsync(id);
        }

        try
        {
            // Double-check
            cachedProduct = await _cacheService
                .GetAsync<ProductResponseDto>(cacheKey);

            if (cachedProduct is not null)
                return cachedProduct;

            if (await _cacheService.ExistsAsync(notFoundKey))
                return null;

            var product = await GetProductFromDatabaseAsync(id);

            if (product is null)
            {
                await _cacheService.SetAsync(
                    notFoundKey,
                    true,
                    CacheDurations.ProductNotFound);

                return null;
            }

            await _cacheService.SetAsync(
                cacheKey,
                product,
                CacheDurations.WithJitter(CacheDurations.Product));

            return product;
        }
        finally
        {
            await _distributedLockService.ReleaseAsync(
                lockKey,
                token);
        }
    }

    public async Task<Product?> UpdateProductAsync(int id, UpdateProductDto productFromPayload)
    {
        var product = await _productRepository.GetProductByIdAsync(id);
        if (product == null)
        {
            return null;
        }

        product.Name = productFromPayload.Name;
        product.Description = productFromPayload.Description;
        product.Price = productFromPayload.Price;
        product.Stock = productFromPayload.Stock;
        product.CategoryId = productFromPayload.CategoryId;
        await _unitOfWork.SaveChangesAsync();
        await _cacheService.RemoveAsync(
            CacheKeys.Product(id));
        _logger.LogInformation(
            "Product updated successfully. ProductId: {ProductId}",
            product.Id
        );
        return product;
    }

    public async Task<bool> DeleteProductAsync(int id)
    {
        var foundProduct = await _productRepository.GetProductByIdAsync(id);
        if (foundProduct == null)
        {
            return false;
        }

        _productRepository.Delete(foundProduct);

        await _unitOfWork.SaveChangesAsync();
        await _cacheService.RemoveAsync(
            CacheKeys.Product(id));
        _logger.LogInformation(
            "Product deleted successfully. ProductId: {ProductId}",
            foundProduct.Id
        );
        return true;
    }
}