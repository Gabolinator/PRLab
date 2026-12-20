using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Mappers;

public static class RequiredValueMapper
{
    public static BaseMovementCategory RequireBaseCategory(BaseMovementCategory? category) =>
        RequireValue(category, "Base category is required.");

    public static VisibilityScope RequireVisibility(VisibilityScope? visibility) =>
        RequireValue(visibility, "Visibility is required.");

    public static BodySection RequireBodySection(BodySection? section) =>
        RequireValue(section, "Body section is required.");

    private static T RequireValue<T>(T? value, string errorMessage) where T : struct =>
        value ?? throw new InvalidOperationException(errorMessage);
}
