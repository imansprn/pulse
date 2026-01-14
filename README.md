# Pulse - MT4 Real-Time Data Pumping System

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![License](https://img.shields.io/badge/license-MIT-blue.svg)
![CI](https://github.com/yourusername/pulse/workflows/CI/badge.svg)

A high-performance, fault-tolerant real-time data pumping system for MetaTrader 4 (MT4) built with C# (.NET 8).

## Overview

Pulse bridges MT4 Server → MT4ManagerAPI.dll (native) → C# P/Invoke layer → Managed C# services, providing real-time event pumping, connection pooling, circuit breaker patterns, and comprehensive monitoring.

## Features

- **Direct P/Invoke**: No SWIG overhead, maximum performance
- **Connection Pooling**: Automatic health checks and failover
- **Circuit Breaker**: Prevents cascading failures
- **Rate Limiting**: Protects MT4 server from overload
- **Backpressure Management**: Uses `Channel<T>` for non-blocking event queuing
- **Observability**: OpenTelemetry, structured logging, Prometheus metrics
- **Cross-Platform**: Mock implementation for Mac/Linux development

## Architecture

```
MT4 Server → MT4ManagerAPI.dll → P/Invoke Layer → MarketManager → PumpEventReceiver → Business Services
```

## Prerequisites

- .NET 8 SDK
- Windows (for production with native MT4 DLL)
- MT4ManagerAPI.dll (Windows only)

## Quick Start

1. Clone the repository
2. Configure `appsettings.json` with your MT4 connection details
3. Run the application:
   ```bash
   dotnet run --project src/Pulse.Api
   ```

## Configuration

See `appsettings.json` for configuration options. Key settings:

- `Metatrader:Host`: MT4 server address
- `Metatrader:Account`: Manager account number
- `Metatrader:Password`: Manager password
- `Metatrader:Connection`: Connection pool settings
- `Pumping`: Pump event processing configuration

## Development

### Mac/Linux Development

The system includes a mock implementation (`MT4ManagerMock`) that simulates MT4 pump events, allowing development on non-Windows platforms.

### Windows Production

On Windows, the system uses the native `MT4ManagerAPI.dll` for full MT4 integration.

## Testing

Run tests with:
```bash
dotnet test
```

## Documentation

- [Deployment Guide](docs/DEPLOYMENT.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [API Documentation](docs/API.md)

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) for details on our code of conduct and the process for submitting pull requests.

## Security

For security vulnerabilities, please see [SECURITY.md](SECURITY.md).

