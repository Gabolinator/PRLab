using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class WorkoutBlockProgressComponentTests : BunitContext
{
    [Fact]
    public void IndividualValuesRenderOneProgressBarPerSection()
    {
        var component = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(block => block.ProgressValues, new double[] { 20, 75, 100, -5 })
            .Add(block => block.AriaLabel, "Rounds"));

        component.Find("[role=group]").GetAttribute("aria-label").Should().Be("Rounds");
        component.FindComponents<ProgressBarComponent>().Should().HaveCount(4);
        GetRenderedProgress(component).Should().Equal("20", "75", "100", "0");
        component.FindAll("[role=progressbar]").Select(bar => bar.GetAttribute("aria-label"))
            .Should().Equal("Rounds 1", "Rounds 2", "Rounds 3", "Rounds 4");

        component.Render(parameters => parameters.Add(block => block.ProgressValues, new double[] { 40, 80 }));
        GetRenderedProgress(component).Should().Equal("40", "80");
    }

    [Theory]
    [InlineData(0, "0", "0", "0")]
    [InlineData(15, "45", "0", "0")]
    [InlineData(50, "100", "50", "0")]
    [InlineData(75, "100", "100", "25")]
    [InlineData(100, "100", "100", "100")]
    [InlineData(-20, "0", "0", "0")]
    [InlineData(150, "100", "100", "100")]
    [InlineData(double.NaN, "0", "0", "0")]
    public void OverallProgressFillsSectionsSuccessively(double value, string first, string second, string third)
    {
        var component = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(block => block.SectionCount, 3)
            .Add(block => block.OverallProgress, value));

        GetRenderedProgress(component).Should().Equal(first, second, third);
    }

    [Fact]
    public void OverallProgressUsesSuppliedListCountAndCanReturnToIndividualValues()
    {
        var values = new double[] { 20, 65, 0, 30 };
        var component = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(block => block.ProgressValues, values)
            .Add(block => block.OverallProgress, 37.5));

        GetRenderedProgress(component).Should().Equal("100", "50", "0", "0");

        component.Render(parameters => parameters.Add(block => block.OverallProgress, null));
        GetRenderedProgress(component).Should().Equal("20", "65", "0", "30");
        values.Should().Equal(20, 65, 0, 30);

        component.Render(parameters => parameters
            .Add(block => block.ProgressValues, null)
            .Add(block => block.SectionCount, 5)
            .Add(block => block.OverallProgress, 50));
        GetRenderedProgress(component).Should().Equal("100", "100", "50", "0", "0");
    }

    [Fact]
    public void EmptyListOrZeroSectionsRendersNoBars()
    {
        var component = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(block => block.ProgressValues, Array.Empty<double>())
            .Add(block => block.OverallProgress, 50));

        component.FindAll("[role=progressbar]").Should().BeEmpty();
        component.Render(parameters => parameters
            .Add(block => block.ProgressValues, null)
            .Add(block => block.SectionCount, 0));
        component.FindAll("[role=progressbar]").Should().BeEmpty();
    }

    [Fact]
    public void SharedStylingAppliesToEverySectionAndWidthBelongsToTheBlock()
    {
        var preset = ProgressBarPreset.WorkoutBlock();
        var component = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(block => block.SectionCount, 3)
            .Add(block => block.OverallProgress, 50)
            .Add(block => block.Preset, preset)
            .Add(block => block.Colors, preset.Colors with { BackgroundColor = null })
            .Add(block => block.ProgressColors, new ComponentColors { BackgroundColor = SemanticColor.Warning })
            .Add(block => block.Dimensions, preset.Dimensions with { Width = BaseWidth.Width350, Height = BaseHeight.Height12 }));

        component.Find("[role=group]").GetAttribute("style").Should().Contain("--workout-block-progress-width: var(--width-350)");
        component.FindComponents<ProgressBarComponent>().Should().OnlyContain(bar =>
            bar.Instance.BackgroundColor == null &&
            bar.Instance.ProgressColor == SemanticColor.Warning &&
            bar.Instance.Height == BaseHeight.Height12 &&
            bar.Instance.Width == null);
    }

    private static IEnumerable<string?> GetRenderedProgress(IRenderedComponent<WorkoutBlockProgressComponent> component) =>
        component.FindAll("[role=progressbar]").Select(bar => bar.GetAttribute("aria-valuenow"));
}
