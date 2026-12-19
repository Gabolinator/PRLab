using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Tests.Store.MovementCategory;

public sealed class MovementCategoryReducerTests
{
    [Fact]
    public void Visibility_WhenDetailsAndSubmissionOverlap_ShouldPreserveConfirmedScope()
    {
        var category = new MovementCategoryGetDTO { Id = Guid.NewGuid(), Visibility = VisibilityScope.Private };
        var initial = new MovementCategoryState
        {
            Items = [category],
            ListLoadingState = LoadingState.Success(Guid.NewGuid())
        };
        var details = new LoadMovementCategoryDetailsAction(category.Id);
        var submission = new UpdateMovementCategoryAction(Guid.NewGuid(), category.Id, new MovementCategoryPutDTO());
        var visibility = new ChangeMovementCategoryVisibilityAction(category.Id, VisibilityScope.Public);

        var state = MovementCategoryReducers.ReduceLoadMovementCategoryDetails(initial, details);
        state = MovementCategoryReducers.ReduceUpdateMovementCategory(state, submission);
        state = MovementCategoryReducers.ReduceChangeVisibility(state, visibility);
        state = MovementCategoryReducers.ReduceChangeVisibilitySuccess(state, new(visibility.RequestId, category.Id, visibility.Visibility));

        // A subsequent failed request must retain the previous confirmed scope and request correlations.
        var retry = new ChangeMovementCategoryVisibilityAction(category.Id, VisibilityScope.Shared);
        state = MovementCategoryReducers.ReduceChangeVisibility(state, retry);
        state = MovementCategoryReducers.ReduceChangeVisibilityFailure(state, new(retry.RequestId, category.Id, new ApiErrorResult("Failed")));
        state.VisibilityOperations[category.Id].LoadingState.Should().Be(LoadingState.Failure(retry.RequestId, "Failed", isLoaded: true));
        MovementCategoryReducers.ReduceChangeVisibilitySuccess(state, new(retry.RequestId, category.Id, retry.Visibility)).Should().BeSameAs(state);

        state = MovementCategoryReducers.ReduceLoadMovementCategoryDetailsSuccess(state, new(details.RequestId, category));
        state = MovementCategoryReducers.ReduceMovementCategorySubmissionSuccess(state, new(submission.RequestId, category));

        state.Items.Should().ContainSingle().Which.Visibility.Should().Be(VisibilityScope.Public);
        state.Details!.Visibility.Should().Be(VisibilityScope.Public);
        state.DetailsLoadingState.Should().Be(LoadingState.Success(details.RequestId));
        state.SubmissionLoadingState.Should().Be(LoadingState.Success(submission.RequestId));
        initial.Items[0].Visibility.Should().Be(VisibilityScope.Private);
        initial.VisibilityOperations.Should().BeEmpty();
    }
}
