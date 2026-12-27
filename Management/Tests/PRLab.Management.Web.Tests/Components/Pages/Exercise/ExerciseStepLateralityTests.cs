using Bunit;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Components.Forms.Exercise;
using PRLab.Management.Web.Components.Pages.Exercise;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Tests.Components.Pages.Exercise;

public sealed class ExerciseStepLateralityTests : BunitContext, IAsyncLifetime
{
    public ExerciseStepLateralityTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task StepFieldsAllowSelectionAndClearing()
    {
        var movement = new MovementGetDTO
        {
            Id = Guid.NewGuid(), Name = "Step Up", Laterality = MovementLaterality.Unilateral
        };
        var model = new ExerciseStepFormModel
        {
            Movement = new MovementReference(movement.Id, movement.Name),
            Scope = WorkTargetScope.Total
        };
        var cut = Render<ExerciseStepFields>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.Movements, new[] { movement }));
        var select = cut.FindComponent<MudSelect<LateralityExecution?>>();
        select.Instance.Clearable.Should().BeTrue();

        await cut.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(LateralityExecution.Alternating));
        model.SideExecution.Should().Be(LateralityExecution.Alternating);
        await cut.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync((LateralityExecution?)null));
        model.SideExecution.Should().BeNull();

        await cut.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(LateralityExecution.Alternating));
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<WorkTargetScope>>().Instance.ValueChanged.InvokeAsync(WorkTargetScope.Left));
        model.SideExecution.Should().BeNull();
    }

    [Fact]
    public void StepDetailsDisplayExplicitSideExecution()
    {
        var cut = Render<ExerciseStepDetails>(parameters => parameters
            .Add(component => component.LinkReferences, false)
            .Add(component => component.Step, new ExerciseStepGetDTO
            {
                Movement = new() { Id = Guid.NewGuid(), Name = "Step Up" },
                Target = new() { Value = 20, Scope = WorkTargetScope.Total, TargetType = WorkTargetType.Repetitions },
                SideExecution = LateralityExecution.Alternating
            }));
        cut.Markup.Should().Contain("Side execution").And.Contain("Alternating");
    }

    [Fact]
    public async Task CadenceCanBeEditedClearedAndDisplayed()
    {
        var model = new ExerciseStepFormModel { MeasurementTargets = [new() { Type = MeasurementType.CyclingCadence, Value = 50 }] };
        var fields = Render<ExerciseStepFields>(parameters => parameters.Add(component => component.Model, model));
        var input = fields.FindComponents<MudNumericField<double?>>()
            .Single(component => component.Instance.Label == "Value (rpm)");
        await fields.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(55));
        model.MeasurementTargets.Single().Value.Should().Be(55);
        fields.FindAll("button").Single(button => button.TextContent.Trim() == "Remove target").Click();
        model.MeasurementTargets.Should().BeEmpty();

        var details = Render<ExerciseStepDetails>(parameters => parameters
            .Add(component => component.LinkReferences, false)
            .Add(component => component.Step, new ExerciseStepGetDTO
            {
                Movement = new() { Id = Guid.NewGuid(), Name = "Bike" },
                Target = new() { Value = 20, TargetType = WorkTargetType.Calories },
                MeasurementTargets = [new() { Type = MeasurementType.CyclingCadence, Value = 50 }]
            }));
        details.Markup.Should().Contain("Measurement target").And.Contain("CyclingCadence").And.Contain("50");
    }
}
