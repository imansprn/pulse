# Deployment Guide

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Build Process](#build-process)
3. [Configuration](#configuration)
4. [Deployment Methods](#deployment-methods)
5. [Health Checks](#health-checks)
6. [Monitoring](#monitoring)
7. [Troubleshooting](#troubleshooting)

---

## Prerequisites

### System Requirements

| Component | Requirement |
|-----------|-------------|
| **Operating System** | Windows Server 2016+ (for production) |
| **.NET Runtime** | .NET 8.0 Runtime or SDK |
| **Memory** | Minimum 2GB RAM (4GB+ recommended) |
| **Disk Space** | 500MB for application + logs |
| **Network** | Access to MT4 server on configured port |

### Required Files

- `Pulse.Api.dll` (and dependencies)
- `mtmanapi64.dll` (MT4 Manager API - Windows only)
- `appsettings.Production.json` (production configuration)
- `.NET 8 Runtime` (if not using self-contained deployment)

### Network Configuration

- **Firewall Rules**: Allow outbound connections to MT4 server
- **Port Access**: Ensure MT4 server port is accessible
- **DNS Resolution**: MT4 server hostname must resolve correctly

---

## Build Process

### 1. Build the Application

```bash
# Restore dependencies
dotnet restore

# Build in Release configuration
dotnet build -c Release

# Publish for deployment
dotnet publish -c Release -o ./publish
```

### 2. Copy Required Files

After publishing, ensure the following files are in the publish directory:

```bash
# Copy MT4 DLL (Windows only)
cp src/Pulse.MT4Api/ManagerAPI/mtmanapi64.dll ./publish/

# Verify DLL is present
ls ./publish/mtmanapi64.dll
```

### 3. Verify Build Output

The publish directory should contain:
- `Pulse.Api.dll`
- `Pulse.Core.dll`
- `Pulse.Services.dll`
- `Pulse.MT4Api.dll`
- `Pulse.Abstractions.dll`
- `mtmanapi64.dll` (Windows only)
- All NuGet package dependencies
- `appsettings.json` and `appsettings.Production.json`

---

## Configuration

### Environment Variables

Set sensitive configuration via environment variables:

```bash
# Windows (PowerShell)
$env:MT4_HOST = "mt4.example.com:443"
$env:MT4_ACCOUNT = "12345"
$env:MT4_PASSWORD = "your_secure_password"

# Linux/Mac (Bash)
export MT4_HOST="mt4.example.com:443"
export MT4_ACCOUNT="12345"
export MT4_PASSWORD="your_secure_password"
```

### appsettings.Production.json

Create or update `appsettings.Production.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Pulse": "Information"
    }
  },
  "Metatrader": {
    "Host": "${MT4_HOST}",
    "Account": "${MT4_ACCOUNT}",
    "Password": "${MT4_PASSWORD}",
    "Connection": {
      "MaxConnections": 3,
      "HealthCheckInterval": "00:00:10",
      "ReconnectDelay": "00:00:05",
      "MaxReconnectAttempts": 3,
      "ConnectionTimeout": "00:00:30",
      "CircuitBreakerEnabled": true,
      "CircuitBreakerThreshold": 5,
      "CircuitBreakerTimeout": "00:01:00",
      "RateLimitEnabled": true,
      "MaxRequestsPerMinute": 60,
      "BurstSize": 10,
      "RateLimitWindow": "00:01:00"
    }
  },
  "Pumping": {
    "WorkerCount": 4,
    "BidAskMinInterval": 500
  }
}
```

### Secure Configuration

**Never commit sensitive data to version control!**

Use one of the following methods:
- Environment variables
- Azure Key Vault
- AWS Secrets Manager
- HashiCorp Vault
- Windows Credential Manager

---

## Deployment Methods

### Option 1: Windows Service (Recommended)

#### Install as Windows Service

```powershell
# Create service
sc.exe create PulseService binPath="C:\Path\To\Pulse.Api.exe" start=auto

# Configure service account (optional)
sc.exe config PulseService obj="DOMAIN\ServiceAccount" password="Password"

# Start service
sc.exe start PulseService

# Check status
sc.exe query PulseService
```

#### Service Configuration

- **Startup Type**: Automatic (Delayed Start recommended)
- **Service Account**: Use dedicated service account with minimal privileges
- **Recovery Options**: Configure automatic restart on failure

### Option 2: IIS (Internet Information Services)

#### Prerequisites

- IIS 10.0 or later
- ASP.NET Core Hosting Bundle
- Application Pool configured for .NET 8

#### Deployment Steps

1. **Create Application Pool**
   - Target .NET CLR Version: No Managed Code
   - Managed Pipeline Mode: Integrated
   - Identity: ApplicationPoolIdentity or custom account

2. **Create Website/Application**
   - Point to publish directory
   - Bind to appropriate port (80/443)

3. **Configure web.config** (auto-generated)
   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <configuration>
     <system.webServer>
       <handlers>
         <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
       </handlers>
       <aspNetCore processPath="dotnet" 
                  arguments=".\Pulse.Api.dll" 
                  stdoutLogEnabled="true" 
                  stdoutLogFile=".\logs\stdout" />
     </system.webServer>
   </configuration>
   ```

### Option 3: Docker Container

#### Dockerfile Example

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/Pulse.Api/Pulse.Api.csproj", "src/Pulse.Api/"]
# ... copy other projects
RUN dotnet restore "src/Pulse.Api/Pulse.Api.csproj"
COPY . .
WORKDIR "/src/src/Pulse.Api"
RUN dotnet build "Pulse.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Pulse.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=publish /app/publish/mtmanapi64.dll .
ENTRYPOINT ["dotnet", "Pulse.Api.dll"]
```

#### Build and Run

```bash
docker build -t pulse:latest .
docker run -d -p 5000:80 -p 5001:443 \
  -e MT4_HOST="mt4.example.com:443" \
  -e MT4_ACCOUNT="12345" \
  -e MT4_PASSWORD="password" \
  pulse:latest
```

**Note**: Docker deployment requires Windows containers for native MT4 DLL support.

### Option 4: Standalone Executable

For self-contained deployment:

```bash
dotnet publish -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o ./publish
```

---

## Health Checks

### Endpoint

The application exposes health checks at `/health`.

### Integration

Configure your load balancer or monitoring system to check:

```
GET http://your-server:5000/health
```

**Expected Response:**
- `200 OK` - System healthy
- `503 Service Unavailable` - System unhealthy

### Health Check Components

- **MT4 Connection**: Verifies connection to MT4 server
- **Pump Status**: Checks if pump events are being received
- **Memory**: Monitors memory usage
- **Circuit Breaker**: Checks circuit breaker state

---

## Monitoring

### Prometheus Metrics

Metrics are available at `/metrics` endpoint.

**Scrape Configuration:**
```yaml
scrape_configs:
  - job_name: 'pulse'
    scrape_interval: 15s
    static_configs:
      - targets: ['localhost:5000']
```

### Key Metrics

| Metric | Description |
|--------|-------------|
| `pulse_mt4_connection_active` | Connection status (0/1) |
| `pulse_pump_events_total` | Total pump events received |
| `pump_event_processing_duration_seconds` | Event processing duration |
| `pulse_quotes_total` | Total quotes cached |
| `pulse_trades_total` | Total trades cached |

### Logging

Structured logs are written to:
- **Console**: Standard output
- **File**: `logs/pulse-{Date}.log` (configurable)

**Log Levels:**
- `Debug` - Detailed diagnostic information
- `Information` - General informational messages
- `Warning` - Warning messages
- `Error` - Error messages
- `Fatal` - Critical errors

---

## Troubleshooting

### Common Issues

#### Service Won't Start

1. Check Windows Event Viewer for errors
2. Verify DLL is in correct location
3. Check file permissions
4. Review application logs

#### Connection Failures

1. Verify MT4 server address and port
2. Check firewall rules
3. Test network connectivity: `telnet mt4.example.com 443`
4. Verify credentials

#### High Memory Usage

1. Review connection pool size
2. Check event queue depth
3. Monitor for memory leaks
4. Adjust worker count

### Logs Location

- **Windows Service**: Check service logs or `logs/` directory
- **IIS**: Check `logs/` directory in application folder
- **Docker**: Check container logs: `docker logs <container-id>`

### Diagnostic Commands

```bash
# Check if process is running
tasklist | findstr Pulse.Api

# Check port availability
netstat -an | findstr :5000

# Test health endpoint
curl http://localhost:5000/health

# View recent logs
tail -f logs/pulse-*.log
```

For more detailed troubleshooting, see [TROUBLESHOOTING.md](TROUBLESHOOTING.md).

---

## See Also

- [API Documentation](API.md)
- [Troubleshooting Guide](TROUBLESHOOTING.md)
- [Contributing Guidelines](../CONTRIBUTING.md)
