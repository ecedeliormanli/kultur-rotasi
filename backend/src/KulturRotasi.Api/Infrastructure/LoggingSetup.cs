using System.Diagnostics;
using KulturRotasi.Api.Auth;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace KulturRotasi.Api.Infrastructure;

/// <summary>
/// Structured logging with Serilog (similar to Logback + logstash-encoder in Spring, or pino in Fastify).
/// Levels come from the <c>Serilog</c> configuration section. Development writes readable lines;
/// other environments write one JSON object per event, ready for a log store such as Seq, Elasticsearch or Azure Monitor.
/// </summary>
public static class LoggingSetup
{
    public const string CorrelationHeader = "X-Correlation-Id";

    public static WebApplicationBuilder AddSerilogLogging(this WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, logger) =>
        {
            logger
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName);

            if (builder.Environment.IsDevelopment())
            {
                logger.WriteTo.Console(outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}",
                    formatProvider: System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                logger.WriteTo.Console(new RenderedCompactJsonFormatter());
            }
        });

        return builder;
    }

    /// <summary>
    /// One log line per request (method, path, status, duration) instead of several framework lines.
    /// The trace id is returned as <c>X-Correlation-Id</c>, so a user's error report can be matched to the log.
    /// </summary>
    public static WebApplication UseRequestLogging(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
            context.Response.Headers[CorrelationHeader] = traceId;
            return next(context);
        });

        app.UseSerilogRequestLogging(options =>
        {
            options.EnrichDiagnosticContext = (diagnostics, context) =>
            {
                if (context.User.Identity?.IsAuthenticated == true)
                {
                    diagnostics.Set("UserId", context.User.GetUserId());
                }
            };

            // Health probes run every few seconds; keep them out of the normal log
            options.GetLevel = (context, _, exception) =>
                exception is not null || context.Response.StatusCode >= 500 ? LogEventLevel.Error
                : context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
                : LogEventLevel.Information;
        });

        return app;
    }
}
