using CommerceAPI.Application.DTOs.Auth;
using FluentValidation;

namespace CommerceAPI.Application.Validators.Auth;

public class LoginValidator : AbstractValidator<LoginDto>

{
    public LoginValidator()

    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email boş bırakılamaz.")
            .EmailAddress().WithMessage("Geçerli bir email adresi giriniz.")
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre boş bırakılamaz.")
            .MaximumLength(128);
    }
}