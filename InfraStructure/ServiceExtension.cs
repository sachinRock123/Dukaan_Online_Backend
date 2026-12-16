using Application.Common.Interfaces;
using Application.Common.Models;
using Application.Interfaces;
using Application.Interfaces.IEmailService;
using Application.Interfaces.IRepository;
using Domain.Entities;
using InfraStructure.Context;
using InfraStructure.Repository;
using InfraStructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Security.Claims;
using System.Text;

namespace InfraStructure
{
    public static class ServiceExtension
    {
        public static void AddInfraStructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Database Context
            var connectionString = configuration.GetConnectionString("Constr");
            var dbProvider = configuration["DatabaseProvider"] ?? "Sqlite";

            bool useSqlite = string.Equals(dbProvider, "Sqlite", StringComparison.OrdinalIgnoreCase) ||
                             (connectionString != null && (connectionString.Contains(".db") || connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)));

            if (useSqlite)
            {
                var sqliteConn = !string.IsNullOrWhiteSpace(connectionString) && connectionString.Contains("Data Source=")
                    ? connectionString
                    : "Data Source=dukaanonline.db";
                services.AddDbContext<ApplicationDbContext>(option => option.UseSqlite(sqliteConn));
            }
            else
            {
                services.AddDbContext<ApplicationDbContext>(option => option.UseSqlServer(connectionString));
            }

            services.AddScoped<IApplicationDbcontext>(sp => sp.GetRequiredService<ApplicationDbContext>());
            services.AddScoped<ITenantContext, TenantContext>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // External Services
            services.AddSingleton<IImageStorageService, CloudinaryImageService>();
            services.AddSingleton<IRazorpayService, RazorPayService>();
            services.AddScoped<IEmailService, EmailService>();

            // Identity
            services.AddIdentity<Customer, Role>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 6;

                options.SignIn.RequireConfirmedAccount = true;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // JWT Settings Configuration
            var jwtSettings = new JwtSettings();
            var jwtSection = configuration.GetSection(JwtSettings.SectionName);
            if (jwtSection.Exists())
            {
                jwtSection.Bind(jwtSettings);
            }
            else
            {
                // Fallback to legacy keys if present
                if (!string.IsNullOrWhiteSpace(configuration["JwtKey"]))
                    jwtSettings.Secret = configuration["JwtKey"]!;
                if (!string.IsNullOrWhiteSpace(configuration["JwtIssuer"]))
                    jwtSettings.Issuer = configuration["JwtIssuer"]!;
            }
            services.Configure<JwtSettings>(options =>
            {
                options.Secret = jwtSettings.Secret;
                options.Issuer = jwtSettings.Issuer;
                options.Audience = jwtSettings.Audience;
                options.ExpiryDays = jwtSettings.ExpiryDays;
            });

            // Authentication & JWT Bearer
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,

                    ValidateAudience = false,

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Secret)
                    ),

                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        Console.WriteLine($"[JWT ERROR] Authentication failed: {context.Exception.GetType().Name} - {context.Exception.Message}");
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        Console.WriteLine($"[JWT CHALLENGE] Error: {context.Error}, ErrorDescription: {context.ErrorDescription}");
                        return Task.CompletedTask;
                    }
                };
            });

            services.AddAuthorization();
            services.AddTransient<IUserService, UserService>();

            services.Configure<DataProtectionTokenProviderOptions>(opt =>
            {
                opt.TokenLifespan = TimeSpan.FromHours(2);
            });
        }
    }
}
