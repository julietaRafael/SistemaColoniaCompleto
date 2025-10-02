using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace Colonia.LoginApi.Data
{
    public static class Database
    {
        public static IServiceCollection AddMySql(this IServiceCollection services, IConfiguration cfg)
        {
            services.AddScoped<MySqlConnection>(_ =>
                new MySqlConnection(cfg.GetConnectionString("DefaultConnection")));
            return services;
        }
    }
}
