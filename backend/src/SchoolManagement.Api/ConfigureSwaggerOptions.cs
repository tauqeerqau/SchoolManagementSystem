using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SchoolManagement.Api;

/// <summary>Creates one Swagger document for every API version discovered by API Explorer.</summary>
public sealed class ConfigureSwaggerOptions(
    IApiVersionDescriptionProvider provider) : IConfigureOptions<SwaggerGenOptions>
{
    public void Configure(SwaggerGenOptions options)
    {
        foreach (var description in provider.ApiVersionDescriptions)
        {
            options.SwaggerDoc(description.GroupName, new OpenApiInfo
            {
                Title = "School Management API",
                Version = description.ApiVersion.ToString(),
                Description = $"School Management API {description.GroupName.ToUpperInvariant()}"
            });
        }
    }
}
