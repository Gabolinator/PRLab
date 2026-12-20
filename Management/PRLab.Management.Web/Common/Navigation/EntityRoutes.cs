namespace PRLab.Management.Web.Common.Navigation;

public abstract class EntityRoutes
{
    protected const string DetailsSuffix = "/{Id:guid}";
    protected const string CreateSuffix = "/create";
    protected const string EditSuffix = "/edit";

    protected static string BuildDetails(string list, Guid id) =>
        $"{list}/{id}";

    protected static string BuildEdit(string list, Guid id) =>
        $"{BuildDetails(list, id)}{EditSuffix}";
}