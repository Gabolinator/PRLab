using FluentAssertions;
using PRLab.Formatting;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Policies;
using PRLab.Formatting.Formatters.PlainText;

namespace PRLab.Tests.DomainTests.Exercices;

public sealed class ExerciseLateralityTests
{
    [Fact]
    public void AlternatingTotalPreservesRepetitionCount()
    {
        var movement = NewMovement(MovementLaterality.Unilateral);
        var exercise = Exercise.NewBuiltIn("Alternating Box Step Up", "");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);

        var step = exercise.Steps.Single();
        step.SideExecution.Should().Be(LateralityExecution.Alternating);
        step.Target.Value.Should().Be(20);
        step.Target.Scope.Should().Be(WorkTargetScope.Total);
        movement.Laterality.Should().Be(MovementLaterality.Unilateral);
        ExerciseLateralityResolver.Resolve(exercise, step, null).Should().Be(LateralityExecution.Alternating);
        ExerciseLateralityResolver.Resolve(exercise, step,
            WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(20))
                .WithLateralityExecution(LateralityExecution.NotApplicable)).Should().Be(LateralityExecution.NotApplicable);
    }

    [Theory]
    [InlineData(MovementLaterality.Bilateral, WorkTargetScope.Total)]
    [InlineData(MovementLaterality.Unilateral, WorkTargetScope.Left)]
    public void AlternatingRejectsIncompatibleMovementOrScope(MovementLaterality laterality, WorkTargetScope scope)
    {
        var movement = NewMovement(laterality);
        var action = () => ExerciseSteps.New(ExerciseId.New(), movement.Id, 1,
            WorkTarget.New(20, WorkTargetType.Repetitions, scope), movement: movement,
            sideExecution: LateralityExecution.Alternating);

        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void OmittedUpdatePreservesDefaultAndMovementChangeRevalidatesIt()
    {
        var movement = NewMovement(MovementLaterality.Unilateral);
        var bilateral = NewMovement(MovementLaterality.Bilateral);
        var exercise = Exercise.NewBuiltIn("Alternating Box Step Up", "");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);
        var step = exercise.Steps.Single();

        ExerciseUpdate Update(Movement resolved, bool clear = false) => new()
        {
            Steps = [new ExerciseStepUpdate
            {
                Id = step.Id, MovementId = resolved.Id, Sequence = 1,
                Target = step.Target, WasSideExecutionProvided = clear
            }]
        };

        exercise.Update(Update(movement), _ => movement);
        step.SideExecution.Should().Be(LateralityExecution.Alternating);

        var action = () => exercise.Update(Update(bilateral), _ => bilateral);
        action.Should().Throw<ArgumentException>();
        step.MovementId.Should().Be(movement.Id);
        step.SideExecution.Should().Be(LateralityExecution.Alternating);

        exercise.Update(Update(bilateral, true), _ => bilateral);
        step.MovementId.Should().Be(bilateral.Id);
        step.SideExecution.Should().BeNull();
    }

    [Fact]
    public void InheritedExecutionRequiresCompatibleWorkoutScope()
    {
        var movement = NewMovement(MovementLaterality.Unilateral);
        var exercise = Exercise.NewBuiltIn("Box Step Up", "");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);

        var leftTarget = WorkoutStepPrescription.New(workTarget: WorkTarget.ForRepsLeft(20));
        var action = () => WorkoutBlockSegmentStep.NewExerciseStep(
            WorkoutBlockSegmentId.New(), exercise, 1, leftTarget);
        action.Should().Throw<ArgumentException>();

        var explicitSide = leftTarget.WithLateralityExecution(LateralityExecution.LeftOnly);
        ExerciseLateralityResolver.Resolve(exercise, exercise.Steps.Single(), explicitSide)
            .Should().Be(LateralityExecution.LeftOnly);
    }

    [Fact]
    public void MultiStepDefaultsRemainIndependent()
    {
        var movement = NewMovement(MovementLaterality.Unilateral);
        var exercise = Exercise.NewBuiltIn("Combined exercise", "");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);
        exercise.AddStep(movement.Id, WorkTarget.ForRepsLeft(5), movement: movement,
            sideExecution: LateralityExecution.LeftOnly);
        var prescription = WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(1))
            .WithLateralityExecution(LateralityExecution.NotApplicable);

        exercise.Steps.OrderBy(step => step.Sequence)
            .Select(step => ExerciseLateralityResolver.Resolve(exercise, step, prescription))
            .Should().Equal(LateralityExecution.Alternating, LateralityExecution.LeftOnly);
    }

    [Fact]
    public void WorkoutFormattingUsesDefaultAndExplicitOverride()
    {
        var movement = NewMovement(MovementLaterality.Unilateral);
        var exercise = Exercise.NewBuiltIn("Box Step Up", "");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(20), movement: movement,
            sideExecution: LateralityExecution.Alternating);

        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        var inherited = WorkoutStepPrescription.New(workTarget: WorkTarget.ForReps(20));
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, inherited));
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 2,
            inherited.WithLateralityExecution(LateralityExecution.NotApplicable)));
        block.AddSegment(segment);
        var workout = Workout.NewBuiltIn("Workout", "Fixture");
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        var formatted = new PlainTextWorkoutFormatter().FormatWorkout(workout);
        formatted.Should().Contain("20 reps").And.NotContain("20 reps per side");
        formatted.Split("Alternate sides.").Should().HaveCount(2);
    }

    private static Movement NewMovement(MovementLaterality laterality) =>
        Movement.NewBuiltIn("Step Up", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, laterality);
}
