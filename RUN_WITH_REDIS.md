# 🚀 Running Rate Limiter with Redis

Complete guide to run your distributed rate limiter with Redis backend.

---

## 📋 Quick Start

### Option 1: Using Docker Compose (Recommended for Development)

```bash
# Start Redis in Docker
docker run -d -p 6379:6379 --name redis redis:latest

# Or use Docker Compose
docker-compose up -d
```

Then enable Redis in your app:

```bash
# Run with Redis enabled
dotnet run --configuration Release
```

And update `appsettings.json`:
```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "localhost:6379"
}
```

### Option 2: Using Local Redis

#### Windows
```powershell
# Install Redis via WSL2 (recommended)
# Or use Memurai (Windows port of Redis)
choco install memurai

# Start Memurai
# Then set in appsettings.json:
"Redis": {
  "Enabled": true,
  "ConnectionString": "localhost:6379"
}
```

#### macOS
```bash
brew install redis
redis-server
```

#### Linux
```bash
sudo apt-get install redis-server
redis-server
```

---

## ⚙️ Configuration

### 1. Enable Redis in `appsettings.json`

**Before (In-Memory Only):**
```json
"Redis": {
  "Enabled": false,
  "ConnectionString": "localhost:6379",
  "Ssl": false,
  "AbortOnConnectFail": false
}
```

**After (Redis Enabled):**
```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "localhost:6379",
  "Ssl": false,
  "AbortOnConnectFail": false
}
```

### 2. Redis Connection Options

```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "localhost:6379",           // Default Redis port
  "Ssl": false,                                   // Use SSL/TLS
  "AbortOnConnectFail": false                     // Fail gracefully if Redis unavailable
}
```

#### For Remote Redis (Cloud):
```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "your-redis-host.com:6379",
  "Ssl": true,
  "AbortOnConnectFail": false
}
```

#### For Redis with Password:
```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "localhost:6379,password=your-password",
  "Ssl": false
}
```

---

## 🐳 Docker Setup

### Option A: Run Redis with Docker

```bash
# Pull Redis image
docker pull redis:latest

# Run Redis container
docker run -d \
  -p 6379:6379 \
  --name redis-container \
  redis:latest

# Verify it's running
docker ps

# Test connection
redis-cli ping
# Should return: PONG
```

### Option B: Docker Compose (Full Stack)

Create `docker-compose.yml`:

```yaml
version: '3.8'

services:
  redis:
	image: redis:latest
	ports:
	  - "6379:6379"
	volumes:
	  - redis-data:/data
	command: redis-server --appendonly yes
	healthcheck:
	  test: ["CMD", "redis-cli", "ping"]
	  interval: 5s
	  timeout: 3s
	  retries: 5

  app:
	build: .
	ports:
	  - "5271:5271"
	environment:
	  - ASPNETCORE_ENVIRONMENT=Production
	  - Redis__Enabled=true
	  - Redis__ConnectionString=redis:6379
	depends_on:
	  redis:
		condition: service_healthy

volumes:
  redis-data:
```

Run it:
```bash
docker-compose up -d
```

---

## 🔧 Modify Program.cs (If Not Already Done)

Your `Program.cs` currently uses in-memory repository. To use Redis:

### Check Current Setup:
```csharp
// Current (In-Memory):
builder.Services.AddSingleton<IRateLimitRepository, InMemoryRateLimitRepository>();
```

### To Use Redis, Update to:
```csharp
// Add Redis connection
var redisEnabled = builder.Configuration.GetValue<bool>("Redis:Enabled");
var redisConnectionString = builder.Configuration.GetValue<string>("Redis:ConnectionString");

if (redisEnabled && !string.IsNullOrEmpty(redisConnectionString))
{
	var options = ConfigurationOptions.Parse(redisConnectionString);
	options.AbortOnConnectFail = builder.Configuration.GetValue<bool>("Redis:AbortOnConnectFail");
	var redis = ConnectionMultiplexer.Connect(options);

	builder.Services.AddSingleton<IConnectionMultiplexer>(redis);
	builder.Services.AddSingleton<IRateLimitRepository, RedisRateLimitRepository>();
	builder.Services.AddSingleton<IRateLimitStrategy, DistributedTokenBucketStrategy>();

	Log.Information("Redis enabled for rate limiting");
}
else
{
	builder.Services.AddSingleton<IRateLimitRepository, InMemoryRateLimitRepository>();
	Log.Information("Using in-memory rate limiting");
}
```

