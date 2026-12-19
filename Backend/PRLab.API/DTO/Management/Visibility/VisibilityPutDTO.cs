using System.ComponentModel.DataAnnotations;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Visibility;

public sealed record VisibilityPutDTO
{
    [Required]
    public required VisibilityScope VisibilityScope { get; init; }
}
