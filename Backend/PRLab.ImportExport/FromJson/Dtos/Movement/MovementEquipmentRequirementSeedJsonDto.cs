using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.ImportExport.FromJson.Dtos;

public sealed record MovementEquipmentRequirementSeedJsonDto
{
    public string GroupKey { get; init; } = string.Empty;

    public EquipmentRequirementKind Kind { get; init; }

    public IReadOnlyList<SeedEntityReferenceJsonDto> Options { get; init; } = [];
    
}