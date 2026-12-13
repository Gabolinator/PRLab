using PRLab.API.DTO.Shared.Muscle;
using PRLab.API.DTO.Management.Muscle;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

public static class MuscleMapper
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

        return new MuscleGetDTO(
            muscle.Id,
            muscle.Name,
            muscle.LatinName,
            muscle.BodySection,
            DescriptionMapper.ToGetDTO(muscle.Description, language),
            ToGetDTOs(muscle.Functions),
            muscle.Antagonists
                .Where(antagonist => antagonist.AntagonistMuscle is not null)
                .Select(antagonist => ToSummaryDTO(antagonist.AntagonistMuscle))
                .ToList())
        {
            Aliases = aliases
        };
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
            .Select(muscleFunction => new MuscleFunctionGetDTO(
                muscleFunction.Function,
                muscleFunction.Role))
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

        return new MuscleSummaryDTO(
            muscle.Id,
            muscle.Name,
            muscle.LatinName,
            muscle.BodySection
        );
    }

    public static IReadOnlyCollection<MuscleSummaryDTO> ToSummaryDTOs(
        IReadOnlyCollection<Muscle> muscles)
    {
        ArgumentNullException.ThrowIfNull(muscles);

        return muscles
            .Select(ToSummaryDTO)
            .ToList();
    }

    public static Muscle ToEntity(MusclePostDTO payload, User? currentUser)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var description = payload.Descriptor is null
            ? Description.New(null)
            : DescriptionMapper.ToEntity(payload.Descriptor);

        var muscle = Muscle.New(
            payload.Name,
            payload.LatinName,
            payload.BodySection,
            description,
            currentUser
        );

        if (payload.AntagonistIds is null)
        {
            return muscle;
        }

        foreach (var antagonistId in payload.AntagonistIds.Distinct())
        {
            muscle.AddAntagonist(
                antagonistId,
                currentUser
            );
        }

        return muscle;
    }
}
