using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Exercise;

public static class ExerciseFactory
{
    public static ExerciseEntity Create(CreateExerciseCommand request, User user,
        Func<MovementId, MovementEntity?>? resolveMovement = null)
    {
        var description = Description.New(request.DescriptionContent, request.DescriptionLanguage);
        var exercise = ExerciseEntity.NewUserCreated(request.Name, description, user, request.Visibility);
        exercise.Update(new ExerciseUpdate
        {
            Aliases = request.Aliases,
            Steps = request.Steps,
            UpdatedBy = user
        }, resolveMovement);

        return exercise;
    }
}
