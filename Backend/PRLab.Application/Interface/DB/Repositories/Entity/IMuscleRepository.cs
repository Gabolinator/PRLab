using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Interface.DB.Repositories.Entity;

public interface IMuscleRepository
{
    Task<IReadOnlyList<Muscle>> ListAsync(CancellationToken ct);

    Task<IReadOnlyList<Muscle>> ListByAnyFunctionsAsync(
        IReadOnlyList<MuscleFunction> functions,
        IReadOnlyList<MuscleFunctionRole>? muscleFunctionRoles,
        CancellationToken ct);
    
    Task<IReadOnlyList<Muscle>> ListByAllFunctionsAsync(
        IReadOnlyList<MuscleFunction> functions,
        IReadOnlyList<MuscleFunctionRole>? muscleFunctionRoles,
        CancellationToken ct);
    
    Task<Muscle?> GetByIdAsync(MuscleId id, CancellationToken ct);

    Task<Muscle?> GetByNameAsync(string name, CancellationToken ct);

    Task<Muscle> CreateAsync(Muscle muscle, CancellationToken ct);

    Task<Muscle> UpdateAsync(Muscle muscle, CancellationToken ct);

    Task<bool> ExistsAsync(MuscleId id, CancellationToken ct);

    Task<bool> HasDependenciesAsync(MuscleId id, CancellationToken ct);

    Task<bool> AllExistAsync(
        IReadOnlyCollection<MuscleId> ids,
        CancellationToken ct);

    Task<Muscle> UpdateAntagonistsAsync(
        MuscleId id,
        IReadOnlyCollection<MuscleId> antagonistIds,
        CancellationToken ct);
    
    Task<Muscle?> GetTrackedByIdAsync(
        MuscleId id,
        CancellationToken ct);
    
    Task<bool> NameExistsAsync(
        string name,
        MuscleId? excludedMuscleId,
        CancellationToken ct);
}
