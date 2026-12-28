using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Workout;

public sealed record FormatWorkoutViewRequested(Guid RequestId, Guid? WorkoutId, WorkoutReviewItemDTO? Review,
    string Format, CancellationToken Token, WorkoutDraftDTO? Draft = null);
public sealed record WorkoutViewFormatted(Guid RequestId, string Content);
public sealed record WorkoutViewFormattingFailed(Guid RequestId, ApiErrorResult Error);

public sealed class WorkoutFormattedViewEffects(IManagementWorkoutsClient client, IAppLogger logger)
{
    [EffectMethod]
    public Task FormatAsync(FormatWorkoutViewRequested action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(WorkoutFormattedViewEffects)).ExecuteAsync(action.Token,
            async ct =>
            {
                if (action.Draft is { } draft)
                {
                    var result = await client.FormatWorkoutDraftAsync(new FormatWorkoutDraftDTO
                    {
                        Workout = draft,
                        Format = action.Format
                    }, ct);
                    return result.Content;
                }

                if (action.Review is { } review)
                {
                    var result = await client.FormatWorkoutReviewAsync(new FormatWorkoutReviewDTO
                    {
                        Workout = review,
                        Format = action.Format
                    }, ct);
                    return result.Content;
                }

                using var file = await client.ExportWorkoutAsync(new EntityExportDTO
                {
                    EntityIds = [action.WorkoutId!.Value],
                    Format = action.Format
                }, ct);
                using var reader = new StreamReader(file.Stream);
                return await reader.ReadToEndAsync(ct);
            },
            content => dispatcher.Dispatch(new WorkoutViewFormatted(action.RequestId, content)),
            exception => dispatcher.Dispatch(new WorkoutViewFormattingFailed(action.RequestId,
                ApiErrorHandler.Handle(exception, new ApiErrorContext
                {
                    ValidationFailedMessage = "Unable to format the workout. Check the fields in Structured view.",
                    UnexpectedFailureMessage = "Unable to format the workout. Try again."
                }))));
}
