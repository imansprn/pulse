# Troubleshooting Guide

## Table of Contents

1. [Quick Diagnostics](#quick-diagnostics)
2. [Connection Issues](#connection-issues)
3. [Pump Event Issues](#pump-event-issues)
4. [Performance Issues](#performance-issues)
5. [Memory Issues](#memory-issues)
6. [Configuration Issues](#configuration-issues)
7. [Log Analysis](#log-analysis)

---

## Quick Diagnostics

### Health Check

First, check the system health:

```bash
curl http://localhost:5000/health
```

**Expected Response:**
```json
{
  "status": "Healthy",
  "data": {
    "IsActive": true,
    "LastUpdate": "2024-01-01T00:00:00Z",
    "UpdateCount": 1000,
    "ErrorCount": 0
  }
}
```

### Common Checks

| Check | Command | Expected Result |
|-------|---------|-----------------|
| Process Running | `tasklist \| findstr Pulse.Api` | Process listed |
| Port Listening | `netstat -an \| findstr :5000` | Port in LISTENING state |
| DLL Present | `dir mtmanapi64.dll` | File exists |
| Logs Directory | `dir logs\` | Log files present |

---

## Connection Issues

### Problem: Cannot Connect to MT4 Server

**Symptoms:**
- Health check returns `Unhealthy`
- Logs show connection errors
- No pump events received

**Diagnostic Steps:**

1. **Verify MT4 Server Address**
   ```bash
   # Test DNS resolution
   nslookup mt4.example.com
   
   # Test connectivity
   telnet mt4.example.com 443
   ```

2. **Check Firewall Rules**
   - Ensure outbound connections are allowed
   - Verify port is not blocked
   - Check Windows Firewall rules

3. **Verify Credentials**
   - Confirm account number is correct
   - Verify password is correct
   - Check account has Manager API access

4. **Check Network Connectivity**
   ```powershell
   # Test connection
   Test-NetConnection -ComputerName mt4.example.com -Port 443
   ```

**Solutions:**

| Issue | Solution |
|-------|----------|
| DNS resolution fails | Check DNS settings or use IP address |
| Port blocked | Configure firewall to allow outbound connections |
| Invalid credentials | Verify account and password in configuration |
| Connection timeout | Increase `ConnectionTimeout` in configuration |
| SSL/TLS errors | Verify MT4 server certificate |

### Problem: Intermittent Connection Drops

**Symptoms:**
- Connection works initially but drops periodically
- Circuit breaker trips frequently
- Reconnection attempts fail

**Solutions:**

1. **Increase Reconnect Attempts**
   ```json
   {
     "Metatrader": {
       "Connection": {
         "MaxReconnectAttempts": 10,
         "ReconnectDelay": "00:00:10"
       }
     }
   }
   ```

2. **Adjust Circuit Breaker Settings**
   ```json
   {
     "CircuitBreakerThreshold": 10,
     "CircuitBreakerTimeout": "00:02:00"
   }
   ```

3. **Check Network Stability**
   - Monitor network latency
   - Check for packet loss
   - Verify MT4 server stability

---

## Pump Event Issues

### Problem: Pump Events Not Being Received

**Symptoms:**
- No events in logs
- `UpdateCount` remains at 0
- Health check shows `IsActive: false`

**Diagnostic Steps:**

1. **Verify Connection is Active**
   ```bash
   curl http://localhost:5000/health
   # Check IsActive: true
   ```

2. **Check DLL Location**
   ```bash
   # Verify DLL is in application directory
   dir mtmanapi64.dll
   ```

3. **Review Logs for Errors**
   ```bash
   # Check for callback registration errors
   findstr /i "callback\|pump\|register" logs\pulse-*.log
   ```

**Solutions:**

| Issue | Solution |
|-------|----------|
| DLL not found | Copy `mtmanapi64.dll` to application directory |
| Callback not registered | Check logs for registration errors |
| Connection not established | Verify connection configuration |
| Garbage collection | Ensure callback delegate is kept alive |

### Problem: Events Received But Not Processed

**Symptoms:**
- Events appear in logs but services don't receive them
- Queue depth increases
- Processing delays

**Solutions:**

1. **Increase Worker Count**
   ```json
   {
     "Pumping": {
       "WorkerCount": 8
     }
   }
   ```

2. **Check Service Registration**
   - Verify services are registered in DI container
   - Check for service resolution errors in logs

3. **Monitor Queue Depth**
   - Check metrics for queue depth
   - Adjust worker count based on load

---

## Performance Issues

### Problem: Slow Event Processing

**Symptoms:**
- High latency in event processing
- Queue depth increasing
- High CPU usage

**Diagnostic Steps:**

1. **Check Metrics**
   ```bash
   curl http://localhost:5000/metrics | findstr processing_duration
   ```

2. **Review Worker Configuration**
   - Current worker count
   - Event processing rate
   - Queue depth

**Solutions:**

| Issue | Solution |
|-------|----------|
| Insufficient workers | Increase `WorkerCount` in configuration |
| Rate limiting too strict | Adjust `MaxRequestsPerMinute` |
| Circuit breaker tripped | Check circuit breaker state and adjust threshold |
| High queue depth | Increase worker count or optimize processing |

### Problem: High CPU Usage

**Symptoms:**
- CPU usage consistently above 80%
- System becomes unresponsive
- Event processing slows down

**Solutions:**

1. **Reduce Worker Count**
   ```json
   {
     "Pumping": {
       "WorkerCount": 2
     }
   }
   ```

2. **Optimize Event Processing**
   - Review service implementations
   - Remove unnecessary processing
   - Use async/await properly

3. **Check for Infinite Loops**
   - Review logs for repeated operations
   - Monitor for recursive calls

---

## Memory Issues

### Problem: High Memory Usage

**Symptoms:**
- Memory usage continuously increases
- System becomes slow
- Out of memory errors

**Diagnostic Steps:**

1. **Check Memory Metrics**
   ```bash
   # Windows
   tasklist /FI "IMAGENAME eq Pulse.Api.exe" /FO CSV
   
   # Check for memory leaks
   # Monitor memory over time
   ```

2. **Review Cache Sizes**
   - Quote cache size
   - Trade cache size
   - Connection pool size

**Solutions:**

| Issue | Solution |
|-------|----------|
| Memory leak in callbacks | Ensure callbacks are properly disposed |
| Large cache sizes | Implement cache eviction policies |
| Connection pool too large | Reduce `MaxConnections` |
| Event queue too deep | Increase worker count or reduce event rate |

### Problem: Memory Leaks

**Symptoms:**
- Memory usage grows over time
- System requires periodic restarts
- Out of memory exceptions

**Solutions:**

1. **Review Event Handler Subscriptions**
   - Ensure handlers are unsubscribed
   - Check for proper disposal

2. **Monitor Object Lifecycle**
   - Use memory profiler
   - Check for objects not being garbage collected

3. **Review P/Invoke Calls**
   - Ensure handles are properly released
   - Check for unmanaged memory leaks

---

## Configuration Issues

### Problem: Configuration Validation Fails

**Symptoms:**
- Application fails to start
- Configuration errors in logs
- Services not registered

**Solutions:**

1. **Verify Configuration Format**
   ```bash
   # Validate JSON
   # Use JSON validator tool
   ```

2. **Check Required Fields**
   - `Metatrader:Host`
   - `Metatrader:Account`
   - `Metatrader:Password`
   - Connection settings

3. **Review Configuration Schema**
   - Check `appsettings.json` structure
   - Verify all required sections are present

### Problem: Environment Variables Not Loaded

**Symptoms:**
- Configuration uses default values
- Sensitive data not set
- Connection fails

**Solutions:**

1. **Verify Environment Variables**
   ```bash
   # Windows
   echo %MT4_HOST%
   
   # Linux/Mac
   echo $MT4_HOST
   ```

2. **Check Variable Names**
   - Use correct prefix (if using `:` separator, escape as `__`)
   - Verify case sensitivity

3. **Restart Application**
   - Environment variables are loaded at startup
   - Restart required after changes

---

## Log Analysis

### Log Locations

| Deployment Method | Log Location |
|-------------------|--------------|
| Windows Service | `logs/pulse-{Date}.log` |
| IIS | `logs/pulse-{Date}.log` |
| Docker | Container logs or mounted volume |
| Standalone | `logs/pulse-{Date}.log` |

### Common Log Patterns

#### Connection Errors
```
[ERROR] Failed to connect to MT4 server: {Error}
```
**Action**: Check network connectivity and credentials

#### Pump Registration Errors
```
[ERROR] Failed to register pump callback: {Error}
```
**Action**: Verify DLL is present and connection is established

#### Service Resolution Errors
```
[ERROR] Failed to resolve service: {ServiceName}
```
**Action**: Check DI container configuration

#### Memory Warnings
```
[WARN] High memory usage detected: {Usage}MB
```
**Action**: Review memory usage and optimize

### Log Analysis Commands

```bash
# Find errors
findstr /i "error\|exception\|fatal" logs\pulse-*.log

# Find connection issues
findstr /i "connection\|connect\|disconnect" logs\pulse-*.log

# Find pump events
findstr /i "pump\|event\|callback" logs\pulse-*.log

# Count errors by type
findstr /i "error" logs\pulse-*.log | findstr /c:"Connection" /c:"Pump" /c:"Service"
```

---

## Getting Help

If you're unable to resolve an issue:

1. **Collect Diagnostic Information**
   - Application logs
   - Health check response
   - Configuration (sanitized)
   - System information

2. **Check Documentation**
   - [API Documentation](API.md)
   - [Deployment Guide](DEPLOYMENT.md)

3. **Report Issue**
   - Create GitHub issue with diagnostic information
   - Include relevant log excerpts
   - Describe steps to reproduce

---

## See Also

- [API Documentation](API.md)
- [Deployment Guide](DEPLOYMENT.md)
- [Contributing Guidelines](../CONTRIBUTING.md)
