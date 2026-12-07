using CommerceAPI.Application.DTOs;

using FluentValidation;

namespace CommerceAPI.Application.Validators;


public class ProductFilterValidator : AbstractValidator<ProductFilterDto>

{
    public ProductFilterValidator()

    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Sayfa numarası en az 1 olmalıdır.");


        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Sayfa boyutu 1 ile 100 arasında olmalıdır.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0)
            .When(x => x.CategoryId.HasValue)
            .WithMessage("Kategori ID 0'dan büyük olmalıdır.");

        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MinPrice.HasValue)
            .WithMessage("Minimum fiyat negatif olamaz.");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MaxPrice.HasValue)
            .WithMessage("Maksimum fiyat negatif olamaz.");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice)
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue)
            .WithMessage("Maksimum fiyat minimum fiyattan küçük olamaz.");

        RuleFor(x => x.SortDirection)
            .Must(x => x?.ToLowerInvariant() is "asc" or "desc")
            .WithMessage("Sıralama yönü asc veya desc olmalıdır.");

        RuleFor(x => x.SortBy)
            .Must(x => x?.ToLowerInvariant() is "price" or "name" or "stock" or "id")
            .When(x => !string.IsNullOrWhiteSpace(x.SortBy))
            .WithMessage("Geçersiz sıralama alanı.");
    }
}