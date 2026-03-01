using System.Net;

using PaymentGateway.Api.Models;

namespace PaymentGateway.Api.Services;

public interface IBankClient
{
    Task<(HttpStatusCode StatusCode, BankPaymentResponse? Response)> ProcessPaymentAsync(BankPaymentRequest request);
}
