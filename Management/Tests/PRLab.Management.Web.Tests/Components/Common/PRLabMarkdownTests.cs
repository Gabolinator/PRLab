using Bunit;
using FluentAssertions;
using PRLab.Management.Web.Components.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed class PRLabMarkdownTests : BunitContext
{
    [Fact]
    public void RendersWorkoutMarkdownHierarchyAndKeepsRawHtmlInert()
    {
        const string markdown = """
            # Workout

            *Training notes*

            ---

            ## Block 1 — Strength

            ### Segment 1 — Press

            Complete the prescribed work.

            **1. Double Dumbbell Shoulder Press**

            **3 sets × 10 reps @ 15 kg**

            - **Equipment:** 2 × Dumbbell
            - **Set 1**
                - **Notes:** Control the descent.

            <script>alert('unsafe')</script>
            <img src="untrusted" onerror="alert('unsafe')">

            [Unsafe](javascript:alert%281%29) [Safe](https://example.com)
            """;

        var component = Render<PRLabMarkdown>(parameters => parameters
            .Add(item => item.Content, markdown)
            .Add(item => item.Class, "workout-markdown"));

        var document = component.Find(".prlab-markdown.workout-markdown");
        document.QuerySelector("h1")!.TextContent.Should().Be("Workout");
        document.QuerySelector("h2")!.TextContent.Should().Be("Block 1 — Strength");
        document.QuerySelector("h3")!.TextContent.Should().Be("Segment 1 — Press");
        document.QuerySelector("em")!.TextContent.Should().Be("Training notes");
        document.QuerySelectorAll("p > strong").Select(item => item.TextContent)
            .Should().Equal("1. Double Dumbbell Shoulder Press", "3 sets × 10 reps @ 15 kg");
        document.QuerySelectorAll("ul").Should().HaveCount(2);
        document.QuerySelector("ul ul li")!.TextContent.Should().Contain("Control the descent.");
        document.QuerySelectorAll("hr").Should().ContainSingle();
        document.QuerySelectorAll("script, img, [onerror]").Should().BeEmpty();
        document.QuerySelectorAll("a").Select(link => link.GetAttribute("href")).Should().Equal("#", "https://example.com");
    }
}
