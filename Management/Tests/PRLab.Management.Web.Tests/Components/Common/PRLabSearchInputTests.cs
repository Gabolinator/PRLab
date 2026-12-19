using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Services;
using PRLab.Management.Web.Components.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed class PRLabSearchInputTests : BunitContext, IAsyncLifetime
{
    public PRLabSearchInputTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public void Render_WhenUsingDefaults_ShouldConfigureNativeSearchInput()
    {
        var cut = Render<PRLabSearchInput>();
        var textField = cut.FindComponent<MudTextField<string>>().Instance;

        textField.DebounceInterval.Should().Be(300);
        textField.Clearable.Should().BeTrue();
        textField.AdornmentIcon.Should().Be(Icons.Material.Filled.Search);
        cut.Find("input").GetAttribute("placeholder").Should().Be("Search...");
    }

    [Fact]
    public void Render_WhenDisabledAndConfigured_ShouldForwardSettingsToNativeInput()
    {
        var cut = Render<PRLabSearchInput>(parameters => parameters
            .Add(component => component.Placeholder, "Find items")
            .Add(component => component.DebounceInterval, 42)
            .Add(component => component.Value, "Current text")
            .Add(component => component.Disabled, true));

        cut.Find("input").HasAttribute("disabled").Should().BeTrue();
        cut.Find("input").GetAttribute("placeholder").Should().Be("Find items");
        cut.Find("input").GetAttribute("value").Should().Be("Current text");
        cut.FindComponent<MudTextField<string>>().Instance.DebounceInterval.Should().Be(42);
    }

    [Fact]
    public async Task Input_WhenDebouncedAndCleared_ShouldNotifyConsumerOfValues()
    {
        var values = new List<string?>();
        var cut = Render<PRLabSearchInput>(parameters => parameters
            .Add(component => component.DebounceInterval, 25)
            .Add(component => component.ValueChanged, value => values.Add(value)));

        await cut.Find("input").InputAsync(new ChangeEventArgs { Value = "search" });
        cut.WaitForAssertion(() => values.Should().Equal("search"));

        await cut.InvokeAsync(() => cut.Find("button[aria-label='Clear']").ClickAsync());
        cut.WaitForAssertion(() =>
        {
            values.Should().HaveCount(2);
            values.Last().Should().BeNullOrEmpty();
        });
    }
}
