using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace shopMVC.Filters
{
    public class LogInvalidModelStateFilter : IActionFilter
    {
        private readonly ILogger<LogInvalidModelStateFilter> _logger;

        public LogInvalidModelStateFilter(
            ILogger<LogInvalidModelStateFilter> logger)
        {
            _logger = logger;
        }

        public void OnActionExecuting(
            ActionExecutingContext context)
        {
            if (context.ModelState.IsValid)
            {
                return;
            }

            var fields = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => entry.Key)
                .ToList();

            _logger.LogInformation(
                "Invalid input for {Action}: {Fields}",
                context.ActionDescriptor.DisplayName,
                string.Join(", ", fields));
        }

        public void OnActionExecuted(
            ActionExecutedContext context)
        {
        }
    }
}