using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Pages;
using PRLab.Management.Web.Components.Pages.Equipment;
using PRLab.Management.Web.Components.Pages.MovementCategory;
using PRLab.Management.Web.Components.Pages.Muscle;
using PRLab.Management.Web.Components.Pages.Movement;
using PRLab.Management.Web.Components.Pages.Exercise;
using PRLab.Management.Web.Components.Pages.Workout;

namespace PRLab.Management.Web.Tests.Common.Navigation;

public sealed class ManagementRoutesTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EquipmentUrl_WhenGeneratingWithIdentifier_ShouldMatchRouteTemplate(bool edit)
    {
        var id = Guid.Parse("46e86294-abb3-4597-a613-3228470050e2");
        var template = edit ? ManagementRoutes.Equipment.Edit : ManagementRoutes.Equipment.Details;

        var url = edit ? ManagementRoutes.Equipment.GetEdit(id) : ManagementRoutes.Equipment.GetDetails(id);

        url.Should().Be(edit ? $"/equipment/{id}/edit" : $"/equipment/{id}");
        var matcher = new TemplateMatcher(TemplateParser.Parse(template.TrimStart('/')), new RouteValueDictionary());
        var values = new RouteValueDictionary();
        matcher.TryMatch(new PathString(url), values).Should().BeTrue();
        Guid.Parse(values["Id"]!.ToString()!).Should().Be(id);
        RoutePatternFactory.Parse(template).Parameters.Should().ContainSingle()
            .Which.ParameterPolicies.Should().ContainSingle().Which.Content.Should().Be("guid");
    }

    [Fact]
    public void RegisteredNavigation_WhenComparedWithPageRoutes_ShouldContainUniqueImplementedRoutes()
    {
        var registeredRoutes = new[] { ManagementPages.Home.Route, ManagementPages.Import.Route }
            .Concat(ManagementPages.EntityNavigationPages.Select(page => page.Route));
        var implementedRoutes = new[] { typeof(Home), typeof(EquipmentPage), typeof(MovementCategoryPage), typeof(MusclePage), typeof(MovementPage), typeof(ExercisePage), typeof(WorkoutPage), typeof(PRLab.Management.Web.Components.Pages.Import.ImportPage) }
            .SelectMany(pageType => pageType.GetCustomAttributes<RouteAttribute>())
            .Select(attribute => attribute.Template);

        registeredRoutes.Should().OnlyHaveUniqueItems();
        registeredRoutes.Should().BeEquivalentTo(implementedRoutes);
        registeredRoutes.Should().NotContain(ManagementRoutes.Equipment.Create);
        registeredRoutes.Should().NotContain(ManagementRoutes.Equipment.Details);
        registeredRoutes.Should().NotContain(ManagementRoutes.Equipment.Edit);
        registeredRoutes.Should().NotContain(ManagementRoutes.MovementCategory.Create);
        registeredRoutes.Should().NotContain(ManagementRoutes.MovementCategory.Details);
        registeredRoutes.Should().NotContain(ManagementRoutes.MovementCategory.Edit);
    }
}
