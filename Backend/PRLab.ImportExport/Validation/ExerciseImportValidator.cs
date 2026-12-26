using PRLab.Domain;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.Validation;

public static class ExerciseImportValidator
{
    public static void Validate(ExerciseImportJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

        AliasImportValidator.Validate(seedDto.Name, seedDto.Aliases);

        var ownerUserId = seedDto.OwnerUserId.HasValue
            ? UserId.FromGuid(seedDto.OwnerUserId.Value)
            : (UserId?)null;

        try
        {
            DomainGuard.NotEmptyName(
                seedDto.Name,
                nameof(seedDto.Name));

            DomainGuard.ValidOptionalId(
                seedDto.Id,
                nameof(seedDto.Id));


            DataAccessPolicy.ValidateOwnership(
                seedDto.Origin,
                ownerUserId);

            DataAccessPolicy.ValidateVisibility(
                seedDto.Origin,
                seedDto.VisibilityScope);

            foreach (var step in seedDto.Steps)
            {
                try
                {
                    step.ExecutionDetails?.ToDomain();
                    var assistance = step.AssistanceConfigurations?.Select(item => item.ToDomain()).ToArray() ?? [];
                    if (assistance.Distinct().Count() != assistance.Length)
                    {
                        throw new ArgumentException("Duplicate assistance configuration.");
                    }
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidOperationException(
                        $"Step {step.Sequence} has invalid execution or assistance details: {exception.Message}", exception);
                }
            }
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Exercise seed '{seedDto.Name}' is invalid: {exception.Message}",
                exception);
        }
    }
}
