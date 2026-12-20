using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Tests.Mappers;

public sealed class MovementMapperTests
{
    [Fact]
    public void EditMapping_ShouldRetainAllRolesAndRelationshipsAndClearOptionalValues()
    {
        var categoryId = Guid.NewGuid();
        var muscleId = Guid.NewGuid();
        var equipmentId = Guid.NewGuid();
        var positionId = Guid.NewGuid();
        var dto = new MovementGetDTO
        {
            Id = Guid.NewGuid(), Name = "Squat", Category = new() { Id = categoryId, Name = "Strength" },
            Description = new() { Content = "Description" }, Visibility = VisibilityScope.Shared,
            DefaultWorkTargetType = WorkTargetType.Repetitions, AllowedWorkTargetTypes = [WorkTargetType.Repetitions],
            AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad], Aliases = ["SQ"],
            Laterality = MovementLaterality.Bilateral, Technique = MovementTechnique.Strict,
            PrimaryPattern = MovementPattern.Squat, Patterns = [MovementPattern.Squat],
            StabilizerMuscles = [new() { Id = muscleId, Name = "Core" }],
            EquipmentRequirements = [new() { GroupKey = "bar", Kind = EquipmentRequirementKind.RequiredGroup,
                Options = [new() { Id = equipmentId, Name = "Barbell" }] }],
            ExecutionPositions = [new() { Id = positionId, Name = "Bottom", SupportsPause = true }],
            DefaultExecutionPositions = [new() { Intent = RepPositionExecutionIntent.Pause, PositionId = positionId }]
        };

        var original = MovementMapper.FromMovement(dto);
        var model = original.Copy();
        model.Name = " Front squat ";
        model.Technique = null;
        model.PrimaryPattern = null;
        model.Aliases.Clear();
        model.AllowedLoadTargetTypes.Clear();
        model.EquipmentRequirements[0].Equipment.Clear();

        original.Aliases.Should().Equal("SQ");
        original.EquipmentRequirements[0].Equipment.Should().ContainSingle();
        original.DefaultPositions[RepPositionExecutionIntent.Pause].Should().Be(positionId);
        model.EquipmentRequirements.Clear();
        var update = MovementMapper.ToUpdateDto(model);
        update.Name.Should().Be("Front squat");
        update.MovementCategoryId.Should().Be(categoryId);
        update.Muscles.Should().ContainSingle().Which.Role.Should().Be(MuscleRole.Stabilizer);
        update.Muscles!.Single().MuscleId.Should().Be(muscleId);
        update.EquipmentRequirements.Should().BeEmpty();
        update.Aliases.Should().BeEmpty();
        update.AllowedLoadTargetTypes.Should().BeEmpty();
        update.Patterns.Should().Equal(MovementPattern.Squat);
        update.PrimaryPattern.Should().BeNull();
        update.Technique.Should().BeNull();

        var visible = MovementMapper.WithVisibility(dto, VisibilityScope.Public);
        visible.Should().NotBeSameAs(dto);
        visible.EquipmentRequirements.Should().BeSameAs(dto.EquipmentRequirements);
        dto.Visibility.Should().Be(VisibilityScope.Shared);
    }

    [Fact]
    public void CreateMapping_ShouldMapPositionDefaultsByNameAndEquipmentGroups()
    {
        var position = new MovementPositionFormModel { Name = " Bottom ", SupportsPause = true, PositionType = MovementPositionType.Start | MovementPositionType.End };
        var equipment = new MovementReference(Guid.NewGuid(), "Barbell");
        var model = new MovementFormModel
        {
            Name = "Squat", Category = new(Guid.NewGuid(), "Strength"),
            ExecutionPositions = [position],
            DefaultPositions = new() { [RepPositionExecutionIntent.Pause] = position.Key },
            EquipmentRequirements = [new() { GroupKey = " bar ", Equipment = [equipment] }]
        };

        var dto = MovementMapper.ToCreateDto(model);
        dto.ExecutionPositions.Should().ContainSingle().Which.Name.Should().Be("Bottom");
        dto.ExecutionPositions.Single().PositionType.Should().Be(MovementPositionType.Start | MovementPositionType.End);
        dto.DefaultExecutionPositions.Should().ContainSingle().Which.PositionName.Should().Be("Bottom");
        dto.EquipmentRequirements.Should().ContainSingle().Which.EquipmentIds.Should().Equal(equipment.Id);
    }
}
