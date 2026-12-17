using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlock;

public sealed record WorkoutBlockGetDTO(
    Guid Id,
    string Name,
    WorkoutBlockType BlockType,
    BlockRepeatPrescription RepeatPrescription,
    IReadOnlyList<WorkoutBlockSegmentGetDTO> Segments,
    VisibilityScope Visibility);