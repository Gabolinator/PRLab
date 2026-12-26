using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.Import;

internal static class ImportLoadReferenceValidator
{
    public static async Task ValidateAsync(PRLabPgDBContext db, IReadOnlyCollection<LoadReference> references, CancellationToken ct)
    {
        foreach (var id in references.Select(reference => reference.ExerciseId).OfType<ExerciseId>().Distinct())
        {
            if (!await db.Exercises.AnyAsync(exercise => exercise.Id == id && !exercise.Audit.IsDeleted, ct))
                throw new ArgumentException($"Referenced load exercise '{id}' was not found.");
        }
        foreach (var id in references.Select(reference => reference.MovementId).OfType<MovementId>().Distinct())
        {
            if (!await db.Movements.AnyAsync(movement => movement.Id == id && !movement.Audit.IsDeleted, ct))
                throw new ArgumentException($"Referenced load movement '{id}' was not found.");
        }
    }
}
