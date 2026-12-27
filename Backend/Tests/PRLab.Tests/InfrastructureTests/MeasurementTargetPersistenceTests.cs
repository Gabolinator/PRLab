using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using PRLab.Infrastructure.DB.Migrations;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MeasurementTargetPersistenceTests
{
    [Fact]
    public void MigrationConvertsExistingValuesBeforeRemovingLegacyColumns()
    {
        var operations = new ConsolidateMeasurementTargets().UpOperations.ToList();
        var conversion = operations.FindIndex(operation => operation is SqlOperation);
        conversion.Should().BeGreaterThan(0);
        operations.Take(conversion).OfType<AddColumnOperation>().Select(operation => operation.Name)
            .Should().BeEquivalentTo("IntentPrescription", "MeasurementTargets");
        operations.Skip(conversion + 1).Should().OnlyContain(operation => operation is DropColumnOperation);
        ((SqlOperation)operations[conversion]).Sql.Should().Contain("convert_step_prescription")
            .And.Contain("convert_cadence").And.Contain("RepeatDetails");
    }

    [Fact]
    public async Task StoresIndependentMovementDefaultsOverridesAndSegmentMeasurements()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Conditioning", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Bike", category.Id, "Fixture", WorkTargetType.Calories, MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Bike", "Fixture");
        var inherited = MeasurementTarget.New(MeasurementType.CyclingCadence, 45);
        var overridden = MeasurementTarget.New(MeasurementType.CyclingCadence, 50);
        var watts = MeasurementTarget.Watts(200);
        var heartRate = MeasurementTarget.New(MeasurementType.HeartRate, range: MeasurementTargetRange.New(140, 150), aggregation: MeasurementAggregation.Average);
        exercise.AddStep(movement.Id, WorkTarget.ForCalories(20), measurementTargets: [inherited]);
        var block = WorkoutBlock.NewBuiltIn("Measurements", WorkoutBlockType.Metcon);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Rounds", 1, WorkIntent.ForQuality, [heartRate]);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1,
            WorkoutStepPrescription.New(workTarget: WorkTarget.ForCalories(20), measurementOverrides: [MeasurementOverride.Replace(overridden), MeasurementOverride.Replace(watts)])));
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 2,
            WorkoutStepPrescription.New(workTarget: WorkTarget.ForCalories(20), measurementOverrides: [MeasurementOverride.Suppress(MeasurementType.CyclingCadence)])));
        block.AddSegment(segment);
        database.Db.AddRange(category, movement, exercise, block);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var stored = await database.Db.WorkoutBlocks.Include(item => item.Segments).ThenInclude(item => item.Steps)
            .ThenInclude(item => item.Exercise).ThenInclude(item => item!.Steps).SingleAsync(item => item.Id == block.Id);
        var storedSegment = stored.Segments.Single();
        var steps = storedSegment.Steps.OrderBy(item => item.Sequence).ToArray();
        steps[0].Exercise!.Steps.Single().MeasurementTargets.Should().Equal(inherited);
        MeasurementTargetResolver.Resolve(storedSegment.Intent, steps[0].Exercise, steps[0].Prescription).Select(item => item.Target)
            .Should().BeEquivalentTo(new[] { heartRate, overridden, watts });
        MeasurementTargetResolver.Resolve(storedSegment.Intent, steps[1].Exercise, steps[1].Prescription).Select(item => item.Target)
            .Should().Equal(heartRate);
        WorkoutStructureCopy.CopyPrescription(steps[0].Prescription!).MeasurementOverrides.Should().Equal(steps[0].Prescription!.MeasurementOverrides);
    }
}
