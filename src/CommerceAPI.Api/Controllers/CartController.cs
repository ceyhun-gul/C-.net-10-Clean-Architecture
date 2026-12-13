using CommerceAPI.Api.DTOs;
using CommerceAPI.Application.Constants;
using CommerceAPI.Application.DTOs.Cart;
using CommerceAPI.Application.Interfaces.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CommerceAPI.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Policy = Policies.CustomerOnly)]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;
    private readonly IValidator<AddCartItemDto> _addValidator;
    private readonly IValidator<UpdateCartItemDto> _updateValidator;

    public CartController(
        ICartService cartService,
        IValidator<AddCartItemDto> addValidator,
        IValidator<UpdateCartItemDto> updateValidator)
    {
        _cartService = cartService;
        _addValidator = addValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var result = await _cartService.GetCartAsync();

        return Ok(new ApiResponse<CartResponseDto>
        {
            Success = true,
            Message = "Sepet başarıyla getirildi.",
            Data = result
        });
    }

    [HttpPost("items")]
    public async Task<IActionResult> AddItem(AddCartItemDto dto)
    {
        var validation = await _addValidator.ValidateAsync(dto);

        if (!validation.IsValid)
        {
            return BadRequest(new ApiResponse<CartResponseDto>
            {
                Success = false,
                Message = "Validasyon hatası.",
                Errors = validation.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList()
            });
        }

        var result = await _cartService.AddItemAsync(dto);

        return Ok(new ApiResponse<CartResponseDto>
        {
            Success = true,
            Message = "Ürün sepete eklendi.",
            Data = result
        });
    }

    [HttpPut("items/{productId:int}")]
    public async Task<IActionResult> UpdateItem(
        int productId,
        UpdateCartItemDto dto)
    {
        var validation = await _updateValidator.ValidateAsync(dto);

        if (!validation.IsValid)
        {
            return BadRequest(new ApiResponse<CartResponseDto>
            {
                Success = false,
                Message = "Validasyon hatası.",
                Errors = validation.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList()
            });
        }

        var result = await _cartService
            .UpdateItemAsync(productId, dto);

        return Ok(new ApiResponse<CartResponseDto>
        {
            Success = true,
            Message = "Ürün miktarı güncellendi.",
            Data = result
        });
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> RemoveItem(int productId)
    {
        var result = await _cartService
            .RemoveItemAsync(productId);

        return Ok(new ApiResponse<CartResponseDto>
        {
            Success = true,
            Message = "Ürün sepetten kaldırıldı.",
            Data = result
        });
    }

    [HttpDelete]
    public async Task<IActionResult> ClearCart()
    {
        await _cartService.ClearCartAsync();

        return Ok(new ApiResponse<object>
        {
            Success = true,
            Message = "Sepet başarıyla temizlendi."
        });
    }
}