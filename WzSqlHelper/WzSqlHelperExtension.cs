using Microsoft.Extensions.DependencyInjection;
using System;

namespace WzSqlHelper
{
    public static class WzSqlHelperExtension
    {
        public static IServiceCollection AddWzSqlHelper(this IServiceCollection services, string connectionString)
        {
            services.AddScoped<IWzSqlHelper>(provider => new WzSqlHelper(connectionString));
            return services;
        }

        public static IServiceCollection AddWzSqlHelper(this IServiceCollection services, DatabaseConfig config)
        {
            services.AddScoped<IWzSqlHelper>(provider => new WzSqlHelper(config));
            return services;
        }

        public static IServiceCollection AddWzSqlHelper(this IServiceCollection services, Action<DatabaseConfig> configure)
        {
            var config = new DatabaseConfig();
            configure(config);
            return services.AddWzSqlHelper(config);
        }
    }
}
