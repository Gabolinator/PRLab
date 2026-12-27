using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Components.Forms.Workout;
using PRLab.Management.Web.Components.Pages.Workout;
using PRLab.Management.Web.Models.Forms.Workout;

namespace PRLab.Management.Web.Tests.Components.Pages.Workout;

public sealed class WorkoutCadenceTests : BunitContext, IAsyncLifetime
{
    public WorkoutCadenceTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Render<MudPopoverProvider>();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task EditOverrideAndReadOnlyDisplayKeepCadenceIndependent()
    {
        var prescription = new WorkoutStepPrescriptionPutDTO
        {
            MeasurementOverrides = [new() { Type = MeasurementType.CyclingCadence, Target = new() { Type = MeasurementType.CyclingCadence, Value = 50 } }],
            WorkTarget = new() { Value = 20, TargetType = WorkTargetType.Calories },
            IntentOverride = new() { WorkIntent = WorkIntent.ForQuality }
        };
        var editor = new WorkoutEditorContext(false, () => { }, [], [], [], []);
        var cut = Render<CascadingValue<WorkoutEditorContext>>(parameters => parameters
            .Add(component => component.Value, editor)
            .AddChildContent<WorkoutStepPrescriptionFields>(fields => fields.Add(component => component.Prescription, prescription)));
        var input = cut.FindComponents<MudNumericField<double?>>()
            .Single(component => component.Instance.Label == "Value (rpm)");
        await cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(55));
        prescription.MeasurementOverrides!.Single().Target!.Value.Should().Be(55);
        prescription.WorkTarget.Value.Should().Be(20);
        prescription.IntentOverride.WorkIntent.Should().Be(WorkIntent.ForQuality);

        var details = Render<WorkoutPrescriptionOverrides>(parameters => parameters.Add(component => component.Prescription,
            new WorkoutStepPrescription { MeasurementOverrides = prescription.MeasurementOverrides }));
        details.Markup.Should().Contain("Measurement override").And.Contain("55").And.Contain("rpm");
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Suppress instead").Click();
        prescription.MeasurementOverrides.Single().Target.Should().BeNull();
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Remove override / restore inheritance").Click();
        prescription.MeasurementOverrides.Should().BeEmpty();
    }

    [Fact]
    public void CollectionEditorAddsDistinctTargetsWithAnApplicableRepresentation()
    {
        var targets = new List<MeasurementTarget>();
        var editor = Render<MeasurementTargetCollectionEditor>(parameters => parameters.Add(component => component.Items, targets));
        for (var index = 0; index < Enum.GetValues<MeasurementType>().Length; index++)
        {
            editor.FindAll("button").Single(button => button.TextContent.Trim() == "Add measurement target").Click();
        }

        targets.Select(target => target.Type).Should().OnlyHaveUniqueItems();
        targets.Single(target => target.Type == MeasurementType.Pace).PaceTarget.Should().NotBeNull();
        targets.Single(target => target.Type == MeasurementType.Qualitative).Level.Should().NotBeNull();
        targets.Where(target => target.Type is not (MeasurementType.Pace or MeasurementType.Qualitative))
            .Should().OnlyContain(target => target.Value == 1);
    }
}
