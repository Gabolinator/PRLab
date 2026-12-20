namespace PRLab.Management.Web.Common.Navigation;

public static class ManagementRoutes
{
    public const string Home = "/";
    public const string OriginMovementQuery = "fromMovement";

    public static string WithMovementOrigin(string detailsRoute, Guid movementId) =>
        $"{detailsRoute}?{OriginMovementQuery}={movementId}";

    public static string GetDetailsBackRoute(string? originMovement, string fallback) =>
        Guid.TryParse(originMovement, out var id) && id != Guid.Empty ? Movement.GetDetails(id) : fallback;

    public static class Movement
    {
        public const string List = "/movements";
        public const string Details = List + "/{Id:guid}";
        public const string Create = List + "/create";
        public const string Edit = List + "/{Id:guid}/edit";

        public static string GetDetails(Guid id) => $"{List}/{id}";
        public static string GetEdit(Guid id) => $"{GetDetails(id)}/edit";
    }

    public static class Muscle
    {
        public const string List = "/muscles";
        public const string Details = List + "/{Id:guid}";
        public const string Create = List + "/create";
        public const string Edit = List + "/{Id:guid}/edit";

        public static string GetDetails(Guid id) => $"{List}/{id}";

        public static string GetEdit(Guid id) => $"{GetDetails(id)}/edit";
    }

    public static class MovementCategory
    {
        public const string List = "/movement-categories";
        public const string Details = List + "/{Id:guid}";
        public const string Create = List + "/create";
        public const string Edit = List + "/{Id:guid}/edit";

        public static string GetDetails(Guid id) => $"{List}/{id}";

        public static string GetEdit(Guid id) => $"{GetDetails(id)}/edit";
    }
    
    public static class Equipment
    {
        public const string List = "/equipment";
        public const string Details = List + "/{Id:guid}";
        public const string Create = List + "/create";
        public const string Edit = List + "/{Id:guid}/edit";

        public static string GetDetails(Guid id) => $"{List}/{id}";

        public static string GetEdit(Guid id) => $"{GetDetails(id)}/edit";
    }
}

