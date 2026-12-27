using FluentAssertions;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Policies;

namespace PRLab.Tests.DomainTests;

public sealed class MeasurementResolutionTests
{
    [Theory]
    [InlineData(MeasurementType.CyclingCadence)]
    [InlineData(MeasurementType.RunningCadence)]
    [InlineData(MeasurementType.StrokeRate)]
    [InlineData(MeasurementType.Speed)]
    public void SupportsPositiveExactAndRangeMeasurements(MeasurementType type)
    {
        MeasurementTarget.New(type, 1, aggregation: MeasurementAggregation.Instantaneous).Value.Should().Be(1);
        var range = MeasurementTargetRange.New(1, 3);
        MeasurementTarget.New(type, range: range, aggregation: MeasurementAggregation.Maximum).Range.Should().Be(range);
        Action invalid = () => MeasurementTarget.New(type, 0);
        invalid.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ComposedMovementOverridesDoNotChangeSegmentOrOtherMovementTargets()
    {
        var exercise = Exercise.NewBuiltIn("Bike and run", "Fixture");
        var cycle = MeasurementTarget.New(MeasurementType.CyclingCadence, 50);
        var running = MeasurementTarget.New(MeasurementType.RunningCadence, 160);
        exercise.AddStep(MovementId.New(), WorkTarget.ForCalories(20), measurementTargets: [cycle]);
        exercise.AddStep(MovementId.New(), WorkTarget.ForDistance(100), measurementTargets: [running]);
        var bike = exercise.Steps.First();
        var run = exercise.Steps.Last();
        var averageHeartRate = MeasurementTarget.New(MeasurementType.HeartRate, range: MeasurementTargetRange.New(140, 150), aggregation: MeasurementAggregation.Average);
        var localHeartRate = MeasurementTarget.New(MeasurementType.HeartRate, 160, aggregation: MeasurementAggregation.Instantaneous);
        var power = MeasurementTarget.Watts(200);
        var overrideCadence = MeasurementTarget.New(MeasurementType.CyclingCadence, 55);
        var intent = WorkIntentPrescription.New(WorkIntent.ForQuality, [averageHeartRate]);
        var prescription = WorkoutStepPrescription.New(measurementOverrides:
            [MeasurementOverride.Replace(power), MeasurementOverride.Replace(localHeartRate),
             MeasurementOverride.Replace(overrideCadence, bike.Id), MeasurementOverride.Suppress(MeasurementType.RunningCadence, exerciseStepId: run.Id)]);

        var effective = MeasurementTargetResolver.Resolve(intent, exercise, prescription);
        effective.Select(item => item.Target).Should().BeEquivalentTo(new[] { averageHeartRate, localHeartRate, power, overrideCadence });
        effective.Single(item => item.Target == averageHeartRate).Scope.Should().Be(MeasurementTargetScope.Segment);
        effective.Single(item => item.Target == overrideCadence).ExerciseStepId.Should().Be(bike.Id);
        MeasurementTargetResolver.Resolve(intent, exercise, WorkoutStepPrescription.New()).Select(item => item.Target)
            .Should().BeEquivalentTo(new[] { averageHeartRate, cycle, running });

        var repeat = WorkRepeatPrescription.New(1, measurementOverrides: [MeasurementOverride.Suppress(MeasurementType.Watts)]);
        var repeatTargets = MeasurementTargetResolver.Resolve(intent, exercise, prescription, repeat);
        repeatTargets.Should().NotContain(item => item.Target == power);
        repeatTargets.Should().Contain(item => item.Target == averageHeartRate && item.Scope == MeasurementTargetScope.Segment);
    }

    [Fact]
    public void RejectsConflictsAndTreatsOrderingAsIrrelevant()
    {
        var first = MeasurementTarget.Watts(200);
        var second = MeasurementTarget.HeartRate(130);
        WorkIntentPrescription.New(WorkIntent.Normal, [first, second]).Should()
            .Be(WorkIntentPrescription.New(WorkIntent.Normal, [second, first]));
        Action duplicate = () => WorkIntentPrescription.New(WorkIntent.Normal, [first, MeasurementTarget.Watts(250)]);
        duplicate.Should().Throw<ArgumentException>();
        Action conflicting = () => WorkoutStepPrescription.New(measurementOverrides:
            [MeasurementOverride.Replace(first), MeasurementOverride.Suppress(MeasurementType.Watts)]);
        conflicting.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void OmittedRepeatTargetsPreserveExistingOverridesWhileEmptyClears()
    {
        var target = MeasurementOverride.Replace(MeasurementTarget.Watts(200));
        var work = WorkTarget.ForCalories(20);
        var previous = WorkPartitionPrescription.VariableRepeats(
            [WorkRepeatPrescription.New(1, work, measurementOverrides: [target])]);
        var omitted = WorkoutStepPrescription.New(partition: WorkPartitionPrescription.VariableRepeats(
            [WorkRepeatPrescription.New(1, work)]));
        var cleared = WorkoutStepPrescription.New(partition: WorkPartitionPrescription.VariableRepeats(
            [WorkRepeatPrescription.New(1, work, measurementOverrides: [])]));

        WorkoutStructureCopy.CopyPrescription(omitted, previousPartition: previous).Partition!.RepeatDetails
            .Single().MeasurementOverrides.Should().Equal(target);
        WorkoutStructureCopy.CopyPrescription(cleared, previousPartition: previous).Partition!.RepeatDetails
            .Single().MeasurementOverrides.Should().BeEmpty();
    }
}
