using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace PaymentGateway.Api.HealthChecks;

public class BankSimulatorHealthCheck : IHealthCheck
{
    private readonly HttpClient _httpClient;

    public BankSimulatorHealthCheck(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/payments", cancellationToken);

            // Any response (even 400) means the simulator is reachable
            return HealthCheckResult.Healthy("Bank simulator is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Bank simulator is unreachable.", ex);
        }
    }
}
