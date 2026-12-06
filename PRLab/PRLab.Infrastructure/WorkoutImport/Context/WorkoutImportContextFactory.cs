using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Domain.Utilities.Interface;
using PRLab.Domain.Model.Entity;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Reference;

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

        var userId =
            currentUserService.GetRequiredUserId();

        var catalogs = await catalogProvider.GetAsync(ct);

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

        return new WorkoutImportContext
        {
            UserId = userId,
            Profile = profile,
            Exercises = exerciseReferences,
            Equipment = equipmentReferences,
            Catalogs = catalogs
        };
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