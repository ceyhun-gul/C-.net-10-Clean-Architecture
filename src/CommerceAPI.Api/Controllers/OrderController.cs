using CommerceAPI.Api.DTOs;
using CommerceAPI.Application.Constants;
using CommerceAPI.Application.DTOs.Order;
using CommerceAPI.Application.Interfaces.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CommerceAPI.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IValidator<UpdateOrderStatusDto> _statusValidator;

    public OrderController(
        IOrderService orderService,
        IValidator<UpdateOrderStatusDto> statusValidator)
    {
        _orderService = orderService;
        _statusValidator = statusValidator;
    }

    [HttpPost]
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> CreateOrder()
    {
        var result = await _orderService.CreateOrderAsync();

        return CreatedAtAction(
            nameof(GetOrderById),
            new { orderId = result.Id },
            new ApiResponse<OrderResponseDto>
            {
                Success = true,
                Message = "Sipariş başarıyla oluşturuldu.",
                Data = result
            });
    }

    [HttpGet("my")]
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> GetMyOrders()
    {
        var result = await _orderService.GetMyOrdersAsync();

        return Ok(new ApiResponse<List<OrderResponseDto>>
        {
            Success = true,
            Message = "Siparişler başarıyla getirildi.",
            Data = result
        });
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> GetAllOrders()
    {
        var result = await _orderService.GetAllOrdersAsync();

        return Ok(new ApiResponse<List<OrderResponseDto>>
        {
            Success = true,
            Message = "Siparişler başarıyla getirildi.",
            Data = result
        });
    }

    [HttpGet("{orderId:int}")]
    public async Task<IActionResult> GetOrderById(int orderId)
    {
        var result = await _orderService.GetOrderByIdAsync(orderId);

        return Ok(new ApiResponse<OrderResponseDto>
        {
            Success = true,
            Message = "Sipariş başarıyla getirildi.",
            Data = result
        });
    }

    [HttpPatch("{orderId:int}/cancel")]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var result = await _orderService.CancelOrderAsync(orderId);

        return Ok(new ApiResponse<OrderResponseDto>
        {
            Success = true,
            Message = "Sipariş başarıyla iptal edildi.",
            Data = result
        });
    }

    [HttpPatch("{orderId:int}/status")]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> UpdateOrderStatus(
        int orderId,
        UpdateOrderStatusDto dto)
    {
        var validationResult = await _statusValidator
            .ValidateAsync(dto);

        if (!validationResult.IsValid)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Validasyon hatası.",
                Errors = validationResult.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList()
            });
        }

        var result = await _orderService
            .UpdateOrderStatusAsync(orderId, dto);

        return Ok(new ApiResponse<OrderResponseDto>
        {
            Success = true,
            Message = "Sipariş durumu başarıyla güncellendi.",
            Data = result
        });
    }
}