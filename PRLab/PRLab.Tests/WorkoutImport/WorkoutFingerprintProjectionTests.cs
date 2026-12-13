using PRLab.Application.WorkoutFingerprinting;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Tests.WorkoutImport;

public sealed class WorkoutFingerprintProjectionTests
{
    [Fact]
    public void PreservesTheKnownV1Fingerprints()
    {
        var fingerprints = new WorkoutFingerprintService();
        var workout = Workout.NewBuiltIn("Fixture", "Ignored metadata");
        Assert.Equal(
            "workout-v1:E0561EFF47D108CFF0F3700DADEC017C6A654741CB143B3811AC5A9EA593D980",
            fingerprints.CalculateFingerprint(workout));

        var block = WorkoutBlock.NewBuiltIn("Ignore block name", WorkoutBlockType.Strength,
            BlockRepeatPrescription.Repeat(3, prepareTime: TimeSpan.FromSeconds(15), restBetweenRepeats: RestTarget.Fixed(60)));
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Ignore segment name", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewInstructionStep(segment.Id, "  Contrôle\r\nKeep balance ", 1));
        segment.AddStep(WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(30), 2, "Breathe"));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        Assert.Equal(
            "workout-v1:2897EFBBB25DC7BF952F23AEEA084CCC096A8950DB7693D30D371A49A314CF8E",
            fingerprints.CalculateFingerprint(workout));
        var projected = WorkoutFingerprintProjector.Project(workout, WorkoutFingerprintService.Convention);
        var canonicalBlock = Assert.Single(projected.Blocks);
        Assert.Equal(3, canonicalBlock.RepeatCount);
        Assert.Equal(TimeSpan.FromSeconds(15).Ticks, canonicalBlock.PrepareTicks);
        var canonicalSteps = Assert.Single(canonicalBlock.Segments).Steps;

