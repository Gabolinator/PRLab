using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.BottomSheets;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Tests.Components;

public class BottomSheetComponentTests : BunitContext
{
    private readonly BunitJSModuleInterop _interaction;

    public BottomSheetComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var module = JSInterop.SetupModule("./_content/PRLab.UI/js/bottomSheet.js");
        _interaction = module.SetupModule("attach", _ => true);
    }

    [Fact]
    public async Task VisibilityUpdatesSynchronizeWithTheBrowserAndDisposeTheInteraction()
    {
        var component = Render<BottomSheetComponent>(parameters => parameters.AddChildContent("Body"));
        _interaction.Invocations["sync"].Single().Arguments.Take(4).Should().Equal(false, true, true, 0.25);

        component.Render(parameters => parameters
            .Add(sheet => sheet.IsOpen, true)
            .Add(sheet => sheet.Preset, BottomSheetPreset.Persistent()));
        _interaction.Invocations["sync"].Last().Arguments.Take(4).Should().Equal(true, false, true, 0.25);

        component.Render(parameters => parameters.Add(sheet => sheet.IsOpen, false));
        _interaction.Invocations["sync"].Last().Arguments.Take(4).Should().Equal(false, false, true, 0.25);

        await DisposeComponentsAsync();
        _interaction.Invocations["dispose"].Should().ContainSingle();
    }

    [Fact]
    public void PresetsAndFragmentsDetermineSemanticsAndStyles()
    {
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.HeaderContent, (RenderFragment)(builder => builder.AddContent(0, "Header")))
            .Add(sheet => sheet.Preset, BottomSheetPreset.Persistent())
            .Add(sheet => sheet.Height, BottomSheetHeight.Relative(0.5))
            .Add(sheet => sheet.Texts, new BottomSheetTexts { AriaLabel = "Modifier", DismissLabel = "Fermer" }));

        var dialog = component.Find("dialog");
        dialog.GetAttribute("aria-modal").Should().BeNull();
        dialog.GetAttribute("aria-label").Should().Be("Modifier");
        dialog.GetAttribute("style").Should().Contain("calc(var(--sheet-available-height) * 0.5)");
        component.Find(".sheet-header").TextContent.Should().Be("Header");
        component.Find(".sheet-content").TextContent.Should().Be("Body");
        component.FindAll(".sheet-footer").Should().BeEmpty();
        component.Find("button").GetAttribute("aria-label").Should().Be("Fermer");

        component.Render(parameters => parameters
            .Add(sheet => sheet.Preset, BottomSheetPreset.Modal())
            .Add(sheet => sheet.HeaderContent, (RenderFragment?)null)
            .Add(sheet => sheet.Texts, null));
        component.Find("dialog").GetAttribute("aria-modal").Should().Be("true");
        component.FindAll(".sheet-header").Should().BeEmpty();
    }

    [Fact]
    public void ExplicitNullBackgroundOverridesRecordAndPreset()
    {
        var preset = BottomSheetPreset.Default with { BackgroundColor = SemanticColor.Primary };
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.BackgroundColor, null)
            .Add(sheet => sheet.BackdropOpacity, 0.2)
            .Add(sheet => sheet.Preset, preset)
            .Add(sheet => sheet.Colors, preset.Colors with { BackgroundColor = SemanticColor.Warning }));

        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-background: transparent")
            .And.Contain("--sheet-backdrop-opacity: 20%");
        component.Render(parameters => parameters
            .Add(sheet => sheet.Preset, preset)
            .Add(sheet => sheet.Colors, null));
        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-background: var(--semantic-primary)");
        BottomSheetPreset.Default.BackgroundColor.Should().NotBe(preset.BackgroundColor);
    }

    [Theory]
    [InlineData(BottomSheetDismissReason.Handle)]
    [InlineData(BottomSheetDismissReason.Escape)]
    [InlineData(BottomSheetDismissReason.Backdrop)]
    [InlineData(BottomSheetDismissReason.Drag)]
    public async Task DismissalRequestsControlledVisibility(BottomSheetDismissReason reason)
    {
        var changes = new List<bool>();
        var requests = new List<BottomSheetDismissReason>();
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.IsOpen, true)
            .Add(sheet => sheet.IsOpenChanged, value => changes.Add(value))
            .Add(sheet => sheet.OnDismissRequested, request => requests.Add(request.Reason)));

        await component.InvokeAsync(() => component.Instance.RequestDismissAsync(reason));

        requests.Should().Equal(reason);
        changes.Should().Equal(false);
        component.Instance.IsOpen.Should().BeTrue();
    }

    [Fact]
    public async Task DisabledDismissalAndVetoLeaveVisibilityUnchanged()
    {
        var changes = new List<bool>();
        var requests = new List<BottomSheetDismissReason>();
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.IsOpen, true)
            .Add(sheet => sheet.DragOptions, new BottomSheetDragOptions { CanDismiss = false })
            .Add(sheet => sheet.DismissOptions, new BottomSheetDismissOptions { OnEscape = false })
            .Add(sheet => sheet.Preset, BottomSheetPreset.Persistent())
            .Add(sheet => sheet.IsOpenChanged, value => changes.Add(value))
            .Add(sheet => sheet.OnDismissRequested, request =>
            {
                requests.Add(request.Reason);
                request.Cancel = true;
            }));

        foreach (var reason in Enum.GetValues<BottomSheetDismissReason>())
        {
            await component.InvokeAsync(() => component.Instance.RequestDismissAsync(reason));
        }
        requests.Should().Equal(BottomSheetDismissReason.Handle);
        changes.Should().BeEmpty();

        component.Render(parameters => parameters.Add(sheet => sheet.IsOpen, false));
        await component.InvokeAsync(() => component.Instance.RequestDismissAsync(BottomSheetDismissReason.Handle));
        requests.Should().HaveCount(1);
    }

    [Fact]
    public void HeightConfigurationUsesTokensAndValidatesFractions()
    {
        BottomSheetHeight.Fixed(BaseSize.Size88).CssValue.Should().Be("var(--size-88)");
        BottomSheetHeight.Auto.CssValue.Should().Be("auto");
        BottomSheetHeight.Full.CssValue.Should().Contain("* 1");
        var invalid = () => BottomSheetHeight.Relative(1.1);
        invalid.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void OpenSheetAppliesUpdatedHeightAndMaximumWithoutChangingVisibility()
    {
        var changes = new List<bool>();
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.IsOpen, true)
            .Add(sheet => sheet.IsOpenChanged, value => changes.Add(value)));

        component.Render(parameters => parameters
            .Add(sheet => sheet.Height, BottomSheetHeight.Fixed(BaseSize.Size88))
            .Add(sheet => sheet.MaximumHeight, BottomSheetHeight.Relative(0.5)));
        component.Find("dialog").GetAttribute("style").Should()
            .Contain("--sheet-height: var(--size-88)")
            .And.Contain("--sheet-max-height: calc(var(--sheet-available-height) * 0.5)");

        component.Render(parameters => parameters
            .Add(sheet => sheet.Height, BottomSheetHeight.Auto)
            .Add(sheet => sheet.MaximumHeight, BottomSheetHeight.Full));
        component.Find("dialog").GetAttribute("style").Should()
            .Contain("--sheet-height: auto")
            .And.Contain("--sheet-max-height: calc(var(--sheet-available-height) * 1)");
        component.Instance.IsOpen.Should().BeTrue();
        changes.Should().BeEmpty();
        _interaction.Invocations["sync"].Should().OnlyContain(invocation => (bool)invocation.Arguments[0]!);
    }

    [Fact]
    public void CollapsiblePresetOffersASeparateAccessibleHandleAction()
    {
        var preset = BottomSheetPreset.Collapsible();
        preset.IsModal.Should().BeFalse();
        preset.ShowBackdrop.Should().BeFalse();
        preset.DragOptions.CanCollapse.Should().BeTrue();
        BottomSheetPreset.Default.DragOptions.CanCollapse.Should().BeFalse();
        BottomSheetPreset.Persistent().DragOptions.CanCollapse.Should().BeFalse();

        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.Preset, preset)
            .Add(sheet => sheet.Texts, new BottomSheetTexts
            {
                CollapseLabel = "Réduire",
                ExpandLabel = "Développer"
            }));

        component.Find("dialog").GetAttribute("data-collapsible").Should().Be("true");
        var handle = component.Find("[data-sheet-handle]");
        handle.GetAttribute("aria-expanded").Should().Be("true");
        handle.GetAttribute("aria-label").Should().Be("Réduire");
        handle.GetAttribute("data-expand-label").Should().Be("Développer");
        component.Find("[data-sheet-regions]").TextContent.Should().Contain("Body");

        component.Render(parameters => parameters.Add(sheet => sheet.DragOptions, new BottomSheetDragOptions()));
        component.Find("dialog").GetAttribute("data-collapsible").Should().Be("false");
        handle.GetAttribute("aria-expanded").Should().BeNull();
        handle.GetAttribute("aria-label").Should().Be("Close bottom sheet");
    }

    [Fact]
    public async Task SnapPointsSupportPresetPrecedenceProgrammaticSelectionAndCallbacks()
    {
        var selected = new List<int?>();
        var starts = new List<BottomSheetDragEvent>();
        var changes = new List<BottomSheetDragEvent>();
        var destinations = new List<BottomSheetSnapPointEvent>();
        var preset = BottomSheetPreset.Collapsible() with
        {
            SnapPoints = [BottomSheetHeight.Relative(0.25), BottomSheetHeight.Relative(0.65), BottomSheetHeight.Full],
            DefaultSnapPointIndex = 1
        };
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.IsOpen, true)
            .Add(sheet => sheet.Preset, preset)
            .Add(sheet => sheet.ActiveSnapPointIndexChanged, index => selected.Add(index))
            .Add(sheet => sheet.OnDragStarted, value => starts.Add(value))
            .Add(sheet => sheet.OnDragChanged, value => changes.Add(value))
            .Add(sheet => sheet.OnSnapPointReached, value => destinations.Add(value)));

        var configuration = ReadConfiguration();
        configuration.GetProperty("defaultIndex").GetInt32().Should().Be(1);
        configuration.GetProperty("snapPoints").GetArrayLength().Should().Be(3);
        configuration.GetProperty("activeIndex").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        configuration.GetProperty("reportDragChanged").GetBoolean().Should().BeTrue();

        component.Render(parameters => parameters
            .Add(sheet => sheet.SnapPoints, new[] { BottomSheetHeight.Auto, BottomSheetHeight.Full })
            .Add(sheet => sheet.DefaultSnapPointIndex, 0)
            .Add(sheet => sheet.ActiveSnapPointIndex, 1));
        configuration = ReadConfiguration();
        configuration.GetProperty("snapPoints")[0].GetString().Should().Be("auto");
        configuration.GetProperty("defaultIndex").GetInt32().Should().Be(0);
        configuration.GetProperty("activeIndex").GetInt32().Should().Be(1);

        await component.InvokeAsync(() => component.Instance.NotifyDragStartedAsync(20, 0.2, 0));
        await component.InvokeAsync(() => component.Instance.NotifyDragChangedAsync(30, 0.6, 12));
        await component.InvokeAsync(() => component.Instance.NotifySnapPointSelectedAsync(-1));
        await component.InvokeAsync(() => component.Instance.NotifySnapPointReachedAsync(-1, 2));
        await component.InvokeAsync(() => component.Instance.NotifySnapPointSelectedAsync(5));

        starts.Should().Equal(new BottomSheetDragEvent(20, 0.2, 0));
        changes.Should().Equal(new BottomSheetDragEvent(30, 0.6, 12));
        selected.Should().Equal(-1);
        destinations.Should().Equal(new BottomSheetSnapPointEvent(-1, 2));
        destinations.Single().IsCollapsed.Should().BeTrue();
        component.Instance.IsOpen.Should().BeTrue();

        component.Render(parameters => parameters
            .Add(sheet => sheet.SnapPoints, Array.Empty<BottomSheetHeight>())
            .Add(sheet => sheet.DefaultSnapPointIndex, null)
            .Add(sheet => sheet.ActiveSnapPointIndex, 0));
        configuration = ReadConfiguration();
        configuration.GetProperty("defaultIndex").GetInt32().Should().Be(0);
        configuration.GetProperty("snapPoints").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public void SnapPointAndInertiaParametersRejectInvalidValues()
    {
        var invalidIndex = () => Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.ActiveSnapPointIndex, 3));
        invalidIndex.Should().Throw<ArgumentOutOfRangeException>();

        var invalidDeceleration = () => Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Body")
            .Add(sheet => sheet.DragOptions, new BottomSheetDragOptions { InertiaDeceleration = 0 }));
        invalidDeceleration.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void CollapsedHeightUsesPresetOrExplicitHeightAndFitsOptionalContentByDefault()
    {
        var preset = BottomSheetPreset.Collapsible() with
        {
            SnapPoints = [BottomSheetHeight.Relative(0.25), BottomSheetHeight.Full],
            CollapsedHeight = BottomSheetHeight.Fixed(BaseSize.Size32)
        };
        var component = Render<BottomSheetComponent>(parameters => parameters
            .AddChildContent("Expanded body")
            .Add(sheet => sheet.Preset, preset));

        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-collapsed-height: var(--size-32)");
        component.Find("dialog").HasAttribute("data-has-collapsed-content").Should().BeFalse();

        RenderFragment summary = builder => builder.AddContent(0, "Goblet squat");
        component.Render(parameters => parameters
            .Add(sheet => sheet.HeaderContent, summary)
            .Add(sheet => sheet.CollapsedContent, summary)
            .Add(sheet => sheet.CollapsedHeight, preset.SnapPoints[0]));
        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-collapsed-height: calc(var(--sheet-available-height) * 0.25)");
        component.Find("[data-sheet-header]").TextContent.Should().Be("Goblet squat");
        component.Find("[data-sheet-collapsed-content]").TextContent.Should().Be("Goblet squat");
        component.Find("[data-sheet-collapsed-content]").HasAttribute("inert").Should().BeTrue();

        component.Render(parameters => parameters
            .Add(sheet => sheet.Preset, BottomSheetPreset.Collapsible())
            .Add(sheet => sheet.CollapsedHeight, null));
        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-collapsed-height: auto");
        component.Render(parameters => parameters.Add(sheet => sheet.CollapsedContent, (RenderFragment?)null));
        component.Find("dialog").GetAttribute("style").Should().Contain("--sheet-collapsed-height: var(--sheet-handle-only-height)");
        BottomSheetPreset.Default.CollapsedHeight.Should().BeNull();
    }

    private System.Text.Json.JsonElement ReadConfiguration() => System.Text.Json.JsonSerializer.SerializeToElement(
        _interaction.Invocations["sync"].Last().Arguments[4],
        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase });
}

