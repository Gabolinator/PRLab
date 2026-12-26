namespace PRLab.Management.Web.Common.Navigation;

public static class ManagementRoutes
{
    public const string Home = "/";
    public const string Export = "/export";

    public static class Import
    {
        public const string Page = "/import";
        public static string ForEntity(string entity, string origin) =>
            $"{Page}?entity={Uri.EscapeDataString(entity)}&from={Uri.EscapeDataString(origin)}";

        public static string GetBackRoute(string? origin) =>
            ManagementPages.EntityNavigationPages.Any(page => page.Route == origin) ? origin! : Home;
    }

    public sealed class Movement : EntityRoutes
    {
        public const string List = "/movements";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;

        public const string OriginQuery = "fromMovement";
        
        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);
        
        public static string WithOrigin(
            string detailsRoute,
            Guid movementId) =>
            $"{detailsRoute}?{OriginQuery}={movementId}";

        public static string GetDetailsBackRoute(
            string? originMovement,
            string fallback) =>
            Guid.TryParse(originMovement, out var id) && id != Guid.Empty
                ? GetDetails(id)
                : fallback;
    }

    public sealed class Muscle : EntityRoutes
    {
        public const string List = "/muscles";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;

        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);
    }

    public sealed class MovementCategory : EntityRoutes
    {
        public const string List = "/movement-categories";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;

        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);
    }

    public sealed class Equipment : EntityRoutes
    {
        public const string List = "/equipment";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;

        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);
    }

    public sealed class Exercise : EntityRoutes
    {
        public const string List = "/exercises";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;

        public const string OriginQuery = "fromExercise";

        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);

        public static string WithOrigin(string detailsRoute, Guid exerciseId) =>
            $"{detailsRoute}?{OriginQuery}={exerciseId}";

        public static string GetDetailsBackRoute(string? originExercise, string fallback) =>
            Guid.TryParse(originExercise, out var id) && id != Guid.Empty ? GetDetails(id) : fallback;
    }

    public sealed class Workout : EntityRoutes
    {
        public const string List = "/workouts";
        public const string Details = List + DetailsSuffix;
        public const string Create = List + CreateSuffix;
        public const string Edit = Details + EditSuffix;
        public const string OriginQuery = "fromWorkout";

        public static string GetDetails(Guid id) => BuildDetails(List, id);
        public static string GetEdit(Guid id) => BuildEdit(List, id);
        public static string WithOrigin(string detailsRoute, Guid id) => $"{detailsRoute}?{OriginQuery}={id}";

        public static string GetDetailsBackRoute(string? originWorkout, string fallback) =>
            Guid.TryParse(originWorkout, out var id) && id != Guid.Empty ? GetDetails(id) : fallback;
    }
}
