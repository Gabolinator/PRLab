using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Movement;

namespace PRLab.Infrastructure.DB.Seeding.Validation;

public static class MovementSeedValidator
{
    public static void Validate(MovementSeedJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

        AliasSeedValidator.Validate(seedDto.Name, seedDto.Aliases);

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

            if (seedDto.Technique is { } technique && !Enum.IsDefined(technique))
            {
                throw new InvalidOperationException("Technique must be a defined movement technique.");
            }

            ValidateWorkTargetTypes(seedDto);
            ValidateExecutionPositions(seedDto);
            var loadTypes = seedDto.AllowedLoadTargetTypes ?? [];
            if (loadTypes.Any(type => !Enum.IsDefined(type)) || loadTypes.Distinct().Count() != loadTypes.Count)
            {
                throw new InvalidOperationException("AllowedLoadTargetTypes must contain distinct, valid load target types.");
            }
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Movement seed '{seedDto.Name}' is invalid: {exception.Message}",
                exception);
        }

        ValidateSeedSpecificRules(seedDto);
    }

    private static void ValidateExecutionPositions(MovementSeedJsonDto seedDto)
    {
        const MovementPositionType roles = MovementPositionType.Start | MovementPositionType.Intermediate | MovementPositionType.End;
        var ids = new HashSet<Guid>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var position in seedDto.ExecutionPositions)
        {
            if (position is null || string.IsNullOrWhiteSpace(position.Name))
            {
                throw new InvalidOperationException("An execution position requires a name.");
            }

            var nameKey = FormatingUtilities.NormalizeNameKey(position.Name.Trim());
            if (position.Name.Trim().Length > 150 || nameKey.Length is 0 or > 150 || !names.Add(nameKey))
            {
                throw new InvalidOperationException($"Execution position '{position.Name}' has an invalid or duplicate name.");
            }

            if (position.Id == Guid.Empty || !ids.Add(position.Id))
            {
                throw new InvalidOperationException($"Execution position '{position.Name}' has an empty or duplicate ID.");
            }

            if ((position.PositionType & ~roles) != 0)
            {
                throw new InvalidOperationException($"Execution position '{position.Name}' has undefined classification flags.");
            }
        }

        var intents = new HashSet<RepPositionExecutionIntent>();
        foreach (var entry in seedDto.DefaultExecutionPositions)
        {
            if (entry is null || !Enum.IsDefined(entry.Intent) || !intents.Add(entry.Intent))
            {
                throw new InvalidOperationException("Default execution positions require distinct, valid stationary intents.");
            }

            var position = seedDto.ExecutionPositions.SingleOrDefault(position => position.Id == entry.PositionId);
            if (position is null || !(entry.Intent == RepPositionExecutionIntent.Pause
                ? position.SupportsPause
                : position.SupportsIsometricHold))
            {
                throw new InvalidOperationException(
                    $"Default {entry.Intent} position '{entry.PositionId}' must belong to the movement and support that intent.");
            }
        }
    }

    private static void ValidateSeedSpecificRules(MovementSeedJsonDto seedDto)
    {
        if (seedDto.Id.HasValue &&
            seedDto.Origin != DataOrigin.BuiltIn)
        {
            throw new InvalidOperationException(
                $"Movement seed '{seedDto.Name}' has a fixed Id but is not BuiltIn. " +
                "Only built-in seed data should use stable seed ids for now.");
        }
    }

    private static void ValidateWorkTargetTypes(MovementSeedJsonDto seedDto)
    {
        if (seedDto.DefaultWorkTargetType == WorkTargetType.Unspecified)
        {
            throw new InvalidOperationException(
                "DefaultWorkTargetType must be provided.");
        }

        if (seedDto.AllowedWorkTargetTypes.Any(targetType => targetType == WorkTargetType.Unspecified))
        {
            throw new InvalidOperationException(
                "AllowedWorkTargetTypes contains an invalid Unspecified value.");
        }

        if (!seedDto.AllowedWorkTargetTypes.Contains(seedDto.DefaultWorkTargetType))
        {
            throw new InvalidOperationException(
                "AllowedWorkTargetTypes must contain DefaultWorkTargetType.");
        }
    }
}
