# Distributed Rate Limiter

## Overview

This project implements a highly scalable, configurable and distributed Rate Limiter capable of limiting HTTP requests based on configurable rules.

The system is designed using SOLID principles and common design patterns so that different rate limiting algorithms can be swapped without changing business logic.

The solution supports:

- IP based rate limiting
- User based rate limiting
- Client ID based rate limiting
- Custom property based rate limiting
- Distributed execution
- Redis storage
- Pluggable algorithms
- Dynamic rule loading
- HTTP response headers
- Proper exception handling
- Unit Testing

---

# Goals

The system must

- Accurately limit requests
- Have low latency
- Use minimum memory
- Work across multiple servers
- Support Redis
- Allow multiple algorithms
- Be fault tolerant
- Return proper HTTP headers
- Be easy to extend

---

# Functional Requirements

The system shall support

- Limit by UserId
- Limit by IP Address
- Limit by ClientId
- Limit by any custom property

Example Rules

| Rule | Limit |
|-------|------|
| User | 2 requests / second |
| IP | 10 accounts / day |
| Device | 5 reward claims / week |

---

# Non Functional Requirements

- High Performance
- Thread Safe
- Distributed
- Low Memory
- Configurable
- Testable
- Maintainable
- Extensible

---

# High Level Architecture

```
                Client
                   │
                   ▼
           ASP.NET Middleware
                   │
                   ▼
          Rate Limiter Service
                   │
       ┌───────────┼───────────┐
       ▼           ▼           ▼
 Token Bucket  Sliding Window Fixed Window
       │           │           │
       └───────────┼───────────┘
                   ▼
           Redis Storage Layer
                   │
                   ▼
             HTTP Response
```

---

# Project Structure

```
RateLimiter
│
├── API
│      Middleware
│      Controllers
│
├── Core
│      Interfaces
│      Models
│      Exceptions
│      Constants
│
├── Algorithms
│      TokenBucket
│      SlidingWindow
│      FixedWindow
│      LeakyBucket
│
├── Infrastructure
│      Redis
│      Configuration
│      Logging
│
├── RuleEngine
│      RuleLoader
│      RuleProvider
│
├── Tests
│      UnitTests
│      IntegrationTests
│
└── README.md
```

---

# Design Principles

The solution follows

- SOLID
- Dependency Injection
- Open Closed Principle
- Single Responsibility
- Interface Segregation

---

# Design Patterns Used

## Strategy Pattern

Purpose

Allows changing algorithms without changing application code.

```
IRateLimitingStrategy

       ▲
       │

TokenBucketStrategy

SlidingWindowStrategy

FixedWindowStrategy

LeakyBucketStrategy
```

---

## Factory Pattern

Creates algorithm instances.

```
RateLimiterFactory

↓

Returns

TokenBucket

or

SlidingWindow

or

FixedWindow
```

---

## Repository Pattern

Abstracts Redis implementation.

```
IRateLimitRepository

↓

RedisRepository
```

---

## Decorator Pattern

Can be used later for

- Logging
- Metrics
- Monitoring

without changing existing code.

---

# Why Strategy Pattern?

Future requirements say

- compare algorithms
- swap algorithms

Therefore Strategy Pattern is mandatory.

---

# Interfaces

## IRateLimiter

```csharp
public interface IRateLimiter
{
    Task<RateLimitResult> IsAllowedAsync(RateLimitRequest request);
}
```

---

## IRateLimitStrategy

```csharp
public interface IRateLimitStrategy
{
    Task<RateLimitResult> ExecuteAsync(
        RateLimitRule rule,
        RateLimitRequest request);
}
```

---

## IRuleProvider

```csharp
public interface IRuleProvider
{
    Task<IEnumerable<RateLimitRule>> GetRulesAsync();
}
```

---

## IRateLimitRepository

```csharp
public interface IRateLimitRepository
{
    Task<long> IncrementAsync(string key);

    Task SetExpiryAsync(string key, TimeSpan expiry);

    Task<long> GetAsync(string key);
}
```

---

# Models

## RateLimitRequest

```text
UserId

IPAddress

ClientId

Endpoint

Timestamp
```

---

## RateLimitRule

```text
RuleId

Property

Limit

Window

Algorithm

Priority

Enabled
```

---

## RateLimitResult

```text
Allowed

RemainingRequests

RetryAfter

Limit

Headers
```

---

# Redis Key Design

```
rate_limit:user:123

rate_limit:ip:192.168.1.2

rate_limit:client:ABC

rate_limit:reward:device123
```

---

# Why Redis?

Redis provides

- INCR
- EXPIRE
- Atomic operations
- High performance
- Distributed support

