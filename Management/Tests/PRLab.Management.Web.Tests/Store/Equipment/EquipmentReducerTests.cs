using FluentAssertions;
using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Store.Equipment;

public sealed class EquipmentReducerTests
{
    [Fact]
    public void Visibility_WhenRequestsOverlap_ShouldPreserveConfirmedScopeAndIgnoreStaleCompletions()
    {
        var equipment = new EquipmentGetDTO { Id = Guid.NewGuid(), Visibility = VisibilityScope.Private };
        var other = new EquipmentGetDTO { Id = Guid.NewGuid(), Visibility = VisibilityScope.Private };
        var state = new EquipmentState { Items = [equipment, other], Details = equipment, DetailsId = equipment.Id };
        var list = new LoadEquipmentAction();
        state = EquipmentReducers.ReduceLoadEquipment(state, list);
        var request = new ChangeEquipmentVisibilityAction(equipment.Id, VisibilityScope.Public);
        var secondRow = new ChangeEquipmentVisibilityAction(other.Id, VisibilityScope.Shared);
        state = EquipmentReducers.ReduceChangeVisibility(state, request);
        state = EquipmentReducers.ReduceChangeVisibility(state, secondRow);
        EquipmentReducers.ReduceChangeVisibility(state, new(equipment.Id, VisibilityScope.Shared)).Should().BeSameAs(state);
        EquipmentReducers.ReduceChangeVisibilitySuccess(state, new(Guid.NewGuid(), equipment.Id, VisibilityScope.Shared)).Should().BeSameAs(state);

        var confirmed = EquipmentReducers.ReduceChangeVisibilitySuccess(state, new(request.RequestId, equipment.Id, VisibilityScope.Public));
        confirmed.Details!.Visibility.Should().Be(VisibilityScope.Public);
        confirmed.Items[0].Visibility.Should().Be(VisibilityScope.Public);
        equipment.Visibility.Should().Be(VisibilityScope.Private);
        confirmed.VisibilityOperations[other.Id].LoadingState.IsLoading.Should().BeTrue();
        var refreshed = EquipmentReducers.ReduceLoadEquipmentSuccess(confirmed, new(list.RequestId, [equipment, other]));
        refreshed.Items[0].Visibility.Should().Be(VisibilityScope.Public);
        var failed = EquipmentReducers.ReduceChangeVisibilityFailure(refreshed, new(secondRow.RequestId, other.Id, new ApiErrorResult("Failed")));
        failed.Items[1].Visibility.Should().Be(VisibilityScope.Private);
        failed.VisibilityOperations[other.Id].LoadingState.ErrorMessage.Should().Be("Failed");
        EquipmentReducers.ReduceChangeVisibilitySuccess(failed, new(secondRow.RequestId, other.Id, VisibilityScope.Shared)).Should().BeSameAs(failed);
    }
    [Fact]
    public void ReduceLoadEquipment_WhenCollectionIsUnloaded_ShouldStartRequest()
    {
        var initial = new EquipmentState();
        var action = new LoadEquipmentAction();

        var state = EquipmentReducers.ReduceLoadEquipment(initial, action);

        state.ListLoadingState.Should().Be(LoadingState.Loading(action.RequestId));
        state.Items.Should().BeEmpty();
        initial.ListLoadingState.Should().Be(LoadingState.Initial());
    }

    [Fact]
    public void ReduceLoadEquipment_WhenAlreadyLoading_ShouldIgnoreAnotherRequest()
    {
        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(new EquipmentState(), action);

        EquipmentReducers.ReduceLoadEquipment(loading, new LoadEquipmentAction()).Should().BeSameAs(loading);
        EquipmentReducers.ReduceLoadEquipment(loading, action).Should().BeSameAs(loading);
    }

    [Fact]
    public void ReduceLoadEquipmentSuccess_WhenCollectionIsEmpty_ShouldMarkResourceLoaded()
    {
        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(new EquipmentState(), action);

        var state = EquipmentReducers.ReduceLoadEquipmentSuccess(loading, new LoadEquipmentSuccessAction(action.RequestId, []));

        state.ListLoadingState.Should().Be(LoadingState.Success(action.RequestId));
        state.Items.Should().BeEmpty();
        EquipmentReducers.ReduceLoadEquipment(state, action).Should().BeSameAs(state);
    }

