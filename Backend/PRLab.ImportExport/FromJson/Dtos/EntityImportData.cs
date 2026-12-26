using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos;

public abstract record EntityImportData
{
    public Guid? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string NameKey { get; init; } = string.Empty;
    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;
    public Guid? OwnerUserId { get; init; }
    public VisibilityScope? VisibilityScope { get; init; }
    public ImportOperation Action { get; init; } = ImportOperation.Ignore;
}
