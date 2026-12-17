using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Value.Identifier;
using Riok.Mapperly.Abstractions;

namespace PRLab.API.Mapper.Shared;

public static class IdentifierMapper
{
    [UserMapping]
    public static Guid ToGuid(SeedHistoryId id) => id.Value;

    [UserMapping]
    public static Guid ToGuid(DescriptionId id) => id.Value;

    [UserMapping]
    public static DescriptionId ToDescriptionId(Guid id) => DescriptionId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(EquipmentId id) => id.Value;

    [UserMapping]
    public static EquipmentId ToEquipmentId(Guid id) => EquipmentId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(ExerciseId id) => id.Value;

    [UserMapping]
    public static ExerciseId ToExerciseId(Guid id) => ExerciseId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(ExerciseStepsId id) => id.Value;

    [UserMapping]
    public static ExerciseStepsId ToExerciseStepsId(Guid id) => ExerciseStepsId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(MovementId id) => id.Value;

    [UserMapping]
    public static MovementId ToMovementId(Guid id) => MovementId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(MovementCategoryId id) => id.Value;

    [UserMapping]
    public static MovementCategoryId ToMovementCategoryId(Guid id) => MovementCategoryId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(MovementExecutionPositionId id) => id.Value;

    [UserMapping]
    public static MovementExecutionPositionId ToMovementExecutionPositionId(Guid id) => MovementExecutionPositionId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(MuscleId id) => id.Value;

    [UserMapping]
    public static MuscleId ToMuscleId(Guid id) => MuscleId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(UserId id) => id.Value;

    [UserMapping]
    public static UserId ToUserId(Guid id) => UserId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(WorkoutId id) => id.Value;

    [UserMapping]
    public static WorkoutId ToWorkoutId(Guid id) => WorkoutId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(WorkoutBlockId id) => id.Value;

    [UserMapping]
    public static WorkoutBlockId ToWorkoutBlockId(Guid id) => WorkoutBlockId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(WorkoutBlockAssignmentId id) => id.Value;

    [UserMapping]
    public static WorkoutBlockAssignmentId ToWorkoutBlockAssignmentId(Guid id) => WorkoutBlockAssignmentId.FromGuid(id);

    [UserMapping]
    public static Guid ToGuid(WorkoutBlockSegmentId id) => id.Value;

    [UserMapping]
    public static Guid ToGuid(WorkoutBlockSegmentStepId id) => id.Value;
}
