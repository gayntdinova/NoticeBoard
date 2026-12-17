using Microsoft.Extensions.DependencyInjection;
using NoticeBoard.Application.Repositories;
using NoticeBoard.Infrastructure.Persistence;
using NoticeBoard.Infrastructure.Repositories;

namespace NoticeBoard.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<NoticeBoardDbContext>(options => YdbOptionsConfiguration.Configure(options, connectionString));
        services.AddScoped<IAdvertisementRepository, AdvertisementRepository>();
        return services;
    }
}
