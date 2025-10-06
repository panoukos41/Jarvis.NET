using Jarvis.NET.Functions;
using Jarvis.NET.Models;
using Jarvis.NET.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Jarvis.NET;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJarvis(this IServiceCollection services, Action<OpenAIOptions> configureOptions)
    {
        services.Configure(configureOptions);
        services.AddScoped<FunctionBase, HackerNewsTopStoriesFunction>();
        services.AddScoped<FunctionBase, BinancePriceFunction>();
        services.AddScoped<FunctionBase, BinanceLeadingCoinsFunction>();
        services.AddScoped<FunctionBase, WeatherFunction>();

        services.AddScoped<AssistantService>();
        services.AddHttpClient<AssistantService>();

        return services;
    }
}
