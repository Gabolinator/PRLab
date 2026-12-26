using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;

namespace PRLab.ImportExport.FromJson.Dtos;

public sealed record EntityReferenceJsonDto
{
    public Guid? Id { get; init; }

    public string? Name { get; init; }

    public string? NameKey { get; init; }
    
    public static EntityReferenceJsonDto FromCategory(MovementCategory entity) =>
        new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
        };

    public static EntityReferenceJsonDto FromMuscle(Domain.Model.Entity.Muscle entity) =>
        new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
        };

    public static EntityReferenceJsonDto FromMovement(Domain.Model.Entity.Movement entity) =>
        new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
        };

    public static EntityReferenceJsonDto FromEquipment(Equipment entity) =>
        new()
        {
            Id = entity.Id.Value,
            Name = entity.Name,
            NameKey = entity.NameKey,
        };

    public static EntityReferenceJsonDto FromMovementEquipment(MovementEquipmentRequirement entity)
        =>
            new()
            {
                Id = entity.EquipmentId.Value,
                Name = entity.Equipment.Name,
                NameKey = entity.Equipment.NameKey,
            };
}