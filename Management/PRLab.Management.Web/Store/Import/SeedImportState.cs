using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Import;

[FeatureState]
public sealed record SeedImportState
{
    public EntityType? EntityType { get; init; }
    public SeedImportFile? File { get; init; }
    public SeedImportMode Mode { get; init; } = SeedImportMode.RespectSeedActions;
    public ImportPreview? Preview { get; init; }
    public ImportBatch? Batch { get; init; }
    public ImmutableHashSet<string> SelectedIds { get; init; } = ImmutableHashSet<string>.Empty;
    public LoadingState PreviewLoading { get; init; } = LoadingState.Initial();
    public LoadingState ExecutionLoading { get; init; } = LoadingState.Initial();
    public ApiErrorResult? Error { get; init; }

    public bool CanPreview => EntityType.HasValue && File is not null && !PreviewLoading.IsLoading && !ExecutionLoading.IsLoading;
    public bool CanExecute => CanPreview && Preview is not null && Preview.Errors.Count == 0 && SelectedIds.Count > 0;
}

public sealed record InitializeImportAction(EntityType? EntityType);
public sealed record SetImportEntityAction(EntityType? EntityType);
public sealed record SetImportFileAction(SeedImportFile? File);
public sealed record SetImportModeAction(SeedImportMode Mode);
public sealed record SetImportSelectionAction(string ItemId, bool Selected);
public sealed record SelectAllImportItemsAction(bool Selected);
public sealed record PreviewImportAction(Guid RequestId, CancellationToken CancellationToken);
public sealed record CancelImportPreviewAction;
public sealed record PreviewImportSuccessAction(Guid RequestId, ImportPreview Preview);
public sealed record PreviewImportFailureAction(Guid RequestId, ApiErrorResult Error);
public sealed record ExecuteImportAction(Guid RequestId, Guid PreviewRequestId, ImmutableArray<string> SelectedIds);
public sealed record ExecuteImportSuccessAction(Guid RequestId, ImportBatch Batch);
public sealed record ExecuteImportFailureAction(Guid RequestId, ApiErrorResult Error);
