using System.Text.Json.Serialization;
using KulturRotasi.Application.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace KulturRotasi.Api.Notifications;

public static class NotificationsSetup
{
    public static IServiceCollection AddNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        // Same JSON shape as the REST API: enums as names ("Approved"), not numbers
        var signalR = services.AddSignalR()
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        // With several API instances, Redis passes messages between them (backplane), so a user
        // connected to instance A still gets an event raised on instance B
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            signalR.AddStackExchangeRedis(redis, options => options.Configuration.ChannelPrefix =
                StackExchange.Redis.RedisChannel.Literal("kultur-rotasi"));
        }

        services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
        services.AddScoped<INotificationService, SignalRNotificationService>();
        return services;
    }
}
