using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Application.Authentication;
using SchoolManagement.Application.Students;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.Infrastructure.Identity;
using SchoolManagement.Application.Enrollments;
using SchoolManagement.Infrastructure.Background;
using SchoolManagement.Application.AI;
using SchoolManagement.Infrastructure.AI;
using Google.GenAI;
using Microsoft.Extensions.AI;

namespace SchoolManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IStudentStore, StudentStore>();
        services.AddScoped<IEnrollmentStore, EnrollmentStore>();
        services.AddScoped<IAiChatService, GeminiChatService>();
        services.AddScoped<IChatClient>(serviceProvider =>
        {
            var apiKey = configuration["AI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Gemini API key is not configured. Set AI:ApiKey using User Secrets or another secure configuration provider.");
            }

            var model = configuration["AI:Model"];
            if (string.IsNullOrWhiteSpace(model))
            {
                throw new InvalidOperationException("AI:Model is not configured.");
            }

            return new Client(apiKey: apiKey).AsIChatClient(model);
        });
        services.AddSingleton<IEnrollmentNotificationQueue, ChannelEnrollmentNotificationQueue>();

        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<SchoolManagementDbContext>();
        services.Configure<IdentityOptions>(options =>
        {
            options.User.RequireUniqueEmail = true;
        });

        services.AddScoped<IAdminAccountRegistration, AdminAccountRegistration>();
        services.AddScoped<AdminAccountBootstrapper>();
        services.AddScoped<IUserAuthenticator, IdentityUserAuthenticator>();
        services.AddScoped<IIdentityRoleProvisioner, IdentityRoleProvisioner>();

        services.AddDbContext<SchoolManagementDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("SchoolManagementDatabase");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'SchoolManagementDatabase' was not found.");
            }

            options.UseSqlServer(connectionString);
        });

        return services;
    }
}
