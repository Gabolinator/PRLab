using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.API.Mapper.Shared;
using PRLab.Application.Features.Exercise;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
[UseStaticMapper(typeof(ExerciseMapper))]
public static partial class ExerciseCommandMapper
{
    public static CreateExerciseCommand ToCreateCommand(ExercisePostDTO payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (payload.Steps is null || payload.Steps.Any(step => step is null || step.Target is null))
        {
            throw new ArgumentException("Each exercise step must define a work target.", nameof(payload));
        }

        return MapCommand(payload);
    }

    [MapProperty(nameof(ExercisePostDTO.Descriptor), nameof(CreateExerciseCommand.DescriptionContent), Use = nameof(DescriptionContent))]
    [MapProperty(nameof(ExercisePostDTO.Descriptor), nameof(CreateExerciseCommand.DescriptionLanguage), Use = nameof(DescriptionLanguage))]
    private static partial CreateExerciseCommand MapCommand(ExercisePostDTO payload);

    [MapperIgnoreTarget(nameof(ExerciseStepUpdate.Id))]
    [MapperIgnoreTarget(nameof(ExerciseStepUpdate.WasExecutionDetailsProvided))]
    [MapperIgnoreTarget(nameof(ExerciseStepUpdate.WasSideExecutionProvided))]
    private static partial ExerciseStepUpdate MapStep(ExerciseStepPostDTO payload);

    private static string? DescriptionContent(DescriptionPostDTO? description) => description?.Content;

    private static LocalizationHelper.Language? DescriptionLanguage(DescriptionPostDTO? description) => description?.Language;
}
