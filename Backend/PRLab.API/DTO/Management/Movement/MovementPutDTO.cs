using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Movement;

public sealed record MovementPutDTO
{
    public required string Name { get; init; }

    public required MovementCategoryId MovementCategoryId { get; init; }

    public DescriptionPutDTO? Description { get; init; }

    public required WorkTargetType DefaultWorkTargetType { get; init; }

    public IReadOnlyList<WorkTargetType> AllowedWorkTargetTypes { get; init; } = [];

    public IReadOnlyList<MovementEquipmentRequirementPutDTO> EquipmentRequirements { get; init; } = [];

    public IReadOnlyList<MovementMusclePutDTO> Muscles { get; init; } = [];

    public MovementPattern? PrimaryPattern { get; init; }

    public IReadOnlyList<MovementPattern> Patterns { get; init; } = [];
    
    public MovementLaterality? Laterality { get; init; }

    private MovementTechnique? technique;

    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(MovementTechnique))]
    public MovementTechnique? Technique
    {
        get => technique;
        init
        {
            technique = value;
            WasTechniqueProvided = true;
        }
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool WasTechniqueProvided { get; private set; }

    public MovementId? VariantOfMovementId { get; init; }
}