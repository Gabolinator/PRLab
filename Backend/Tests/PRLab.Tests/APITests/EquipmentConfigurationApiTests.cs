using PRLab.Application.Features.Exercise;
using System.Text.Json;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.Tests.APITests;

public sealed class EquipmentConfigurationApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = ApiTestJson.Options;

    [Fact]
    public void ExercisePostAndPutPreserveOptionalSettingsAndExplicitClearing()
    {
        var equipmentId = EquipmentId.New();
        var movementId = MovementId.New();
        var post = new ExercisePostDTO
        {
            Name = "Box Step Up",
            Visibility = VisibilityScope.Private,
            Steps =
            [
                new()
                {
                    MovementId = movementId,
                    Sequence = 1,
                    Target = new() { Value = 8, TargetType = WorkTargetType.Repetitions },
                    EquipmentConfigurations =
                    [
                        new(equipmentId, Measurement: new(EquipmentConfigurationType.Height, 61, EquipmentMeasurementUnit.Centimeters),
                            Usage: EquipmentUsage.On)
                    ]
                }
            ]
        };
        var exercise = ExerciseFactory.Create(ExerciseCommandMapper.ToCreateCommand(RoundTrip(post)), User.Admin());
        var step = Assert.Single(exercise.Steps);
        var configuration = Assert.Single(step.EquipmentConfigurations);
        Assert.Null(configuration.Quantity);
        Assert.Equal(equipmentId, configuration.EquipmentId);
        Assert.Equal(61, configuration.Measurement!.Value);
        Assert.Equal(EquipmentUsage.On, configuration.Usage);
        Assert.Equal(EquipmentConfigurationDTO.FromDomain(configuration),
            RoundTrip(EquipmentConfigurationDTO.FromDomain(configuration)));

        exercise.Update(ExerciseUpdateMapper.ToUpdate(new ExercisePutDTO { Name = "Box Step Up Renamed" }));
        Assert.Same(step, Assert.Single(exercise.Steps));
        Assert.Single(step.EquipmentConfigurations);

        var update = new ExercisePutDTO
        {
            Name = "Box Step Up Renamed",
            Blocks =
            [
                new()
                {
                    Id = step.Id,
                    MovementId = movementId,
                    Sequence = 1,
                    Target = new() { Value = 10, TargetType = WorkTargetType.Repetitions },
                    EquipmentConfigurations = []
                }
            ]
        };
        exercise.Update(ExerciseUpdateMapper.ToUpdate(RoundTrip(update)));
        Assert.Same(step, Assert.Single(exercise.Steps));
        Assert.Empty(step.EquipmentConfigurations);
    }

    [Fact]
    public void NestedWorkoutPrescriptionJsonPreservesOverrideTargetAndPartialSettings()
    {
        var target = ExerciseStepsId.New();
        var configuration = EquipmentConfiguration.New(EquipmentId.New(),
            measurement: EquipmentMeasurement.New(EquipmentConfigurationType.Height, 61, EquipmentMeasurementUnit.Centimeters),
            usage: EquipmentUsage.On);
        var prescription = WorkoutStepPrescription.New(
            equipmentConfigurationOverrides: [new EquipmentConfigurationOverride(configuration, target)]);

        var restored = RoundTrip(prescription);
        var item = Assert.Single(restored.EquipmentConfigurationOverrides);
        Assert.Equal(target, item.ExerciseStepId);
        Assert.Equal(configuration, item.Configuration);
        Assert.Null(item.Configuration.Quantity);
    }

    private static T RoundTrip<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!;
}
