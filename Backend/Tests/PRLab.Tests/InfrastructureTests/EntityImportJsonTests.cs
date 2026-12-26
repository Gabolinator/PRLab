using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;
using System.Text.Json;
using FluentAssertions;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.Tests.InfrastructureTests;

public sealed class EntityImportJsonTests
{
    [Fact]
    public void PortableLoadAndPositionReferencesResolveWithinDestinationCatalogAndParent()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Bottom", MovementPositionType.End, true, true);
        var another = movement.AddExecutionPosition("Top", MovementPositionType.End, true, true);
        var exerciseCatalog = new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>([], entity => entity.Id, entity => entity.NameKey));
        var movementCatalog = new MovementSeedCatalog(new EntityCatalog<MovementId, Movement>([movement], entity => entity.Id, entity => entity.NameKey));
        var options = ImportExecutionOptions.FullReseed with { LoadReferences = new LoadReferenceCatalogs(exerciseCatalog, movementCatalog) };

        var load = new LoadReferenceImportJsonDto { Kind = LoadReferenceKind.Movement, MovementId = Guid.NewGuid(), ReferenceNameKey = movement.NameKey };
        load.ToDomain(options).MovementId.Should().Be(movement.Id);
        var execution = new RepPositionExecutionImportJsonDto(Guid.NewGuid(), RepPositionExecutionIntent.Pause, 2, position.NameKey);
        execution.Resolve(movement, true).Should().Be(position.Id);
        var conflict = execution with { PositionId = another.Id.Value };
        FluentActions.Invoking(() => conflict.Resolve(movement, false)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ExportedIdentityAndSourceOwnershipAreSeparateFromDestinationPreferences()
    {
        var user = User.New("Owner");
        var equipment = Equipment.NewImported("Barbell", Description.New("Fixture"), user);
        var document = EntityImportJson.FromEntities([EquipmentImportJsonDto.FromEquipment(equipment)]);

        var json = EntityImportJson.Write(document);
        using var parsed = JsonDocument.Parse(json);
        var entry = parsed.RootElement.GetProperty("items")[0];
        entry.GetProperty("source").GetProperty("id").GetGuid().Should().Be(equipment.Id.Value);
        entry.GetProperty("source").GetProperty("ownerUserId").GetGuid().Should().Be(user.Id.Value);
        entry.GetProperty("data").TryGetProperty("id", out _).Should().BeFalse();
        entry.GetProperty("data").TryGetProperty("ownerUserId", out _).Should().BeFalse();

        var restored = EntityImportJson.Read<EquipmentImportJsonDto>(json).Items.Single();
        restored.UpdateTargetId.Should().BeNull();
        restored.Creation.Should().BeNull();
        restored.Data.Name.Should().Be("Barbell");
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"format\":\"prlab-import\",\"version\":2,\"entityType\":\"Equipment\",\"items\":[]}")]
    [InlineData("{\"format\":\"prlab-import\",\"version\":1,\"entityType\":\"Workout\",\"items\":[]}")]
    public void RejectsLegacyUnknownVersionAndWrongEntity(string json) =>
        FluentActions.Invoking(() => EntityImportJson.Read<EquipmentImportJsonDto>(json)).Should().Throw<JsonException>();

    [Fact]
    public void SeedReaderRetainsStableSourceIdentityAndConfiguredOperation()
    {
        var id = Guid.NewGuid();
        var document = new EntityImportDocument<EquipmentImportJsonDto>(EntityImportJson.Format, EntityImportJson.Version,
            EntityType.Equipment, [new(new EquipmentImportJsonDto { Name = "Barbell" }, new EntityImportSource(id, DataOrigin.BuiltIn, null, VisibilityScope.Public))],
            new EntityImportDefaults(ImportOperation.CreateOrUpdate, new EntityCreationPreferences(DataOrigin.BuiltIn, null, VisibilityScope.Public)));
        var restored = EntityImportJson.Read<EquipmentImportJsonDto>(EntityImportJson.Write(document));
        var data = EntityImportJson.ToSeedData(restored.Items.Single(), restored.Defaults);

        data.Id.Should().Be(id);
        data.Action.Should().Be(ImportOperation.CreateOrUpdate);
        data.Origin.Should().Be(DataOrigin.BuiltIn);
        data.VisibilityScope.Should().Be(VisibilityScope.Public);
    }
}
