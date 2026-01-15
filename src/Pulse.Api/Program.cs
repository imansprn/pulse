using System;
using Pulse.Core;
using Pulse.Core.Configuration;
using Pulse.Core.Health;
using Pulse.Core.Repositories;
using Pulse.Core.Telemetry;
using Pulse.Services;
using Pulse.Abstractions.Configuration;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Contracts.Services;
using Pulse.MT4Manager.Wrapper.Extensions;
using Pulse.MT4Manager.Adapter.MetaTrader4.Extensions;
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

// Register MT4 Manager Wrapper and Adapter
// Register wrapper (contracts and configuration)
builder.Services.AddMT4ManagerWrapper(options =>
{
    options.ConnectionPoolSize = mt4Config.GetValue<int>("Connection:MaxConnections", 3);
    options.ConnectionTimeout = TimeSpan.FromSeconds(mt4Config.GetValue<int>("Connection:ConnectionTimeout", 30));
    options.HealthCheckInterval = TimeSpan.FromSeconds(mt4Config.GetValue<int>("Connection:HealthCheckInterval", 10));
});

// Register adapter (implementations)
builder.Services.AddMetaTrader4Adapter();

// Initialize connection pool with connection parameters
builder.Services.AddSingleton<Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool>>();
    var options = sp.GetService<Microsoft.Extensions.Options.IOptions<Pulse.MT4Manager.Wrapper.Configuration.MT4WrapperOptions>>();
    var pool = new Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool(logger, options);
    
    // Initialize pool asynchronously - this will be done in a hosted service
    var serverAddr = builder.Configuration["Metatrader:Host"] ?? throw new InvalidOperationException("Metatrader:Host not configured");
    var account = builder.Configuration.GetValue<int>("Metatrader:Account");
    var password = builder.Configuration["Metatrader:Password"] ?? throw new InvalidOperationException("Metatrader:Password not configured");
    
    // Note: Pool initialization will be done in MarketManagerHostedService
    return pool;
});

// Register core services
builder.Services.AddSingleton<IHealthCheckRegistry, Pulse.Core.Health.HealthCheckRegistry>();

// Register repositories
builder.Services.AddSingleton<IQuoteRepository, QuoteRepository>();
builder.Services.AddSingleton<ITradeRepository>(sp =>
{
    var marketManager = sp.GetRequiredService<Pulse.Core.MarketManager>();
    var logger = sp.GetRequiredService<ILogger<TradeRepository>>();
    return new TradeRepository(marketManager, logger);
});

// Register MarketManager
builder.Services.AddSingleton<Pulse.Core.MarketManager>();

// Register business services
builder.Services.AddScoped<IQuoteService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<QuoteService>>();
    var quoteRepository = sp.GetRequiredService<IQuoteRepository>();
    var marketManager = sp.GetRequiredService<Pulse.Core.MarketManager>();
    var socketService = sp.GetService<ISocketIOService>();
    return new QuoteService(quoteRepository, marketManager, logger, socketService);
});
builder.Services.AddScoped<ITradeService, TradeService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAccountProfitService, AccountProfitService>();
builder.Services.AddScoped<IChartService, ChartService>();
builder.Services.AddScoped<ISymbolService, SymbolService>();
builder.Services.AddScoped<IGroupService, GroupService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Register hosted services
builder.Services.AddHostedService<MarketManagerHostedService>(sp =>
{
    var marketManager = sp.GetRequiredService<Pulse.Core.MarketManager>();
    var logger = sp.GetRequiredService<ILogger<MarketManagerHostedService>>();
    var config = sp.GetRequiredService<IConfiguration>();
    var pool = sp.GetService<Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool>();
    return new MarketManagerHostedService(marketManager, logger, config, pool);
});

// Add health checks
builder.Services.AddHealthChecks()
    .AddCheck<Pulse.Core.Health.MT4HealthCheck>("mt4_connection");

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

