using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.WorkoutAnalysis;

namespace PRLab.Management.Web.Tests.Store;

public sealed class WorkoutAnalysisReducersTests
{
    [Fact]
    public void EditsInvalidateValidationAndRejectDelayedResponses()
    {
        var session = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var review = new WorkoutAnalysisReviewDTO { SessionId = session, Revision = 2, Workouts = [] };
        var state = new WorkoutAnalysisState { Review = review };
        state = WorkoutAnalysisReducers.Validate(state, new ValidateAnalysisReview(requestId, review, default));

        var edited = WorkoutAnalysisReducers.Edited(state, new AnalysisEdited());
        edited.Review!.Revision.Should().Be(3);
        var stale = new WorkoutReviewValidation { SessionId = session, Revision = 2, Digest = "old", Diagnostics = [] };
        WorkoutAnalysisReducers.Validated(edited, new AnalysisReviewValidated(requestId, stale)).Should().BeSameAs(edited);

        var freshId = Guid.NewGuid();
        var validating = WorkoutAnalysisReducers.Validate(edited, new ValidateAnalysisReview(freshId, edited.Review, default));
        var current = new WorkoutReviewValidation { SessionId = session, Revision = 3, Digest = "current", Diagnostics = [] };
        var validated = WorkoutAnalysisReducers.Validated(validating, new AnalysisReviewValidated(freshId, current));
        validated.Validation.Should().BeSameAs(current);

        var generating = WorkoutAnalysisReducers.Generate(validated, new GenerateAnalysisImport(Guid.NewGuid(),
            new GenerateWorkoutReviewDTO { Review = edited.Review, Digest = current.Digest, SelectedIds = [] }, default));
        var cancelled = WorkoutAnalysisReducers.Cancelled(generating, new AnalysisCancelled());
        cancelled.Loading.IsLoading.Should().BeFalse();
        cancelled.Generation.Should().BeNull();
    }
}
