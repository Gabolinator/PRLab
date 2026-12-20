using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Muscle;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class MuscleMapper
{
    public static MuscleFormModel FromMuscle(MuscleGetDTO muscle)
    {
        var model = new MuscleFormModel
        {
            Id = muscle.Id,
            RequiresDescription = DescriptionMapper.HasDescription(muscle.Description)
        };
        MapFields(muscle, model);
        return model;
    }

    [MapperIgnoreSource(nameof(MuscleGetDTO.Id))]
    [MapperIgnoreSource(nameof(MuscleGetDTO.Aliases))]
    [MapperIgnoreTarget(nameof(MuscleFormModel.Id))]
    [MapperIgnoreTarget(nameof(MuscleFormModel.RequiresDescription))]
    [MapProperty(nameof(MuscleGetDTO.Description), nameof(MuscleFormModel.Description), Use = nameof(@DescriptionMapper.DescriptionContent))]
    [MapProperty(nameof(MuscleGetDTO.Functions), nameof(MuscleFormModel.Functions), Use = nameof(ToFormFunctions))]
    [MapProperty(nameof(MuscleGetDTO.Antagonists), nameof(MuscleFormModel.Antagonists), Use = nameof(ToFormAntagonists))]
    private static partial void MapFields(MuscleGetDTO muscle, MuscleFormModel model);

    [MapperIgnoreSource(nameof(MuscleFormModel.Id))]
    [MapperIgnoreSource(nameof(MuscleFormModel.RequiresDescription))]
    [MapProperty(nameof(MuscleFormModel.Name), nameof(MusclePostDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MuscleFormModel.LatinName), nameof(MusclePostDTO.LatinName), Use = nameof(@StringNormalization.NormalizeOptionalText))]
    [MapProperty(nameof(MuscleFormModel.BodySection), nameof(MusclePostDTO.BodySection), Use = nameof(@RequiredValueMapper.RequireBodySection))]
    [MapProperty(nameof(MuscleFormModel.Description), nameof(MusclePostDTO.Descriptor), Use = nameof(@DescriptionMapper.CreateDescription))]
    [MapProperty(nameof(MuscleFormModel.Functions), nameof(MusclePostDTO.Functions), Use = nameof(ToInputFunctions))]
    [MapProperty(nameof(MuscleFormModel.Antagonists), nameof(MusclePostDTO.AntagonistIds), Use = nameof(ToAntagonistIds))]
    public static partial MusclePostDTO ToCreateDto(MuscleFormModel model);

    [MapperIgnoreSource(nameof(MuscleFormModel.Id))]
    [MapperIgnoreSource(nameof(MuscleFormModel.RequiresDescription))]
    [MapProperty(nameof(MuscleFormModel.Name), nameof(MusclePutDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MuscleFormModel.LatinName), nameof(MusclePutDTO.LatinName), Use = nameof(@StringNormalization.NormalizeOptionalText))]
    [MapProperty(nameof(MuscleFormModel.Description), nameof(MusclePutDTO.Description), Use = nameof(@DescriptionMapper.UpdateDescription))]
    [MapProperty(nameof(MuscleFormModel.Functions), nameof(MusclePutDTO.Functions), Use = nameof(ToInputFunctions))]
    [MapProperty(nameof(MuscleFormModel.Antagonists), nameof(MusclePutDTO.AntagonistIds), Use = nameof(ToAntagonistIds))]
    public static partial MusclePutDTO ToUpdateDto(MuscleFormModel model);

    public static MuscleAntagonistFormModel ToAntagonist(MuscleGetDTO muscle) =>
        new(muscle.Id, muscle.Name, muscle.LatinName);


    private static List<MuscleFunctionFormModel> ToFormFunctions(ICollection<MuscleFunctionGetDTO>? functions) =>
        (functions ?? []).Select(MapFunction).ToList();

    private static ICollection<MuscleFunctionInputDTO> ToInputFunctions(List<MuscleFunctionFormModel> functions) =>
        functions.Select(MapFunctionInput).ToList();

    private static List<MuscleAntagonistFormModel> ToFormAntagonists(ICollection<MuscleSummaryDTO>? antagonists) =>
        (antagonists ?? []).Select(MapAntagonist).ToList();

    private static ICollection<Guid> ToAntagonistIds(List<MuscleAntagonistFormModel> antagonists) =>
        antagonists.Select(antagonist => antagonist.Id).ToArray();

    [MapperIgnoreSource(nameof(MuscleSummaryDTO.BodySection))]
    private static partial MuscleAntagonistFormModel MapAntagonist(MuscleSummaryDTO antagonist);

    private static partial MuscleFunctionFormModel MapFunction(MuscleFunctionGetDTO function);
    private static partial MuscleFunctionInputDTO MapFunctionInput(MuscleFunctionFormModel function);
}
