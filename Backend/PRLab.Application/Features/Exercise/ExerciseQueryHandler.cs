using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;

namespace PRLab.Application.Features.Exercise;

public sealed class ExerciseQueryHandler(IExerciseRepository repository) :
    IRequestHandler<GetExerciseQuery, ExerciseEntity?>,
    IRequestHandler<ListExercisesQuery, IReadOnlyCollection<ExerciseEntity>>,
    IRequestHandler<ListExercisesByMovementQuery, IReadOnlyCollection<ExerciseEntity>>
{
    public Task<ExerciseEntity?> Handle(GetExerciseQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);

    public Task<IReadOnlyCollection<ExerciseEntity>> Handle(ListExercisesQuery request, CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    public Task<IReadOnlyCollection<ExerciseEntity>> Handle(ListExercisesByMovementQuery request, CancellationToken cancellationToken) =>
        repository.ListByMovementAsync(request.MovementId, cancellationToken);
}
