using MediatR;
using PRLab.Application.Results;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Provenance;

namespace PRLab.Application.Features.Workout;

public sealed record WorkoutReviewDiagnostic(Guid WorkoutId, Guid? ElementId, string Field, string Message, bool IsError, string? SourceReference = null, string? SourceText = null);

public sealed record WorkoutReviewItem(Guid Id, string Name, string? Description, EstimatedDuration? EstimatedDuration,
    IReadOnlyList<WorkoutBlockAssignmentInput> Blocks, ImportProvenance Provenance,
    DataOrigin Origin = DataOrigin.Imported, Guid? OwnerUserId = null, VisibilityScope Visibility = VisibilityScope.Private,
    Guid? UpdateTargetId = null, IReadOnlyList<WorkoutReviewDiagnostic>? PendingCorrections = null,
    IReadOnlyList<WorkoutReviewElementIdentity>? ElementIdentities = null, string? MappingError = null, string? RawFingerprint = null);

public sealed record WorkoutReviewElementIdentity(Guid Id, Guid ParentId, string Field, int Index);

public sealed record WorkoutAnalysisReview(Guid SessionId, long Revision, IReadOnlyList<WorkoutReviewItem> Workouts);
public sealed record WorkoutAnalysisResult(WorkoutAnalysisReview Review, IReadOnlyList<WorkoutReviewDiagnostic> HistoricalDiagnostics);
public sealed record WorkoutAnalysisProfileOption(string Id, string DisplayName, string? Error);
public sealed record WorkoutAnalysisProfiles(IReadOnlyList<WorkoutAnalysisProfileOption> Profiles, string? DefaultProfile,
    long MaxWorkbookBytes, long MaxProfileBytes, IReadOnlyList<string> SupportedExtensions);
public sealed record WorkoutReviewValidation(Guid SessionId, long Revision, string Digest, IReadOnlyList<WorkoutReviewDiagnostic> Diagnostics);
public sealed record WorkoutReviewGeneration(WorkoutReviewValidation Validation, string? Json, WorkoutImportPreviewResult? Preview);

public sealed record AnalyzeWorkoutSourceQuery(WorkoutImportSource Source, string? ProfileId, byte[]? ProfileContent) :
    IRequest<Result<WorkoutAnalysisResult>>;
public sealed record GetWorkoutAnalysisProfilesQuery : IRequest<Result<WorkoutAnalysisProfiles>>;
public sealed record ValidateWorkoutReviewQuery(WorkoutAnalysisReview Review) : IRequest<Result<WorkoutReviewValidation>>;
public sealed record GenerateWorkoutReviewQuery(WorkoutAnalysisReview Review, string Digest, IReadOnlyCollection<Guid> SelectedIds, bool Preview) :
    IRequest<Result<WorkoutReviewGeneration>>;

public interface IWorkoutAnalysisService
{
    Task<WorkoutAnalysisProfiles> GetProfilesAsync(CancellationToken ct);
    Task<WorkoutAnalysisResult> AnalyzeAsync(AnalyzeWorkoutSourceQuery query, PRLab.Domain.Model.Entity.User user, CancellationToken ct);
    Task<WorkoutReviewValidation> ValidateAsync(WorkoutAnalysisReview review, PRLab.Domain.Model.Entity.User user, CancellationToken ct);
    Task<WorkoutReviewGeneration> GenerateAsync(GenerateWorkoutReviewQuery query, PRLab.Domain.Model.Entity.User user, CancellationToken ct);
}



