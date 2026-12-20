using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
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
        var model = new MovementCategoryFormModel
        {
            RequiresDescription = DescriptionMapper.HasDescription(category.Description),
            Description = DescriptionMapper.DescriptionContent(category.Description)
        };
        MapFields(category, model);
        return model;
    }

    [MapperIgnoreSource(nameof(MovementCategoryGetDTO.Id))]
    [MapperIgnoreSource(nameof(MovementCategoryGetDTO.Description))]
    [MapperIgnoreTarget(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapperIgnoreTarget(nameof(MovementCategoryFormModel.Description))]
    private static partial void MapFields(MovementCategoryGetDTO category, MovementCategoryFormModel model);

    [MapperIgnoreSource(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapProperty(nameof(MovementCategoryFormModel.Name), nameof(MovementCategoryPostDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MovementCategoryFormModel.BaseCategory), nameof(MovementCategoryPostDTO.BaseCategory), Use = nameof(@RequiredValueMapper.RequireBaseCategory))]
    [MapProperty(nameof(MovementCategoryFormModel.Visibility), nameof(MovementCategoryPostDTO.Visibility), Use = nameof(@RequiredValueMapper.RequireVisibility))]
    [MapProperty(nameof(MovementCategoryFormModel.Description), nameof(MovementCategoryPostDTO.Description), Use = nameof(@DescriptionMapper.CreateDescription))]
    public static partial MovementCategoryPostDTO ToCreateDto(MovementCategoryFormModel model);

    [MapperIgnoreSource(nameof(MovementCategoryFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(MovementCategoryFormModel.Visibility))]
    [MapProperty(nameof(MovementCategoryFormModel.Name), nameof(MovementCategoryPutDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MovementCategoryFormModel.BaseCategory), nameof(MovementCategoryPutDTO.BaseMovementCategory))]
    [MapProperty(nameof(MovementCategoryFormModel.Description), nameof(MovementCategoryPutDTO.Description), Use = nameof(@DescriptionMapper.UpdateDescription))]
    public static partial MovementCategoryPutDTO ToUpdateDto(MovementCategoryFormModel model);
}
