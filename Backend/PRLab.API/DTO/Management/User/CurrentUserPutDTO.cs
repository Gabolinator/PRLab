using System.ComponentModel.DataAnnotations;

namespace PRLab.API.DTO.Management.User;

public sealed record CurrentUserPutDTO
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public required string Name { get; init; }
}