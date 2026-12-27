using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi;
using PRLab.API.DTO.Shared.Serialization;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Modularity;

public static class DIExtensions
{
    public static IMvcBuilder AddPRLabControllers(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.ConfigureHttpJsonOptions(options => PRLabJson.Configure(options.SerializerOptions));
        return services
            .AddControllers(options =>
            {
                options.Conventions.Add(new ApiSurfaceConvention());
                options.Filters.Add<ApiProblemDetailsFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.AllowInputFormatterExceptionMessages = false;
                PRLabJson.Configure(options.JsonSerializerOptions);
            });
    }

    public static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        return services.AddEndpointsApiExplorer()
            .AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new() { Title = "PRLab API", Version = "v1" });
                options.SwaggerDoc(ApiSurfaceConvention.Management, new() { Title = "PRLab Management API", Version = "v1" });
                options.SwaggerDoc(ApiSurfaceConvention.Consumer, new() { Title = "PRLab Consumer API", Version = "v1" });
                options.DocInclusionPredicate((document, action) => document == "v1" || document == action.GroupName);
                options.CustomOperationIds(GetOperationId);
                options.TagActionsBy(action => [GetClientGroup(action)]);
                options.SupportNonNullableReferenceTypes();
                options.OperationFilter<WorkoutAnalysisMultipartFilter>();
                options.UseAllOfToExtendReferenceSchemas();
                options.MapType<TimeSpan>(() => new OpenApiSchema { Type = JsonSchemaType.String, Format = "duration" });
                options.MapType<EquipmentId>(UuidSchema);
                options.MapType<ExerciseId>(UuidSchema);
                options.MapType<ExerciseStepsId>(UuidSchema);
                options.MapType<MovementId>(UuidSchema);
                options.MapType<MovementExecutionPositionId>(UuidSchema);
            });
    }

    private static OpenApiSchema UuidSchema() => new() { Type = JsonSchemaType.String, Format = "uuid" };

    private static string GetOperationId(ApiDescription action)
    {
        var operation = action.ActionDescriptor is ControllerActionDescriptor controller
            ? controller.ActionName
            : action.ActionDescriptor.EndpointMetadata.OfType<IEndpointNameMetadata>().FirstOrDefault()?.EndpointName
                ?? $"{action.HttpMethod}_{action.RelativePath}";

        return $"{GetClientGroup(action)}_{operation}";
    }

    private static string GetClientGroup(ApiDescription action)
    {
        if (action.GroupName is not (ApiSurfaceConvention.Management or ApiSurfaceConvention.Consumer))
        {
            return "System";
        }

        var segments = action.RelativePath!.Split('/');
        var resource = segments[action.GroupName == ApiSurfaceConvention.Management ? 2 : 1];
        return PascalCase(action.GroupName) + string.Concat(resource.Split('-').Select(PascalCase));
    }

    private static string PascalCase(string value) => char.ToUpperInvariant(value[0]) + value[1..];
}
