using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Infrastructure.WorkoutImport.Context;

public sealed class WorkoutImportContextFactory(
    IWorkoutImportCatalogProvider catalogProvider,
    ICurrentUserService currentUserService,
    IWorkoutImportProfileProvider profileProvider,
    IAppLogger logger)
    : IWorkoutImportContextFactory
{
    public async Task<WorkoutImportContext> CreateAsync(
        string? profileName = null,
        CancellationToken ct = default)
    {
        var profile = await profileProvider.GetAsync(
            profileName,
            ct);

        return await CreateAsync(profile, ct);
    }

    public async Task<WorkoutImportContext> CreateAsync(WorkoutImportProfile profile, CancellationToken ct = default, bool allowUnresolvedMappings = false)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var userId =
            currentUserService.GetRequiredUserId();

        var catalogs = await catalogProvider.GetAsync(ct, profile.Execution.PositionMappings.Keys.ToArray());

        var exercises = catalogs.Exercises.GetAll();
        var equipment = catalogs.Equipment.GetAll();

        logger.Log(
            nameof(WorkoutImportContextFactory),
            $"Retrieved exercises: {exercises.Count}");

        logger.Log(
            nameof(WorkoutImportContextFactory),
            $"Retrieved equipment: {equipment.Count}");

        var exerciseReferences =
            exercises
                .Select(CreateExerciseReference)
                .ToList();

        var equipmentReferences =
            equipment
                .Select(CreateEquipmentReference)
                .ToList();

        var unresolvedMappings = new List<string>();
        return new WorkoutImportContext
        {
            UserId = userId,
            Profile = profile,
            UnresolvedCatalogMappings = unresolvedMappings,
            Exercises = exerciseReferences,
            Equipment = equipmentReferences,
            Catalogs = profile.Execution.PositionMappings.Count == 0
                ? catalogs
                : catalogs with { ExecutionPositions = ResolveExecutionPositions(profile.Execution, catalogs.PositionMappingMovements, allowUnresolvedMappings, unresolvedMappings) }
        };
    }

    private static IReadOnlyDictionary<(MovementId, string), MovementExecutionPositionId> ResolveExecutionPositions(
        WorkoutImportExecutionProfile execution,
        IReadOnlyList<Movement> catalogMovements, bool allowUnresolvedMappings, List<string> unresolvedMappings)
    {
        var movements = catalogMovements.ToLookup(movement => movement.NameKey);
        var positions = new Dictionary<(MovementId, string), MovementExecutionPositionId>();
        foreach (var (movementName, selectors) in execution.PositionMappings)
        {
            var candidates = movements[FormatingUtilities.NormalizeNameKey(movementName)].ToArray();
            if (candidates is not [var movement])
            {
                if (allowUnresolvedMappings)
                {
                    unresolvedMappings.Add($"Unresolved catalog movement '{movementName}' in profile execution mappings.");
                    continue;
                }
                throw new WorkoutImportInterpretationException(
                    $"Execution position mappings require a unique catalog movement named '{movementName}'.");
            }

            foreach (var (selector, name) in selectors)
            {
                var matches = movement.ExecutionPositions
                    .Where(position => position.NameKey == FormatingUtilities.NormalizeNameKey(name))
                    .ToArray();
                if (matches is not [var position] ||
                    !positions.TryAdd((movement.Id, FormatingUtilities.NormalizeNameKey(selector)), position.Id))
                {
                    if (allowUnresolvedMappings)
                    {
                        unresolvedMappings.Add($"Unresolved catalog position '{name}' on movement '{movementName}' for selector '{selector}'.");
                        continue;
                    }
                    throw new WorkoutImportInterpretationException(
                        $"Invalid or ambiguous execution position mapping '{selector}' to '{name}' on '{movementName}'.");
                }
            }
        }

        return positions;
    }
    
    private static WorkoutImportExerciseReference CreateExerciseReference(Exercise exercise)
    {
        var movements =
            exercise.Steps
                .Select(step => step.Movement)
                .DistinctBy(movement => movement.Id)
                .ToList();

        var defaults =
            movements
                .Select(movement => movement.DefaultWorkTargetType)
                .Distinct()
                .ToList();
        var allowedTypes =
            movements
                .Select(movement => movement.AllowedWorkTargets
                    .Select(target => target.TargetType)
                    .Append(movement.DefaultWorkTargetType))
                .ToList();
        var sharedTypes = allowedTypes.Count == 0
            ? null
            : allowedTypes
                .Aggregate((shared, next) => shared.Intersect(next))
                .Distinct()
                .ToArray();

        var declaredLoadTypes =
            movements
                .Select(movement => movement.AllowedLoadTargetTypes)
                .Where(types => types.Count > 0)
                .Select(types => types.AsEnumerable())
                .ToList();
        // A movement with no declaration cannot rule out a load type.
        var sharedLoadTypes = declaredLoadTypes.Count == 0
            ? null
            : declaredLoadTypes.Aggregate((shared, next) => shared.Intersect(next)).ToArray();

        var singleMovement = exercise.Steps.Count == 1 ? movements.Single() : null;
        return new WorkoutImportExerciseReference
        {
            Id = exercise.Id,
            Name = exercise.Name,
            NameKey = exercise.NameKey,
            SingleMovementFamilyId = singleMovement is null ? null : singleMovement.VariantOfId ?? singleMovement.Id,
            SingleMovementTechnique = singleMovement?.Technique,
            SingleMovementLaterality = singleMovement?.Laterality,
            Aliases = exercise.Aliases.Select(relation => relation.Alias.Value).ToArray(),
            DefaultWorkTargetType = defaults.Count == 1 ? defaults[0] : null,
            AllowedWorkTargetTypes = sharedTypes,
            AllowedLoadTargetTypes = sharedLoadTypes,
            EquipmentIds = movements
                .SelectMany(movement => movement.EquipmentRequirements)
                .Select(requirement => requirement.EquipmentId)
                .Distinct()
                .ToArray()
        };
    }

    private static WorkoutImportEquipmentReference CreateEquipmentReference(Equipment equipment)
    {
        var aliases = equipment.Aliases.Select(relation => relation.Alias.Value).ToArray();

        return new WorkoutImportEquipmentReference
        {
            Id = equipment.Id,
            Name = equipment.Name,
            NameKey = equipment.NameKey,
            Aliases = aliases,
            SupportedConfigurationTypes = equipment.SupportedConfigurationTypes.ToArray()
        };
    }
}
