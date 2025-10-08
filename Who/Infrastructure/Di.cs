using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Who.Application.Repos;
using Who.Application.Services;

namespace Who.Infrastructure;

public static class Di
{
    public static void AddSqlDbServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SQLConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'SQLConnection' is not configured. " +
                "Please add it to your appsettings.json or environment variables.");
        }

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlServer(connectionString,
                sqlOptions => sqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        });
    }
    public static void AddMediatRConfigurations(this IServiceCollection services, Assembly assembly)
    {
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(assembly);
        });
    }
    public static void AddWhoFoundationServices(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddScoped<IWhoClient, WhoClient>();
        services.AddScoped<IWhoService, WhoService>();
        services.AddScoped<IFoundationEntityRepo, FoundationEntityRepo>();
    }
}