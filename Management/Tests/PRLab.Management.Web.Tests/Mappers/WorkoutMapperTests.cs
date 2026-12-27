using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms.Workout;

namespace PRLab.Management.Web.Tests.Mappers;

public sealed class WorkoutMapperTests
{
    [Fact]
    public void EditSnapshotPreservesIdentityAndIsolatesNestedChanges()
    {
        var assignmentId = Guid.NewGuid();
        var blockId = Guid.NewGuid();
        var segmentId = Guid.NewGuid();
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var dto = new WorkoutGetDTO
        {
            Name = "Strength",
            Visibility = VisibilityScope.Shared,
            Description = new() { Content = "Example description" },
            EstimatedDuration = new() { Minimum = TimeSpan.FromMinutes(10) },
            Blocks = [new()
            {
                Id = assignmentId, Sequence = 1, Block = new()
                {
                    Id = blockId, Name = "Main", Visibility = VisibilityScope.Private, RepeatPrescription = new() { RepeatCount = 3 },
                    Segments = [new()
                    {
                        Id = segmentId, Sequence = 1, Name = "Squats",
                        Intent = new() { WorkIntent = WorkIntent.Practice },
                        Steps =
                        [
                            new() { Id = secondId, Sequence = 2, StepKind = WorkoutStepKind.Instruction, Notes = "Finish" },
                            new()
                            {
                                Id = firstId, Sequence = 1, StepKind = WorkoutStepKind.Exercise, Exercise = new() { Id = exerciseId },
                                Prescription = new()
                                {
                                    WorkTarget = new() { TargetType = WorkTargetType.Repetitions, Value = 4 },
                                    MeasurementOverrides = [new() { Type = MeasurementType.CyclingCadence, Target = new() { Type = MeasurementType.CyclingCadence, Value = 50 } }],
                                    SideExecution = LateralityExecution.Alternating,
                                    EquipmentConfigurationOverrides = [new() { Configuration = new() { EquipmentId = Guid.NewGuid() } }],
                                    ExecutionOverrides = [new() { ExerciseStepId = Guid.NewGuid(), ExecutionDetails = new() { Intent = "Slow" } }],
                                    AssistanceOverrides = [new() { ExerciseStepId = Guid.NewGuid(), Configurations = [] }],
                                    Partition = new() { Strategy = WorkPartitionStrategy.VariableRepeats, RepeatCount = 1,
                                        RepeatDetails = [new() { Sequence = 8, Notes = "Repeat", RestAfterRepeat = new() { Policy = RestPolicy.AsNeeded } }] }
                                }
                            }
                        ]
                    }]
                }
            }]
        };

        var original = WorkoutMapper.FromWorkout(dto);
        var copy = original.Copy();
        var draftSteps = copy.Blocks.Single().Block!.Segments!.Single().Steps!;
        var moved = draftSteps.First();
        draftSteps.Remove(moved);
        draftSteps.Add(moved);
        moved.Prescription!.EquipmentConfigurationOverrides!.Clear();
        moved.Prescription.MeasurementOverrides!.Single().Target!.Value = 55;
        var update = WorkoutMapper.ToUpdateDto(copy);

        var assignment = update.Blocks.Should().ContainSingle().Which;
        assignment.Id.Should().Be(assignmentId);
        assignment.WorkoutBlockId.Should().Be(blockId);
        var segment = assignment.Block!.Segments.Should().ContainSingle().Which;
        segment.Id.Should().Be(segmentId);
        segment.Steps!.Select(step => step.Id).Should().Equal(secondId, firstId);
        segment.Steps!.Select(step => step.Sequence).Should().Equal(1, 2);
        var updatedStep = segment.Steps!.Last();
        updatedStep.ExerciseId.Should().Be(exerciseId);
        updatedStep.Prescription!.EquipmentConfigurationOverrides.Should().BeEmpty();
        updatedStep.Prescription.MeasurementOverrides!.Single().Target!.Value.Should().Be(55);
        dto.Blocks.Single().Block.Segments.Single().Steps.Last().Prescription!.MeasurementOverrides.Single().Target!.Value.Should().Be(50);
        updatedStep.Prescription.ExecutionOverrides.Should().ContainSingle();
        updatedStep.Prescription.AssistanceOverrides.Should().ContainSingle();
        updatedStep.Prescription.Partition!.RepeatDetails.Should().ContainSingle().Which.Sequence.Should().Be(1);
        original.Blocks.Single().Block!.Segments!.Single().Steps!.First().Prescription!.EquipmentConfigurationOverrides.Should().ContainSingle();
        dto.Blocks.Single().Block.Segments.Single().Steps.Last().Prescription!.EquipmentConfigurationOverrides.Should().ContainSingle();
    }

    [Fact]
    public void CreateMapsInlineAndReferencedBlocksAndTheirPrescriptions()
    {
        var existingBlockId = Guid.NewGuid();
        var exerciseId = Guid.NewGuid();
        var form = new WorkoutFormModel
        {
            Name = "  Interval training  ",
            Blocks =
            [
                new() { WorkoutBlockId = existingBlockId },
                new() { Block = new()
                {
                    Name = "Main block", RepeatPrescription = new() { RepeatCount = 3 },
                    Segments = [new()
                    {
                        Name = "Work", Intent = new() { WorkIntent = WorkIntent.Practice },
                        WorkMode = WorkMode.Intervals, IntervalPrescription = new() { Duration = TimeSpan.FromSeconds(30) },
                        Steps = [new()
                        {
                            StepKind = WorkoutStepKind.Exercise, ExerciseId = exerciseId,
                            Prescription = new() { LoadTarget = new() { Type = LoadTargetType.BodyWeight },
                                RestAfterStep = new() { Policy = RestPolicy.Fixed, Seconds = 10 } }
                        }]
                    }]
                }}
            ]
        };

        var create = WorkoutMapper.ToCreateDto(form);

        create.Name.Should().Be("Interval training");
        create.Blocks.Select(block => block.Sequence).Should().Equal(1, 2);
        create.Blocks.First().WorkoutBlockId.Should().Be(existingBlockId);
        var segment = create.Blocks.Last().Block!.Segments.Should().ContainSingle().Which;
        segment.IntervalPrescription!.Duration.Should().Be(TimeSpan.FromSeconds(30));
        segment.Steps.Should().ContainSingle().Which.Prescription!.RestAfterStep!.Seconds.Should().Be(10);
        form.Blocks[1].Sequence.Should().Be(0);
    }
}
