using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Muscle;

public sealed record MuscleImportTranslation(string LanguageCode, string Content);

public sealed record MuscleImportValues(
    Guid? Id, string Name, string NameKey, string? Description,
    string? LatinName, BodySection BodySection, IReadOnlyList<string> Aliases, IReadOnlyList<string> Functions, IReadOnlyList<string> Antagonists,
    IReadOnlyList<MuscleImportTranslation> Translations);

public sealed record MuscleImportEntry(
    string ItemId, int Index, string SourceJson, MuscleImportValues? Input,
    SeedAction? EffectiveAction, ImportItemStatus Status, MuscleImportValues? Existing,
    MuscleImportValues? Resolved, IReadOnlyList<string> ChangedFields, IReadOnlyList<string> Errors);

public sealed record MuscleImportPreviewResult(IReadOnlyList<MuscleImportEntry> Items, IReadOnlyList<string> Errors);
public sealed record MuscleImportBatchResult(bool Committed, IReadOnlyList<MuscleImportEntry> Items, IReadOnlyList<string> Errors);

public sealed record PreviewMuscleImportQuery(string Json, SeedImportMode Mode)
    : IRequest<Result<MuscleImportPreviewResult>>;

public sealed record ExecuteMuscleImportCommand(string Json, SeedImportMode Mode, IReadOnlyCollection<string> SelectedItemIds)
    : IRequest<Result<MuscleImportBatchResult>>;

public interface IMuscleImportService
{
    Task<MuscleImportPreviewResult> PreviewAsync(string json, SeedExecutionOptions options, CancellationToken ct);
    Task<MuscleImportBatchResult> ExecuteAsync(string json, SeedExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct);
}
