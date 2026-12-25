using PRLab.Common.Logging;
using PRLab.Management.Web.Modularity;

var logger = new PRLabLogger("Management");
logger.ToggleDecoration(false);

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddManagementServices(builder.Configuration, logger);

var app = builder.Build();
app.ConfigureRequestPipeline();
app.MapEndpoints();

await app.RunAsync();
