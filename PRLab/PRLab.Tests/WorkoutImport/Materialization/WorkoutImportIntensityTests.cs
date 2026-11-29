using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Infrastructure.WorkoutImport.Materialization;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportIntensityTests
{
    [Fact]
    public void ExplicitSegmentIntensityTakesPrecedenceOverInheritedBlockIntensity()
    {
        var catalog = new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(
            [],
            exercise => exercise.Id,
            exercise => exercise.NameKey));
        var factory = new WorkoutImportBlockFactory(catalog);
        var explicitIntensity = TargetIntensity.CaloriesPerHour(650);
        var draftBlock = new WorkoutBlockImportDraft
        {
            Name = "Training",
            Intensity = IntensityLevel.Low,
            Segments =
            [
                new() { Name = "Inherited", WorkMode = WorkMode.FixedWork },
                new() { Name = "Explicit", WorkMode = WorkMode.FixedWork, DraftIntensity = explicitIntensity }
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
            inherited => Assert.Equal(TargetIntensity.Qualitative(IntensityLevel.Low), inherited.Intent.TargetIntensity),
            explicitSegment => Assert.Equal(explicitIntensity, explicitSegment.Intent.TargetIntensity));
        Assert.Null(Assert.Single(blockWithoutIntensity.Segments).Intent.TargetIntensity);
    }

    [Fact]
    public void RateConversionRejectsRatesWithNoDomainMapping()
    {
        var draft = new WorkoutRateImportDraft
        {
            Value = 650,
            Metric = WorkoutRateMetric.Calories,
            Period = WorkoutRatePeriod.Minute
        };

        Assert.Throws<NotSupportedException>(() => draft.ToTargetIntensity());
    }
}
