using CommerceAPI.Application.DTOs.Cart;
using FluentValidation;

namespace CommerceAPI.Application.Validators;

public class AddCartItemValidator : AbstractValidator<AddCartItemDto>
{
    public AddCartItemValidator()
    {
        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("Geçerli bir ürün seçilmelidir.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Ürün miktarı sıfırdan büyük olmalıdır.");
    }
}