using FluentAssertions;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;
using PRLab.Management.Web.Store.MovementCategory;
using PRLab.Management.Web.Store.Muscle;

namespace PRLab.Management.Web.Tests.Store.Common;

public sealed class EntityStateTests
{
    [Fact]
    public void InitialStates_ShouldShareEmptyItemsAndOperationStates()
    {
        var equipment = new EquipmentState();
        var movementCategory = new MovementCategoryState();
        var muscle = new MuscleState();

        AssertInitialState(equipment);
        AssertInitialState(movementCategory);
        AssertInitialState(muscle);
        equipment.VisibilityOperations.Should().BeEmpty();
        movementCategory.VisibilityOperations.Should().BeEmpty();
    }

    private static void AssertInitialState<TDto>(EntityState<TDto> state) where TDto : class
    {
        state.Items.Should().BeEmpty();
        state.Details.Should().BeNull();
        state.DetailsId.Should().BeNull();
        state.ListLoadingState.Should().Be(LoadingState.Initial());
        state.DetailsLoadingState.Should().Be(LoadingState.Initial());
        state.SubmissionLoadingState.Should().Be(LoadingState.Initial());
        state.DeletionOperations.Should().BeEmpty();
        state.SubmissionValidationErrors.Should().BeEmpty();
    }
}
