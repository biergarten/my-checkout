using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Validation;

namespace PaymentGateway.Api.Tests;

public class PostPaymentRequestValidatorTests
{
    private readonly PostPaymentRequestValidator _validator = new();

    private static PostPaymentRequest ValidRequest() => new()
    {
        CardNumber = "2222405343248877",
        ExpiryMonth = 6,
        ExpiryYear = 2030,
        Currency = "GBP",
        Amount = 100,
        Cvv = "123"
    };

    [Fact]
    public void ValidRequest_Passes()
    {
        var result = _validator.Validate(ValidRequest());
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567890")]       // too short (10 digits)
    [InlineData("12345678901234567890")] // too long (20 digits)
    [InlineData("2222ABCD43248877")] // non-numeric
    public void InvalidCardNumber_Fails(string? cardNumber)
    {
        var request = ValidRequest();
        request.CardNumber = cardNumber!;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(13)]
    public void InvalidExpiryMonth_Fails(int month)
    {
        var request = ValidRequest();
        request.ExpiryMonth = month;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ExpiredCard_Fails()
    {
        var request = ValidRequest();
        request.ExpiryMonth = 1;
        request.ExpiryYear = 2020;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("XY")]
    [InlineData("XYZ")]
    [InlineData("USDD")]
    public void InvalidCurrency_Fails(string? currency)
    {
        var request = ValidRequest();
        request.Currency = currency!;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("GBP")]
    [InlineData("EUR")]
    public void ValidCurrency_Passes(string currency)
    {
        var request = ValidRequest();
        request.Currency = currency;

        var result = _validator.Validate(request);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void InvalidAmount_Fails(int amount)
    {
        var request = ValidRequest();
        request.Amount = amount;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12")]       // too short
    [InlineData("12345")]    // too long
    [InlineData("12A")]      // non-numeric
    public void InvalidCvv_Fails(string? cvv)
    {
        var request = ValidRequest();
        request.Cvv = cvv!;

        var result = _validator.Validate(request);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("1234")]
    public void ValidCvv_Passes(string cvv)
    {
        var request = ValidRequest();
        request.Cvv = cvv;

        var result = _validator.Validate(request);
        Assert.True(result.IsValid);
    }
}
