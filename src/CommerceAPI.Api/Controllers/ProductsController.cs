using CommerceAPI.Api.DTOs;
using CommerceAPI.Application.Constants;
using CommerceAPI.Application.DTOs;
using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Domain.Constants;
using CommerceAPI.Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CommerceAPI.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IValidator<CreateProductDto> _validator;
    private readonly IValidator<UpdateProductDto> _updateValidator;
    private readonly IValidator<ProductFilterDto> _filterValidator;

    public ProductsController(IProductService productService, IValidator<CreateProductDto> validator,
        IValidator<UpdateProductDto> updateValidator, IValidator<ProductFilterDto> filterValidator)
    {
        _productService = productService;
        _validator = validator;
        _updateValidator = updateValidator;
        _filterValidator = filterValidator;
    }


    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetProducts([FromQuery] ProductFilterDto filter)
    {
        var validationResult = await _filterValidator.ValidateAsync(filter);

        if (!validationResult.IsValid)

        {
            return BadRequest(new ApiResponse<PagedResponse<ProductResponseDto>>

            {
                Success = false,

                Message = validationResult.Errors.First().ErrorMessage,

                Errors = validationResult.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList(),

                Data = null
            });
        }

        var result = await _productService.GetAllProductsAsync(filter);


        var response = new ApiResponse<PagedResponse<ProductResponseDto>>
        {
            Success = true,

            Message = "Ürünler başarıyla listelendi.",

            Data = new PagedResponse<ProductResponseDto>()
            {
                Items = result.Items,
                TotalCount = result.TotalCount,
                Page = result.Page,
                PageSize = result.PageSize
            },

            Errors = null
        };
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CreateProduct)]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductDto product)
    {
        var validationResult = await _validator.ValidateAsync(product);
        if (!validationResult.IsValid)

        {
            var errorMessages = validationResult.Errors
                .Select(x => x.ErrorMessage)
                .ToList();
            var responseWithErrors = new ApiResponse<List<ProductResponseDto>>
            {
                Success = false,
                Data = null,
                Errors = errorMessages,
                Message = validationResult.Errors.First().ErrorMessage
            };
            return BadRequest(responseWithErrors);
        }

        var createdProductFromApi = new Product

        {
            Name = product.Name,

            Description = product.Description,

            Price = product.Price,

            Stock = product.Stock,

            CategoryId = product.CategoryId
        };

        var createdProduct = await _productService.CreateProductAsync(createdProductFromApi);


        var productFromDto = new ProductResponseDto

        {
            Id = createdProduct.Id,

            Name = createdProduct.Name,

            Description = createdProduct.Description,

            Price = createdProduct.Price,

            Stock = createdProduct.Stock,

            CategoryId = createdProduct.CategoryId
        };

        var response = new ApiResponse<ProductResponseDto>

        {
            Success = true,

            Message = "Ürünler başarıyla oluşturuldu.",

            Data = productFromDto,

            Errors = null
        };
        return CreatedAtAction(
            nameof(GetProductById),
            new { id = productFromDto.Id },
            response
        );
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductById(int id)
    {
        var product = await _productService.GetProductByIdAsync(id);

        if (product == null)

        {
            var newResponse = new ApiResponse<ProductResponseDto>
            {
                Success = false,
                Data = null,
                Errors = null,
                Message = "Ürün bulunamadı"
            };
            return NotFound(newResponse);
        }

        var newProduct = new ProductResponseDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            CategoryId = product.CategoryId
        };

        var response = new ApiResponse<ProductResponseDto>
        {
            Success = true,
            Data = newProduct,
            Errors = null,
            Message = "Ürün başarıyla getirildi."
        };
        return Ok(response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = Policies.UpdateProduct)]
    public async Task<IActionResult> UpdateProductAsync(int id, [FromBody] UpdateProductDto product)
    {
        var validationResult = await _updateValidator.ValidateAsync(product);
        if (!validationResult.IsValid)

        {
            var errorMessages = validationResult.Errors
                .Select(x => x.ErrorMessage)
                .ToList();
            var responseWithErrors = new ApiResponse<List<UpdateProductDto>>
            {
                Success = false,
                Data = null,
                Errors = errorMessages,
                Message = validationResult.Errors.First().ErrorMessage
            };
            return BadRequest(responseWithErrors);
        }

        var updatedProduct = await _productService.UpdateProductAsync(id, product);
        if (updatedProduct == null)

        {
            return NotFound(new ApiResponse<ProductResponseDto>

            {
                Success = false,

                Message = "Ürün bulunamadı."
            });
        }

        var response = new ApiResponse<ProductResponseDto>
        {
            Success = true,

            Message = "Ürünler başarıyla güncellendi.",

            Data = new ProductResponseDto

            {
                Id = updatedProduct.Id,

                Name = updatedProduct.Name,

                Description = updatedProduct.Description,

                Price = updatedProduct.Price,

                Stock = updatedProduct.Stock,

                CategoryId = updatedProduct.CategoryId
            },

            Errors = null
        };
        return Ok(response);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = Policies.DeleteProduct)]
    public async Task<IActionResult> DeleteProductAsync(int id)
    {
        var response = await _productService.DeleteProductAsync(id);
        if (response)
        {
            var apiResponse = new ApiResponse<bool>
            {
                Success = true,
                Message = "Veri başarıyla silindi!",
                Data = true,
                Errors = null
            };
            return Ok(apiResponse);
        }

        return NotFound(new ApiResponse<bool>

        {
            Success = false,

            Message = "Ürün bulunamadı.",

            Data = false
        });
    }
}