using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace shopMVC.Middleware
{
    public class RequestTimingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestTimingMiddleware> _logger;
        private readonly TimeProvider _timeProvider;

        public static readonly TimeSpan SlowRequestThreshold =
            TimeSpan.FromMilliseconds(500);

        public RequestTimingMiddleware(
            RequestDelegate next,
            ILogger<RequestTimingMiddleware> logger,
            TimeProvider timeProvider)
        {
            _next = next;
            _logger = logger;
            _timeProvider = timeProvider;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var start = _timeProvider.GetTimestamp();

            await _next(context);

            var elapsed = _timeProvider.GetElapsedTime(start);

            var level = elapsed > SlowRequestThreshold
                ? LogLevel.Warning
                : LogLevel.Information;

            _logger.Log(
                level,
                "{Method} {Path} responded {StatusCode} in {ElapsedMs:0} ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                elapsed.TotalMilliseconds);
        }
    }
}