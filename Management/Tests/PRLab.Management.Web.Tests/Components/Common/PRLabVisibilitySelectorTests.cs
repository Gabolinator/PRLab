using Bunit;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed class PRLabVisibilitySelectorTests : BunitContext, IAsyncLifetime
{
    public PRLabVisibilitySelectorTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task Selector_WhenConfigured_ShouldRenderOptionsAndNotifyOnlyPermittedChanges()
    {
        var selected = new List<VisibilityScope?>();
        var cut = Render<PRLabVisibilitySelector>(parameters => parameters
            .Add(component => component.Value, VisibilityScope.Private)
            .Add(component => component.Options, [VisibilityScope.Private, VisibilityScope.Public])
            .Add(component => component.ValueChanged, value => selected.Add(value)));
        cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.Value.Should().Be(VisibilityScope.Private);
        cut.FindComponents<MudSelectItem<VisibilityScope?>>().Select(item => item.Instance.Value)
            .Should().BeEquivalentTo(new VisibilityScope?[] { VisibilityScope.Private, VisibilityScope.Public });

        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Shared));
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Public));
        selected.Should().Equal(VisibilityScope.Public);

        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Loading(Guid.NewGuid())));
        cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeTrue();
        cut.FindComponent<MudProgressCircular>().Should().NotBeNull();
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.ValueChanged.InvokeAsync(VisibilityScope.Public));
        selected.Should().ContainSingle();

        cut.Render(parameters => parameters
            .Add(component => component.LoadingState, LoadingState.Initial())
            .Add(component => component.Disabled, true));
        cut.FindComponent<MudSelect<VisibilityScope?>>().Instance.Disabled.Should().BeTrue();
    }
}
