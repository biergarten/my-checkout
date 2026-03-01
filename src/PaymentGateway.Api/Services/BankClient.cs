using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.Logging;

using PaymentGateway.Api.Models;

namespace PaymentGateway.Api.Services;

public class BankClient : IBankClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BankClient> _logger;

    public BankClient(HttpClient httpClient, ILogger<BankClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<(HttpStatusCode StatusCode, BankPaymentResponse? Response)> ProcessPaymentAsync(BankPaymentRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/payments", request);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Bank returned non-success status: {StatusCode}", response.StatusCode);
                return (response.StatusCode, null);
            }

            var bankResponse = await response.Content.ReadFromJsonAsync<BankPaymentResponse>();
            return (response.StatusCode, bankResponse);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to reach the bank.");
            return (HttpStatusCode.ServiceUnavailable, null);
        }
    }
}
