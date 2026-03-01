using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Controllers;
using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Tests;

public class PaymentsControllerTests
{
    private readonly Random _random = new();

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class UnreachableBankClient : IBankClient
    {
        public Task<(HttpStatusCode StatusCode, BankPaymentResponse? Response)> ProcessPaymentAsync(BankPaymentRequest request) =>
            Task.FromResult<(HttpStatusCode, BankPaymentResponse?)>((HttpStatusCode.ServiceUnavailable, null));
    }

    [Fact]
    public async Task RetrievesAPaymentSuccessfully()
    {
        var payment = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            ExpiryYear = 2030,
            ExpiryMonth = _random.Next(1, 12),
            Amount = _random.Next(1, 10000),
            CardNumberLastFour = _random.Next(1111, 9999).ToString(),
            Currency = "GBP"
        };

        var paymentsRepository = new PaymentsRepository();
        paymentsRepository.Add(payment);

        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => ((ServiceCollection)services)
                .AddSingleton(paymentsRepository)))
            .CreateClient();

        var response = await client.GetAsync($"/api/Payments/{payment.Id}");
        var paymentResponse = await response.Content.ReadFromJsonAsync<GetPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(payment.Id, paymentResponse.Id);
        Assert.Equal(payment.Amount, paymentResponse.Amount);
        Assert.Equal(payment.Currency, paymentResponse.Currency);
        Assert.Equal(payment.CardNumberLastFour, paymentResponse.CardNumberLastFour);
        Assert.Equal(payment.ExpiryMonth, paymentResponse.ExpiryMonth);
        Assert.Equal(payment.ExpiryYear, paymentResponse.ExpiryYear);
    }

    [Fact]
    public async Task Returns404IfPaymentNotFound()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var response = await client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static PostPaymentRequest BuildRequest(
        string cardNumber = "2222405343248877",
        int expiryMonth = 4,
        int expiryYear = 2030,
        string currency = "GBP",
        int amount = 100,
        string cvv = "123") => new()
    {
        CardNumber = cardNumber,
        ExpiryMonth = expiryMonth,
        ExpiryYear = expiryYear,
        Currency = currency,
        Amount = amount,
        Cvv = cvv
    };

    [Fact]
    public async Task PostPayment_AuthorizedSuccessfully()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Payments", BuildRequest());
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(PaymentStatus.Authorized, paymentResponse.Status);
        Assert.Equal("8877", paymentResponse.CardNumberLastFour);
        Assert.Equal(4, paymentResponse.ExpiryMonth);
        Assert.Equal(2030, paymentResponse.ExpiryYear);
        Assert.Equal("GBP", paymentResponse.Currency);
        Assert.Equal(100, paymentResponse.Amount);
    }

    [Fact]
    public async Task PostPayment_Declined()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Payments", BuildRequest(cardNumber: "2222405343248112", expiryMonth: 1, amount: 60000, cvv: "456"));
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(PaymentStatus.Declined, paymentResponse.Status);
        Assert.Equal("8112", paymentResponse.CardNumberLastFour);
    }

    [Fact]
    public async Task PostPayment_InvalidRequest_ReturnsBadRequest()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Payments", BuildRequest(cardNumber: "123", expiryYear: 2020, currency: "XYZ", amount: -5, cvv: "1"));
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(PaymentStatus.Rejected, paymentResponse.Status);
    }

    [Fact]
    public async Task PostPaymentThenGetPayment_DataIsConsistent()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var postResponse = await client.PostAsJsonAsync("/api/Payments", BuildRequest());
        var postPaymentResponse = await postResponse.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.NotNull(postPaymentResponse);

        var getResponse = await client.GetAsync($"/api/Payments/{postPaymentResponse.Id}");
        var getPaymentResponse = await getResponse.Content.ReadFromJsonAsync<GetPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(getPaymentResponse);
        Assert.Equal(postPaymentResponse.Id, getPaymentResponse.Id);
        Assert.Equal(postPaymentResponse.Status, getPaymentResponse.Status);
        Assert.Equal(postPaymentResponse.CardNumberLastFour, getPaymentResponse.CardNumberLastFour);
        Assert.Equal(postPaymentResponse.ExpiryMonth, getPaymentResponse.ExpiryMonth);
        Assert.Equal(postPaymentResponse.ExpiryYear, getPaymentResponse.ExpiryYear);
        Assert.Equal(postPaymentResponse.Currency, getPaymentResponse.Currency);
        Assert.Equal(postPaymentResponse.Amount, getPaymentResponse.Amount);
    }

    [Fact]
    public async Task PostPayment_BankUnavailable_ReturnsRejected()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/Payments", BuildRequest(cardNumber: "2222405343248880"));
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(PaymentStatus.Rejected, paymentResponse.Status);
    }

    [Fact]
    public async Task PostPayment_BankUnreachable_ReturnsRejected()
    {
        var webApplicationFactory = new WebApplicationFactory<PaymentsController>();
        var client = webApplicationFactory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddScoped<IBankClient, UnreachableBankClient>()))
            .CreateClient();

        var response = await client.PostAsJsonAsync("/api/Payments", BuildRequest());
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(PaymentStatus.Rejected, paymentResponse.Status);
    }
}
