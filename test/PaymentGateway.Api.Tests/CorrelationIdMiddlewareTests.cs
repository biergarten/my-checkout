using Microsoft.AspNetCore.Mvc.Testing;

using PaymentGateway.Api.Controllers;

namespace PaymentGateway.Api.Tests;

public class CorrelationIdMiddlewareTests
{
    private const string CorrelationIdHeader = "X-Correlation-ID";

    [Fact]
    public async Task Request_WithCorrelationId_ReturnsSameCorrelationId()
    {
        var client = new WebApplicationFactory<PaymentsController>().CreateClient();
        var correlationId = Guid.NewGuid().ToString();
        client.DefaultRequestHeaders.Add(CorrelationIdHeader, correlationId);

        var response = await client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        Assert.True(response.Headers.Contains(CorrelationIdHeader));
        Assert.Equal(correlationId, response.Headers.GetValues(CorrelationIdHeader).First());
    }

    [Fact]
    public async Task Request_WithoutCorrelationId_GeneratesCorrelationId()
    {
        var client = new WebApplicationFactory<PaymentsController>().CreateClient();

        var response = await client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        Assert.True(response.Headers.Contains(CorrelationIdHeader));
        Assert.True(Guid.TryParse(response.Headers.GetValues(CorrelationIdHeader).First(), out _));
    }
}
