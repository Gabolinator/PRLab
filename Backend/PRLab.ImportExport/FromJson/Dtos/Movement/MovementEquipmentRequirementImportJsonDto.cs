using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.ImportExport.FromJson.Dtos;

public sealed record MovementEquipmentRequirementImportJsonDto
{
    public string GroupKey { get; init; } = string.Empty;

    public EquipmentRequirementKind Kind { get; init; }

    public IReadOnlyList<EntityReferenceJsonDto> Options { get; init; } = [];
    
}