using System.Net;

using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;

namespace PaymentGateway.Api.Services;

public interface IPaymentService
{
    Task<(HttpStatusCode StatusCode, PostPaymentResponse Response)> ProcessPaymentAsync(PostPaymentRequest request);
}
