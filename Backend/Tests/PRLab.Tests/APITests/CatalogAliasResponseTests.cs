using Microsoft.AspNetCore.Mvc;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Muscle;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tests.ApplicationTests.Equipment;

namespace PRLab.Tests.APITests;

public sealed class CatalogAliasResponseTests
{
    [Fact]
    public async Task CatalogReadsReturnPersistedAliasesInFullResponses()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn("Dumbbell", Description.None());
        var bench = Equipment.NewBuiltIn("Flat Bench", Description.None());
        var movement = Movement.NewBuiltIn(
            "Squat",
            MovementCategory.NewBuiltIn("Strength", "Strength movements.", BaseMovementCategory.Resistance),
            Description.None(),
            WorkTargetType.Repetitions,
            MovementLaterality.Bilateral);
        var exercise = Exercise.FromMovementBuiltIn(movement);
        var muscle = Muscle.New("Quadriceps", null, BodySection.LowerBody, Description.None());
        equipment.AddAlias("Dumb Bell");
        equipment.AddAlias("DB");
        movement.AddAlias("Knee Bend");
        exercise.AddAlias("Air Squat");
        muscle.AddAlias("Quads");

        database.Db.AddRange(equipment, bench, movement, exercise, muscle);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();


        using var application = EquipmentTestServices.Create(new EquipmentRepository(database.Db));
        var equipmentController = new EquipmentManagementController(application.GetRequiredService<ISender>());
        using var movementApplication = new ServiceCollection()
            .AddSingleton<IMovementRepository>(new MovementRepository(database.Db))
            .AddPRLabApplication()
            .BuildServiceProvider();
        var movementController = new MovementController(movementApplication.GetRequiredService<ISender>());
        using var exerciseApplication = new ServiceCollection()
            .AddSingleton<IExerciseRepository>(new ExerciseRepository(database.Db))
            .AddPRLabApplication()
            .BuildServiceProvider();
        var exerciseController = new ExerciseController(exerciseApplication.GetRequiredService<ISender>());
        using var muscleApplication = new ServiceCollection()
            .AddSingleton<IMuscleRepository>(new MuscleRepository(database.Db))
            .AddSingleton<ICurrentUserService>(new CurrentUserProbe(null))
            .AddPRLabApplication()
            .BuildServiceProvider();
        var muscleController = new MuscleController(muscleApplication.GetRequiredService<ISender>());

        var equipmentDetail = GetResponse<EquipmentGetDTO>(await equipmentController.GetEquipment(equipment.Id.Value));
        var equipmentList = GetResponse<IReadOnlyCollection<EquipmentGetDTO>>(await equipmentController.GetAllEquipments());
        Assert.Equal(["DB", "Dumb Bell"], equipmentDetail.Aliases);
        Assert.Equal(equipmentDetail.Aliases, Assert.Single(equipmentList, entry => entry.Id == equipment.Id).Aliases);
        Assert.Empty(Assert.Single(equipmentList, entry => entry.Id == bench.Id).Aliases);

        var movementDetail = GetResponse<MovementGetDTO>(await movementController.GetMovement(movement.Id.Value));
        var movementList = GetResponse<IReadOnlyCollection<MovementGetDTO>>(await movementController.GetAllMovements());
        Assert.Equal("Knee Bend", Assert.Single(movementDetail.Aliases));
        Assert.Equal(movementDetail.Aliases, Assert.Single(movementList).Aliases);

        var exerciseDetail = GetResponse<ExerciseGetDTO>(await exerciseController.GetExercise(exercise.Id.Value));
        var exerciseList = GetResponse<IReadOnlyCollection<ExerciseGetDTO>>(await exerciseController.GetAllExercises());
        var exercisesByMovement = GetResponse<IReadOnlyCollection<ExerciseGetDTO>>(
            await exerciseController.GetExercisesByMovement(movement.Id.Value));
        Assert.Equal("Air Squat", Assert.Single(exerciseDetail.Aliases));
        Assert.Equal(exerciseDetail.Aliases, Assert.Single(exerciseList).Aliases);
        Assert.Equal(exerciseDetail.Aliases, Assert.Single(exercisesByMovement).Aliases);

        var muscleDetail = GetResponse<MuscleGetDTO>(await muscleController.GetMuscle(muscle.Id.Value));
        var muscleList = GetResponse<IReadOnlyCollection<MuscleGetDTO>>(await muscleController.GetAllMuscles());
        Assert.Equal("Quads", Assert.Single(muscleDetail.Aliases));
        Assert.Equal(muscleDetail.Aliases, Assert.Single(muscleList).Aliases);
    }

    private static T GetResponse<T>(ActionResult<T> response) =>
        Assert.IsAssignableFrom<T>(Assert.IsType<OkObjectResult>(response.Result).Value);
}
