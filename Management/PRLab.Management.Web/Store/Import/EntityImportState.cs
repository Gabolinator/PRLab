using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Import;

[FeatureState]
public sealed record EntityImportState
{
    public EntityType? EntityType { get; init; }
    public EntityImportFile? File { get; init; }
    public EntityImportMode Mode { get; init; } = EntityImportMode.RespectDocumentOperations;
    public ImportPreview? Preview { get; init; }
    public ImportBatch? Batch { get; init; }
    public ImmutableHashSet<string> SelectedIds { get; init; } = ImmutableHashSet<string>.Empty;
    public LoadingState PreviewLoading { get; init; } = LoadingState.Initial();
    public LoadingState ExecutionLoading { get; init; } = LoadingState.Initial();
    public ApiErrorResult? Error { get; init; }

    public bool CanPreview => EntityType.HasValue && File is not null && !PreviewLoading.IsLoading && !ExecutionLoading.IsLoading;
    public bool CanExecute => CanPreview && Preview is not null && Preview.Errors.Count == 0 && SelectedIds.Count > 0;
}