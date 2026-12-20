using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;

namespace PRLab.Management.Web.Mappers;

public static class DescriptionMapper
{
    public static string? DescriptionContent(DescriptionGetDTO? description) => description?.Content;

    public static bool HasDescription(DescriptionGetDTO? description) =>
        !string.IsNullOrWhiteSpace(DescriptionContent(description));

    public static DescriptionPostDTO? CreateDescription(string? description) =>
        StringNormalization.NormalizeOptionalText(description) is { } content
            ? new DescriptionPostDTO { Content = content }
            : null;

    public static DescriptionPutDTO? UpdateDescription(string? description) =>
        StringNormalization.NormalizeOptionalText(description) is { } content
            ? new DescriptionPutDTO { Content = content }
            : null;
}
