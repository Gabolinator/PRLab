using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Exercise;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.ImportExport.Validation;

namespace PRLab.Tests.InfrastructureTests;

public sealed class IntrinsicExecutionSeedTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public void CheckedInCatalogRetainsBothGeneralInstructions()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SeedData", "exercises.seed.json");
        var data = PRLab.ImportExport.FromJson.Factory.JsonExerciseImportFactory.Deserialize(File.ReadAllText(path)).ToArray();
        foreach (var exercise in data)
        {
            ExerciseImportValidator.Validate(exercise);
        }

        var instructions = data.SelectMany(exercise => exercise.Steps
                .Where(step => step.ExecutionDetails is not null)
                .Select(step => (exercise.Name, step.ExecutionDetails!.ToDomain())))
            .ToDictionary(item => item.Name, item => item.Item2);
        Assert.Equal(2, instructions.Count);
        Assert.Equal("Dead stop, strict", instructions["Dead Stop Strict Hand Stand Push Up"].Intent);
        Assert.Equal("Strict", instructions["Strict P-Bar Dip"].Intent);
        Assert.All(instructions.Values, execution => Assert.Empty(execution.PositionExecutions));
    }

    [Fact]
    public void SeedRoundTripPreservesConcretePositionIdsAndRejectsUnsupportedReferences()
    {
        var movement = Movement.NewBuiltIn("Bench Press", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Chest", MovementPositionType.Intermediate, true, false);
        var catalog = new MovementSeedCatalog(new EntityCatalog<MovementId, Movement>(
            [movement], item => item.Id, item => item.NameKey));
        var execution = new RepExecutionDetailsImportJsonDto
        {
            Eccentric = new(null, 3),
            Concentric = new(RepPhaseExecutionIntent.Explosive, null),
            PositionExecutions = [new(position.Id.Value, RepPositionExecutionIntent.Pause, 2)]
        };
        var create = Exercise.NewBuiltIn("Tempo bench", "Fixture");
        var seedStep = new ExerciseStepsImportJsonDto
        {
            Id = Guid.NewGuid(),
            Sequence = 1,
            Movement = EntityReferenceJsonDto.FromMovement(movement),
            Target = new() { Value = 5, TargetType = WorkTargetType.Repetitions },
            ExecutionDetails = execution
        };
        var seed = new ExerciseImportJsonDto { Name = create.Name, Steps = [seedStep] };
        var resolver = new ExerciseImportRelationResolver();
        resolver.ApplyRelations(create, seed, catalog, SeedExecutionOptions.Default, User.Admin());
        var step = Assert.Single(create.Steps);
        Assert.Equal(seedStep.Id, step.Id.Value);
        var exported = RepExecutionDetailsImportJsonDto.FromRepExecutionDetails(step.ExecutionDetails);
        var restored = JsonSerializer.Deserialize<RepExecutionDetailsImportJsonDto>(
            JsonSerializer.Serialize(exported, Options), Options)!;
        Assert.Equal(step.ExecutionDetails, restored.ToDomain());
        foreach (var invalid in new[]
        {
            new RepPositionExecutionImportJsonDto(Guid.NewGuid(), RepPositionExecutionIntent.Pause, 2),
            new RepPositionExecutionImportJsonDto(position.Id.Value, RepPositionExecutionIntent.IsometricHold, 2)
        })
        {
            var error = Assert.Throws<InvalidOperationException>(() => resolver.ApplyRelations(
                Exercise.NewBuiltIn("Invalid", "Fixture"),
                seed with { Steps = [seedStep with { ExecutionDetails = execution with { PositionExecutions = [invalid] } }] },
                catalog, SeedExecutionOptions.Default, User.Admin()));
            Assert.Contains("step 1 ('Bench Press')", error.Message);
        }
    }
}