        segment.AddStep(WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(15), 3));

        Assert.Collection(canonicalSteps,
            step =>
            {
                Assert.Equal(WorkoutStepKind.Instruction, step.StepKind);
                Assert.Equal("Contrôle\nKeep balance", Assert.Single(step.Notes));
            },
            step =>
            {
                Assert.Equal(WorkoutStepKind.Rest, step.StepKind);
                Assert.Equal(30, step.Rest?.Seconds);
            });
    }

    [Fact]
    public void StandaloneBlockFingerprintsIgnoreIdentityAndMetadata()
    {
        IWorkoutFingerprintService fingerprints = new WorkoutFingerprintService();
        var first = WorkoutBlock.NewBuiltIn(
            "Strength",
            WorkoutBlockType.Strength,
            BlockRepeatPrescription.Repeat(2, estimatedRepeatDuration: EstimatedDuration.Seconds(60)));
        var owner = User.New("Athlete");
        var second = WorkoutBlock.NewUserCreated(
            "Another display name",
            WorkoutBlockType.Strength,
            owner,
            BlockRepeatPrescription.Repeat(2, estimatedRepeatDuration: EstimatedDuration.Seconds(90)));
        second.MarkDeleted(owner);
        AddRestSegment(first, "Recovery", 30, estimateSeconds: 60);
        AddRestSegment(second, "Another segment name", 30, estimateSeconds: 120);
        var firstSegment = Assert.Single(first.Segments);
        var secondSegment = Assert.Single(second.Segments);

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(firstSegment.Id, secondSegment.Id);
        Assert.NotEqual(Assert.Single(firstSegment.Steps).Id, Assert.Single(secondSegment.Steps).Id);
        Assert.NotEqual(first.Ownership, second.Ownership);
        Assert.NotEqual(first.Visibility, second.Visibility);
        Assert.NotEqual(first.Audit, second.Audit);
        var fingerprint = fingerprints.CalculateFingerprint(first);
        Assert.StartsWith("workout-block-v1:", fingerprint);
        Assert.Equal(fingerprint, fingerprints.CalculateFingerprint(second));
    }

    [Fact]
    public void StandaloneBlockFingerprintsDistinguishRepetitionsTimingAndOrder()
    {
        var fingerprints = new WorkoutFingerprintService();
        var original = CreateRecoveryBlock(2, 30, 60);
        var changedRepetitions = CreateRecoveryBlock(3, 30, 60);
        var changedTiming = CreateRecoveryBlock(2, 30, 90);
        var reorderedSegments = CreateRecoveryBlock(2, 60, 30);
        var fingerprint = fingerprints.CalculateFingerprint(original);

        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(changedRepetitions));
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(changedTiming));
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(reorderedSegments));
    }

    [Fact]
    public void EquipmentProjectionOrdersMatchingIdsByTheirEffectiveFields()
    {
        var first = EquipmentId.FromGuid(new Guid("10000000-0000-0000-0000-000000000001"));
        var second = EquipmentId.FromGuid(new Guid("20000000-0000-0000-0000-000000000002"));
        var low = EquipmentMeasurement.New(EquipmentConfigurationType.Height, 2m, EquipmentMeasurementUnit.Centimeters);
        var high = EquipmentMeasurement.New(EquipmentConfigurationType.Height, 10m, EquipmentMeasurementUnit.Centimeters);
        EquipmentConfiguration[] configurations =
        [
            EquipmentConfiguration.New(first, quantity: 2, measurement: high, usage: EquipmentUsage.On),
            EquipmentConfiguration.New(second, quantity: 1),
            EquipmentConfiguration.New(first, quantity: 1),
            EquipmentConfiguration.New(first, quantity: 2, measurement: low, usage: EquipmentUsage.On),
            EquipmentConfiguration.New(first, quantity: 2, measurement: low)
        ];

        var ordered = WorkoutFingerprintProjector.ProjectEquipment(configurations);
        var reversed = WorkoutFingerprintProjector.ProjectEquipment(configurations.Reverse());

        Assert.Equal(ordered, reversed);
        Assert.Equal(new[] { first.Value, first.Value, first.Value, first.Value, second.Value }, ordered.Select(item => item.EquipmentId));
        Assert.Equal(new string?[] { null, "2", "2", "10", null }, ordered.Select(item => item.Measurement?.Value));
        Assert.Null(ordered[1].Usage);
        Assert.Equal(EquipmentUsage.On, ordered[2].Usage);
    }

    [Theory]
    [InlineData(false, "Exercise")]
    [InlineData(true, "Movement")]
    public void FingerprintingRejectsUnloadedCatalogReferences(bool loadExercise, string missingReference)
    {
        var workout = Workout.NewBuiltIn("Incomplete", "Fixture");
        var block = WorkoutBlock.NewBuiltIn("Strength", WorkoutBlockType.Strength);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squat work", 1, WorkIntent.Normal);
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(MovementId.New(), WorkTarget.ForReps(1));
        var prescription = WorkoutStepPrescription.New(WorkTarget.ForReps(1));
        segment.AddStep(loadExercise
            ? WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, prescription)
            : WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise.Id, 1, prescription));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        var failure = Assert.Throws<InvalidOperationException>(
            () => new WorkoutFingerprintService().CalculateFingerprint(workout));

        Assert.StartsWith(missingReference, failure.Message);
        Assert.Contains("must be loaded", failure.Message);
    }

    private static WorkoutBlock CreateRecoveryBlock(int repeats, int firstRestSeconds, int secondRestSeconds)
    {
        var block = WorkoutBlock.NewBuiltIn("Recovery", WorkoutBlockType.Strength, BlockRepeatPrescription.Repeat(repeats));
        AddRestSegment(block, "First recovery", firstRestSeconds, estimateSeconds: 60);
        AddRestSegment(block, "Second recovery", secondRestSeconds, estimateSeconds: 60);
        return block;
    }

    private static void AddRestSegment(WorkoutBlock block, string name, int restSeconds, int estimateSeconds)
    {
        var segment = WorkoutBlockSegment.FixedWork(
            block.Id,
            name,
            block.Segments.Count + 1,
            WorkIntent.Normal,
            estimatedDuration: EstimatedDuration.Seconds(estimateSeconds));
        segment.AddStep(WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(restSeconds), 1));
        block.AddSegment(segment);
    }
}
