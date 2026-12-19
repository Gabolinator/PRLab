using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Value.Access;
using PRLab.API.DTO.Shared.MovementCategory;
using PRLab.API.DTO.Management.MovementCategory;
using PRLab.Application.Features.MovementCategory;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class MovementCategoryMapper
{
    public static MovementCategoryGetDTO ToGetDTO(
        MovementCategory movementCategory)
    {
        return ToGetDTO(
            movementCategory,
            (LocalizationHelper.Language?)null);
    }

    public static MovementCategoryGetDTO ToGetDTO(
        MovementCategory movementCategory,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(movementCategory);

        return MapResponse(
            movementCategory,
            DescriptionMapper.ToGetDTO(movementCategory.Description, language));
    }

    public static IReadOnlyCollection<MovementCategoryGetDTO> ToGetDTOs(
        IReadOnlyCollection<MovementCategory> movementCategories)
    {
        return ToGetDTOs(
            movementCategories,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<MovementCategoryGetDTO> ToGetDTOs(
        IReadOnlyCollection<MovementCategory> movementCategories,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(movementCategories);

        return movementCategories
            .Select(movementCategory => ToGetDTO(movementCategory, language))
            .ToList();
    }

    [MapProperty(nameof(MovementCategoryPostDTO.Description) + "." + nameof(DescriptionPostDTO.Content), nameof(CreateMovementCategoryCommand.DescriptionContent))]
    [MapProperty(nameof(MovementCategoryPostDTO.Description) + "." + nameof(DescriptionPostDTO.Language), nameof(CreateMovementCategoryCommand.DescriptionLanguage))]
    public static partial CreateMovementCategoryCommand ToCreateCommand(MovementCategoryPostDTO payload);
    
    public static partial MovementCategorySummaryDTO? ToSummaryDTO(MovementCategory category);

    [MapProperty(nameof(MovementCategory.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(MovementCategoryGetDTO.Visibility))]
    [MapProperty(nameof(MovementCategory.BaseMovementCategory), nameof(MovementCategoryGetDTO.BaseCategory))]
    private static partial MovementCategoryGetDTO MapResponse(
        MovementCategory category,
        DescriptionGetDTO description);
}