---

## ▶️ Running the Application

### With In-Memory (Current):
```powershell
dotnet run
```

Output:
```
[INFO] Rate Limiter API
[INFO] Using in-memory rate limiting
[INFO] Now listening on: http://localhost:5271
```

### With Redis (After Configuration):
```powershell
# Make sure Redis is running first!
redis-cli ping  # Should return PONG

# Then run your app
dotnet run
```

Output:
```
[INFO] Redis enabled for rate limiting
[INFO] Now listening on: http://localhost:5271
```

---

## ✅ Verify Redis Connection

### Using redis-cli:

```bash
# Connect to Redis
redis-cli

# Check connection
127.0.0.1:6379> ping
PONG

# Monitor keys being created
127.0.0.1:6379> monitor

# In another terminal, make a request:
curl http://localhost:5271/api/test

# You should see Redis commands in monitor output:
# GET "ratelimit:user:john"
# SET "ratelimit:user:john" ...
```

### Using Application Logs:

Your app logs will show:
```
[INFO] RateLimitingMiddleware: Rate limit check for user=john
[INFO] DistributedTokenBucketStrategy: Token allocation successful
[DEBUG] RedisRateLimitRepository: Executing Redis operation
```

---

## 🧪 Test the Setup

### 1. Single Request (Should Pass)
```powershell
curl -H "X-Client-ID: test-client" http://localhost:5271/api/test
```

Response:
```json
{
  "message": "Request allowed",
  "allowed": true,
  "remainingRequests": 9
}
```

### 2. Rapid Requests (Will Hit Limit)
```powershell
for ($i = 1; $i -le 15; $i++) {
  Write-Host "Request $i"
  curl -H "X-Client-ID: test-client" http://localhost:5271/api/test
  Start-Sleep -Milliseconds 100
}
```

You'll see:
- First 10 requests: `"allowed": true`
- Remaining requests: `"allowed": false`, `"statusCode": 429`

### 3. Check Rate Limit Headers
```powershell
curl -v -H "X-Client-ID: test-client" http://localhost:5271/api/test 2>&1 | Select-String "X-RateLimit"
```

Response headers:
```
X-RateLimit-Limit: 10
X-RateLimit-Remaining: 9
X-RateLimit-Retry-After: 600
```

---

## 🔍 Monitor Redis

### Real-time Monitoring:
```bash
# Terminal 1: Start monitor
redis-cli monitor

# Terminal 2: Run your app and make requests
dotnet run

# Terminal 1 will show live Redis commands
COMMAND GET "ratelimit:user:john"
COMMAND SET "ratelimit:user:john" {"tokens":10,...}
```

### Check Stored Keys:
```bash
redis-cli

# View all keys
> KEYS "ratelimit:*"
1) "ratelimit:user:john"
2) "ratelimit:ip:192.168.1.100"

# View specific key
> GET "ratelimit:user:john"
"{\"tokens\":8,\"lastRefillTime\":1704067200000}"

# Check expiration (TTL in seconds)
> TTL "ratelimit:user:john"
(integer) 599

# View Redis stats
> INFO
```

---

## 🐛 Troubleshooting

### Redis Connection Failed

**Error:**
```
ERROR: Could not connect to Redis at localhost:6379
```

**Fix:**
```powershell
# Check if Redis is running
redis-cli ping

# If not running, start it:
docker run -d -p 6379:6379 redis:latest

# Or on Windows with Memurai:
net start Memurai
```

### Too Many Requests (429)

**Error:** All requests getting rate-limited even with low traffic

**Causes:**
1. **Redis keys not expiring** - Check TTL
2. **Wrong configuration** - Verify limits in `appsettings.json`
3. **Multiple app instances** - Keys shared across instances (as expected)

