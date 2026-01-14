# API Documentation

## Overview

Pulse provides a RESTful API for interacting with the MT4 real-time data pumping system. The API exposes health checks, metrics, and service interfaces for managing quotes, trades, accounts, and other MT4 entities.

## Base URL

```
http://localhost:5000
https://localhost:5001
```

## Endpoints

### Health Checks

#### `GET /health`

Returns the health status of the MT4 connection and pump system.

**Response Format:**
```json
{
  "status": "Healthy",
  "data": {
    "IsActive": true,
    "LastUpdate": "2024-01-01T00:00:00Z",
    "LastBidAskTime": "2024-01-01T00:00:00Z",
    "UpdateCount": 1000,
    "ErrorCount": 0
  }
}
```

**Status Codes:**
- `200 OK` - System is healthy
- `503 Service Unavailable` - System is unhealthy

**Example:**
```bash
curl http://localhost:5000/health
```

---

### Metrics

#### `GET /metrics`

Prometheus metrics endpoint for monitoring system performance.

**Response Format:**
- Prometheus text format

**Example:**
```bash
curl http://localhost:5000/metrics
```

**Available Metrics:**
- `pulse_mt4_connection_active` - Connection status (0/1)
- `pulse_pump_events_total` - Total pump events received
- `pump_event_processing_duration_seconds` - Event processing duration
- `pulse_quotes_total` - Total quotes cached
- `pulse_trades_total` - Total trades cached

---

### Swagger UI

#### `GET /swagger`

Interactive API documentation (available in Development mode only).

**Access:**
- Swagger UI: `http://localhost:5000/swagger`
- Swagger JSON: `http://localhost:5000/swagger/v1/swagger.json`

---

## Service Interfaces

The following service interfaces are available through dependency injection:

### IQuoteService

Manages real-time quote updates from MT4.

**Methods:**

| Method | Description | Parameters |
|--------|-------------|------------|
| `PumpAsync` | Process quote updates | `correlationId: string` |
| `GetQuoteAsync` | Get quote for a symbol | `symbol: string` |
| `GetAllQuotesAsync` | Get all cached quotes | None |

**Example Usage:**
```csharp
var quoteService = serviceProvider.GetRequiredService<IQuoteService>();
var quote = await quoteService.GetQuoteAsync("EURUSD");
var allQuotes = await quoteService.GetAllQuotesAsync();
```

---

### ITradeService

Manages trade operations (create, update, delete).

**Methods:**

| Method | Description | Parameters |
|--------|-------------|------------|
| `CreateAsync` | Create a new trade | `trade: Trade`, `correlationId: string` |
| `UpdateAsync` | Update an existing trade | `trade: Trade`, `correlationId: string` |
| `DeleteAsync` | Delete a trade | `trade: Trade`, `correlationId: string` |

**Example Usage:**
```csharp
var tradeService = serviceProvider.GetRequiredService<ITradeService>();
await tradeService.CreateAsync(newTrade, correlationId);
```

---

### IAccountService

Manages account-related operations.

**Methods:**

| Method | Description | Parameters |
|--------|-------------|------------|
| `GetOnlineAccountsAsync` | Get all online accounts | None |
| `PumpAsync` | Process account updates | `request: AccountRequest`, `correlationId: string` |

**Example Usage:**
```csharp
var accountService = serviceProvider.GetRequiredService<IAccountService>();
var onlineAccounts = await accountService.GetOnlineAccountsAsync();
```

---

### Additional Services

The following services are also available:

- **IAccountProfitService** - Account profit calculations
- **IChartService** - Chart data operations
- **ISymbolService** - Symbol management
- **IGroupService** - Group management
- **IUserService** - User management
- **IAuthService** - Authentication operations

---

## Configuration

All configuration options are available in `appsettings.json`. Key sections:

- **Metatrader** - MT4 connection settings
- **Pumping** - Pump event processing configuration
- **Serilog** - Logging configuration
- **Logging** - ASP.NET Core logging settings

For detailed configuration options, see the [Deployment Guide](DEPLOYMENT.md).

---

## Error Handling

The API uses standard HTTP status codes:

- `200 OK` - Request succeeded
- `400 Bad Request` - Invalid request parameters
- `401 Unauthorized` - Authentication required
- `404 Not Found` - Resource not found
- `500 Internal Server Error` - Server error
- `503 Service Unavailable` - Service temporarily unavailable

Errors are logged with structured logging (Serilog) and include correlation IDs for tracing.

---

## Rate Limiting

Rate limiting is configured in `appsettings.json` under `Metatrader:Connection`:

```json
{
  "RateLimitEnabled": true,
  "MaxRequestsPerMinute": 60,
  "BurstSize": 10,
  "RateLimitWindow": "00:01:00"
}
```

---

## Monitoring

### Health Checks

Monitor system health using the `/health` endpoint. Integrate with monitoring systems like:
- Prometheus
- Grafana
- Azure Application Insights
- Custom health check aggregators

### Metrics

Prometheus metrics are available at `/metrics`. Configure Prometheus to scrape this endpoint for comprehensive monitoring.

### Logging

Structured logs are written using Serilog. Logs include:
- Correlation IDs for request tracing
- Structured data for easy querying
- Multiple sinks (Console, File)

---

## See Also

- [Deployment Guide](DEPLOYMENT.md)
- [Troubleshooting](TROUBLESHOOTING.md)
- [Contributing Guidelines](../CONTRIBUTING.md)
