using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Muscle;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class MuscleMapper
{
    public static MuscleFormModel FromMuscle(MuscleGetDTO muscle)
    {
        var model = new MuscleFormModel { RequiresDescription = !string.IsNullOrWhiteSpace(muscle.Description?.Content) };
        MapFields(muscle, model);
        return model;
    }

    [MapperIgnoreSource(nameof(MuscleGetDTO.Id))]
    [MapperIgnoreSource(nameof(MuscleGetDTO.Aliases))]
    [MapperIgnoreSource(nameof(MuscleGetDTO.Antagonists))]
    [MapperIgnoreTarget(nameof(MuscleFormModel.RequiresDescription))]
    [MapProperty(nameof(MuscleGetDTO.Description), nameof(MuscleFormModel.Description), Use = nameof(DescriptionContent))]
    [MapProperty(nameof(MuscleGetDTO.Functions), nameof(MuscleFormModel.Functions), Use = nameof(ToFormFunctions))]
    private static partial void MapFields(MuscleGetDTO muscle, MuscleFormModel model);

    public static MusclePostDTO ToCreateDto(MuscleFormModel model)
    {
        var dto = MapCreate(model);
        dto.AntagonistIds = [];
        return dto;
    }

    [MapperIgnoreSource(nameof(MuscleFormModel.RequiresDescription))]
    [MapperIgnoreTarget(nameof(MusclePostDTO.AntagonistIds))]
    [MapProperty(nameof(MuscleFormModel.Name), nameof(MusclePostDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(MuscleFormModel.LatinName), nameof(MusclePostDTO.LatinName), Use = nameof(NormalizeOptionalText))]
    [MapProperty(nameof(MuscleFormModel.BodySection), nameof(MusclePostDTO.BodySection), Use = nameof(RequireBodySection))]
    [MapProperty(nameof(MuscleFormModel.Description), nameof(MusclePostDTO.Descriptor), Use = nameof(CreateDescription))]
    [MapProperty(nameof(MuscleFormModel.Functions), nameof(MusclePostDTO.Functions), Use = nameof(ToInputFunctions))]
    private static partial MusclePostDTO MapCreate(MuscleFormModel model);

    [MapperIgnoreSource(nameof(MuscleFormModel.RequiresDescription))]
    [MapProperty(nameof(MuscleFormModel.Name), nameof(MusclePutDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(MuscleFormModel.LatinName), nameof(MusclePutDTO.LatinName), Use = nameof(NormalizeOptionalText))]
    [MapProperty(nameof(MuscleFormModel.Description), nameof(MusclePutDTO.Description), Use = nameof(UpdateDescription))]
    [MapProperty(nameof(MuscleFormModel.Functions), nameof(MusclePutDTO.Functions), Use = nameof(ToInputFunctions))]
    public static partial MusclePutDTO ToUpdateDto(MuscleFormModel model);

    private static string NormalizeName(string name) => name.Trim();
    private static string? NormalizeOptionalText(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static BodySection RequireBodySection(BodySection? section) => section ?? throw new InvalidOperationException("Body section is required.");
    private static string? DescriptionContent(DescriptionGetDTO? description) => description?.Content;
    private static DescriptionPostDTO? CreateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPostDTO { Content = description.Trim() };
    private static DescriptionPutDTO? UpdateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPutDTO { Content = description.Trim() };

    private static List<MuscleFunctionFormModel> ToFormFunctions(ICollection<MuscleFunctionGetDTO>? functions) =>
        (functions ?? []).Select(MapFunction).ToList();

    private static ICollection<MuscleFunctionInputDTO> ToInputFunctions(List<MuscleFunctionFormModel> functions) =>
        functions.Select(MapFunctionInput).ToList();

    private static partial MuscleFunctionFormModel MapFunction(MuscleFunctionGetDTO function);
    private static partial MuscleFunctionInputDTO MapFunctionInput(MuscleFunctionFormModel function);
}
