using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Store.Equipment;

public sealed class EquipmentReducerTests
{
    [Fact]
    public void ReduceLoadEquipment_WhenCollectionIsUnloaded_ShouldStartRequest()
    {
        var initial = new EquipmentState();
        var action = new LoadEquipmentAction();

        var state = EquipmentReducers.ReduceLoadEquipment(initial, action);

        state.EquipmentLoadingState.Should().Be(LoadingState.Loading(action.RequestId));
        state.Equipments.Should().BeEmpty();
        initial.EquipmentLoadingState.Should().Be(LoadingState.Initial());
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

        state.EquipmentLoadingState.Should().Be(LoadingState.Success(action.RequestId));
        state.Equipments.Should().BeEmpty();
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

        refreshing.Equipments.Should().ContainSingle().Which.Should().BeSameAs(previous);
        refreshing.EquipmentLoadingState.Should().Be(LoadingState.Loading(refresh.RequestId, true));
        refreshed.Equipments.Should().ContainSingle().Which.Should().BeSameAs(replacement);
        refreshed.EquipmentLoadingState.Should().Be(LoadingState.Success(refresh.RequestId));
        loaded.Equipments.Should().ContainSingle().Which.Should().BeSameAs(previous);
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
                Equipments = [new EquipmentGetDTO { Name = "Barbell" }],
                EquipmentLoadingState = LoadingState.Success(Guid.NewGuid())
            };
        }

        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(initial, action);
        var failed = EquipmentReducers.ReduceLoadEquipmentFailure(
            loading,
            new LoadEquipmentFailureAction(action.RequestId, "Failed."));

        failed.Equipments.Should().Equal(initial.Equipments);
        failed.EquipmentLoadingState.Should().Be(LoadingState.Failure(action.RequestId, "Failed.", previouslyLoaded));
        EquipmentReducers.ReduceLoadEquipment(failed, action).Should().BeSameAs(failed);
    }

    [Fact]
    public void ReduceLoadEquipmentCompletion_WhenRequestIsOutdated_ShouldIgnoreSuccessAndFailure()
    {
        var action = new LoadEquipmentAction();
        var loading = EquipmentReducers.ReduceLoadEquipment(new EquipmentState(), action);
        var staleRequest = Guid.NewGuid();

        EquipmentReducers.ReduceLoadEquipmentSuccess(loading, new LoadEquipmentSuccessAction(staleRequest, [])).Should().BeSameAs(loading);
        EquipmentReducers.ReduceLoadEquipmentFailure(loading, new LoadEquipmentFailureAction(staleRequest, "Stale.")).Should().BeSameAs(loading);
    }
}
