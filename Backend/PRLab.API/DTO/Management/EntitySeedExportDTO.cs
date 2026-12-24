namespace PRLab.API.DTO.Management;

public sealed record EntitySeedExportDTO(IReadOnlyCollection<Guid> EntityIds);
