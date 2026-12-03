using System.Text.Json;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Tests.DomainTests.Exercices;

public sealed class WorkPartitionPrescriptionTests
{
    [Fact]
    public void DistinguishesAbsentRestFromExplicitNoRest()
    {
        Assert.Null(WorkPartitionPrescription.SplitAnyhow().RestBetweenRepeats);
        Assert.Equal(RestTarget.None(), WorkPartitionPrescription.SplitAnyhow(RestTarget.None()).RestBetweenRepeats);
        Assert.Equal(RestTarget.AtLeast(120), WorkPartitionPrescription.SplitAnyhow(RestTarget.AtLeast(120)).RestBetweenRepeats);
        Assert.Null(WorkPartitionPrescription.Repeated(2).RestBetweenRepeats);
        Assert.Equal(RestTarget.Fixed(60), WorkPartitionPrescription.Repeated(2, RestTarget.Fixed(60)).RestBetweenRepeats);
        Assert.Null(WorkPartitionPrescription.Unbroken().RestBetweenRepeats);
    }

    [Fact]
    public void KeepsRepeatOverridesAndNormalizesSequence()
    {
        var first = WorkRepeatPrescription.New(1, WorkTarget.ForReps(8));
        var second = WorkRepeatPrescription.New(2, WorkTarget.ForReps(6), restAfterRepeat: RestTarget.None());
        var partition = WorkPartitionPrescription.VariableRepeats([second, first], RestTarget.Fixed(45));
        Assert.Equal(2, partition.RepeatCount);
        Assert.Equal(new[] { first, second }, partition.RepeatDetails);
        Assert.Null(partition.RepeatDetails[0].RestAfterRepeat);
        Assert.Equal(RestTarget.None(), partition.RepeatDetails[1].RestAfterRepeat);
        Assert.Equal(RestTarget.Fixed(45), partition.RestBetweenRepeats);
        Assert.Throws<ArgumentException>(() => WorkPartitionPrescription.VariableRepeats([first, first]));
        Assert.Throws<ArgumentException>(() => WorkPartitionPrescription.VariableRepeats([]));
        Assert.Throws<ArgumentException>(() => WorkPartitionPrescription.Repeated(0));
        Assert.Throws<ArgumentException>(() => WorkPartitionPrescription.Repeated(1, RestTarget.None()));
    }

    [Theory]
    [InlineData(WorkPartitionStrategy.Unbroken, null, true, false)]
    [InlineData(WorkPartitionStrategy.Unbroken, 2, false, false)]
    [InlineData(WorkPartitionStrategy.SplitAnyhow, 2, false, false)]
    [InlineData(WorkPartitionStrategy.SplitAnyhow, null, false, true)]
    [InlineData(WorkPartitionStrategy.Unbroken, null, false, true)]
    [InlineData((WorkPartitionStrategy)999, null, false, false)]
    public void DeserializationRejectsContradictoryStrategyData(
        WorkPartitionStrategy strategy, int? count, bool hasRest, bool hasDetails)
    {
        var json = JsonSerializer.Serialize(new
        {
            Strategy = strategy,
            RepeatCount = count,
            RestBetweenRepeats = hasRest ? RestTarget.None() : null,
            RepeatDetails = hasDetails ? new[] { WorkRepeatPrescription.New(1, WorkTarget.ForReps(8)) } : []
        });

        Assert.ThrowsAny<ArgumentException>(() => JsonSerializer.Deserialize<WorkPartitionPrescription>(json));
    }
}