    [Fact]
    public void ReduceLoadEquipment_WhenPreviouslyLoaded_ShouldPreserveDataUntilSuccessfulRefresh()
    {
        var previous = new EquipmentGetDTO { Name = "Barbell" };
        var replacement = new EquipmentGetDTO { Name = "Dumbbell" };
        var initial = new EquipmentState();
        var load = new LoadEquipmentAction();
        var loaded = EquipmentReducers.ReduceLoadEquipmentSuccess(
            EquipmentReducers.ReduceLoadEquipment(initial, load),
            new LoadEquipmentSuccessAction(load.RequestId, [previous]));
        var refresh = new LoadEquipmentAction();

        var refreshing = EquipmentReducers.ReduceLoadEquipment(loaded, refresh);
        var refreshed = EquipmentReducers.ReduceLoadEquipmentSuccess(
            refreshing,
            new LoadEquipmentSuccessAction(refresh.RequestId, [replacement]));

        refreshing.Items.Should().ContainSingle().Which.Should().BeSameAs(previous);
        refreshing.ListLoadingState.Should().Be(LoadingState.Loading(refresh.RequestId, true));
        refreshed.Items.Should().ContainSingle().Which.Should().BeSameAs(replacement);
        refreshed.ListLoadingState.Should().Be(LoadingState.Success(refresh.RequestId));
        loaded.Items.Should().ContainSingle().Which.Should().BeSameAs(previous);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReduceLoadEquipmentFailure_WhenRequestFails_ShouldPreservePreviouslyLoadedState(bool previouslyLoaded)
    {
        var initial = new EquipmentState();
        if (previouslyLoaded)
        {
            initial = initial with
            {
                Items = [new EquipmentGetDTO { Name = "Barbell" }],
                ListLoadingState = LoadingState.Success(Guid.NewGuid())
            };
        }

        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(initial, action);
        var failed = EquipmentReducers.ReduceLoadEquipmentFailure(
            loading,
            new LoadEquipmentFailureAction(action.RequestId, new ApiErrorResult("Failed.")));

        failed.Items.Should().Equal(initial.Items);
        failed.ListLoadingState.Should().Be(LoadingState.Failure(action.RequestId, "Failed.", previouslyLoaded));
        EquipmentReducers.ReduceLoadEquipment(failed, action).Should().BeSameAs(failed);
    }

    [Fact]
    public void ReduceLoadEquipmentCompletion_WhenRequestIsOutdated_ShouldIgnoreSuccessAndFailure()
    {
        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(new EquipmentState(), action);
        var staleRequest = Guid.NewGuid();

        EquipmentReducers.ReduceLoadEquipmentSuccess(loading, new LoadEquipmentSuccessAction(staleRequest, [])).Should().BeSameAs(loading);
        EquipmentReducers.ReduceLoadEquipmentFailure(loading, new LoadEquipmentFailureAction(staleRequest, new ApiErrorResult("Stale."))).Should().BeSameAs(loading);
    }

    [Fact]
    public void Details_WhenNewRequestStarts_ShouldIgnorePreviousCompletionAndHandleFailure()
    {
        var first = new LoadEquipmentDetailsAction(Guid.NewGuid());
        var second = new LoadEquipmentDetailsAction(Guid.NewGuid());
        var firstLoading = EquipmentReducers.ReduceLoadEquipmentDetails(new EquipmentState(), first);
        firstLoading.DetailsLoadingState.Should().Be(LoadingState.Loading(first.RequestId));
        var secondLoading = EquipmentReducers.ReduceLoadEquipmentDetails(firstLoading, second);
        secondLoading.Details.Should().BeNull();
        EquipmentReducers.ReduceLoadEquipmentDetailsSuccess(secondLoading,
            new(first.RequestId, new EquipmentGetDTO { Id = first.EquipmentId })).Should().BeSameAs(secondLoading);
        EquipmentReducers.ReduceLoadEquipmentDetailsFailure(secondLoading, new(first.RequestId, new ApiErrorResult("Old error"))).Should().BeSameAs(secondLoading);

        var result = new EquipmentGetDTO { Id = second.EquipmentId, Name = "Dumbbell" };
        var success = EquipmentReducers.ReduceLoadEquipmentDetailsSuccess(secondLoading, new(second.RequestId, result));
        success.Details.Should().BeSameAs(result);
        success.DetailsLoadingState.Should().Be(LoadingState.Success(second.RequestId));
        var next = new LoadEquipmentDetailsAction(second.EquipmentId);
        var loading = EquipmentReducers.ReduceLoadEquipmentDetails(success, next);
        var failed = EquipmentReducers.ReduceLoadEquipmentDetailsFailure(loading, new(next.RequestId, new ApiErrorResult("Not found", 404)));
        failed.Details.Should().BeNull();
        failed.DetailsLoadingState.Should().Be(LoadingState.Failure(next.RequestId, "Not found"));
    }

    [Fact]
    public void Submission_WhenCreatingAndUpdating_ShouldSynchronizeCachedListAndIgnoreOldRequests()
    {
        var existing = new EquipmentGetDTO { Id = Guid.NewGuid(), Name = "Barbell" };
        var initial = new EquipmentState { Items = [existing], ListLoadingState = LoadingState.Success(Guid.NewGuid()) };
        var create = new CreateEquipmentAction(Guid.NewGuid(), new EquipmentPostDTO { Name = "Dumbbell" });
        var creating = EquipmentReducers.ReduceCreateEquipment(initial, create);
        creating.SubmissionLoadingState.Should().Be(LoadingState.Loading(create.RequestId));
        creating.Items.Should().Equal(existing);
        creating.ListLoadingState.Should().Be(initial.ListLoadingState);
        var created = new EquipmentGetDTO { Id = Guid.NewGuid(), Name = "Dumbbell" };
        var success = EquipmentReducers.ReduceEquipmentSubmissionSuccess(creating, new(create.RequestId, created));
        success.Items.Should().Equal(existing, created);
        success.SubmissionLoadingState.Should().Be(LoadingState.Success(create.RequestId));

        var update = new UpdateEquipmentAction(Guid.NewGuid(), existing.Id, new EquipmentPutDTO { Name = "Updated" });
        var updating = EquipmentReducers.ReduceUpdateEquipment(success, update);
        updating.Items.Should().Equal(existing, created);
        updating.SubmissionLoadingState.Should().Be(LoadingState.Loading(update.RequestId));
        EquipmentReducers.ReduceEquipmentSubmissionSuccess(updating, new(create.RequestId, created)).Should().BeSameAs(updating);
        var updated = new EquipmentGetDTO { Id = existing.Id, Name = "Updated" };
        var saved = EquipmentReducers.ReduceEquipmentSubmissionSuccess(updating, new(update.RequestId, updated));
        saved.Items.Should().Equal(updated, created);
        saved.SubmissionLoadingState.Should().Be(LoadingState.Success(update.RequestId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Submission_WhenFailureOccurs_ShouldPreserveListAndValidationAndClearPreviousErrorsOnRetry(bool update)
    {
        var existing = new EquipmentGetDTO { Id = Guid.NewGuid(), Name = "Barbell" };
        var initial = new EquipmentState { Items = [existing], ListLoadingState = LoadingState.Success(Guid.NewGuid()) };
        var requestId = Guid.NewGuid();
        var loading = update
            ? EquipmentReducers.ReduceUpdateEquipment(initial, new(requestId, existing.Id, new EquipmentPutDTO()))
            : EquipmentReducers.ReduceCreateEquipment(initial, new(requestId, new EquipmentPostDTO()));
        var errors = ImmutableDictionary<string, ImmutableArray<string>>.Empty.Add("Name", ["Invalid name"]);
        EquipmentReducers.ReduceEquipmentSubmissionFailure(loading, new(Guid.NewGuid(), new ApiErrorResult("Old error", errors, 400))).Should().BeSameAs(loading);
        var failed = EquipmentReducers.ReduceEquipmentSubmissionFailure(loading, new(requestId, new ApiErrorResult("Validation failed", errors, 400)));
        failed.SubmissionLoadingState.Should().Be(LoadingState.Failure(requestId, "Validation failed"));
        failed.SubmissionValidationErrors.Should().Equal(errors);
        failed.Items.Should().Equal(existing);
        var retry = EquipmentReducers.ReduceCreateEquipment(failed, new(Guid.NewGuid(), new EquipmentPostDTO()));
        retry.SubmissionValidationErrors.Should().BeEmpty();
        retry.SubmissionLoadingState.IsLoading.Should().BeTrue();
        retry.SubmissionLoadingState.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Failures_WhenOperationsOverlap_ShouldUpdateOnlyTheMatchingLoadingState()
    {
        var list = new LoadEquipmentAction();
        var details = new LoadEquipmentDetailsAction(Guid.NewGuid());
        var submission = new CreateEquipmentAction(Guid.NewGuid(), new EquipmentPostDTO());
        var state = EquipmentReducers.ReduceLoadEquipment(new EquipmentState(), list);
        state = EquipmentReducers.ReduceLoadEquipmentDetails(state, details);
        state = EquipmentReducers.ReduceCreateEquipment(state, submission);
        var error = new ApiErrorResult("Validation failed", ImmutableDictionary<string, ImmutableArray<string>>.Empty.Add("Name", ["Invalid"]), 422);

        var listFailed = EquipmentReducers.ReduceLoadEquipmentFailure(state, new(list.RequestId, error));
        listFailed.ListLoadingState.Should().Be(LoadingState.Failure(list.RequestId, error.Message));
        listFailed.DetailsLoadingState.Should().BeSameAs(state.DetailsLoadingState);
        listFailed.SubmissionLoadingState.Should().BeSameAs(state.SubmissionLoadingState);
        listFailed.SubmissionValidationErrors.Should().BeEmpty();

        var detailsFailed = EquipmentReducers.ReduceLoadEquipmentDetailsFailure(state, new(details.RequestId, error));
        detailsFailed.DetailsLoadingState.Should().Be(LoadingState.Failure(details.RequestId, error.Message));
        detailsFailed.ListLoadingState.Should().BeSameAs(state.ListLoadingState);
        detailsFailed.SubmissionLoadingState.Should().BeSameAs(state.SubmissionLoadingState);
        detailsFailed.SubmissionValidationErrors.Should().BeEmpty();

        var submissionFailed = EquipmentReducers.ReduceEquipmentSubmissionFailure(state, new(submission.RequestId, error));
        submissionFailed.SubmissionLoadingState.Should().Be(LoadingState.Failure(submission.RequestId, error.Message));
        submissionFailed.ListLoadingState.Should().BeSameAs(state.ListLoadingState);
        submissionFailed.DetailsLoadingState.Should().BeSameAs(state.DetailsLoadingState);
        submissionFailed.SubmissionValidationErrors.Should().BeSameAs(error.ValidationErrors);
    }
}
