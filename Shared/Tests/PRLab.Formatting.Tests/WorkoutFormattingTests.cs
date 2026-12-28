using System.Text;
using FluentAssertions;
using Markdig;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Formatting.Formatters.Markdown;
using PRLab.Formatting.Formatters.PlainText;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Models;
using PRLab.Formatting.Options;
using PRLab.Formatting.Presentation.Workout;
using PRLab.Formatting.Services;
using Xunit;

namespace PRLab.Formatting.Tests;

public sealed class WorkoutFormattingTests
{
    [Fact]
    public void MarkdownStructureAndPlainTextRegression()
    {
        var workout = BuildWorkout("Workout");
        var plain = Encoding.UTF8.GetString(new PlainTextWorkoutFormatter().FormatDocument([workout]).Content.Span);
        var markdown = Encoding.UTF8.GetString(new MarkdownWorkoutFormatter().FormatDocument([workout]).Content.Span);
        var html = Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().DisableHtml().Build());
        const string expectedPlain = """
            Workout
            Description

            Block 1 — Training
              Segment 1 — Main
                Complete the prescribed work.
                Target: 100 W
                Record: whether you completed the work
                1. Row
                  10 reps @ 80% of 1RM for Reference lift
                  Target: Average 140 bpm
                  Suppress Rpe (Unspecified).
                  Follow the sets below · 1 sets.
                    Set 1 · 10 reps
                      Target: RPE 8
                  Rest after this step: none
                  Movement details unavailable. Catalog equipment and position details may be incomplete.
                  Rest between reps: none
            """;
        plain.Should().Be(expectedPlain.ReplaceLineEndings(Environment.NewLine));
        html.Should().Contain("<h1>Workout</h1>").And.Contain("<p><em>Description</em></p>")
            .And.Contain("<hr />").And.Contain("<h2>Block 1 — Training</h2>").And.Contain("<h3>Segment 1 — Main</h3>")
            .And.Contain("<p>Complete the prescribed work.</p>").And.Contain("<p><strong>Record:</strong> whether you completed the work</p>")
            .And.Contain("<p><strong>1. Row</strong></p>").And.Contain("<p><strong>10 reps @ 80% of 1RM for Reference lift</strong></p>")
            .And.Contain("<li><strong>Partition:</strong> Follow the set below · 1 set.</li>")
            .And.Contain("<li><strong>Set 1 · 10 reps</strong>").And.Contain("<li><strong>Target:</strong> RPE 8</li>")
            .And.NotContain("<pre>");
        html.Split("<ul>").Should().HaveCount(3);
    }

    [Fact]
    public void MarkdownEmphasizesPrimaryPrescriptionsAndSeparatesBlocks()
    {
        var workout = BuildWorkout("Training & technique");
        var block = workout.Blocks.Single().WorkoutBlock!;
        var segment = block.Segments.Single();
        var template = segment.Steps.Single();
        var equipmentId = EquipmentId.New();
        var positionId = MovementExecutionPositionId.New();
        var component = template.Exercise!.Steps.Single();
        var movement = new MovementPresentation("Dumbbell press", null,
            new Dictionary<MovementExecutionPositionId, string> { [positionId] = "Overhead Lockout" });
        var execution = RepExecutionDetails.New(positionExecutions: [RepPositionExecutionDetails.New(positionId, RepPositionExecutionIntent.Pause, 1)]);
        var exercise = template.Exercise! with
        {
            Name = "Dumbbell press (strict)",
            Steps = [component with { Movement = movement }],
            Execution = new Dictionary<ExerciseStepsId, RepExecutionDetails> { [component.Id] = execution },
            EquipmentNames = new Dictionary<EquipmentId, string> { [equipmentId] = "Dumbbell" },
            Equipment = new([], [new(component.Id, [EquipmentConfiguration.New(equipmentId, 2)], [])])
        };
        var steps = new[]
        {
            template with
            {
                Exercise = exercise, Notes = "Keep <control> & focus", Measurements = [],
                Prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(10),
                    loadTarget: LoadTarget.ExternalLoad(15, LoadUnit.Kilogram),
                    partition: WorkPartitionPrescription.Repeated(3, RestTarget.AtLeast(120)))
            },
            template with { Sequence = 2, Measurements = [], Prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForDuration(90)) },
            template with { Sequence = 3, Measurements = [], Prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForDistance(400)) },
            template with { Sequence = 4, Measurements = [], Prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForCalories(20)) }
        };
        workout = workout with
        {
            Blocks = [workout.Blocks.Single() with { WorkoutBlock = block with { Segments = [segment with { Steps = steps }] } },
                new(2, WorkoutBlockId.New(), block with { Name = "Conditioning", BlockRepeatPrescription = BlockRepeatPrescription.Repeat(5) })]
        };

        var markdown = Encoding.UTF8.GetString(new MarkdownWorkoutFormatter().FormatDocument([workout]).Content.Span);
        markdown.Should().Contain("**1. Dumbbell press (strict)**").And.Contain("**3 sets × 10 reps @ 15 kg**")
            .And.Contain("**1 min 30 s**").And.Contain("**400 m**").And.Contain("**20 cal**")
            .And.Contain("- **Rest between sets:** at least 2 min").And.Contain("- **Equipment:** 2 × Dumbbell")
            .And.Contain("- **Execution:** Pause at Overhead Lockout for 1 s each rep.")
            .And.Contain("*Note: Keep &lt;control&gt; &amp; focus*").And.Contain("\n\n---\n\n## Block 2 — Conditioning")
            .And.Contain("**Repeat this block 5 times.**");
        var html = Markdown.ToHtml(markdown, new MarkdownPipelineBuilder().DisableHtml().Build());
        html.Should().Contain("<h1>Training &amp; technique</h1>").And.Contain("<p><strong>3 sets × 10 reps @ 15 kg</strong></p>")
            .And.Contain("<em>Note: Keep &lt;control&gt; &amp; focus</em>").And.NotContain("<control>").And.NotContain("<pre>");
        html.Split("<hr />").Should().HaveCount(3);
    }

    [Fact]
    public void PresentationRetainsEffectiveScopesAndExplicitSuppression()
    {
        var presentation = BuildWorkout("Workout");
        var segment = presentation.Blocks.Single().WorkoutBlock!.Segments.Single();
        var step = segment.Steps.Single();

        step.Measurements.Should().Contain(target => target.Scope == MeasurementTargetScope.Exercise &&
            target.Target.Aggregation == MeasurementAggregation.Average && target.Target.Value == 140);
        step.Measurements.Should().Contain(target => target.Scope == MeasurementTargetScope.Segment);
        step.Prescription!.MeasurementOverrides.Should().Contain(item => item.Target == null);
        step.Measurements.Should().NotContain(target => target.Target.Type == MeasurementType.Rpe);
        step.RepeatMeasurements[1].Should().Contain(target => target.Scope == MeasurementTargetScope.WorkRepeat &&
            target.Target.Value == 8);
        step.RepeatMeasurements[1].Should().Contain(target => target.Scope == MeasurementTargetScope.Exercise &&
            target.Target.Aggregation == MeasurementAggregation.Average);
        step.Exercise!.Steps.Single().MeasurementTargetsSpecified.Should().BeTrue();
        step.LoadReferenceNames.Values.Should().ContainSingle().Which.Should().Be("Reference lift");
    }

    [Fact]
    public void IncompleteStepRetainsRecordedPrescriptionAndExplainsUnavailableReferences()
    {
        var builder = new WorkoutPresentationBuilder();
        var prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(12),
            measurementOverrides: [MeasurementOverride.Replace(MeasurementTarget.Watts(150), ExerciseStepsId.New())]);
        var step = builder.BuildStep(new(WorkoutBlockSegmentStepId.New(), null, 1, WorkoutStepKind.Exercise,
            null, "Check movement", prescription, null, null));
        var segment = new WorkoutSegmentPresentation(WorkoutBlockSegmentId.New(), "", 1, WorkMode.FixedWork,
            null, WorkoutScoreType.None, null, null, null, null, null, [step]);
        var workout = new WorkoutPresentation(WorkoutId.New(), "Draft", null, null,
            [new(1, WorkoutBlockId.New(), new("", WorkoutBlockType.Custom, null, [segment]))]);
        var text = Encoding.UTF8.GetString(new PlainTextWorkoutFormatter().FormatDocument([workout]).Content.Span);
        text.Should().Contain("12 reps").And.Contain("Exercise name unavailable").And.Contain("Unresolved movement target: 150 W")
            .And.Contain("Select an exercise").And.Contain("Block repeat count unavailable").And.Contain("Check movement");
    }

    [Fact]
    public void RegisteredFormatsGenerateCombinedDocumentsAndValidateOptions()
    {
        var service = new FormattingService<WorkoutPresentation>([new PlainTextWorkoutFormatter(), new MarkdownWorkoutFormatter()]);
        service.Formats.Select(format => format.Extension).Should().BeEquivalentTo(".txt", ".md");
        var presentations = new[] { BuildWorkout("First [workout]"), BuildWorkout("Second workout") };

        var plain = service.FormatDocument(presentations, DocumentFormat.PlainText);
        var text = Encoding.UTF8.GetString(plain.Content.Span);
        text.Should().Contain("First [workout]").And.Contain("Second workout").And.Contain("Average 140 bpm")
            .And.Contain("80% of 1RM for Reference lift")
            .And.Contain("Suppress Rpe").And.Contain("Set 1").And.Contain("Rest after this step: none");

        var markdown = service.FormatDocument(presentations, DocumentFormat.Markdown);
        Encoding.UTF8.GetString(markdown.Content.Span).Should().Contain("# First \\[workout\\]")
            .And.Contain("\n\n---\n\n# Second workout").And.Contain("### Segment 1");
        var action = () => service.FormatDocument(presentations, DocumentFormat.Markdown, new FormattingOptions());
        action.Should().Throw<ArgumentException>();
    }

    private static WorkoutPresentation BuildWorkout(string name)
    {
        var movement = Movement.NewBuiltIn("Row", MovementCategoryId.New(), "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Row", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(10), movement: movement,
            measurementTargets: [MeasurementTarget.New(MeasurementType.HeartRate, 140, aggregation: MeasurementAggregation.Average),
                MeasurementTarget.Rpe(7)]);
        var repeat = WorkRepeatPrescription.New(1, WorkTarget.ForReps(10),
            measurementOverrides: [MeasurementOverride.Replace(MeasurementTarget.Rpe(8))]);
        var referenceId = ExerciseId.New();
        var prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(10), restAfterStep: RestTarget.None(),
            loadTarget: LoadTarget.PercentageOfOneRepMax(80, LoadReference.Exercise(referenceId)),
            partition: WorkPartitionPrescription.VariableRepeats([repeat]),
            measurementOverrides: [MeasurementOverride.Suppress(MeasurementType.Rpe)]);
        var workout = Workout.NewBuiltIn(name, "Description");
        var block = WorkoutBlock.NewBuiltIn("Training", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Main", 1, WorkIntent.Normal, [MeasurementTarget.Watts(100)]);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, prescription));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        return new WorkoutPresentationBuilder().Build(new(workout,
            ExerciseNames: new Dictionary<ExerciseId, string> { [referenceId] = "Reference lift" }));
    }
}
