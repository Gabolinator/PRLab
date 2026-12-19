using FluentAssertions;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Tests.Models.Navigation;

public sealed class EntityPageDefinitionTests
{
    [Fact]
    public void Equipment_WhenRegistered_ShouldUseCorrectUncountableEntityWording()
    {
        var page = ManagementPages.Equipment;

        page.BrowserTitle.Should().Be("Equipment | PRLab Management");
        page.SearchPlaceholder.Should().Be("Search equipment...");
        page.LoadingMessage.Should().Be("Loading equipment…");
        page.EmptyMessage.Should().Be("No equipment found.");
        page.NoMatchingResultsMessage.Should().Be("No equipment matches the filters.");
        page.CreateTitle.Should().Be("Create equipment");
        page.EditTitle.Should().Be("Edit equipment");
    }

    [Fact]
    public void EntityPageDefinition_WhenCollectionNameIsPlural_ShouldUseExplicitSingularAndSearchWording()
    {
        var page = new EntityPageDefinition("movement", "Movements", "movements", "/movements", "icon");

        page.BrowserTitle.Should().Be("Movements | PRLab Management");
        page.SearchPlaceholder.Should().Be("Search movements...");
        page.LoadingMessage.Should().Be("Loading movements…");
        page.EmptyMessage.Should().Be("No movements found.");
        page.NoMatchingResultsMessage.Should().Be("No matching movements found.");
        page.CreateTitle.Should().Be("Create movement");
        page.EditTitle.Should().Be("Edit movement");
    }

    [Fact]
    public void EntityPageDefinition_WhenWordingIsOverridden_ShouldPreserveExplicitMetadata()
    {
        var original = new EntityPageDefinition("category", "Categories", "categories", "/categories", "icon");

        var customized = original with
        {
            BrowserTitle = "Custom title",
            SearchPlaceholder = "Find a category",
            LoadingMessage = "Fetching categories",
            EmptyMessage = "There are no categories.",
            NoMatchingResultsMessage = "No results.",
            LoadingFailedMessage = "Categories unavailable.",
            CreateTitle = "Add category",
            EditTitle = "Update category"
        };

        customized.BrowserTitle.Should().Be("Custom title");
        customized.SearchPlaceholder.Should().Be("Find a category");
        customized.LoadingMessage.Should().Be("Fetching categories");
        customized.EmptyMessage.Should().Be("There are no categories.");
        customized.NoMatchingResultsMessage.Should().Be("No results.");
        customized.LoadingFailedMessage.Should().Be("Categories unavailable.");
        customized.CreateTitle.Should().Be("Add category");
        customized.EditTitle.Should().Be("Update category");
        original.BrowserTitle.Should().Be("Categories | PRLab Management");
        original.EmptyMessage.Should().Be("No categories found.");
    }
}
