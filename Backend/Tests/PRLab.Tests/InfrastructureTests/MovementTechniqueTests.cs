using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Features.Movement;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Infrastructure.DB.Query;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Movement;
using PRLab.Infrastructure.DB.Seeding.Validation;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MovementTechniqueTests
{
    [Fact]
    public async Task PersistsIndependentVariantTechniquesAndExportsActualValues()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Pull", "Fixture", BaseMovementCategory.BodyWeight);
        var parent = CreateMovement("Pull Up", MovementTechnique.Strict);
        var kipping = CreateMovement("Kipping Pull Up", MovementTechnique.Kipping);
        var butterfly = CreateMovement("Butterfly Pull Up", MovementTechnique.Butterfly);
        var unspecified = CreateMovement("Unclassified", null);
        kipping.MakeVariantOf(parent.Id);
        butterfly.MakeVariantOf(parent.Id);
        unspecified.MakeVariantOf(parent.Id);
        database.Db.AddRange(category, parent, kipping, butterfly, unspecified);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var loaded = await database.Db.Movements.ForFullRead().ToDictionaryAsync(item => item.Id);
        Assert.Equal(MovementTechnique.Strict, loaded[parent.Id].Technique);
        Assert.Equal(MovementTechnique.Kipping, loaded[kipping.Id].Technique);
        Assert.Equal(MovementTechnique.Butterfly, loaded[butterfly.Id].Technique);
        Assert.Null(loaded[unspecified.Id].Technique);
        Assert.Equal(parent.Id, loaded[kipping.Id].VariantOfId);
        Assert.Equal(parent.Id, loaded[butterfly.Id].VariantOfId);
        var exported = MovementSeedJsonDto.FromMovement(loaded[kipping.Id]);
        Assert.Equal(MovementTechnique.Kipping, exported.Technique);
        Assert.Equal(parent.Id.Value, exported.VariantOf?.Id);

        Movement CreateMovement(string name, MovementTechnique? technique) =>
            Movement.NewBuiltIn(name, category.Id, "Fixture", WorkTargetType.Repetitions,
                MovementLaterality.Bilateral, technique: technique);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(MovementTechnique.Strict)]
    [InlineData(MovementTechnique.Kipping)]
    [InlineData(MovementTechnique.Butterfly)]
    public void MovementPostAndGetMapOptionalTechnique(MovementTechnique? technique)
    {
        var user = PredefinedUsers.Development.Create(Guid.NewGuid(), "Technique fixture");
        var payload = new MovementPostDTO
        {
            Name = "Pull Up",
            MovementCategoryId = MovementCategoryId.New(),
            DefaultWorkTargetType = WorkTargetType.Repetitions,
            Laterality = MovementLaterality.Bilateral,
            Visibility = VisibilityScope.Public,
            Technique = technique
        };

        var movement = MovementFactory.Create(MovementCommandMapper.ToCreateCommand(payload), user);

        Assert.Equal(technique, movement.Technique);
        Assert.Equal(technique, MovementMapper.ToGetDTO(movement).Technique);
        Assert.Equal(technique, MovementMapper.ToSummaryDTO(movement).Technique);
    }

    [Fact]
    public void UpdateDistinguishesOmittedTechniqueFromExplicitClearing()
    {
        var movement = Movement.NewBuiltIn("Pull Up", MovementCategoryId.New(),
            "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral, technique: MovementTechnique.Strict);
        var payload = new MovementPutDTO
        {
            Name = movement.Name, MovementCategoryId = movement.MovementCategoryId,
            DefaultWorkTargetType = WorkTargetType.Repetitions
        };
        movement.Update(MovementUpdateMapper.ToUpdate(movement.Id, payload));
        Assert.Equal(MovementTechnique.Strict, movement.Technique);
        Assert.Throws<ArgumentOutOfRangeException>(() => movement.Update(new MovementUpdate
        {
            Technique = (MovementTechnique)99, WasTechniqueProvided = true
        }));
        var json = JsonSerializer.Serialize(payload);
        var clear = JsonSerializer.Deserialize<MovementPutDTO>(json)!;
        Assert.True(clear.WasTechniqueProvided);
        movement.Update(MovementUpdateMapper.ToUpdate(movement.Id, clear));
        Assert.Null(movement.Technique);
        Assert.Throws<InvalidOperationException>(() => MovementSeedValidator.Validate(new MovementSeedJsonDto
        {
            Name = "Invalid technique", Technique = (MovementTechnique)99
        }));
    }
}
