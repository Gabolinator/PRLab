using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;

namespace PRLab.ImportExport.Validation;

public static class WorkoutImportValidator
{
    public static void Validate(WorkoutImportJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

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

            ValidateBlockSequences(seedDto);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Workout seed '{seedDto.Name}' is invalid: {exception.Message}",
                exception);
        }

        ValidateSeedSpecificRules(seedDto);
    }

    private static void ValidateSeedSpecificRules(WorkoutImportJsonDto seedDto)
    {
        if (seedDto.Provenance is not null && seedDto.Origin != DataOrigin.Imported)
        {
            throw new InvalidOperationException(
                $"Workout seed '{seedDto.Name}' has import provenance but its origin is '{seedDto.Origin}'.");
        }


    }

    public static void ValidateBlockSequences(WorkoutImportJsonDto seedDto)
    {
        var duplicateBlockSequence = seedDto.Blocks
            .GroupBy(block => block.Sequence)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicateBlockSequence is not null)
        {
            throw new InvalidOperationException(
                $"Duplicate block sequence '{duplicateBlockSequence.Key}'.");
        }
    }
}
