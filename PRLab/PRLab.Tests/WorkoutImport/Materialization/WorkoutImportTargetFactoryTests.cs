using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportTargetFactoryTests
{
    public static TheoryData<WorkoutRestImportDraft, RestTarget> RestMappings => new()
    {
        { new() { Policy = RestPolicy.None }, RestTarget.None() },
        { new() { Policy = RestPolicy.Fixed, Seconds = 30 }, RestTarget.Fixed(30) },
        { new() { Policy = RestPolicy.NoMoreThan, MaximumSeconds = 45 }, RestTarget.NoMoreThan(45) },
        { new() { Policy = RestPolicy.AtLeast, MinimumSeconds = 60 }, RestTarget.AtLeast(60) },
        { new() { Policy = RestPolicy.Range, MinimumSeconds = 30, MaximumSeconds = 45 }, RestTarget.Range(30, 45) },
        { new() { Policy = RestPolicy.AsNeeded }, RestTarget.AsNeeded() },
        { new() { Policy = RestPolicy.UntilRecovered }, RestTarget.UntilRecovered() }
    };

    [Theory]
    [MemberData(nameof(RestMappings))]
    public void PreservesStructuredRestPolicies(WorkoutRestImportDraft draft, RestTarget expected)
    {
        Assert.Equal(expected, WorkoutImportTargetFactory.CreateRestTarget(draft, "Fixture"));
    }

    [Fact]
    public void RetainsRestContextAndOriginalException()
    {
        var draft = new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast };
        var error = Assert.Throws<WorkoutImportMaterializationException>(
            () => WorkoutImportTargetFactory.CreateRestTarget(draft, "Between rounds"));

        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidPrescription, error.Code);
        Assert.Contains("Between rounds", error.Message);
        Assert.Contains("AtLeast", error.Message);
        Assert.IsType<ArgumentException>(error.InnerException);
    }
}
