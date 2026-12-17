namespace PRLab.API.Modularity;

public static class SwaggerConfiguration
{
    public static WebApplication ConfigureSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "PrLab API v1");
            options.SwaggerEndpoint("/swagger/management/swagger.json", "PRLab Management v1");
            options.SwaggerEndpoint("/swagger/consumer/swagger.json", "PRLab Consumer v1");
            options.RoutePrefix = "swagger";
        });
        
        return app;
    }
}
