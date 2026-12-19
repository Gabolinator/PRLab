using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Shared.Muscle;
using PRLab.API.DTO.Management.Muscle;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.Application.Features.Muscle;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class MuscleMapper
{
    public static MuscleGetDTO ToGetDTO(Muscle muscle)
    {
        return ToGetDTO(
            muscle,
            (LocalizationHelper.Language?)null
        );
    }

    public static MuscleGetDTO ToGetDTO(
        Muscle muscle,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(muscle);

        var aliases =
            muscle.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray();

        var antagonists =
            muscle.Antagonists
                .Where(antagonist => antagonist.AntagonistMuscle is not null)
                .Select(antagonist => ToSummaryDTO(antagonist.AntagonistMuscle))
                .ToList();

        return MapResponse(
            muscle,
            DescriptionMapper.ToGetDTO(muscle.Description, language),
            ToGetDTOs(muscle.Functions),
            antagonists,
            aliases);
    }
    
    public static IReadOnlyList<MuscleFunctionAssignment> ToAssignments(
        IReadOnlyCollection<MuscleFunctionInputDTO> functions,
        MuscleId muscleId)
    {
        ArgumentNullException.ThrowIfNull(functions);

        return functions
            .Select(function => MuscleFunctionAssignment.New(
                muscleId,
                function.Function,
                function.Role))
            .ToList();
    }
    
    public static IReadOnlyList<MuscleFunctionGetDTO> ToGetDTOs(
        IReadOnlyCollection<MuscleFunctionAssignment> functions)
    {
        ArgumentNullException.ThrowIfNull(functions);

        return functions
            .OrderBy(muscleFunction => muscleFunction.Role)
            .ThenBy(muscleFunction => muscleFunction.Function)
            .Select(MapFunction)
            .ToList();
    }

    public static IReadOnlyCollection<MuscleGetDTO> ToGetDTOs(
        IReadOnlyCollection<Muscle> muscles)
    {
        return ToGetDTOs(
            muscles,
            (LocalizationHelper.Language?)null
        );
    }

    public static IReadOnlyCollection<MuscleGetDTO> ToGetDTOs(
        IReadOnlyCollection<Muscle> muscles,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(muscles);

        return muscles
            .Select(muscle => ToGetDTO(muscle, language))
            .ToList();
    }

    public static MuscleSummaryDTO ToSummaryDTO(Muscle muscle)
    {
        ArgumentNullException.ThrowIfNull(muscle);

        return MapSummary(muscle);
    }

    public static IReadOnlyCollection<MuscleSummaryDTO> ToSummaryDTOs(
        IReadOnlyCollection<Muscle> muscles)
    {
        ArgumentNullException.ThrowIfNull(muscles);

        return muscles
            .Select(ToSummaryDTO)
            .ToList();
    }

    public static CreateMuscleCommand ToCreateCommand(MusclePostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return new CreateMuscleCommand(
            payload.Name,
            payload.LatinName,
            payload.BodySection,
            payload.Descriptor?.Content,
            payload.Descriptor?.Language,
            ToFunctionDefinitions(payload.Functions ?? []),
            (payload.AntagonistIds ?? []).Select(IdentifierMapper.ToMuscleId).ToArray());
    }

    public static IReadOnlyCollection<MuscleFunctionDefinition> ToFunctionDefinitions(IReadOnlyList<MuscleFunctionInputDTO> functions) =>
        functions.Select(MapFunctionDefinition).ToArray();

    private static partial MuscleFunctionDefinition MapFunctionDefinition(MuscleFunctionInputDTO function);

    private static partial MuscleGetDTO MapResponse(
        Muscle muscle,
        DescriptionGetDTO description,
        IReadOnlyList<MuscleFunctionGetDTO> functions,
        IReadOnlyList<MuscleSummaryDTO> antagonists,
        IReadOnlyList<string> aliases);

    private static partial MuscleSummaryDTO MapSummary(Muscle muscle);

    private static partial MuscleFunctionGetDTO MapFunction(MuscleFunctionAssignment assignment);
}
