using CommerceAPI.Application.DTOs.Order;
using FluentValidation;

namespace CommerceAPI.Application.Validators;

public class UpdateOrderStatusValidator
    : AbstractValidator<UpdateOrderStatusDto>
{
    public UpdateOrderStatusValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum()
            .WithMessage("Geçersiz sipariş durumu.");
    }
}