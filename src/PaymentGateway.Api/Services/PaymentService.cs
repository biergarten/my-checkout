using System.Net;

using FluentValidation;

using Microsoft.Extensions.Logging;

using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;

namespace PaymentGateway.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly IValidator<PostPaymentRequest> _validator;
    private readonly IBankClient _bankClient;
    private readonly PaymentsRepository _paymentsRepository;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IValidator<PostPaymentRequest> validator, IBankClient bankClient, PaymentsRepository paymentsRepository, ILogger<PaymentService> logger)
    {
        _validator = validator;
        _bankClient = bankClient;
        _paymentsRepository = paymentsRepository;
        _logger = logger;
    }

    public async Task<(HttpStatusCode StatusCode, PostPaymentResponse Response)> ProcessPaymentAsync(PostPaymentRequest request)
    {
        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
            _logger.LogWarning("Payment rejected due to validation failure. Errors: {ValidationErrors}", string.Join(", ", errors));

            return (HttpStatusCode.BadRequest, BuildResponse(request, PaymentStatus.Rejected, errors));
        }

        var bankRequest = new BankPaymentRequest
        {
            CardNumber = request.CardNumber,
            ExpiryDate = $"{request.ExpiryMonth:D2}/{request.ExpiryYear}",
            Currency = request.Currency,
            Amount = request.Amount,
            Cvv = request.Cvv
        };

        _logger.LogInformation("Sending payment request to bank. Amount: {Amount} {Currency}, Card: ****{CardLastFour}",
            request.Amount, request.Currency, GetLastFourDigits(request.CardNumber));

        var (bankStatusCode, bankResponse) = await _bankClient.ProcessPaymentAsync(bankRequest);

        if (bankResponse is null)
        {
            _logger.LogError("Bank returned an unexpected response. StatusCode: {BankStatusCode}", bankStatusCode);
            return (HttpStatusCode.BadGateway, BuildResponse(request, PaymentStatus.Rejected));
        }

        var status = bankResponse.Authorized
            ? PaymentStatus.Authorized
            : PaymentStatus.Declined;

        var response = BuildResponse(request, status);

        if (status == PaymentStatus.Authorized)
            _logger.LogInformation("Payment {PaymentId} authorized. Amount: {Amount} {Currency}, Card: ****{CardLastFour}",
                response.Id, response.Amount, response.Currency, response.CardNumberLastFour);
        else
            _logger.LogWarning("Payment {PaymentId} declined. Amount: {Amount} {Currency}, Card: ****{CardLastFour}",
                response.Id, response.Amount, response.Currency, response.CardNumberLastFour);

        _paymentsRepository.Add(response);

        return (HttpStatusCode.OK, response);
    }

    private PostPaymentResponse BuildResponse(PostPaymentRequest request, PaymentStatus status, IEnumerable<string>? errors = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Status = status,
            CardNumberLastFour = GetLastFourDigits(request.CardNumber),
            ExpiryMonth = request.ExpiryMonth,
            ExpiryYear = request.ExpiryYear,
            Currency = request.Currency,
            Amount = request.Amount,
            Errors = errors
        };

    private static string GetLastFourDigits(string? cardNumber)
    {
        if (string.IsNullOrEmpty(cardNumber) || cardNumber.Length < 4)
        {
            return string.Empty;
        }

        return cardNumber[^4..];
    }
}
