using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false, UseDeepCloning = true)]
public static partial class MovementCategoryMapper
{
    public static MovementCategoryGetDTO WithVisibility(MovementCategoryGetDTO category, VisibilityScope visibility)
    {
        var copy = Copy(category);
        copy.Description = category.Description;
        copy.Visibility = visibility;
        return copy;
    }

    [MapperIgnoreSource(nameof(MovementCategoryGetDTO.Description))]
    [MapperIgnoreTarget(nameof(MovementCategoryGetDTO.Description))]
    private static partial MovementCategoryGetDTO Copy(MovementCategoryGetDTO category);

    public static MovementCategoryFormModel FromCategory(MovementCategoryGetDTO category)
    {
        var model = new MovementCategoryFormModel { RequiresDescription = !string.IsNullOrWhiteSpace(category.Description?.Content) };
        MapFields(category, model);
        return model;
    }

    [MapperIgnoreSource(nameof(MovementCategoryGetDTO.Id))]
    [MapperIgnoreTarget(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapProperty(nameof(MovementCategoryGetDTO.Description), nameof(MovementCategoryFormModel.Description), Use = nameof(DescriptionContent))]
    private static partial void MapFields(MovementCategoryGetDTO category, MovementCategoryFormModel model);

    [MapperIgnoreSource(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapProperty(nameof(MovementCategoryFormModel.Name), nameof(MovementCategoryPostDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(MovementCategoryFormModel.BaseCategory), nameof(MovementCategoryPostDTO.BaseCategory), Use = nameof(RequireBaseCategory))]
    [MapProperty(nameof(MovementCategoryFormModel.Visibility), nameof(MovementCategoryPostDTO.Visibility), Use = nameof(RequireVisibility))]
    [MapProperty(nameof(MovementCategoryFormModel.Description), nameof(MovementCategoryPostDTO.Description), Use = nameof(CreateDescription))]
    public static partial MovementCategoryPostDTO ToCreateDto(MovementCategoryFormModel model);

    [MapperIgnoreSource(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(MovementCategoryFormModel.Visibility))]
    [MapProperty(nameof(MovementCategoryFormModel.Name), nameof(MovementCategoryPutDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(MovementCategoryFormModel.BaseCategory), nameof(MovementCategoryPutDTO.BaseMovementCategory))]
    [MapProperty(nameof(MovementCategoryFormModel.Description), nameof(MovementCategoryPutDTO.Description), Use = nameof(UpdateDescription))]
    public static partial MovementCategoryPutDTO ToUpdateDto(MovementCategoryFormModel model);

    private static string NormalizeName(string name) => name.Trim();
    private static string? DescriptionContent(DescriptionGetDTO? description) => description?.Content;
    private static BaseMovementCategory RequireBaseCategory(BaseMovementCategory? category) => category ?? throw new InvalidOperationException("Base category is required.");
    private static VisibilityScope RequireVisibility(VisibilityScope? visibility) => visibility ?? throw new InvalidOperationException("Visibility is required.");
    private static DescriptionPostDTO? CreateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPostDTO { Content = description.Trim() };
    private static DescriptionPutDTO? UpdateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPutDTO { Content = description.Trim() };
}
