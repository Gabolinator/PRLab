using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Models.Import;

namespace PRLab.Management.Web.Store.Import;

public sealed record InitializeImportAction(EntityType? EntityType);
public sealed record SetImportEntityAction(EntityType? EntityType);
public sealed record SetImportFileAction(EntityImportFile? File);
public sealed record SetImportModeAction(EntityImportMode Mode);
public sealed record SetImportSelectionAction(string ItemId, bool Selected);
public sealed record SelectAllImportItemsAction(bool Selected);
public sealed record PreviewImportAction(Guid RequestId, CancellationToken CancellationToken);
public sealed record CancelImportPreviewAction;
public sealed record PreviewImportSuccessAction(Guid RequestId, ImportPreview Preview);
public sealed record PreviewImportFailureAction(Guid RequestId, ApiErrorResult Error);
public sealed record ExecuteImportAction(Guid RequestId, Guid PreviewRequestId, ImmutableArray<string> SelectedIds);
public sealed record ExecuteImportSuccessAction(Guid RequestId, ImportBatch Batch);
public sealed record ExecuteImportFailureAction(Guid RequestId, ApiErrorResult Error);public sealed record AnalysisImportHandoffAction(EntityImportFile File, ImportPreview Preview, Guid RequestId);
