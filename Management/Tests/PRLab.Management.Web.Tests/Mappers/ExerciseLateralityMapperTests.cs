using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;

namespace PRLab.Management.Web.Tests.Mappers;

public sealed class ExerciseLateralityMapperTests
{
    [Fact]
    public void ExerciseFormMapsSideExecutionAndAllowsClearing()
    {
        var movementId = Guid.NewGuid();
        var exercise = new ExerciseGetDTO
        {
            Id = Guid.NewGuid(), Name = "Alternating Box Step Up",
            Blocks = [new ExerciseStepGetDTO
            {
                Id = Guid.NewGuid(), Sequence = 1,
                Movement = new() { Id = movementId, Name = "Step Up" },
                Target = new() { Value = 20, TargetType = WorkTargetType.Repetitions, Scope = WorkTargetScope.Total },
                SideExecution = LateralityExecution.Alternating
            }]
        };

        var model = ExerciseMapper.FromExercise(exercise);
        var step = model.Steps.Single();
        step.SideExecution.Should().Be(LateralityExecution.Alternating);
        step.AllowedSides(new() { Laterality = MovementLaterality.Unilateral }).Should().Contain(LateralityExecution.Alternating);
        step.AllowedSides(new() { Laterality = MovementLaterality.Bilateral }).Should().NotContain(LateralityExecution.Alternating);
        ExerciseMapper.ToCreateDto(model).Steps.Single().SideExecution.Should().Be(LateralityExecution.Alternating);
        ExerciseMapper.ToUpdateDto(model).Blocks!.Single().SideExecution.Should().Be(LateralityExecution.Alternating);

        step.SideExecution = null;
        ExerciseMapper.ToUpdateDto(model).Blocks!.Single().SideExecution.Should().BeNull();
    }
}
