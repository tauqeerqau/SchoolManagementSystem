using SchoolManagement.Application.Students;
using SchoolManagement.Application.Authentication;
using SchoolManagement.Infrastructure;
using SchoolManagement.Infrastructure.Identity;
using SchoolManagement.Api.ExceptionHandling;
using SchoolManagement.Api.Authentication;
using SchoolManagement.Application.Enrollments;
using SchoolManagement.Api.Background;
using System.Text;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;
using SchoolManagement.Api;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

const string AngularDevelopment = "AngularDevelopment";

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<RegisterAdmin>();
builder.Services.AddScoped<AuthenticateUser>();
builder.Services.AddScoped<EnrollStudentInCourse>();
builder.Services.AddHostedService<EnrollmentNotificationBackgroundService>();
builder.Services
    .AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer), "JWT issuer is required.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.Audience), "JWT audience is required.")
    .Validate(
        settings => settings.AccessTokenExpirationMinutes is > 0 and <= 1440,
        "JWT access token expiration must be between 1 and 1440 minutes.")
    .Validate(
        settings => Encoding.UTF8.GetByteCount(settings.SigningKey ?? string.Empty) >= 32,
        "JWT signing key must contain at least 32 UTF-8 bytes.")
    .ValidateOnStart();
builder.Services.AddSingleton<IAccessTokenGenerator, JwtAccessTokenGenerator>();
builder.Services.AddJwtBearerAuthentication();
builder.Services.AddControllers();
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = false;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers["Retry-After"] =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.ContentType = "application/problem+json";
        await JsonSerializer.SerializeAsync(
            context.HttpContext.Response.Body,
            new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests.",
                Detail = "The request limit for this endpoint has been reached. Please try again later."
            },
            cancellationToken: cancellationToken);
    };

    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientPartitionKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("RegistrationPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientPartitionKey(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("StudentReadPolicy", context =>
        RateLimitPartition.GetSlidingWindowLimiter(
            GetClientPartitionKey(context),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("EnrollmentPolicy", context =>
        RateLimitPartition.GetTokenBucketLimiter(
            GetClientPartitionKey(context),
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 10,
                TokensPerPeriod = 10,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("AiChatPolicy", context =>
        RateLimitPartition.GetTokenBucketLimiter(
            GetClientPartitionKey(context),
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 10,
                TokensPerPeriod = 10,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddCors(options =>
{
    options.AddPolicy(AngularDevelopment, policy =>
    {
        policy
            .WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
            .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
            .WithHeaders("Content-Type", "Authorization");
    });
});

var app = builder.Build();

if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    var credentials = new AdminBootstrapCredentials(
        RequiredBootstrapValue(builder.Configuration, "FirstName"),
        RequiredBootstrapValue(builder.Configuration, "LastName"),
        RequiredBootstrapValue(builder.Configuration, "Email"),
        RequiredBootstrapValue(builder.Configuration, "Password"));

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider
        .GetRequiredService<IIdentityRoleProvisioner>()
        .ProvisionAsync();
    var bootstrapStatus = await scope.ServiceProvider
        .GetRequiredService<AdminAccountBootstrapper>()
        .BootstrapAsync(credentials);
    Console.WriteLine(bootstrapStatus == AdminBootstrapStatus.Created
        ? "Initial Admin account created. Remove the bootstrap credentials from the environment or secret store."
        : "An Admin account already exists; no account was created.");
    await app.DisposeAsync();
    return;
}

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    foreach (var description in app.DescribeApiVersions())
    {
        options.SwaggerEndpoint(
            $"/swagger/{description.GroupName}/swagger.json",
            description.GroupName.ToUpperInvariant());
    }
});
app.UseRouting();
app.UseCors(AngularDevelopment);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (builder.Configuration.GetValue<bool>("Identity:ProvisionRolesOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var roleProvisioner = scope.ServiceProvider
        .GetRequiredService<IIdentityRoleProvisioner>();
    await roleProvisioner.ProvisionAsync();
}

app.MapControllers();

app.Run();

static string GetClientPartitionKey(HttpContext context) =>
    context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

static string RequiredBootstrapValue(IConfiguration configuration, string name)
{
    var value = configuration[$"Identity:AdminBootstrap:{name}"];
    return !string.IsNullOrWhiteSpace(value)
        ? value
        : throw new InvalidOperationException(
            $"Identity:AdminBootstrap:{name} is required when --bootstrap-admin is used.");
}

public partial class Program { }
