using CommerceAPI.Application.DTOs.Cart;
using FluentValidation;

namespace CommerceAPI.Application.Validators;

public class UpdateCartItemValidator
    : AbstractValidator<UpdateCartItemDto>
{
    public UpdateCartItemValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Ürün miktarı sıfırdan büyük olmalıdır.");
    }
}