using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Content;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Tests.Components;

public class ContentOverrideTests : BunitContext
{
    public ContentOverrideTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./_content/PRLab.UI/js/slider.js");
    }

    [Fact]
    public void TimerContentControlsEveryNestedComponentAndCanChangeOnRerender()
    {
        var texts = new TimerTexts
        {
            Label = "CHRONOMÈTRE",
            PausedLabel = "EN PAUSE",
            SliderText = "Glisser pour terminer",
            SliderAriaLabel = "Terminer le chronomètre",
            ResumeSliderText = "Glisser pour reprendre",
            ResumeSliderAriaLabel = "Reprendre le chronomètre",
            AdjustmentUnit = "s",
            AriaLabel = "Chronomètre",
            PauseAriaLabel = "Mettre en pause",
            RestartAriaLabel = "Redémarrer",
            DecreaseAriaLabel = "Réduire le temps",
            IncreaseAriaLabel = "Augmenter le temps",
            ProgressAriaLabel = "Progression",
            UnknownTime = "Inconnu"
        };
        var preset = TimerPreset.WithAdjustments(texts) with
        {
            SliderPreset = SliderPreset.Progression() with { Label = "Independent", AriaLabel = "Independent" }
        };
        var state = new TimerState { Status = TimerStatus.Running, Progress = 25 };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.State, state)
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.OnRestartClicked, () => { }));

        component.Find("[role=group]").GetAttribute("aria-label").Should().Be("Chronomètre");
        component.Find(".timer-header").TextContent.Should().Contain("CHRONOMÈTRE");
        component.Find("[role=timer]").TextContent.Should().Be("Inconnu");
        component.Find("button[aria-label='Redémarrer']").Should().NotBeNull();
        component.Find("button[aria-label='Mettre en pause']").Should().NotBeNull();
        component.Find("button[aria-label='Réduire le temps']").TextContent.Should().Contain("s");
        component.Find("button[aria-label='Augmenter le temps']").Should().NotBeNull();
        component.Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progression");
        component.FindComponent<SliderComponent>().Instance.Label.Should().Be("Glisser pour terminer");
        component.FindComponent<SliderComponent>().Instance.AriaLabel.Should().Be("Terminer le chronomètre");

        component.Render(parameters => parameters
            .Add(timer => timer.State, state with { Status = TimerStatus.Paused })
            .Add(timer => timer.Texts, texts with { PausedLabel = "PAUSIERT", ResumeSliderText = "Weiter" })
            .Add(timer => timer.PausedLabel, null));

        component.Find(".timer-header").TextContent.Should().NotContain("PAUSIERT");
        component.FindComponent<SliderComponent>().Instance.Label.Should().Be("Weiter");
        component.FindComponent<SliderComponent>().Instance.AriaLabel.Should().Be("Reprendre le chronomètre");
        preset.SliderPreset!.Label.Should().Be("Independent");
        TimerPreset.Default.Texts.Label.Should().Be(UIDefaultTexts.Timer.Label);
        SliderPreset.Progression().Label.Should().Be(UIDefaultTexts.Slider.CompleteSet);
    }

    [Fact]
    public void ButtonGroupedContentAllowsIndividualNullOverridesAndReset()
    {
        var preset = ButtonPreset.Start();
        var texts = preset.Texts with { Text = "Démarrer", Detail = "Aujourd’hui", AriaLabel = "Démarrer la séance" };
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Detail, null)
            .Add(button => button.Texts, texts)
            .Add(button => button.Preset, preset));

        component.Find("button").TextContent.Should().Contain("Démarrer").And.NotContain("Aujourd’hui");
        component.Find("button").GetAttribute("aria-label").Should().Be("Démarrer la séance");

        component.Render(parameters => parameters.Add(button => button.Texts, null));
        component.Find("button").TextContent.Should().Contain(UIDefaultTexts.Button.Start);
        component.Find("button").GetAttribute("aria-label").Should().BeNull();
        preset.Texts.Text.Should().Be(UIDefaultTexts.Button.Start);
    }

    [Fact]
    public void ButtonIndividualTextParametersWinRegardlessOfOrderAndResetToPreset()
    {
        var preset = ButtonPreset.Start(new ButtonTexts { Text = "Preset", Detail = "Preset detail", AriaLabel = "Preset label" });
        var texts = new ButtonTexts { Text = "Group", Detail = "Group detail", AriaLabel = "Group label" };
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Text, "Individual")
            .Add(button => button.Detail, null)
            .Add(button => button.AriaLabel, null)
            .Add(button => button.Texts, texts)
            .Add(button => button.Preset, preset));

        component.Instance.Text.Should().Be("Individual");
        component.Instance.Detail.Should().BeNull();
        component.Instance.AriaLabel.Should().BeNull();

        component.Render(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Texts, texts)
            .Add(button => button.Text, null)
            .Add(button => button.Detail, string.Empty)
            .Add(button => button.AriaLabel, "Individual label"));

        component.Instance.Text.Should().BeNull();
        component.Instance.Detail.Should().BeEmpty();
        component.Find("button").GetAttribute("aria-label").Should().Be("Individual label");

        component.Render(parameters => parameters.Add(button => button.Texts, null));
        component.Instance.Text.Should().Be(preset.Texts.Text);
        component.Instance.Detail.Should().Be(preset.Texts.Detail);
        component.Instance.AriaLabel.Should().Be(preset.Texts.AriaLabel);
    }

    [Fact]
    public void TimerIndividualTextOverridesWinAndNullContentInheritsTheCurrentPreset()
    {
        var preset = TimerPreset.WithAdjustments(new TimerTexts
        {
            Label = "Preset timer", SliderText = "Preset slide", AdjustmentUnit = "sec", AriaLabel = "Preset label"
        });
        var texts = preset.Texts with { Label = "Group timer", SliderText = "Group slide", AdjustmentUnit = "s", AriaLabel = "Group label" };
        var state = new TimerState { Status = TimerStatus.Running, Progress = 25 };
        var component = Render<TimerComponent>(parameters => parameters
            .Add(timer => timer.Label, null)
            .Add(timer => timer.SliderText, "Individual slide")
            .Add(timer => timer.AdjustmentUnit, null)
            .Add(timer => timer.AriaLabel, "Individual label")
            .Add(timer => timer.Texts, texts)
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.State, state));

        component.Find(".timer-header").TextContent.Trim().Should().BeEmpty();
        component.FindComponent<SliderComponent>().Instance.Label.Should().Be("Individual slide");
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().OnlyContain(button => button.Instance.Detail == null);
        component.Find("[role=group]").GetAttribute("aria-label").Should().Be("Individual label");

        component.Render(parameters => parameters
            .Add(timer => timer.Preset, preset)
            .Add(timer => timer.Texts, texts)
            .Add(timer => timer.Label, "Individual timer")
            .Add(timer => timer.SliderText, null));

        component.Find(".timer-header").TextContent.Should().Contain("Individual timer");
        component.FindComponent<SliderComponent>().Instance.Label.Should().BeNull();
        component.FindComponents<ButtonComponent<TimeSpan>>().Should().OnlyContain(button => button.Instance.Detail == "s");

        component.Render(parameters => parameters.Add(timer => timer.Texts, null));
        component.Find(".timer-header").TextContent.Should().Contain(preset.Texts.Label!);
        component.FindComponent<SliderComponent>().Instance.Label.Should().Be(preset.Texts.SliderText);
        component.Find("[role=group]").GetAttribute("aria-label").Should().Be(preset.Texts.AriaLabel);
    }

    [Fact]
    public void StepperFormatsLabelsUsingCallerTemplatesAndIndividualLabel()
    {
        var texts = new NumericStepperTexts
        {
            Label = "Répétitions",
            DecreaseText = "Moins",
            IncreaseText = "Plus",
            DecreaseAriaLabelFormat = "{0} : diminuer",
            IncreaseAriaLabelFormat = "{0} : augmenter",
            InputAriaLabel = "Nombre de répétitions"
        };
        var preset = NumericStepperPreset.Repetitions(texts);
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.Label, "Séries")
            .Add(stepper => stepper.Value, 5));

        component.Find("label").TextContent.Should().Be("Séries");
        component.Find("button[aria-label='Séries : diminuer']").TextContent.Should().Be("Moins");
        component.Find("button[aria-label='Séries : augmenter']").TextContent.Should().Be("Plus");
        component.Find("input").GetAttribute("aria-label").Should().Be("Nombre de répétitions");

        component.Render(parameters => parameters
            .Add(stepper => stepper.Preset, NumericStepperPreset.Default));
        component.Find("label").TextContent.Should().Be(UIDefaultTexts.NumericStepper.Label);
        component.Find("button[aria-label='Decrease Value']").TextContent.Should().Be("−");
        preset.Texts.Label.Should().Be("Répétitions");
    }

    [Fact]
    public void StepperContentOverrideAndIndividualLabelTakePrecedenceOverPreset()
    {
        var preset = NumericStepperPreset.Repetitions(new NumericStepperTexts { Label = "Preset", IncreaseText = "More" });
        var texts = preset.Texts with { Label = "Group", IncreaseText = "Plus", InputAriaLabel = "Group input" };
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Individual")
            .Add(stepper => stepper.Texts, texts)
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.Value, 5));

        component.Find("label").TextContent.Should().Be("Individual");
        component.Find("button[aria-label='Increase Individual']").TextContent.Should().Be("Plus");
        component.Find("input").GetAttribute("aria-label").Should().Be("Group input");

        component.Render(parameters => parameters
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.Texts, texts)
            .Add(stepper => stepper.Label, string.Empty));

        component.Find("label").TextContent.Should().BeEmpty();

        component.Render(parameters => parameters.Add(stepper => stepper.Texts, null));
        component.Find("label").TextContent.Should().Be("Preset");
        component.Find("button[aria-label='Increase Preset']").TextContent.Should().Be("More");
        component.Find("input").GetAttribute("aria-label").Should().BeNull();
    }

    [Fact]
    public void ContentFactoriesKeepPresentationAndDefaultContentIndependent()
    {
        var texts = new ButtonTexts { Text = "Commencer", Detail = "Aujourd’hui", AriaLabel = "Démarrer" };
        var localized = ButtonPreset.Start(texts);

        localized.Texts.Should().BeSameAs(texts);
        localized.Icon.Should().Be(ButtonPreset.Start().Icon);
        localized.Dimensions.Should().Be(ButtonPreset.Start().Dimensions);
        ButtonPreset.Start().Texts.Text.Should().Be(UIDefaultTexts.Button.Start);

        var timerTexts = new TimerTexts { Label = "Chronomètre" };
        var timer = TimerPreset.WithoutAdjustments(timerTexts);

        timer.Texts.Should().BeSameAs(timerTexts);
        timer.Texts.PausedLabel.Should().Be(UIDefaultTexts.Timer.Paused);
        timer.LayoutPolicy.Should().Be(TimerPreset.WithoutAdjustments().LayoutPolicy);
    }

    [Fact]
    public void SliderCanReplaceVisibleAndAccessibleTextIndependently()
    {
        var preset = SliderPreset.Resume();
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.Label, "Glisser pour reprendre")
            .Add(slider => slider.AriaLabel, "Reprendre"));

        component.Find(".slider-content").TextContent.Should().Contain("Glisser pour reprendre");
        component.Find("button").GetAttribute("aria-label").Should().Be("Reprendre");

        component.Render(parameters => parameters
            .Add(slider => slider.Label, null)
            .Add(slider => slider.AriaLabel, "Continuer"));
        component.Find(".slider-content").TextContent.Trim().Should().BeEmpty();
        component.Find("button").GetAttribute("aria-label").Should().Be("Continuer");
        preset.Label.Should().Be(UIDefaultTexts.Slider.Resume);
    }

    [Fact]
    public void SimpleComponentsAcceptLocalizedAccessibilityText()
    {
        var icon = Render<IconComponent>(parameters => parameters
            .Add(item => item.Value, IconType.Checkmark)
            .Add(item => item.AriaLabel, "Terminé"));
        icon.Find("[role=img]").GetAttribute("aria-label").Should().Be("Terminé");

        var progress = Render<ProgressBarComponent>(parameters => parameters
            .Add(bar => bar.Preset, ProgressBarPreset.Default with { AriaLabel = "Progression" }));
        progress.Find("[role=progressbar]").GetAttribute("aria-label").Should().Be("Progression");

        var block = Render<WorkoutBlockProgressComponent>(parameters => parameters
            .Add(item => item.ProgressValues, new double[] { 10, 20 })
            .Add(item => item.AriaLabel, "Bloc")
            .Add(item => item.SectionAriaLabelFormat, "Série {1} du {0}"));
        block.FindAll("[role=progressbar]").Select(item => item.GetAttribute("aria-label"))
            .Should().Equal("Série 1 du Bloc", "Série 2 du Bloc");
    }
}
