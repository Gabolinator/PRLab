namespace PRLab.API.DTO.Management;

public sealed record EntityExportDTO(IReadOnlyCollection<Guid> EntityIds, string? Format = null);
