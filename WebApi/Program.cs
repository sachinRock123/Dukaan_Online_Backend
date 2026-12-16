
using Application;
using Application.Common.Interfaces;
using InfraStructure;
using Microsoft.OpenApi.Models;
using WebApi.Middleware;
using Serilog;
using WebApi.BackgroundServices;

namespace WebApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .WriteTo.Console()
                .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
                .CreateLogger();
            try
            {
                var builder = WebApplication.CreateBuilder(args);

                // Add services to the container.
                builder.Services.AddControllers();
                // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddMemoryCache();
                builder.Services.AddApplication();
                builder.Services.AddInfraStructure(builder.Configuration);

                // Register Background Worker & Coordinator
                builder.Services.AddSingleton<IBackgroundJobCoordinator, BackgroundJobCoordinator>();
                builder.Services.AddHostedService<ScheduledOperationsBackgroundService>();
                builder.Services.AddSwaggerGen(c =>
                {
                    c.SwaggerDoc("v1", new OpenApiInfo { Title = "DukaanOnline Multi-Tenant Commerce API", Version = "v1" });

                    // Add security definition for bearer token
                    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        In = ParameterLocation.Header,
                        Description = "Please enter your bearer token",
                        Name = "Authorization",
                        Type = SecuritySchemeType.ApiKey
                    });

                    c.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] {}
                    }
                    });
                });

                var app = builder.Build();

                // Seed Platform and Multi-Tenant Dummy Data on Startup
                try
                {
                    using (var scope = app.Services.CreateScope())
                    {
                        InfraStructure.Persistence.DukaanOnlineDataSeeder.SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "An error occurred while seeding DukaanOnline test data on startup.");
                }

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI(c =>
                    {
                        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DukaanOnline API V1");
                    });
                }

                app.UseMiddleware<ExceptionHandlingMiddleware>(); // Should wrap everything to catch exceptions

                app.UseHttpsRedirection();

                app.UseCors(options =>
                {
                    options.WithOrigins(
                        "http://localhost:5173",
                        "https://localhost:5173",
                        "http://localhost:5174",
                        "https://localhost:5174",
                        "http://localhost:5175",
                        "https://localhost:5175",
                        "http://localhost:5176",
                        "https://localhost:5176",
                        "http://localhost:4173",
                        "https://localhost:4173",
                        "http://localhost:3000"
                    )
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
                });

                app.UseRouting();

                app.UseAuthentication(); // Must come before Authorization

                app.UseMiddleware<TenantResolutionMiddleware>();

                app.UseAuthorization();  // Required before endpoint execution


                app.UseMiddleware<CustomAuthorizationMiddleware>(); // Now it can catch 401s properly

                app.MapControllers();

                app.Run();
            }
            catch (Exception ex) when (ex is not HostAbortedException)
            {
                Log.Fatal(ex, "Application start-up failed");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
