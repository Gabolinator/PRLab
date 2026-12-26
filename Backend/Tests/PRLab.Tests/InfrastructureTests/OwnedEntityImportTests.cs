using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.Import;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class OwnedEntityImportTests
{
    [Fact]
    public async Task GeneralDocumentsCreateOwnedEntitiesUsingDestinationReferencesAndAuthenticatedActor()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var actor = User.New("Importer", UserRole.Admin);
        var owner = User.New("Owner", UserRole.Coach);
        database.Db.Users.AddRange(actor, owner);
        await database.Db.SaveChangesAsync();
        var options = new ImportExecutionOptions { Actor = actor };
        var dbOptions = new DbContextOptionsBuilder<PRLabPgDBContext>().UseSqlite(database.Db.Database.GetDbConnection()).Options;
        var users = new DevSystemUserProvider();
        var logger = new PRLabLogger();

        var equipment = new EquipmentInteractiveImport(dbOptions, users, logger);
        var equipmentDocument = Document(new EquipmentImportJsonDto { Name = "Portable rack" }, owner);
        var equipmentPreview = await equipment.PreviewAsync(equipmentDocument, options);
        equipmentPreview.Items.Single().Resolved!.Equipment.Origin.Should().Be(DataOrigin.Imported);
        (await equipment.ExecuteAsync(equipmentDocument, options, [equipmentPreview.Items.Single().ItemId])).Committed.Should().BeTrue();

        var categories = new MovementCategoryInteractiveImport(dbOptions, users, logger);
        var categoryDocument = Document(new MovementCategoryImportJsonDto { Name = "Portable category" }, owner);
        var categoryPreview = await categories.PreviewAsync(categoryDocument, options);
        (await categories.ExecuteAsync(categoryDocument, options, [categoryPreview.Items.Single().ItemId])).Committed.Should().BeTrue();

        var movements = new MovementInteractiveImport(dbOptions, users, logger);
        var movementDocument = Document(new MovementImportJsonDto
        {
            Name = "Portable movement", Category = new EntityReferenceJsonDto { Id = Guid.NewGuid(), Name = "Portable category" },
            DefaultWorkTargetType = WorkTargetType.Repetitions, AllowedWorkTargetTypes = [WorkTargetType.Repetitions]
        }, owner);
        var movementPreview = await movements.PreviewAsync(movementDocument, options);
        (await movements.ExecuteAsync(movementDocument, options, [movementPreview.Items.Single().ItemId])).Committed.Should().BeTrue();

        var exercises = new ExerciseInteractiveImport(dbOptions, users, logger);
        var exerciseDocument = Document(new ExerciseImportJsonDto
        {
            Name = "Portable exercise", Steps = [new() { Sequence = 1, Movement = new() { Name = "Portable movement" },
                Target = new() { TargetType = WorkTargetType.Repetitions, Value = 5 } }]
        }, owner);
        var exercisePreview = await exercises.PreviewAsync(exerciseDocument, options);
        (await exercises.ExecuteAsync(exerciseDocument, options, [exercisePreview.Items.Single().ItemId])).Committed.Should().BeTrue();

        database.Db.ChangeTracker.Clear();
        var savedEquipment = await database.Db.Equipments.SingleAsync();
        var savedCategory = await database.Db.MovementCategories.SingleAsync();
        var savedMovement = await database.Db.Movements.SingleAsync();
        var savedExercise = await database.Db.Exercises.SingleAsync();
        new[] { savedEquipment.Ownership, savedCategory.Ownership, savedMovement.Ownership, savedExercise.Ownership }
            .Should().OnlyContain(ownership => ownership.Origin == DataOrigin.Imported && ownership.OwnerUserId == owner.Id);
        new[] { savedEquipment.Audit.CreatedBy, savedCategory.Audit.CreatedBy, savedMovement.Audit.CreatedBy, savedExercise.Audit.CreatedBy }
            .Should().OnlyContain(id => id == actor.Id);
    }

    private static EntityImportDocument<T> Document<T>(T data, User owner) where T : EntityImportData =>
        new(EntityImportJson.Format, EntityImportJson.Version, EntityImportJson.EntityTypeFor<T>(),
            [new(data, Operation: ImportOperation.Create)], new EntityImportDefaults(Creation: new EntityCreationPreferences(OwnerUserId: owner.Id.Value)));
}
