using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.Tests.APITests;

public sealed class MapperRegressionTests
{
    private static readonly JsonSerializerOptions JsonOptions = ApiTestJson.Options;

    [Fact]
    public void JsonUsesUtcTimestampsIsoDatesAndDurationsAndStringEnums()
    {
        var instant = new DateTimeOffset(2026, 12, 17, 11, 0, 0, TimeSpan.FromHours(2));
        var payload = new
        {
            AppliedAt = instant,
            SourceDate = new DateOnly(2026, 12, 17),
            Elapsed = TimeSpan.FromMinutes(25),
            Visibility = VisibilityScope.Public
        };
        var json = JsonSerializer.SerializeToElement(payload, JsonOptions);

        Assert.Equal("2026-12-17T09:00:00Z", json.GetProperty("appliedAt").GetString());
        Assert.Equal("2026-12-17", json.GetProperty("sourceDate").GetString());
        Assert.Equal("PT25M", json.GetProperty("elapsed").GetString());
        Assert.Equal("Public", json.GetProperty("visibility").GetString());
        Assert.Equal(TimeSpan.FromMinutes(25), json.GetProperty("elapsed").Deserialize<TimeSpan>(JsonOptions));
        Assert.Equal(TimeSpan.Zero, JsonSerializer.Deserialize<DateTimeOffset>("\"2026-12-17T11:00:00+02:00\"", JsonOptions).Offset);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<VisibilityScope>("0", JsonOptions));
    }

    [Theory]
    [InlineData(LocalizationHelper.Language.FR, LocalizationHelper.Language.FR, "Poids libre.")]
    [InlineData(LocalizationHelper.Language.DE, LocalizationHelper.Language.EN, "A free weight.")]
    public void EquipmentResponsesKeepTheirSerializedFieldsAndLanguageFallback(
        LocalizationHelper.Language requestedLanguage,
        LocalizationHelper.Language resolvedLanguage,
        string content)
    {
        var owner = User.Admin();
        var equipment = Equipment.NewUserCreated("Dumbbell", Description.None(), owner, VisibilityScope.Shared,
            [EquipmentConfigurationType.Resistance]);
        equipment.ChangeDescription("A free weight.", LocalizationHelper.Language.EN, owner);
        equipment.ChangeDescription("Poids libre.", LocalizationHelper.Language.FR, owner);
        equipment.AddAlias("Dumb Bell");
        equipment.AddAlias("DB");

        var management = EquipmentMapper.ToGetDTO(equipment, requestedLanguage);
        var expectedManagement = new
        {
            Id = equipment.Id.Value,
            Name = "Dumbbell",
            Descriptor = new { Id = equipment.Description.Id.Value, RequestedLanguage = requestedLanguage, ResolvedLanguage = resolvedLanguage, Content = content },
            Visibility = VisibilityScope.Shared,
            Aliases = new[] { "DB", "Dumb Bell" },
            SupportedConfigurationTypes = new[] { EquipmentConfigurationType.Resistance }
        };
        AssertJsonEquals(expectedManagement, management);
        AssertJsonEquals(new { Id = equipment.Id.Value, Name = "Dumbbell" }, EquipmentSummaryMapper.ToSummaryDTO(equipment));
        Assert.True(equipment.Ownership.IsOwnedBy(owner));
    }

    [Fact]
    public void UpdateAndEquipmentFactoriesStillValidateTheirInputs()
    {
        var equipment = new EquipmentPutDTO { Name = "Dumbbell" };
        var invalidConfiguration = new EquipmentConfigurationDTO(EquipmentId.New(), Quantity: 0);

        var id = EquipmentId.New();
        EquipmentUpdateMapper.ToUpdateCommand(id, equipment).Update.DescriptionUpdate.Should().BeNull();
        Assert.Throws<ArgumentNullException>(() => EquipmentUpdateMapper.ToUpdateCommand(id, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidConfiguration.ToDomain());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"aliases\":null}")]
    public void EquipmentUpdate_WhenAliasesOmittedOrNull_ShouldMapToNoReplacement(string json)
    {
        var payload = JsonSerializer.Deserialize<EquipmentPutDTO>(json, JsonOptions)!;
        var id = EquipmentId.New();
        var command = EquipmentUpdateMapper.ToUpdateCommand(id, payload);
        command.EquipmentId.Should().Be(id);
        var update = command.Update;
        update.Aliases.Should().BeNull();
        update.Name.Should().BeNull();
        update.DescriptionUpdate.Should().BeNull();
    }

    [Fact]
    public void EquipmentUpdate_WhenAliasesProvided_ShouldMapEmptyAndNonEmptyCollections()
    {
        var clear = JsonSerializer.Deserialize<EquipmentPutDTO>("""{"aliases":[]}""", JsonOptions)!;
        EquipmentUpdateMapper.ToUpdateCommand(EquipmentId.New(), clear).Update.Aliases.Should().BeEmpty();
        var replace = JsonSerializer.Deserialize<EquipmentPutDTO>("""{"aliases":[" KB ","Cast iron kettlebell"]}""", JsonOptions)!;
        EquipmentUpdateMapper.ToUpdateCommand(EquipmentId.New(), replace).Update.Aliases.Should().Equal(" KB ", "Cast iron kettlebell");
    }

    [Fact]
    public void EquipmentUpdate_WhenDescriptionProvided_ShouldMapDomainUpdateWithoutAuditIdentity()
    {
        var id = EquipmentId.New();
        var command = EquipmentUpdateMapper.ToUpdateCommand(id, new EquipmentPutDTO
        {
            Name = "Updated kettlebell",
            Description = new DescriptionPutDTO { Content = "New description", Language = LocalizationHelper.Language.FR }
        });
        command.EquipmentId.Should().Be(id);
        command.Update.Name.Should().Be("Updated kettlebell");
        command.Update.DescriptionUpdate!.Content.Should().Be("New description");
        command.Update.DescriptionUpdate.Language.Should().Be(LocalizationHelper.Language.FR);
        command.Update.UpdatedBy.Should().BeNull();
        command.Update.Aliases.Should().BeNull();
        command.Update.SupportedConfigurationTypes.Should().BeNull();
    }

    [Theory]
    [InlineData("{\"name\":\"Kettlebell\"}")]
    [InlineData("{\"name\":\"Kettlebell\",\"aliases\":null}")]
    [InlineData("{\"name\":\"Kettlebell\",\"aliases\":[]}")]
    public void EquipmentCreation_WhenAliasesMissingOrEmpty_ShouldMapOptionalInput(string json)
    {
        var dto = JsonSerializer.Deserialize<EquipmentPostDTO>(json, JsonOptions)!;
        var command = EquipmentMapper.ToCreateCommand(dto);
        command.Name.Should().Be("Kettlebell");
        command.Aliases.Should().BeEquivalentTo(dto.Aliases);
        command.DescriptionContent.Should().BeNull();
        command.DescriptionLanguage.Should().BeNull();
    }

    [Fact]
    public void EquipmentCreation_WhenFieldsProvided_ShouldMapCommandWithoutDomainMutation()
    {
        var command = EquipmentMapper.ToCreateCommand(new EquipmentPostDTO
        {
            Name = "Kettlebell",
            Descriptor = new DescriptionPostDTO { Content = "A description", Language = LocalizationHelper.Language.FR },
            VisibilityScope = VisibilityScope.Shared,
            Aliases = [" KB ", "Kettle bell"]
        });
        command.Name.Should().Be("Kettlebell");
        command.DescriptionContent.Should().Be("A description");
        command.DescriptionLanguage.Should().Be(LocalizationHelper.Language.FR);
        command.VisibilityScope.Should().Be(VisibilityScope.Shared);
        command.Aliases.Should().Equal(" KB ", "Kettle bell");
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

        var update = MovementUpdateMapper.ToUpdate(movement.Id, request);
        var requirement = Assert.Single(update.EquipmentRequirements!);

        Assert.Equal(movement.Id, requirement.MovementId);
        Assert.Equal(equipmentId, requirement.EquipmentId);
        Assert.Equal(EquipmentRequirementKind.Optional, requirement.Kind);
        Assert.True(update.WasTechniqueProvided);
        Assert.Null(update.Technique);
        Assert.True(update.WasVariantOfProvided);
        Assert.Null(update.VariantOfId);
        update.Laterality.Should().Be(MovementLaterality.Bilateral);
        Assert.Null(update.Description);
        update.UpdatedBy.Should().BeNull();
        Assert.Equal("Squat", movement.Name);
    }

    private static void AssertJsonEquals<TExpected, TActual>(TExpected expected, TActual actual)
    {
        var expectedJson = JsonSerializer.SerializeToNode(expected, JsonOptions);
        var actualJson = JsonSerializer.SerializeToNode(actual, JsonOptions);

        Assert.True(JsonNode.DeepEquals(expectedJson, actualJson), $"Expected {expectedJson}, got {actualJson}.");
    }
}
