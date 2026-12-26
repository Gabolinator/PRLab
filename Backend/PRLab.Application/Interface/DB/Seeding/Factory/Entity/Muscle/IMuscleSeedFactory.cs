using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;

namespace PRLab.Application.Interface.DB.Seeding.Factory.Entity.Muscle;

public interface IMuscleSeedFactory
{
    public IReadOnlyList<EntityImportCandidate<Domain.Model.Entity.Muscle>> CreateInitialData(SeedExecutionOptions options);
}