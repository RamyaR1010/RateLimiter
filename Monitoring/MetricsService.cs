using Prometheus;

namespace RateLimiter.Monitoring;

public class MetricsService
{
    private static readonly Counter AllowedRequestsCounter = Metrics
        .CreateCounter("ratelimit_allowed_requests_total", "Total number of allowed requests");

    private static readonly Counter BlockedRequestsCounter = Metrics
        .CreateCounter("ratelimit_blocked_requests_total", "Total number of blocked requests");

    private static readonly Gauge ActiveKeysGauge = Metrics
        .CreateGauge("ratelimit_active_keys", "Current number of active rate limit keys");

    private static readonly Histogram RequestDurationHistogram = Metrics
        .CreateHistogram("ratelimit_request_duration_seconds", "Rate limiter request duration");

    private static readonly Counter ErrorsCounter = Metrics
        .CreateCounter("ratelimit_errors_total", "Total number of rate limiter errors");

    public void RecordAllowedRequest()
    {
        AllowedRequestsCounter.Inc();
    }

    public void RecordBlockedRequest()
    {
        BlockedRequestsCounter.Inc();
    }

    public void RecordActiveKeys(int count)
    {
        ActiveKeysGauge.Set(count);
    }

    public void RecordRequestDuration(double duration)
    {
        RequestDurationHistogram.Observe(duration);
    }

    public void RecordError()
    {
        ErrorsCounter.Inc();
    }

    public IDisposable MeasureRequestDuration()
    {
        var start = DateTime.UtcNow;
        return new RequestDurationMeasurement(this, start);
    }

    private class RequestDurationMeasurement : IDisposable
    {
        private readonly MetricsService _service;
        private readonly DateTime _start;

        public RequestDurationMeasurement(MetricsService service, DateTime start)
        {
            _service = service;
            _start = start;
        }

        public void Dispose()
        {
            var duration = (DateTime.UtcNow - _start).TotalSeconds;
            _service.RecordRequestDuration(duration);
        }
    }
}