**Fix:**
```powershell
# Clear Redis keys
redis-cli FLUSHDB

# Verify
redis-cli KEYS "ratelimit:*"  # Should be empty
```

### SSL Connection Issues

**Error:**
```
SSL negotiation failed
```

**Fix:**
```json
"Redis": {
  "Enabled": true,
  "Ssl": false,  // Set to false for local Redis
  "ConnectionString": "localhost:6379"
}
```

For remote Redis with SSL:
```json
"Redis": {
  "Enabled": true,
  "Ssl": true,
  "ConnectionString": "redis-host.com:6380"  // Usually port 6380 for SSL
}
```

---

## 📊 Performance Comparison

### In-Memory vs Redis

| Metric | In-Memory | Redis |
|--------|-----------|-------|
| Latency | < 1ms | 1-5ms (network) |
| Scalability | Single instance | Multiple instances |
| Persistence | No | Yes (optional) |
| Memory Usage | High (in process) | Lower per instance |
| Multi-instance | ❌ No | ✅ Yes |
| Failover | ❌ No | ✅ Yes (Sentinel) |

### When to Use Redis:
- ✅ Multi-instance deployments
- ✅ Distributed systems
- ✅ Kubernetes clusters
- ✅ High availability required
- ✅ Cross-service rate limiting

### When to Use In-Memory:
- ✅ Single instance
- ✅ Development/testing
- ✅ Lowest latency critical
- ✅ Minimal dependencies

---

## 🚢 Production Deployment

### Kubernetes Example

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: rate-limiter
spec:
  replicas: 3
  selector:
	matchLabels:
	  app: rate-limiter
  template:
	metadata:
	  labels:
		app: rate-limiter
	spec:
	  containers:
	  - name: rate-limiter
		image: your-registry/rate-limiter:latest
		env:
		- name: ASPNETCORE_ENVIRONMENT
		  value: Production
		- name: Redis__Enabled
		  value: "true"
		- name: Redis__ConnectionString
		  valueFrom:
			configMapKeyRef:
			  name: redis-config
			  key: connection-string
		ports:
		- containerPort: 5271
---
apiVersion: v1
kind: ConfigMap
metadata:
  name: redis-config
data:
  connection-string: "redis-service:6379"
```

### Docker Production Build

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["RateLimiter.csproj", "."]
RUN dotnet restore

COPY . .
RUN dotnet build -c Release -o /app/build

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/build .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV Redis__Enabled=true

EXPOSE 5271
ENTRYPOINT ["dotnet", "RateLimiter.dll"]
```

---

## ✨ Advanced Configuration

### Sentinel (High Availability)

```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "sentinel-1:26379,sentinel-2:26379,sentinel-3:26379",
  "ServiceName": "mymaster",
  "Ssl": false
}
```

### Redis Cluster

```json
"Redis": {
  "Enabled": true,
  "ConnectionString": "cluster-node-1:6379,cluster-node-2:6379,cluster-node-3:6379",
  "Ssl": false
}
```

---

## 📚 Reference

### Rate Limit Configuration Examples

```json
"RateLimiter": {
  "DefaultAlgorithm": "TokenBucket",
  "Rules": [
	{
	  "RuleId": "user_default",
	  "Property": "User",
	  "Limit": 10,
	  "Window": "00:10:00",
	  "Algorithm": "TokenBucket",  // Now backed by Redis!
	  "Priority": 1,
	  "Enabled": true
	}
  ]
}
```

---

## 🎯 Summary

### To Run with Redis:

1. **Start Redis**
   ```bash
   docker run -d -p 6379:6379 redis:latest
   ```

2. **Enable in config**
   ```json
   "Redis": { "Enabled": true }
   ```

3. **Run app**
   ```bash
   dotnet run
   ```

4. **Verify**
   ```bash
   redis-cli ping  # Should return PONG
   curl http://localhost:5271/api/test
   ```

### Benefits:
- ✅ Distributed rate limiting
- ✅ Multi-instance consistency
- ✅ Persistence
- ✅ High availability
- ✅ Horizontal scaling

---

**Status:** ✅ Ready to Run with Redis
