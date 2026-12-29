using System.Text.Json;
using KulturRotasi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KulturRotasi.Api.Infrastructure;

/// <summary>
/// Health endpoints in the Kubernetes / Azure style (like Spring Boot Actuator's liveness and readiness groups):
/// <list type="bullet">
/// <item><c>/health/live</c>: the process is running. No dependencies are checked, so a slow database does not restart the app.</item>
/// <item><c>/health/ready</c>: dependencies (database, cache) answer; a JSON report per check.</item>
/// <item><c>/health</c>: every check, plain "Healthy"/"Unhealthy" text.</item>
/// </list>
/// </summary>
public static class HealthSetup
{
    public const string ReadyTag = "ready";

    public static IHealthChecksBuilder AddAppHealthChecks(this IServiceCollection services) =>
        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database", tags: [ReadyTag]);

    public static WebApplication MapAppHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks("/health");
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(ReadyTag),
            ResponseWriter = WriteJsonAsync,
        });
        return app;
    }

    private static Task WriteJsonAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        return JsonSerializer.SerializeAsync(context.Response.Body, new
        {
            status = report.Status.ToString(),
            durationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 1),
                // Only the exception type, never connection strings or stack traces (OWASP: information exposure)
                error = entry.Value.Exception?.GetType().Name,
            }),
        });
    }
}
