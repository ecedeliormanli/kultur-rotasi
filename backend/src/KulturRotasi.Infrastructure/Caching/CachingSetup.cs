using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace KulturRotasi.Infrastructure.Caching;

public static class CachingSetup
{
    /// <summary>
    /// HybridCache: a fast in-process cache (L1) in front of Redis (L2), shared by every API instance.
    /// Without <c>ConnectionStrings:Redis</c> only the in-process cache is used, so Redis is optional locally.
    /// </summary>
    public static IServiceCollection AddAppCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            // One multiplexer for the whole app (thread-safe and expensive to create), shared by the cache and the health check.
            // AbortOnConnectFail=false: the API still starts when Redis is down and reconnects later.
            var redisOptions = ConfigurationOptions.Parse(redisConnection);
            redisOptions.AbortOnConnectFail = false;
            var multiplexer = new Lazy<IConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(redisOptions));

            services.AddSingleton(_ => multiplexer.Value);
            services.AddStackExchangeRedisCache(options =>
            {
                options.InstanceName = "kultur-rotasi:";
                options.ConnectionMultiplexerFactory = () => Task.FromResult(multiplexer.Value);
            });
            services.AddHealthChecks().AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);
        }

        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(30),
                LocalCacheExpiration = TimeSpan.FromMinutes(5),
            };
        }).AddSerializerFactory<GeoJsonCacheSerializerFactory>();

        return services;
    }
}
