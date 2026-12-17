using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace PRLab.API.Modularity;

internal sealed class ApiSurfaceConvention : IControllerModelConvention
{
    public const string Management = "management";
    public const string Consumer = "consumer";

    public void Apply(ControllerModel controller)
    {
        controller.ApiExplorer.GroupName = controller.ControllerType.Namespace switch
        {
            "PRLab.API.Controllers.Management" => Management,
            "PRLab.API.Controllers.Consumer" => Consumer,
            _ => controller.ApiExplorer.GroupName
        };
    }
}
