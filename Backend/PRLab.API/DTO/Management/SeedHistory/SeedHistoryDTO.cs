namespace PRLab.API.DTO.Management.SeedHistory;

public sealed record SeedHistoryDTO(Guid Id, string Name, string Version, DateTimeOffset AppliedAtUtc);
