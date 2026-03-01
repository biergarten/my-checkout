using FluentValidation;

using PaymentGateway.Api.Models.Requests;

namespace PaymentGateway.Api.Validation;

public class PostPaymentRequestValidator : AbstractValidator<PostPaymentRequest>
{
    private static readonly HashSet<string> SupportedCurrencies = new() { "USD", "GBP", "EUR" };

    public PostPaymentRequestValidator()
    {
        RuleFor(x => x.CardNumber)
            .NotEmpty()
            .MinimumLength(14)
            .MaximumLength(19)
            .Matches(@"^\d+$")
            .WithMessage("Card number must be 14-19 numeric digits.");

        RuleFor(x => x.ExpiryMonth)
            .InclusiveBetween(1, 12);

        RuleFor(x => x)
            .Must(x => !IsExpired(x.ExpiryMonth, x.ExpiryYear))
            .WithMessage("Card has expired.");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .Must(currency => SupportedCurrencies.Contains(currency))
            .WithMessage("Currency must be one of: USD, GBP, EUR.");

        RuleFor(x => x.Amount)
            .GreaterThan(0);

        RuleFor(x => x.Cvv)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(4)
            .Matches(@"^\d+$")
            .WithMessage("CVV must be 3-4 numeric digits.");
    }

    private static bool IsExpired(int month, int year)
    {
        if (month < 1 || month > 12)
        {
            return true;
        }

        var expiryDate = new DateTime(year, month, 1).AddMonths(1);
        return expiryDate <= DateTime.UtcNow;
    }
}
