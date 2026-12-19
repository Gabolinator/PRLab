using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.API.DTO.Management.Muscle;


public record MusclePutDTO
{
    [StringLength(150, MinimumLength = 2)]
    public string? Name { get; set; }

    [StringLength(256)]
    public string? LatinName { get; set; }
    
    [EnumDataType(typeof(BodySection))]
    public BodySection? BodySection { get; set; } = null;
    
    public DescriptionPutDTO? Description { get; set; } = null;

    public IReadOnlyList<MuscleFunctionInputDTO>? Functions { get; init; }

    public IReadOnlyList<Guid>? AntagonistIds { get; init; }
}
