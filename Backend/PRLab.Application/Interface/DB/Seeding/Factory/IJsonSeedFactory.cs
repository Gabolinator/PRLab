using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;

namespace PRLab.Application.Interface.DB.Seeding.Factory;

public interface IJsonSeedFactory<TEntity, TJsonDto>
{
    IReadOnlyList<TJsonDto> LoadSeedDtos();

    public EntityImportCandidate<TEntity> CreateImportCandidate(ImportExecutionOptions options, TJsonDto seedDto);
}