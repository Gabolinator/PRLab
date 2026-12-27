using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportIntensityTests
{
    [Fact]
    public void ExplicitSegmentIntensityTakesPrecedenceOverInheritedBlockIntensity()
    {
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var factory = new WorkoutImportBlockFactory(catalogs);
        var explicitIntensity = MeasurementTarget.CaloriesPerHour(650);
        var draftBlock = new WorkoutBlockImportDraft
        {
            Name = "Training",
            Intensity = IntensityLevel.Low,
            Segments =
            [
                new() { Name = "Inherited", WorkMode = WorkMode.FixedWork },
                new() { Name = "Explicit", WorkMode = WorkMode.FixedWork, MeasurementTargets = [explicitIntensity] }
            ]
        };

        var block = factory.CreateFromBlockDraft(draftBlock, User.Admin());
        var blockWithoutIntensity = factory.CreateFromBlockDraft(draftBlock with
        {
            Intensity = null,
            Segments = [draftBlock.Segments[0]]
        }, User.Admin());

        Assert.Collection(
            block.Segments,
            inherited => Assert.Equal(MeasurementTarget.Qualitative(IntensityLevel.Low), inherited.Intent.MeasurementTargets.Single()),
            explicitSegment => Assert.Contains(explicitIntensity, explicitSegment.Intent.MeasurementTargets));
        Assert.Empty(Assert.Single(blockWithoutIntensity.Segments).Intent.MeasurementTargets);
    }

    [Fact]
    public void MeasurementTypesHaveExplicitValidatedUnits()
    {
        Assert.Throws<ArgumentException>(() => MeasurementTarget.New(MeasurementType.Speed, -1));
        Assert.Equal(50, MeasurementTarget.New(MeasurementType.CyclingCadence, 50).Value);
    }
}
