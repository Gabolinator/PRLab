using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Exercise;

public sealed class ExerciseRequestHandler(IExerciseRepository repository, IMovementRepository movements,
    ICurrentUserService userService) :
    IRequestHandler<CreateExerciseCommand, Result<ExerciseEntity>>,
    IRequestHandler<UpdateExerciseCommand, Result<ExerciseEntity>>
{
    public async Task<Result<ExerciseEntity>> Handle(CreateExerciseCommand request, CancellationToken cancellationToken)
    {
        if (!IsValidName(request.Name))
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("name", "A valid name of at most 150 characters is required."));
        }

        var user = await userService.GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        if (await repository.NameExistsAsync(request.Name, null, cancellationToken))
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "An exercise with this name already exists."));
        }

        try
        {
            var executionMovements = await ResolveStepsAsync(request.Steps, cancellationToken);
            var exercise = ExerciseFactory.Create(request, user, executionMovements.GetValueOrDefault);
            var created = await repository.CreateAsync(exercise, cancellationToken);
            return Result<ExerciseEntity>.SuccessResult(await repository.GetByIdAsync(created.Id, cancellationToken) ?? created);
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("aliases", exception.Message));
        }
        catch (ArgumentException exception)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Validation, exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, exception.Message));
        }
    }

    public async Task<Result<ExerciseEntity>> Handle(UpdateExerciseCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("id", "Exercise id cannot be empty."));
        }

        if (!IsValidName(request.Update.Name))
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("name", "A valid name of at most 150 characters is required."));
        }

        var exercise = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (exercise is null)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (await repository.NameExistsAsync(request.Update.Name!, request.Id, cancellationToken))
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Another exercise with this name already exists."));
        }

        if (request.Update.Steps is null && exercise.Steps.Count == 0)
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("blocks", "An exercise must contain at least one step."));
        }

        // Ordinary updates retain the existing policy and use the system audit identity when no user is resolved.
        var user = await userService.GetCurrentUserAsync(cancellationToken);
        try
        {
            var executionMovements = request.Update.Steps is null
                ? new Dictionary<MovementId, MovementEntity>()
                : await ResolveStepsAsync(request.Update.Steps, cancellationToken);

            exercise.Update(new ExerciseUpdate
            {
                Name = request.Update.Name,
                Description = request.Update.Description,
                Aliases = request.Update.Aliases,
                Steps = request.Update.Steps,
                UpdatedBy = user
            }, executionMovements.GetValueOrDefault);
            var updated = await repository.UpdateAsync(exercise, cancellationToken);
            return Result<ExerciseEntity>.SuccessResult(await repository.GetByIdAsync(updated.Id, cancellationToken) ?? updated);
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            return Result<ExerciseEntity>.Failure(ApplicationError.Validation("aliases", exception.Message));
        }
        catch (ArgumentException exception)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Validation, exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return Result<ExerciseEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, exception.Message));
        }
    }

    private static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) &&
        FormatingUtilities.NormalizeName(name).Length <= 150 &&
        FormatingUtilities.NormalizeNameKey(name).Length is > 0 and <= 150;

    private async Task<IReadOnlyDictionary<MovementId, MovementEntity>> ResolveStepsAsync(
        IReadOnlyCollection<ExerciseStepUpdate> steps, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (steps.Count == 0)
        {
            throw new ArgumentException("An exercise must contain at least one step.", nameof(steps));
        }

        if (steps.Any(step => step is null || step.MovementId.Value == Guid.Empty ||
                step.Sequence <= 0 || step.Target is null ||
                !Enum.IsDefined(step.Target.TargetType) || step.Target.TargetType == WorkTargetType.Unspecified))
        {
            throw new ArgumentException("Each step requires a movement, a positive sequence and a valid work target.", nameof(steps));
        }

        if (steps.Select(step => step.Sequence).Distinct().Count() != steps.Count)
        {
            throw new ArgumentException("Exercise step sequences must be unique.", nameof(steps));
        }

        var references = steps.Select(step => step.LoadTarget?.LoadReference).OfType<LoadReference>().ToArray();
        var movementIds = steps.Select(step => step.MovementId)
            .Concat(references.Select(reference => reference.MovementId).OfType<MovementId>())
            .Distinct().ToArray();
        var executionMovements = await movements.GetExecutionMovementsAsync(movementIds, ct);
        if (movementIds.Any(id => !executionMovements.ContainsKey(id)))
        {
            throw new ArgumentException("One or more referenced movements were not found.", nameof(steps));
        }

        foreach (var id in references.Select(reference => reference.ExerciseId).OfType<ExerciseId>().Distinct())
        {
            if (!await repository.ExistsAsync(id, ct))
            {
                throw new ArgumentException("One or more reference exercises were not found.", nameof(steps));
            }
        }

        return executionMovements;
    }
}
