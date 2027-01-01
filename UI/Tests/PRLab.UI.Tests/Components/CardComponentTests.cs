using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class CardComponentTests : BunitContext
{
    [Fact]
    public void CardRendersContentAndResolvesStyleOverPreset()
    {
        var preset = CardPreset.Elevated();
        var style = new CardStyle { Radius = BaseRadius.Radius8, Padding = null };
        var component = Render<CardComponent>(parameters => parameters
            .Add(card => card.Style, style)
            .Add(card => card.Preset, preset)
            .AddChildContent("Card content"));

        component.Markup.Should().Contain("Card content").And.Contain("--card-radius: var(--radius-8)")
            .And.Contain("--card-padding: 0");
        component.Render(parameters => parameters.Add(card => card.Style, null));
        component.Find(".prlab-card").ClassList.Should().Contain("mud-elevation-2");
        preset.Style.Elevation.Should().Be(2);
    }

    [Fact]
    public void ExpandableCardPresetAppliesAllThreeConfigurations()
    {
        var preset = new ExpandableCardPreset
        {
            Card = CardPreset.Elevated(),
            Indicator = ExpansionIndicatorPreset.PlusMinus() with { ToggleOnClick = true, CollapsedIconColor = SemanticColor.Primary },
            Animation = new() { Duration = TimeSpan.FromMilliseconds(600), Easing = "linear" }
        };
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ExpandablePreset, preset)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.FindComponent<CardComponent>().Instance.Preset.Should().Be(preset.Card);
        component.Find(".prlab-card").ClassList.Should().Contain("mud-elevation-2");
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(preset.Animation);
        component.Find(".prlab-collapse").GetAttribute("style").Should().Contain("--collapse-duration: 600ms");
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Plus);
        component.FindComponent<IconComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.Primary);
        component.Find(".card-host").Click();
        requests.Should().Equal(true);

        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Minus);
        component.FindComponent<CollapseComponent>().Instance.Expanded.Should().BeTrue();
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(preset.Animation);
    }

    [Fact]
    public void ExpandableCardDirectConfigurationsAndIndividualParametersOverrideComposite()
    {
        var composite = new ExpandableCardPreset
        {
            Card = CardPreset.Elevated(),
            Indicator = ExpansionIndicatorPreset.Chevron() with { ToggleOnClick = true },
            Animation = new() { Duration = TimeSpan.FromMilliseconds(900) }
        };
        var indicator = ExpansionIndicatorPreset.PlusMinus() with
        {
            ExpandLabel = "Nested open",
            CollapseLabel = "Nested close",
            ToggleOnClick = true
        };
        var style = new CardStyle { Radius = BaseRadius.Radius8, Padding = null };
        var animation = new CollapseAnimation { Enabled = false };
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ShowIndicator, false)
            .Add(card => card.ExpandLabel, "Direct open")
            .Add(card => card.ToggleOnClick, null)
            .Add(card => card.Style, style)
            .Add(card => card.Animation, animation)
            .Add(card => card.IndicatorPreset, indicator)
            .Add(card => card.Preset, CardPreset.Default)
            .Add(card => card.ExpandablePreset, composite)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        var card = component.FindComponent<CardComponent>().Instance;
        card.Preset.Should().Be(CardPreset.Default);
        card.Style.Should().Be(style);
        component.Find(".card-host").GetAttribute("style").Should().Contain("--card-radius: var(--radius-8)");
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(animation);
        component.Find(".prlab-collapse").GetAttribute("style").Should().Contain("--collapse-duration: 0ms");
        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Direct open");
        component.Instance.ToggleOnClick.Should().BeNull();
        component.Find(".card-host").Click();
        requests.Should().BeEmpty();

        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Nested close");
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(animation);
        composite.Card.Should().Be(CardPreset.Elevated());
        composite.Indicator.ShowIndicator.Should().BeTrue();
        composite.Animation.Duration.Should().Be(TimeSpan.FromMilliseconds(900));
        indicator.ExpandLabel.Should().Be("Nested open");
    }

    [Fact]
    public void NullConfigurationOverridesInheritCompositeAndPresetChangesRefreshEffectiveParts()
    {
        var preset = new ExpandableCardPreset
        {
            Card = CardPreset.Elevated(),
            Indicator = ExpansionIndicatorPreset.Labels("Preset open", "Preset close") with { ToggleOnClick = false },
            Animation = new() { Duration = TimeSpan.FromMilliseconds(700) }
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ExpandablePreset, preset)
            .Add(card => card.Preset, null)
            .Add(card => card.Style, null)
            .Add(card => card.IndicatorPreset, null)
            .Add(card => card.Animation, null));

        component.FindComponent<CardComponent>().Instance.Preset.Should().Be(preset.Card);
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(preset.Animation);
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Preset open");

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.PlusMinus())
            .Add(card => card.Preset, CardPreset.Default)
            .Add(card => card.Animation, new CollapseAnimation { Enabled = false }));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Plus);
        component.FindComponent<CardComponent>().Instance.Preset.Should().Be(CardPreset.Default);
        component.FindComponent<CollapseComponent>().Instance.Animation.Enabled.Should().BeFalse();

        var replacement = preset with
        {
            Indicator = ExpansionIndicatorPreset.Labels("New open", "New close"),
            Animation = new() { Duration = TimeSpan.FromMilliseconds(450) }
        };
        component.Render(parameters => parameters.Add(card => card.ExpandablePreset, replacement));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("New open");
        component.FindComponent<CardComponent>().Instance.Preset.Should().Be(replacement.Card);
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(replacement.Animation);

        component.Render(parameters => parameters.Add(card => card.ExpandablePreset, null));
        component.FindComponent<CardComponent>().Instance.Preset.Should().Be(CardPreset.Default);
        component.FindComponent<CollapseComponent>().Instance.Animation.Should().Be(ExpandableCardPreset.Default.Animation);
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.ChevronUp);
    }

    [Fact]
    public async Task StandaloneCollapsePreservesChildAndReportsRequestedState()
    {
        bool? requested = null;
        var component = Render<CollapseComponent>(parameters => parameters
            .Add(collapse => collapse.ExpandedChanged, value => requested = value)
            .AddChildContent<StatefulChild>());

        component.Find(".collapse-content").HasAttribute("inert").Should().BeTrue();
        var child = component.FindComponent<StatefulChild>();
        await component.InvokeAsync(() => component.Instance.SetExpandedAsync(true));
        requested.Should().BeTrue();
        component.Render(parameters => parameters.Add(collapse => collapse.Expanded, true));
        component.Find(".collapse-content").HasAttribute("inert").Should().BeFalse();
        child.Find("button").Click();
        component.Render(parameters => parameters.Add(collapse => collapse.Expanded, false));
        component.Render(parameters => parameters.Add(collapse => collapse.Expanded, true));
        component.FindComponent<StatefulChild>().Instance.Should().BeSameAs(child.Instance);
        child.Find("button").TextContent.Should().Be("1");
    }

    [Fact]
    public void ExpandableCardUsesIndependentTriggerAndParentControlledState()
    {
        bool? requested = null;
        var actions = 0;
        RenderFragment header = builder =>
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, () => actions++));
            builder.AddContent(2, "Edit");
            builder.CloseElement();
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.HeaderContent, header)
            .Add(card => card.ExpandedChanged, value => requested = value)
            .AddChildContent("Details"));

        var trigger = component.Find(".expansion-trigger");
        trigger.GetAttribute("aria-expanded").Should().Be("false");
        component.Find(".prlab-collapse").Id.Should().Be(trigger.GetAttribute("aria-controls"));
        component.Find(".header-content button").Click();
        actions.Should().Be(1);
        requested.Should().BeNull();
        trigger.Click();
        requested.Should().BeTrue();
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.Find(".expansion-trigger").GetAttribute("aria-expanded").Should().Be("true");
        component.Find(".collapse-content").HasAttribute("inert").Should().BeFalse();
        component.Find(".expansion-trigger").Click();
        requested.Should().BeFalse();
    }

    [Fact]
    public void CardSurfaceDispatchesOptionalClickCallback()
    {
        MouseEventArgs? received = null;
        var component = Render<CardComponent>(parameters => parameters
            .Add(card => card.OnClick, args => received = args)
            .AddChildContent("Clickable card"));

        component.Find(".card-host").Click(new MouseEventArgs { ClientX = 24 });
        received.Should().NotBeNull();
        received!.ClientX.Should().Be(24);
        component.Render(parameters => parameters.Add(card => card.OnClick, default(EventCallback<MouseEventArgs>)));
        component.Instance.OnClick.HasDelegate.Should().BeFalse();
    }

    [Fact]
    public void ExpandableCardForwardsClickWithoutRequestingExpansion()
    {
        var clicks = 0;
        bool? requested = null;
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.OnClick, _ => clicks++)
            .Add(card => card.ExpandedChanged, expanded => requested = expanded)
            .AddChildContent("Details"));

        component.Find(".card-host").Click();
        clicks.Should().Be(1);
        requested.Should().BeNull();
        component.Find(".expansion-trigger").Click();
        requested.Should().BeTrue();
        clicks.Should().Be(1);
    }

    [Fact]
    public void ExpandableCardCanToggleFromSurfaceWithoutTogglingContentOrHeaderActions()
    {
        var clicks = 0;
        var actions = 0;
        var requests = new List<bool>();
        RenderFragment header = builder =>
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, () => actions++));
            builder.AddEventStopPropagationAttribute(2, "onclick", true);
            builder.AddContent(3, "Edit");
            builder.CloseElement();
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ToggleOnClick, true)
            .Add(card => card.HeaderContent, header)
            .Add(card => card.OnClick, _ => clicks++)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Find(".header-content button").Click();
        actions.Should().Be(1);
        clicks.Should().Be(0);
        requests.Should().BeEmpty();

        component.Find(".header-content").Click();
        clicks.Should().Be(1);
        requests.Should().Equal(true);
        component.Render(parameters => parameters.Add(card => card.Expanded, true));

        component.Find(".collapse-content > div").Click();
        clicks.Should().Be(2);
        requests.Should().Equal(true);

        component.Find(".card-host").Click();
        clicks.Should().Be(3);
        requests.Should().Equal(true, false);
        component.Find(".expansion-trigger").Click();
        clicks.Should().Be(3);
        requests.Should().Equal(true, false, false);
    }

    [Fact]
    public void ExpansionIndicatorPresetAppliesStateSpecificIconsAndColors()
    {
        var preset = ExpansionIndicatorPreset.PlusMinus() with
        {
            ExpandedIconColor = SemanticColor.Error,
            CollapsedIconColor = SemanticColor.Primary
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, preset));

        var icon = component.FindComponent<IconComponent>();
        icon.Instance.Value.Should().Be(IconType.Plus);
        icon.Instance.Color.Should().Be((ColorToken)SemanticColor.Primary);
        component.Find(".indicator").ClassList.Should().NotContain("rotated");

        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        icon = component.FindComponent<IconComponent>();
        icon.Instance.Value.Should().Be(IconType.Minus);
        icon.Instance.Color.Should().Be((ColorToken)SemanticColor.Error);

        component.Render(parameters => parameters
            .Add(card => card.ExpandedIconColor, (ColorToken)SemanticColor.Warning)
            .Add(card => card.ExpandedIcon, IconType.Checkmark)
            .Add(card => card.IndicatorPreset, preset));
        icon = component.FindComponent<IconComponent>();
        icon.Instance.Value.Should().Be(IconType.Checkmark);
        icon.Instance.Color.Should().Be((ColorToken)SemanticColor.Warning);
        preset.ExpandedIcon.Should().Be(IconType.Minus);
        preset.ExpandedIconColor.Should().Be((ColorToken)SemanticColor.Error);

        component.Render(parameters => parameters
            .Add(card => card.ExpandedIcon, IconType.Minus)
            .Add(card => card.ExpandedIconColor, null));
        component.FindComponent<IconComponent>().Instance.Color.Should().BeNull();
    }

    [Fact]
    public void ExpansionIndicatorCanUseLabelsOrRemoveAnIndividualIcon()
    {
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.Labels())
            .Add(card => card.ExpandLabel, "Afficher")
            .Add(card => card.CollapseLabel, "Masquer"));

        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Afficher");
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Masquer");

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.Chevron())
            .Add(card => card.ExpandedIcon, null));
        component.FindComponents<IconComponent>().Should().BeEmpty();

        component.Render(parameters => parameters
            .Add(card => card.Expanded, false)
            .Add(card => card.CollapsedIcon, IconType.Plus));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Plus);
        component.Find(".indicator").ClassList.Should().NotContain("rotated");

        component.Render(parameters => parameters.Add(card => card.ShowIndicator, false));
        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Expand");
    }

    [Fact]
    public void IndicatorVisibilityInheritsPresetAndUpdatesWhenPresetChanges()
    {
        var hiddenPreset = ExpansionIndicatorPreset.PlusMinus() with
        {
            ShowIndicator = false,
            ExpandLabel = "Show details",
            CollapseLabel = "Hide details"
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, hiddenPreset));

        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Show details");
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Hide details");

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, hiddenPreset with { ShowIndicator = true }));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Minus);
        component.Render(parameters => parameters.Add(card => card.Expanded, false));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Plus);
        hiddenPreset.ShowIndicator.Should().BeFalse();

        component.Render(parameters => parameters.Add(card => card.IndicatorPreset, null));
        component.Instance.ShowIndicator.Should().BeTrue();
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.ChevronUp);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DirectVisibilityOverridesPresetRegardlessOfParameterOrder(bool presetMode, bool overrideMode)
    {
        var preset = ExpansionIndicatorPreset.PlusMinus() with { ShowIndicator = presetMode };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ShowIndicator, overrideMode)
            .Add(card => card.IndicatorPreset, preset));

        component.Instance.ShowIndicator.Should().Be(overrideMode);
        component.FindComponents<IconComponent>().Should().HaveCount(overrideMode ? 1 : 0);
        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.ShowIndicator, overrideMode)
            .Add(card => card.Expanded, true));

        component.FindComponents<IconComponent>().Should().HaveCount(overrideMode ? 1 : 0);
        if (overrideMode)
        {
            component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Minus);
        }
        else
        {
            component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Collapse");
        }

        preset.ShowIndicator.Should().Be(presetMode);
    }

    [Fact]
    public void HidingIconsWithoutLabelsEnablesAutomaticSurfaceToggling()
    {
        var requests = new List<bool>();
        var preset = ExpansionIndicatorPreset.Chevron() with
        {
            ShowIndicator = false,
            ExpandLabel = null,
            CollapseLabel = null
        };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Find(".surface-toggle").GetAttribute("aria-label").Should().Be("Expand");
        component.Find(".card-host").Click();
        requests.Should().Equal(true);

        component.Render(parameters => parameters.Add(card => card.ShowIndicator, true));
        component.FindAll(".surface-toggle").Should().BeEmpty();
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.ChevronUp);
        component.Find(".card-host").Click();
        requests.Should().Equal(true);
    }

    [Fact]
    public void IndicatorPresetLabelsSupportDirectOverridesAndPresetChanges()
    {
        var preset = ExpansionIndicatorPreset.Labels("Afficher les détails", "Masquer les détails");
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ExpandLabel, "Voir")
            .Add(card => card.IndicatorPreset, preset)
            .AddChildContent("Details"));

        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Voir");
        component.Find(".expansion-trigger").GetAttribute("aria-label").Should().Be("Voir");
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Masquer les détails");
        component.Render(parameters => parameters.Add(card => card.Expanded, false));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Voir");

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.Labels("Open", "Close"))
            .Add(card => card.CollapseLabel, "Close now")
            .Add(card => card.Expanded, true));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Close now");
        component.Render(parameters => parameters.Add(card => card.Expanded, false));
        component.Find(".expansion-trigger").TextContent.Trim().Should().Be("Open");
        preset.ExpandLabel.Should().Be("Afficher les détails");
        preset.CollapseLabel.Should().Be("Masquer les détails");
    }

    [Fact]
    public void LabelTypographyAndColorsUseStateSpecificPresetAndDirectOverrides()
    {
        var preset = ExpansionIndicatorPreset.Labels("Open", "Close") with
        {
            ExpandLabelTypography = new() { Size = TextSize.Large, Weight = TextWeight.Bold, Font = TextFont.SourceSansPro },
            CollapseLabelTypography = new() { Size = TextSize.XSmall, Weight = TextWeight.Light },
            ExpandLabelColor = SemanticColor.Primary,
            CollapseLabelColor = SemanticColor.Error
        };
        var expandOverride = new ComponentTypography { Size = TextSize.Medium, Weight = TextWeight.Regular };
        var collapseOverride = new ComponentTypography { Size = TextSize.XLarge, Weight = TextWeight.Medium, Font = TextFont.SourceSansPro };
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ExpandLabelTypography, expandOverride)
            .Add(card => card.ExpandLabelColor, (ColorToken)SemanticColor.Warning)
            .Add(card => card.IndicatorPreset, preset));

        var text = component.FindComponent<TextComponent>().Instance;
        text.Typography.Should().Be(expandOverride);
        text.Size.Should().Be(TextSize.Medium);
        text.Weight.Should().Be(TextWeight.Regular);
        text.Font.Should().Be(TextFont.InterTight);
        text.Color.Should().Be((ColorToken)SemanticColor.Warning);

        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        text = component.FindComponent<TextComponent>().Instance;
        text.Typography.Should().Be(preset.CollapseLabelTypography);
        text.Color.Should().Be((ColorToken)SemanticColor.Error);

        component.Render(parameters => parameters
            .Add(card => card.CollapseLabelTypography, collapseOverride)
            .Add(card => card.CollapseLabelColor, (ColorToken)SemanticColor.Primary)
            .Add(card => card.IndicatorPreset, preset));
        text = component.FindComponent<TextComponent>().Instance;
        text.Size.Should().Be(TextSize.XLarge);
        text.Weight.Should().Be(TextWeight.Medium);
        text.Font.Should().Be(TextFont.SourceSansPro);
        text.Color.Should().Be((ColorToken)SemanticColor.Primary);

        component.Render(parameters => parameters.Add(card => card.CollapseLabelTypography, null));
        component.FindComponent<TextComponent>().Instance.Typography.Should().Be(preset.CollapseLabelTypography);
        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.Expanded, false));
        text = component.FindComponent<TextComponent>().Instance;
        text.Typography.Should().Be(preset.ExpandLabelTypography);
        text.Color.Should().Be((ColorToken)SemanticColor.Primary);
        preset.CollapseLabelColor.Should().Be((ColorToken)SemanticColor.Error);
        preset.ExpandLabelTypography.Weight.Should().Be(TextWeight.Bold);
    }

    [Fact]
    public void SurfaceToggleSupportsExplicitDisableExplicitEnableAndAutomaticMode()
    {
        var requests = new List<bool>();
        var clicks = 0;
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.None())
            .Add(card => card.ToggleOnClick, false)
            .Add(card => card.OnClick, _ => clicks++)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Find(".card-host").Click();
        clicks.Should().Be(1);
        requests.Should().BeEmpty();
        component.Find(".surface-toggle").Click();
        requests.Should().Equal(true);

        component.Render(parameters => parameters
            .Add(card => card.Expanded, true)
            .Add(card => card.ToggleOnClick, null));
        component.Find(".card-host").Click();
        clicks.Should().Be(2);
        requests.Should().Equal(true, false);

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.Labels())
            .Add(card => card.Expanded, false));
        component.Find(".card-host").Click();
        requests.Should().Equal(true, false);

        component.Render(parameters => parameters.Add(card => card.ToggleOnClick, true));
        component.Find(".card-host").Click();
        clicks.Should().Be(4);
        requests.Should().Equal(true, false, true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SurfaceClickModeInheritsSelectedPresetAndUpdatesOnPresetChange(bool toggleOnClick)
    {
        var preset = ExpansionIndicatorPreset.Labels() with { ToggleOnClick = toggleOnClick };
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Find(".card-host").Click();
        requests.Should().HaveCount(toggleOnClick ? 1 : 0);
        requests.Clear();

        component.Render(parameters => parameters.Add(card => card.IndicatorPreset, preset with { ToggleOnClick = !toggleOnClick }));
        component.Find(".card-host").Click();
        requests.Should().HaveCount(toggleOnClick ? 0 : 1);
        preset.ToggleOnClick.Should().Be(toggleOnClick);
    }

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, true)]
    [InlineData(true, null, false, false)]
    [InlineData(false, null, true, true)]
    public void ExplicitSurfaceClickModeOverridesPresetIncludingNull(
        bool presetMode,
        bool? overrideMode,
        bool hideIndicator,
        bool shouldToggle)
    {
        var preset = (hideIndicator ? ExpansionIndicatorPreset.None() : ExpansionIndicatorPreset.Labels()) with
        {
            ToggleOnClick = presetMode
        };
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.ToggleOnClick, overrideMode)
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Instance.ToggleOnClick.Should().Be(overrideMode);
        component.Find(".card-host").Click();
        requests.Should().HaveCount(shouldToggle ? 1 : 0);
        requests.Clear();

        component.Render(parameters => parameters
            .Add(card => card.IndicatorPreset, preset)
            .Add(card => card.ToggleOnClick, overrideMode)
            .Add(card => card.Expanded, true));
        component.Find(".card-host").Click();
        requests.Should().HaveCount(shouldToggle ? 1 : 0);
        preset.ToggleOnClick.Should().Be(presetMode);
    }

    [Fact]
    public void CardWithoutVisibleIndicatorAutomaticallyTogglesSurfaceAndPreservesContentInteraction()
    {
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.None())
            .Add(card => card.ExpandAriaLabel, "Show notes")
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent<StatefulChild>());

        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find(".surface-toggle").GetAttribute("aria-label").Should().Be("Show notes");
        component.Find(".surface-toggle").GetAttribute("aria-expanded").Should().Be("false");
        component.Find(".card-host").Click();
        requests.Should().Equal(true);
        component.Render(parameters => parameters.Add(card => card.Expanded, true));

        component.FindComponent<StatefulChild>().Find("button").Click();
        requests.Should().Equal(true);
        component.Find(".surface-toggle").GetAttribute("aria-label").Should().Be("Collapse");
        component.Find(".card-host").Click();
        requests.Should().Equal(true, false);
        component.Render(parameters => parameters.Add(card => card.Expanded, false));
        component.Find(".surface-toggle").Click();
        requests.Should().Equal(true, false, true);
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.FindComponent<StatefulChild>().Find("button").TextContent.Should().Be("1");
    }

    [Fact]
    public void ExplicitNullOrBlankLabelUsesSurfaceFallbackOnlyWhenCurrentIndicatorIsMissing()
    {
        var requests = new List<bool>();
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.Labels("Open", "Close"))
            .Add(card => card.ExpandLabel, null)
            .Add(card => card.ExpandedChanged, value => requests.Add(value))
            .AddChildContent("Details"));

        component.Find(".surface-toggle").GetAttribute("aria-label").Should().Be("Expand");
        component.Find(".card-host").Click();
        requests.Should().Equal(true);
        component.Render(parameters => parameters.Add(card => card.Expanded, true));
        component.FindAll(".surface-toggle").Should().BeEmpty();
        component.Find(".card-host").Click();
        requests.Should().Equal(true);

        component.Render(parameters => parameters.Add(card => card.CollapseLabel, "   "));
        component.Find(".surface-toggle").GetAttribute("aria-label").Should().Be("Collapse");
        component.Find(".card-host").Click();
        requests.Should().Equal(true, false);
    }

    [Fact]
    public void CardWithoutIndicatorOrChildContentDoesNotAutomaticallyToggle()
    {
        var requests = new List<bool>();
        var clicks = 0;
        var component = Render<ExpandableCardComponent>(parameters => parameters
            .Add(card => card.IndicatorPreset, ExpansionIndicatorPreset.None())
            .Add(card => card.OnClick, _ => clicks++)
            .Add(card => card.ExpandedChanged, value => requests.Add(value)));

        component.FindAll(".expansion-trigger").Should().BeEmpty();
        component.Find(".card-host").Click();
        requests.Should().BeEmpty();
        clicks.Should().Be(1);
    }

    public sealed class StatefulChild : ComponentBase
    {
        private int _count;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, () => _count++));
            builder.AddContent(2, _count);
            builder.CloseElement();
        }
    }
}
