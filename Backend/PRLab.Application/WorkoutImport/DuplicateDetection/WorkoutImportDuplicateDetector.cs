using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.WorkoutFingerprinting;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.WorkoutImport.DuplicateDetection;

public sealed class WorkoutImportDuplicateDetector(
    IWorkoutRepository repository,
    IWorkoutFingerprintService fingerprints) : IWorkoutImportDuplicateDetector
{
    public async Task<WorkoutId?> FindDuplicateAsync(Workout workout, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(workout);
        ct.ThrowIfCancellationRequested();
        if (workout.Ownership.OwnerUserId is not { } owner || workout.Provenance?.SourceItemDate is not { } sourceDate)
        {
            return null;
        }

        var candidates = await repository.ListImportedBySourceDateAsync(owner, sourceDate, ct);
        if (candidates.Count == 0)
        {
            return null;
        }

        var fingerprint = fingerprints.CalculateFingerprint(workout);
        foreach (var candidate in candidates.OrderBy(candidate => candidate.Id.Value))
        {
            ct.ThrowIfCancellationRequested();
            if (string.Equals(fingerprint, fingerprints.CalculateFingerprint(candidate), StringComparison.Ordinal))
            {
                return candidate.Id;
            }
        }

        return null;
    }
}
