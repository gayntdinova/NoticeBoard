using Microsoft.Extensions.DependencyInjection;
using NoticeBoard.Application.Services;

namespace NoticeBoard.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAdvertisementService, AdvertisementService>();
        return services;
    }
}
