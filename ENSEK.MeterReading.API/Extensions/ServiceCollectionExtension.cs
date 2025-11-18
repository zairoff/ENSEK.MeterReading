using ENSEK.MeterReading.Abstraction.Infrastructure.Repository;
using ENSEK.MeterReading.Abstraction.Service;
using ENSEK.MeterReading.Application.Services;
using ENSEK.MeterReading.Infrastructure.Data;
using ENSEK.MeterReading.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

namespace ENSEK.MeterReading.API.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

            // Repositories
            services.AddScoped<IAccountRepository, AccountRepository>();
            services.AddScoped<IMeterReadingRepository, MeterReadingRepository>();

            // Services
            services.AddScoped<DbInitializer>();

            services.AddScoped<IMeterReadingService, MeterReadingService>();
            services.AddScoped<ICsvParserService, CsvParserService>();

            return services;
        }

        public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "ENSEK Meter Reading API",
                    Version = "v1",
                    Description = "API for uploading and processing meter readings",
                    Contact = new OpenApiContact
                    {
                        Name = "ENSEK",
                        Email = "support@ensek.com"
                    }
                });

                // Include XML comments if available
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath);
                }
            });

            return services;
        }
    }
}
