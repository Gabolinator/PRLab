using PRLab.Domain.Model.Entity;

namespace PRLab.ImportExport.FromJson.Dtos;

public sealed record DescriptionImportJsonDto
{
    public string? Content { get; init; }

    public static DescriptionImportJsonDto FromDescription(Description description)
    {
        ArgumentNullException.ThrowIfNull(description);

        return new DescriptionImportJsonDto
        {
            Content = description.GetContent(),
        };
    }

    public Description ToDescription()
    {
        return string.IsNullOrWhiteSpace(Content)
            ? Description.None()
            : Description.New(Content);
    }
}