using System;
using System.Runtime.InteropServices;
using Pulse.Core;
using Pulse.Core.Configuration;
using Pulse.Core.Health;
using Pulse.Core.Repositories;
using Pulse.Core.Telemetry;
using Pulse.MT4Api;
using Pulse.Services;
using Pulse.Abstractions.Configuration;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Contracts.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure OpenTelemetry
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(PulseTelemetry.ServiceName, serviceVersion: PulseTelemetry.ServiceVersion))
    .WithTracing(tracing => tracing
        .AddSource(PulseTelemetry.ServiceName)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
              )
    .WithMetrics(metrics => metrics
        .AddMeter(PulseTelemetry.ServiceName)
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddPrometheusExporter());

// Configure MT4 settings
var mt4Config = builder.Configuration.GetSection("Metatrader");
builder.Services.Configure<ConnectionConfig>(
    mt4Config.GetSection("Connection"));
builder.Services.Configure<PumpingConfig>(
    builder.Configuration.GetSection("Pumping"));

// Validate configuration on startup
builder.Services.AddOptions<ConnectionConfig>()
    .Bind(mt4Config.GetSection("Connection"))
    .Validate(config =>
    {
        var errors = ConfigurationValidator.ValidateConnectionConfig(config);
        if (errors.Count > 0)
        {
            Log.Error("Connection configuration validation failed: {Errors}", string.Join(", ", errors));
            return false;
        }
        return true;
    }, "Connection configuration is invalid");

builder.Services.AddOptions<PumpingConfig>()
    .Bind(builder.Configuration.GetSection("Pumping"))
    .Validate(config =>
    {
        var errors = ConfigurationValidator.ValidatePumpingConfig(config);
        if (errors.Count > 0)
        {
            Log.Error("Pumping configuration validation failed: {Errors}", string.Join(", ", errors));
            return false;
        }
        return true;
    }, "Pumping configuration is invalid");

// Register core services
#if WINDOWS
builder.Services.AddSingleton<IQuoteRepository, NullQuoteRepository>();
#else
builder.Services.AddSingleton<IQuoteRepository, NullQuoteRepository>();
#endif

#if WINDOWS
if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    builder.Services.AddSingleton<MT4ConnectionPool>();
    builder.Services.AddSingleton<Pulse.Core.MarketManager>();
    builder.Services.AddSingleton<IQuoteRepository, QuoteRepository>();
}
else
{
    Log.Warning("Running on non-Windows platform. MarketManager will not be available.");
}
#else
Log.Warning("WINDOWS symbol not defined. MarketManager will not be available.");
#endif

builder.Services.AddSingleton<IPumpReceiver, PumpEventReceiver>();
builder.Services.AddSingleton<IHealthCheckRegistry, Pulse.Core.Health.HealthCheckRegistry>();

// Register repositories
#if WINDOWS
if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    builder.Services.AddSingleton<ITradeRepository>(sp =>
    {
        var marketManager = sp.GetRequiredService<Pulse.Core.MarketManager>();
        var logger = sp.GetRequiredService<ILogger<TradeRepository>>();
        return new TradeRepository(marketManager, logger);
    });
}
else
{
    builder.Services.AddSingleton<ITradeRepository, NullTradeRepository>();
}
#else
builder.Services.AddSingleton<Pulse.Abstractions.Contracts.Data.ITradeRepository, Pulse.Core.Repositories.NullTradeRepository>();
#endif

// Register business services
#if WINDOWS
builder.Services.AddScoped<IQuoteService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<QuoteService>>();
    var quoteRepository = sp.GetRequiredService<IQuoteRepository>();
    var marketManager = sp.GetService<Pulse.Core.MarketManager>();
    var socketService = sp.GetService<ISocketIOService>();
    return marketManager != null 
        ? new QuoteService(quoteRepository, marketManager, logger, socketService)
        : new QuoteService(quoteRepository, logger, socketService);
});
#else
builder.Services.AddScoped<IQuoteService, QuoteService>();
#endif
builder.Services.AddScoped<ITradeService, TradeService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAccountProfitService, AccountProfitService>();
builder.Services.AddScoped<IChartService, ChartService>();
builder.Services.AddScoped<ISymbolService, SymbolService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Register hosted services
#if WINDOWS
if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    builder.Services.AddHostedService<MarketManagerHostedService>();
}
#endif
builder.Services.AddHostedService<PumpEventReceiverHostedService>();

// Add health checks
#if WINDOWS
builder.Services.AddHealthChecks()
    .AddCheck<Pulse.Core.Health.MT4HealthCheck>("mt4_connection");
#else
builder.Services.AddHealthChecks();
#endif

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

// Add Prometheus scraping endpoint
app.MapPrometheusScrapingEndpoint();

// Initialize PumpReceiverBridge logger
var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
PumpReceiverBridge.Initialize(
    loggerFactory.CreateLogger<PumpReceiverBridge>());

try
{
    Log.Information("Starting Pulse API");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

