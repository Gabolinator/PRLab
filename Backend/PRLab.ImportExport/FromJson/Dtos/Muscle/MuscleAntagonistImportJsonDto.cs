using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;

namespace PRLab.ImportExport.FromJson.Dtos.Muscle;

public sealed record MuscleAntagonistImportJsonDto
{
    public EntityReferenceJsonDto Source { get; init; } = new();

    public EntityReferenceJsonDto Target { get; init; } = new();

    public ImportOperation Action { get; init; } = ImportOperation.Ignore;
}