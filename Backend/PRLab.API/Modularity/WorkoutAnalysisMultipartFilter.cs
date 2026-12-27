using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PRLab.API.Modularity;

internal sealed class WorkoutAnalysisMultipartFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(Controllers.Management.WorkoutAnalysisController) ||
            context.MethodInfo.Name != nameof(Controllers.Management.WorkoutAnalysisController.AnalyzeWorkoutSource) ||
            operation.RequestBody?.Content?.TryGetValue("multipart/form-data", out var content) != true ||
            content?.Schema is not OpenApiSchema schema)
            return;

        schema.Required = new HashSet<string> { "sourceFile" };
        foreach (var name in new[] { "profileId", "profileFile" })
        {
            if (schema.Properties?[name] is OpenApiSchema field)
                field.Type = JsonSchemaType.String | JsonSchemaType.Null;
        }
    }
}

