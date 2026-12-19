using FluentAssertions;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Store.Common;

public sealed class LoadingStateTests
{
    [Fact]
    public void Initial_ShouldRepresentAnUnloadedResource()
    {
        var state = LoadingState.Initial();

        state.IsLoading.Should().BeFalse();
        state.IsLoaded.Should().BeFalse();
        state.ErrorMessage.Should().BeNull();
        state.CanStart(Guid.NewGuid()).Should().BeTrue();
        state.IsActiveRequest(Guid.NewGuid()).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Loading_WhenStartingNewRequest_ShouldPreserveLoadedStatus(bool isLoaded)
    {
        var requestId = Guid.NewGuid();

        var state = LoadingState.Loading(requestId, isLoaded);

        state.IsLoading.Should().BeTrue();
        state.IsLoaded.Should().Be(isLoaded);
        state.ErrorMessage.Should().BeNull();
        state.IsActiveRequest(requestId).Should().BeTrue();
        state.IsActiveRequest(Guid.NewGuid()).Should().BeFalse();
        state.CanStart(requestId).Should().BeFalse();
        state.CanStart(Guid.NewGuid()).Should().BeFalse();
    }

    [Fact]
    public void Success_WhenRequestCompletes_ShouldClearLoadingAndPreserveRequestIdentity()
    {
        var requestId = Guid.NewGuid();
        var loading = LoadingState.Loading(requestId);

        var state = LoadingState.Success(requestId);

        state.IsLoading.Should().BeFalse();
        state.IsLoaded.Should().BeTrue();
        state.ErrorMessage.Should().BeNull();
        state.IsActiveRequest(requestId).Should().BeFalse();
        state.CanStart(requestId).Should().BeFalse();
        state.CanStart(Guid.NewGuid()).Should().BeTrue();
        loading.Should().Be(LoadingState.Loading(requestId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Failure_WhenRequestFails_ShouldPreserveLoadedStatusAndRequestIdentity(bool isLoaded)
    {
        var requestId = Guid.NewGuid();
        var loading = LoadingState.Loading(requestId, isLoaded);

        var state = LoadingState.Failure(requestId, "Request failed.", loading.IsLoaded);

        state.IsLoading.Should().BeFalse();
        state.IsLoaded.Should().Be(isLoaded);
        state.ErrorMessage.Should().Be("Request failed.");
        state.CanStart(requestId).Should().BeFalse();
        state.CanStart(Guid.NewGuid()).Should().BeTrue();
        state.IsActiveRequest(requestId).Should().BeFalse();
        loading.Should().Be(LoadingState.Loading(requestId, isLoaded));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Failure_WhenErrorMessageIsInvalid_ShouldThrow(string? message)
    {
        var action = () => LoadingState.Failure(Guid.NewGuid(), message!);

        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Loading_WhenRetryingFailedResource_ShouldClearErrorWithoutMutatingPreviousState()
    {
        var failedRequestId = Guid.NewGuid();
        var failed = LoadingState.Failure(failedRequestId, "Previous failure.", true);
        var requestId = Guid.NewGuid();

        var retry = LoadingState.Loading(requestId, failed.IsLoaded);

        retry.Should().Be(LoadingState.Loading(requestId, true));
        retry.ErrorMessage.Should().BeNull();
        failed.Should().Be(LoadingState.Failure(failedRequestId, "Previous failure.", true));
    }
}
