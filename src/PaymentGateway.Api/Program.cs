using System.Text.Json.Serialization;

using FluentValidation;

using Microsoft.AspNetCore.Diagnostics.HealthChecks;

using PaymentGateway.Api.HealthChecks;
using PaymentGateway.Api.Middleware;
using PaymentGateway.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<PaymentsRepository>();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

var bankSimulatorBaseUrl = builder.Configuration["BankSimulator:BaseUrl"] ?? "http://localhost:8080";

builder.Services.AddHttpClient<IBankClient, BankClient>(client =>
{
    client.BaseAddress = new Uri(bankSimulatorBaseUrl);
});

builder.Services.AddHttpClient<BankSimulatorHealthCheck>(client =>
{
    client.BaseAddress = new Uri(bankSimulatorBaseUrl);
});

builder.Services.AddHealthChecks()
    .AddCheck<BankSimulatorHealthCheck>("bank-simulator", tags: ["ready"]);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = HealthCheckResponseWriter.WriteJsonResponse
});

app.Run();
