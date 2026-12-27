using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.WorkoutAnalysis;

public sealed class WorkoutAnalysisEffects(IManagementWorkoutsClient client, IAppLogger logger)
{
    [EffectMethod]
    public Task LoadAsync(LoadAnalysisProfiles action, IDispatcher dispatcher) =>
        Execute(action.RequestId, action.Token, client.GetAnalysisProfilesAsync,
            profiles => new AnalysisProfilesLoaded(action.RequestId, profiles), "Unable to load analyzer profiles.", dispatcher);

    [EffectMethod]
    public Task AnalyzeAsync(AnalyzeWorkoutFile action, IDispatcher dispatcher) =>
        Execute(action.RequestId, action.Token, async ct =>
        {
            using var source = new MemoryStream(action.Source);
            using var profile = action.ProfileContent is null ? null : new MemoryStream(action.ProfileContent);
            return await client.AnalyzeWorkoutSourceAsync(new FileParameter(source, action.SourceName, "application/octet-stream"),
                action.ProfileId, profile is null ? null! : new FileParameter(profile, action.ProfileName, "application/json"), ct);
        }, result => new WorkoutAnalysisCompleted(action.RequestId, result), "Unable to analyze workout source.", dispatcher);

    [EffectMethod]
    public Task ValidateAsync(ValidateAnalysisReview action, IDispatcher dispatcher) =>
        Execute(action.RequestId, action.Token, ct => client.ValidateWorkoutReviewAsync(action.Review, ct),
            result => new AnalysisReviewValidated(action.RequestId, result), "Unable to validate workout review.", dispatcher);

    [EffectMethod]
    public Task GenerateAsync(GenerateAnalysisImport action, IDispatcher dispatcher) =>
        Execute(action.RequestId, action.Token, ct => client.GenerateWorkoutReviewAsync(action.Request, ct),
            result => new AnalysisImportGenerated(action.RequestId, result), "Unable to generate Import JSON.", dispatcher);

    private Task Execute<T>(Guid id, CancellationToken token, Func<CancellationToken, Task<T>> execute,
        Func<T, object> success, string error, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(WorkoutAnalysisEffects)).ExecuteAsync(token, execute,
            result => dispatcher.Dispatch(success(result)), exception => dispatcher.Dispatch(new AnalysisOperationFailed(id,
                ApiErrorHandler.Handle(exception, new ApiErrorContext { UnexpectedFailureMessage = error }))));
}
