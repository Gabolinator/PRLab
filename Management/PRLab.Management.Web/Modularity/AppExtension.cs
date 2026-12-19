using PRLab.Management.Web.Components;

namespace PRLab.Management.Web.Modularity;

public static class AppExtension
{
    public static void ConfigureRequestPipeline(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler(error => error.Run(context =>
                Results.Problem(statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context)));
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseAntiforgery();
        app.MapStaticAssets();
    }

    public static void MapEndpoints(this WebApplication app)
    {
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();
    }
}
