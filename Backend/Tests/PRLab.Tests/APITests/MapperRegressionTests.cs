using System.Text.Json;
using System.Text.Json.Nodes;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Tests.APITests;

public sealed class MapperRegressionTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(LocalizationHelper.Language.FR, LocalizationHelper.Language.FR, "Poids libre.")]
    [InlineData(LocalizationHelper.Language.DE, LocalizationHelper.Language.EN, "A free weight.")]
    public void EquipmentResponsesKeepTheirSerializedFieldsAndLanguageFallback(
        LocalizationHelper.Language requestedLanguage,
        LocalizationHelper.Language resolvedLanguage,
        string content)
    {
        var owner = User.Admin();
        var equipment = EquipmentMapper.ToEntity(
            new EquipmentPostDTO { Name = "Dumbbell", VisibilityScope = VisibilityScope.Shared },
            owner);
        equipment.ChangeDescription("A free weight.", LocalizationHelper.Language.EN, owner);
        equipment.ChangeDescription("Poids libre.", LocalizationHelper.Language.FR, owner);
        equipment.AddAlias("Dumb Bell");
        equipment.AddAlias("DB");

        var management = EquipmentMapper.ToGetDTO(equipment, requestedLanguage);
        var expectedManagement = new
        {
            equipment.Id,
            Name = "Dumbbell",
            Descriptor = new { equipment.Description.Id, RequestedLanguage = requestedLanguage, ResolvedLanguage = resolvedLanguage, Content = content },
            Visibility = VisibilityScope.Shared,
            Aliases = new[] { "DB", "Dumb Bell" }
        };
        AssertJsonEquals(expectedManagement, management);
        AssertJsonEquals(new { equipment.Id, Name = "Dumbbell" }, EquipmentSummaryMapper.ToSummaryDTO(equipment));
        Assert.True(equipment.Ownership.IsOwnedBy(owner));
    }

    [Fact]
    public void UpdateAndEquipmentFactoriesStillValidateTheirInputs()
    {
        var equipment = new EquipmentPutDTO { Name = "Dumbbell" };
        var invalidConfiguration = new EquipmentConfigurationDTO(EquipmentId.New(), Quantity: 0);

        Assert.Throws<ArgumentNullException>(() => EquipmentUpdateMapper.ToUpdate(equipment, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidConfiguration.ToDomain());
    }

    [Fact]
    public void MovementUpdatePreservesPresenceFlagsAndDomainRelationships()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Strength movements.", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn(
            "Squat",
            category,
            Description.None(),
            WorkTargetType.Repetitions,
            MovementLaterality.Bilateral);
        var owner = User.Admin();
        var equipmentId = EquipmentId.New();
        var request = new MovementPutDTO
        {
            Name = "Front squat",
            MovementCategoryId = category.Id,
            DefaultWorkTargetType = WorkTargetType.Repetitions,
            EquipmentRequirements =
            [
                new MovementEquipmentRequirementPutDTO
                {
                    GroupKey = "Bar Bell",
                    Kind = EquipmentRequirementKind.Optional,
                    EquipmentIds = [equipmentId, equipmentId]
                }
            ],
            Laterality = MovementLaterality.Bilateral,
            Technique = null
        };

        var update = MovementUpdateMapper.ToUpdate(movement, request, owner);
        var requirement = Assert.Single(update.EquipmentRequirements!);

        Assert.Equal(movement.Id, requirement.MovementId);
        Assert.Equal(equipmentId, requirement.EquipmentId);
        Assert.Equal(EquipmentRequirementKind.Optional, requirement.Kind);
        Assert.True(update.WasTechniqueProvided);
        Assert.Null(update.Technique);
        Assert.True(update.WasVariantOfProvided);
        Assert.Null(update.VariantOfId);
        Assert.Null(update.Laterality);
        Assert.Null(update.Description);
        Assert.Same(owner, update.UpdatedBy);
        Assert.Equal("Squat", movement.Name);
    }

    private static void AssertJsonEquals<TExpected, TActual>(TExpected expected, TActual actual)
    {
        var expectedJson = JsonSerializer.SerializeToNode(expected, JsonOptions);
        var actualJson = JsonSerializer.SerializeToNode(actual, JsonOptions);

        Assert.True(JsonNode.DeepEquals(expectedJson, actualJson), $"Expected {expectedJson}, got {actualJson}.");
    }
}