Perfect for counters.

---

# Rule Loading

Rules should not be hardcoded.

Possible sources

- JSON
- SQL Server
- Redis
- Azure App Configuration

Current implementation

```
appsettings.json
```

Future

```
Database
```

No code changes required.

---

# Middleware Flow

```
HTTP Request

↓

Load Matching Rule

↓

Create Request Object

↓

Factory selects Algorithm

↓

Algorithm checks Redis

↓

Allowed ?

YES

↓

Call Controller

NO

↓

Return 429
```

---

# HTTP Headers

Success

```
X-RateLimit-Limit

X-RateLimit-Remaining

X-RateLimit-Retry-After
```

Failure

```
HTTP 429

Too Many Requests
```

---

# Supported Algorithms

---

## 1 Token Bucket

Advantages

- Supports bursts
- High performance
- Recommended

Disadvantages

- Slightly more complex

---

## 2 Fixed Window

Advantages

Very simple

Disadvantages

Boundary problem

---

## 3 Sliding Window Log

Advantages

Very accurate

Disadvantages

Uses more memory

---

## 4 Sliding Window Counter

Advantages

Balanced

Disadvantages

Approximation

---

## 5 Leaky Bucket

Advantages

Smooth traffic

Disadvantages

Does not allow bursts

---

# Recommended Default

Use

✅ Token Bucket

Reason

- Supports burst traffic
- Used by AWS
- Used by Stripe
- Low memory
- High throughput

---

# Exception Handling

Return

```
429 Too Many Requests
```

Body

```json
{
    "message":"Rate limit exceeded",
    "retryAfter":30
}
```

---

# Fault Tolerance

If Redis fails

Fallback options

- Allow request
- Log error
- Raise Alert

Application should continue working.

---

# Thread Safety

Redis atomic operations guarantee

- No race conditions
- Safe under concurrent requests

---

# Configuration Example

```json
{
  "RateLimiter": {

    "DefaultAlgorithm":"TokenBucket",

    "Rules":[

      {

        "Property":"User",

        "Limit":2,

        "Window":"00:00:01"

      },

      {

        "Property":"IP",

        "Limit":100,

        "Window":"00:01:00"

      }

    ]
  }
}
```

---

# Monitoring (Bonus)

Track

- Allowed Requests
- Blocked Requests
- Top Blocked IPs
- Top Users
- Average Latency
- Redis Errors
- Requests per Algorithm

Future

Prometheus

Grafana

Azure Monitor

Application Insights

---

# Logging

Log

```
Request Started

Rule Matched

Redis Access

Decision

Allowed

Blocked

Execution Time
```

---

# Unit Testing

Test

✅ Token Bucket

✅ Fixed Window

✅ Sliding Window

✅ Redis Repository

✅ Middleware

✅ Rule Loader

✅ Factory

✅ Exception Handling

---

# Integration Tests

Verify

- Redis connection
- Middleware
- Multiple requests
- Multiple servers

---

# Future Improvements

- Distributed Cache
- Consistent Hashing
- Rule Priority
- Dynamic Rule Reloading
- Admin Dashboard
- Prometheus Metrics
- Grafana Dashboard
- Kafka Event Publishing
- Circuit Breaker
- Retry Policies

---

# Build vs Buy Decision

## Build

Advantages

- Fully customizable
- Educational
- Easier experimentation
- Supports assignment requirements

Disadvantages

- Maintenance cost

---

## Buy

Examples

- Envoy
- Kong
- NGINX
- Azure API Management

Advantages

- Mature
- Production ready

Disadvantages

- Less customizable
- Vendor lock-in
- Harder to experiment with algorithms

For this assignment,

✅ Build is the correct choice.

---

# Technology Stack

- .NET 8
- ASP.NET Core Web API
- Redis
- StackExchange.Redis
- xUnit
- FluentAssertions
- Moq
- Serilog

---

# Estimated Request Flow

```
Client

↓

Middleware

↓

Rule Loader

↓

Factory

↓

Selected Strategy

↓

Redis

↓

Decision

↓

Controller

↓

Response
```

---

# Deliverables

- Source Code
- README
- Unit Tests
- Integration Tests
- Architecture Diagram
- Sequence Diagram
- Class Diagram
- API Documentation

---

# Success Criteria

✔ Configurable rules

✔ Redis based

✔ Multiple algorithms

✔ Strategy Pattern

✔ Factory Pattern

✔ SOLID

✔ Distributed ready

✔ HTTP Headers

✔ Proper Exceptions

✔ Unit Tests

✔ Easy to extend

✔ Production quality architecture