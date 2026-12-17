using PRLab.API.DTO.Management.SeedHistory;
using PRLab.API.Mapper.Shared;
using PRLab.Application.Models.DB.Seeding;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class SeedHistoryMapper
{
    public static partial SeedHistoryDTO ToGetDTO(SeedHistory history);
}
