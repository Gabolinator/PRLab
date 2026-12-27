using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Layout;
using PRLab.Management.Web.Components.Pages;

namespace PRLab.Management.Web.Tests.Components.Layout;

public sealed class NavigationComponentTests : BunitContext, IAsyncLifetime
{
    public NavigationComponentTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task Render_WhenNavigatingBetweenRegisteredPages_ShouldPreserveMenuOrderAndActiveLink()
    {
        var navigator = Services.GetRequiredService<NavigationManager>();
        var menu = Render<NavMenu>();

        var links = menu.FindAll("a");
        links.Select(link => link.GetAttribute("href")).Should().Equal(ManagementRoutes.Home, ManagementRoutes.Equipment.List, ManagementRoutes.MovementCategory.List, ManagementRoutes.Muscle.List, ManagementRoutes.Movement.List, ManagementRoutes.Exercise.List, ManagementRoutes.Workout.List, ManagementRoutes.Import.Page, ManagementRoutes.Export);
        links.Select(link => link.TextContent.Trim()).Should().Equal(ManagementPages.Home.Name, ManagementPages.Equipment.CollectionName, ManagementPages.MovementCategory.CollectionName, ManagementPages.Muscle.CollectionName, ManagementPages.Movement.CollectionName, ManagementPages.Exercise.CollectionName, ManagementPages.Workout.CollectionName, ManagementPages.Import.Name, ManagementPages.Export.Name);
        links[0].ClassList.Should().Contain("active");
        links[1].ClassList.Should().NotContain("active");

        await menu.InvokeAsync(() => navigator.NavigateTo(ManagementRoutes.Equipment.List));

        menu.WaitForAssertion(() =>
        {
            menu.FindAll("a")[0].ClassList.Should().NotContain("active");
            menu.FindAll("a")[1].ClassList.Should().Contain("active");
        });
    }

    [Fact]
    public void Render_WhenOpeningHome_ShouldRenderRegisteredBrowserTitleAndEquipmentLink()
    {
        var head = Render<HeadOutlet>();
        var home = Render<Home>();

        head.WaitForAssertion(() => head.Markup.Should().Contain($"<title>{ManagementPages.Home.BrowserTitle}</title>"));
        home.Find("h1").TextContent.Should().Be(ManagementTexts.ApplicationName);
        home.FindAll("a").Select(link => link.GetAttribute("href")).Should().Equal(ManagementPages.EntityNavigationPages.Select(page => page.Route));
        home.FindAll("a").Select(link => link.TextContent.Trim()).Should().Equal(ManagementPages.EntityNavigationPages.Select(page => $"{ManagementTexts.Actions.View} {page.Name}"));
    }
}
