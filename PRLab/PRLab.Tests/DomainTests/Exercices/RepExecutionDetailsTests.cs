using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Tests.DomainTests.Exercices;

public sealed class RepExecutionDetailsTests
{
    [Fact]
    public void EmptyAndInstructionOnlyPrescriptionsAreDistinct()
    {
        var empty = RepExecutionDetails.Empty();
        Assert.True(empty.IsEmpty());
        Assert.Null(empty.Eccentric);
        Assert.Null(empty.Concentric);
        Assert.Empty(empty.PositionExecutions);
        Assert.Null(empty.Intent);
        Assert.Equal(empty, RepExecutionDetails.New(intent: "  "));
        var instruction = RepExecutionDetails.New(intent: "  Keep form strict.  ");
        Assert.False(instruction.IsEmpty());
        Assert.Equal("Keep form strict.", instruction.Intent);
    }

    [Fact]
    public void DynamicPhasesSupportDurationIntentAndTheirCombination()
    {
        var eccentric = RepPhaseExecutionDetails.New(durationSeconds: 3);
        var concentric = RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive);
        var combined = RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Controlled, 2);
        Assert.Equal(3, eccentric.DurationSeconds);
        Assert.Null(eccentric.Intent);
        Assert.Equal(RepPhaseExecutionIntent.Explosive, concentric.Intent);
        Assert.Null(concentric.DurationSeconds);
        Assert.Equal(2, combined.DurationSeconds);
        Assert.Equal(RepPhaseExecutionIntent.Controlled, combined.Intent);
        Assert.Equal(0, RepPhaseExecutionDetails.New(durationSeconds: 0).DurationSeconds);
        Assert.Null(RepExecutionDetails.New(eccentric: eccentric).Concentric);
        Assert.Null(RepExecutionDetails.New(concentric: concentric).Eccentric);
        Assert.Throws<ArgumentException>(() => RepPhaseExecutionDetails.New());
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPhaseExecutionDetails.New(durationSeconds: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPhaseExecutionDetails.New((RepPhaseExecutionIntent)4));
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPhaseExecutionDetails.New((RepPhaseExecutionIntent)6));
    }

    [Fact]
    public void PositionInstructionsValidateIdentityIntentAndDuration()
    {
        var id = MovementExecutionPositionId.New();
        Assert.Throws<ArgumentException>(() => RepPositionExecutionDetails.New(default, RepPositionExecutionIntent.Pause));
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPositionExecutionDetails.New(id, (RepPositionExecutionIntent)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPositionExecutionDetails.New(id, RepPositionExecutionIntent.Pause, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => RepPositionExecutionDetails.New(id, RepPositionExecutionIntent.IsometricHold, -1));
        Assert.Null(RepPositionExecutionDetails.New(id, RepPositionExecutionIntent.Pause).DurationSeconds);
    }

    [Fact]
    public void PositionOrderDoesNotAffectValueEqualityAndInputCannotMutateTheValue()
    {
        var pause = RepPositionExecutionDetails.New(MovementExecutionPositionId.New(), RepPositionExecutionIntent.Pause, 2);
        var hold = RepPositionExecutionDetails.New(MovementExecutionPositionId.New(), RepPositionExecutionIntent.IsometricHold, 5);
        List<RepPositionExecutionDetails> source = [pause, hold];
        var details = RepExecutionDetails.New(positionExecutions: source);
        source.Clear();

        var reordered = RepExecutionDetails.New(positionExecutions: [hold, pause]);
        Assert.Equal(details, reordered);
        Assert.Equal(details.GetHashCode(), reordered.GetHashCode());
        Assert.Equal(2, details.PositionExecutions.Count);
        Assert.Null(details.Eccentric);
        Assert.NotEqual(details, RepExecutionDetails.New(
            eccentric: RepPhaseExecutionDetails.New(durationSeconds: 3), positionExecutions: [hold, pause]));
        Assert.Throws<ArgumentException>(() => RepExecutionDetails.New(positionExecutions:
            [pause, RepPositionExecutionDetails.New(pause.PositionId, RepPositionExecutionIntent.IsometricHold, 5)]));
    }
}