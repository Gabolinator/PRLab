using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.FromJson.Relations.Interface;

namespace PRLab.ImportExport.FromJson.Relations;

public sealed class MovementImportRelationResolver : IMovementImportRelationResolver
{
    public void ApplyRelations(
        Movement movement,
        MovementImportJsonDto seedDto,
        MovementSeedCatalogs catalogs,
        User seedUser,
        ImportExecutionOptions options,
        bool includeVariant = false)
    {
        foreach (var requirement in seedDto.EquipmentRequirements)
        {
            if (string.IsNullOrWhiteSpace(requirement.GroupKey))
            {
                throw new InvalidOperationException(
                    $"Movement seed '{seedDto.Name}' has equipment requirement with empty GroupKey.");
            }

            if (requirement.Options.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Movement seed '{seedDto.Name}' has equipment requirement group '{requirement.GroupKey}' with no options.");
            }

            foreach (var equipmentRef in requirement.Options)
            {
                var equipment = ResolveEquipment(
                    options,
                    equipmentRef,
                    catalogs.Equipment);

                if (requirement.Kind == EquipmentRequirementKind.Optional)
                {
                    movement.AddOptionalEquipment(
                        equipment.Id,
                        requirement.GroupKey,
                        seedUser);
                }
                else
                {
                    movement.AddRequiredEquipmentOption(
                        equipment.Id,
                        requirement.GroupKey,
                        seedUser);
                }
            }
        }

        foreach (var muscleRef in seedDto.Muscles)
        {
            var muscle = ResolveMuscle(
                options,
                muscleRef,
                catalogs.Muscle);

            movement.AddMuscle(
                muscle.Id,
                muscleRef.Role,
                seedUser);
        }

        foreach (var pattern in seedDto.Patterns.Distinct())
        {
            movement.AddPattern(
                pattern,
                seedUser);
        }

        if (seedDto.PrimaryPattern.HasValue)
        {
            movement.SetPrimaryPattern(
                seedDto.PrimaryPattern.Value,
                seedUser);
        }
        else
        {
            movement.AutoResolvePrimaryPattern(seedUser);
        }

        if (includeVariant && seedDto.VariantOf is not null)
        {
            if (catalogs.Movement is null)
            {
                throw new InvalidOperationException(
                    $"Movement seed '{seedDto.Name}' has VariantOf, but no MovementSeedCatalog was provided.");
            }

            var parentMovement = ResolveMovement(
                options,
                seedDto.VariantOf,
                catalogs.Movement);

            movement.MakeVariantOf(
                parentMovement.Id,
                seedUser);
        }
    }

    private static Equipment ResolveEquipment(
    ImportExecutionOptions options,
    EntityReferenceJsonDto reference,
    EquipmentSeedCatalog equipmentCatalog)
{
    return equipmentCatalog.ResolveReference(reference.Id is { } id ? EquipmentId.FromGuid(id) : null,
        reference.NameKey, reference.Name, options.IgnoreReferenceIds);
}

private static Muscle ResolveMuscle(
    ImportExecutionOptions options,
    MovementMuscleImportJsonDto reference,
    MuscleSeedCatalog muscleCatalog)
{
    return muscleCatalog.ResolveReference(reference.Id is { } id ? MuscleId.FromGuid(id) : null,
        reference.NameKey, reference.Name, options.IgnoreReferenceIds);
}

private static Movement ResolveMovement(
    ImportExecutionOptions options,
    EntityReferenceJsonDto reference,
    MovementSeedCatalog movementCatalog)
{
    return movementCatalog.ResolveReference(reference.Id is { } id ? MovementId.FromGuid(id) : null,
        reference.NameKey, reference.Name, options.IgnoreReferenceIds);
}
}