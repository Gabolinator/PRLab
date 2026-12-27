using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.WorkoutAnalysis;

[FeatureState]
public sealed record WorkoutAnalysisState
{
    public WorkoutAnalysisProfiles? Profiles { get; init; }
    public WorkoutAnalysisReviewDTO? Review { get; init; }
    public IReadOnlyCollection<WorkoutReviewDiagnostic> Historical { get; init; } = [];
    public WorkoutReviewValidation? Validation { get; init; }
    public WorkoutReviewGenerationDTO? Generation { get; init; }
    public LoadingState Loading { get; init; } = LoadingState.Initial();
    public ApiErrorResult? Error { get; init; }
}

public sealed record LoadAnalysisProfiles(Guid RequestId, CancellationToken Token);
public sealed record AnalyzeWorkoutFile(Guid RequestId, string SourceName, byte[] Source, string? ProfileId,
    string? ProfileName, byte[]? ProfileContent, CancellationToken Token);
public sealed record ValidateAnalysisReview(Guid RequestId, WorkoutAnalysisReviewDTO Review, CancellationToken Token);
public sealed record GenerateAnalysisImport(Guid RequestId, GenerateWorkoutReviewDTO Request, CancellationToken Token);
public sealed record AnalysisProfilesLoaded(Guid RequestId, WorkoutAnalysisProfiles Profiles);
public sealed record WorkoutAnalysisCompleted(Guid RequestId, WorkoutAnalysisResultDTO Result);
public sealed record AnalysisReviewValidated(Guid RequestId, WorkoutReviewValidation Validation);
public sealed record AnalysisImportGenerated(Guid RequestId, WorkoutReviewGenerationDTO Generation);
public sealed record AnalysisOperationFailed(Guid RequestId, ApiErrorResult Error);
public sealed record AnalysisEdited;
public sealed record AnalysisCancelled;
public sealed record AnalysisGenerationConsumed;

public static class WorkoutAnalysisReducers
{
    [ReducerMethod]
    public static WorkoutAnalysisState Load(WorkoutAnalysisState state, LoadAnalysisProfiles action) => Start(state, action.RequestId);

    [ReducerMethod]
    public static WorkoutAnalysisState Analyze(WorkoutAnalysisState state, AnalyzeWorkoutFile action) =>
        Start(state with { Validation = null, Generation = null }, action.RequestId);

    [ReducerMethod]
    public static WorkoutAnalysisState Validate(WorkoutAnalysisState state, ValidateAnalysisReview action) =>
        Start(state with { Validation = null, Generation = null }, action.RequestId);

    [ReducerMethod]
    public static WorkoutAnalysisState Generate(WorkoutAnalysisState state, GenerateAnalysisImport action) =>
        Start(state with { Generation = null }, action.RequestId);

    [ReducerMethod]
    public static WorkoutAnalysisState ProfilesLoaded(WorkoutAnalysisState state, AnalysisProfilesLoaded action) =>
        state.Loading.IsActiveRequest(action.RequestId) ? state with { Profiles = action.Profiles, Loading = LoadingState.Success(action.RequestId) } : state;

    [ReducerMethod]
    public static WorkoutAnalysisState Analyzed(WorkoutAnalysisState state, WorkoutAnalysisCompleted action) =>
        state.Loading.IsActiveRequest(action.RequestId) ? state with
        {
            Review = action.Result.Review, Historical = action.Result.HistoricalDiagnostics.ToArray(),
            Validation = null, Generation = null, Loading = LoadingState.Success(action.RequestId)
        } : state;

    [ReducerMethod]
    public static WorkoutAnalysisState Validated(WorkoutAnalysisState state, AnalysisReviewValidated action) =>
        Current(state, action.RequestId, action.Validation) ? state with
        { Validation = action.Validation, Loading = LoadingState.Success(action.RequestId) } : state;

    [ReducerMethod]
    public static WorkoutAnalysisState Generated(WorkoutAnalysisState state, AnalysisImportGenerated action) =>
        Current(state, action.RequestId, action.Generation.Validation) ? state with
        { Generation = action.Generation, Validation = action.Generation.Validation, Loading = LoadingState.Success(action.RequestId) } : state;

    [ReducerMethod]
    public static WorkoutAnalysisState Failed(WorkoutAnalysisState state, AnalysisOperationFailed action) =>
        state.Loading.IsActiveRequest(action.RequestId) ? state with
        { Error = action.Error, Loading = LoadingState.Failure(action.RequestId, action.Error.Message) } : state;

    [ReducerMethod]
    public static WorkoutAnalysisState Edited(WorkoutAnalysisState state, AnalysisEdited action) =>
        state.Review is null ? state : state with
        {
            Review = new WorkoutAnalysisReviewDTO
            {
                SessionId = state.Review.SessionId, Revision = state.Review.Revision + 1, Workouts = state.Review.Workouts
            },
            Validation = null, Generation = null, Loading = LoadingState.Initial(), Error = null
        };

    [ReducerMethod]
    public static WorkoutAnalysisState Cancelled(WorkoutAnalysisState state, AnalysisCancelled action) =>
        state with { Loading = LoadingState.Initial(), Generation = null };

    [ReducerMethod]
    public static WorkoutAnalysisState Consumed(WorkoutAnalysisState state, AnalysisGenerationConsumed action) =>
        state with { Generation = null };

    private static WorkoutAnalysisState Start(WorkoutAnalysisState state, Guid id) =>
        state with { Loading = LoadingState.Loading(id), Error = null };

    private static bool Current(WorkoutAnalysisState state, Guid requestId, WorkoutReviewValidation result) =>
        state.Loading.IsActiveRequest(requestId) && state.Review?.SessionId == result.SessionId && state.Review.Revision == result.Revision;
}
