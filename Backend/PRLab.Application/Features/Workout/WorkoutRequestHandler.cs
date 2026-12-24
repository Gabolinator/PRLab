using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Model.Value.WorkoutStructure;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;
using WorkoutEntity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed class WorkoutRequestHandler(IWorkoutRepository repository, IWorkoutBlockRepository blockRepository,
    IExerciseRepository exerciseRepository, IMovementRepository movementRepository, ICurrentUserService userService) :
    IRequestHandler<CreateWorkoutCommand, Result<WorkoutEntity>>,
    IRequestHandler<UpdateWorkoutCommand, Result<WorkoutEntity>>,
    IRequestHandler<AddWorkoutBlockCommand, Result<WorkoutEntity>>,
    IRequestHandler<RemoveWorkoutBlockCommand, Result<WorkoutEntity>>,
    IRequestHandler<ReorderWorkoutBlocksCommand, Result<WorkoutEntity>>
{
    public async Task<Result<WorkoutEntity>> Handle(CreateWorkoutCommand request, CancellationToken ct)
    {
        var user = await GetUserAsync(ct);
        if (user is null) return Failure(ApplicationErrorKind.Unauthorized);
        try
        {
            WorkoutStructureFactory.ValidateName(request.Name, "Workout");
            if (await repository.NameExistsAsync(request.Name, null, ct))
                return Failure(ApplicationErrorKind.Conflict, "A workout with this name already exists.");

            var workout = WorkoutEntity.NewUserCreated(request.Name,
                Description.New(request.DescriptionContent, request.DescriptionLanguage), user, request.Visibility);
            if (request.EstimatedDuration is not null)
                workout.ChangeEstimatedDuration(request.EstimatedDuration, user);

            var assignments = await PrepareAssignmentsAsync(workout, request.Blocks, user, ct);
            workout.Update(new WorkoutUpdate { Blocks = assignments, UpdatedBy = user });
            await repository.CreateAsync(workout, ct);
            return await ReadSavedAsync(workout, ct);
        }
        catch (ArgumentException exception) { return Failure(ApplicationErrorKind.Validation, exception.Message); }
        catch (KeyNotFoundException exception) { return Failure(ApplicationErrorKind.NotFound, exception.Message); }
        catch (InvalidOperationException exception) { return Failure(ApplicationErrorKind.Conflict, exception.Message); }
    }

    public Task<Result<WorkoutEntity>> Handle(UpdateWorkoutCommand request, CancellationToken ct) =>
        MutateAsync(request.Id, async (workout, user) =>
        {
            WorkoutStructureFactory.ValidateName(request.Update.Name, "Workout");
            if (await repository.NameExistsAsync(request.Update.Name!, request.Id, ct))
                return Failure(ApplicationErrorKind.Conflict, "Another workout with this name already exists.");

            var assignments = request.Blocks is null ? null : await PrepareAssignmentsAsync(workout, request.Blocks, user, ct);
            workout.Update(new WorkoutUpdate
            {
                Name = request.Update.Name, Description = request.Update.Description, ClearDescription = request.Update.ClearDescription,
                EstimatedDuration = request.Update.EstimatedDuration, WasEstimatedDurationProvided = request.Update.WasEstimatedDurationProvided,
                Blocks = assignments, UpdatedBy = user
            });
            return await SaveAsync(workout, ct);
        }, ct);

    public Task<Result<WorkoutEntity>> Handle(AddWorkoutBlockCommand request, CancellationToken ct) =>
        MutateAsync(request.Id, async (workout, user) =>
        {
            if (request.Block.Id is not null || request.Block.Sequence is <= 0)
                throw new ArgumentException("A new block assignment requires a positive sequence when specified.");
            var lookup = await ResolveExercisesAsync([request.Block], workout, ct);
            var block = await ResolveNewBlockAsync(request.Block, user, lookup, ct);
            var sequence = request.Block.Sequence ?? workout.Blocks.Count + 1;
            workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, sequence), user, sequence);
            return await SaveAsync(workout, ct);
        }, ct);

    public Task<Result<WorkoutEntity>> Handle(RemoveWorkoutBlockCommand request, CancellationToken ct) =>
        MutateAsync(request.Id, async (workout, user) =>
        {
            if (request.AssignmentId.Value == Guid.Empty) return Failure(ApplicationErrorKind.Validation, "Assignment id cannot be empty.");
            if (!workout.Blocks.Any(block => block.Id == request.AssignmentId)) return Failure(ApplicationErrorKind.NotFound);
            workout.RemoveBlock(request.AssignmentId, user);
            return await SaveAsync(workout, ct);
        }, ct);

    public Task<Result<WorkoutEntity>> Handle(ReorderWorkoutBlocksCommand request, CancellationToken ct) =>
        MutateAsync(request.Id, async (workout, user) =>
        {
            var current = workout.Blocks.ToDictionary(block => block.Id);
            var requested = request.Blocks;
            if (requested.Count == 0 || requested.Count != current.Count ||
                requested.Select(item => item.AssignmentId).Distinct().Count() != current.Count ||
                requested.Any(item => !current.ContainsKey(item.AssignmentId)) ||
                !requested.Select(item => item.Sequence).Order().SequenceEqual(Enumerable.Range(1, current.Count)))
            {
                return Failure(ApplicationErrorKind.Validation, "Reordering requires every assignment exactly once with contiguous sequences starting at one.");
            }

            var updates = requested.Select(item => new WorkoutBlockAssignmentUpdate
            {
                Id = item.AssignmentId, Sequence = item.Sequence, WorkoutBlock = current[item.AssignmentId].WorkoutBlock
            }).ToArray();
            workout.Update(new WorkoutUpdate { Blocks = updates, UpdatedBy = user });
            return await SaveAsync(workout, ct);
        }, ct);

    private static Result<WorkoutEntity> Failure(ApplicationErrorKind kind, string? message = null) =>
        Result<WorkoutEntity>.Failure(new ApplicationError(kind, message));

    private async Task<User?> GetUserAsync(CancellationToken ct) =>
        userService.IsAuthenticated ? await userService.GetCurrentUserAsync(ct) : null;

    private async Task<Result<WorkoutEntity>> MutateAsync(WorkoutId id,
        Func<WorkoutEntity, User, Task<Result<WorkoutEntity>>> mutate, CancellationToken ct)
    {
        if (id.Value == Guid.Empty) return Failure(ApplicationErrorKind.Validation, "Workout id cannot be empty.");
        var user = await GetUserAsync(ct);
        if (user is null) return Failure(ApplicationErrorKind.Unauthorized);
        var workout = await repository.GetTrackedByIdAsync(id, ct);
        if (workout is null) return Failure(ApplicationErrorKind.NotFound);
        if (user.Role != UserRole.Admin && !workout.Ownership.IsOwnedBy(user))
            return Failure(workout.Visibility.IsVisibleToUser(user.Id) ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound);

        try { return await mutate(workout, user); }
        catch (ArgumentException exception) { return Failure(ApplicationErrorKind.Validation, exception.Message); }
        catch (KeyNotFoundException exception) { return Failure(ApplicationErrorKind.NotFound, exception.Message); }
        catch (UnauthorizedAccessException exception) { return Failure(ApplicationErrorKind.Forbidden, exception.Message); }
        catch (InvalidOperationException exception) { return Failure(ApplicationErrorKind.Conflict, exception.Message); }
    }

    private async Task<Result<WorkoutEntity>> SaveAsync(WorkoutEntity workout, CancellationToken ct)
    {
        await repository.UpdateAsync(workout, ct);
        return await ReadSavedAsync(workout, ct);
    }

    private async Task<Result<WorkoutEntity>> ReadSavedAsync(WorkoutEntity workout, CancellationToken ct) =>
        Result<WorkoutEntity>.SuccessResult(await repository.GetByIdAsync(workout.Id, ct) ?? workout);

    private async Task<IReadOnlyCollection<WorkoutBlockAssignmentUpdate>> PrepareAssignmentsAsync(
        WorkoutEntity workout, IReadOnlyList<WorkoutBlockAssignmentInput> inputs, User user, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var assignments = workout.Blocks.ToDictionary(item => item.Id);
        var ordered = inputs.Select((item, index) => (Input: item, Sequence: item.Sequence ?? index + 1))
            .OrderBy(item => item.Sequence).ToArray();
        if (!ordered.Select(item => item.Sequence).SequenceEqual(Enumerable.Range(1, inputs.Count)))
            throw new ArgumentException("Workout block sequences must start at one and be contiguous.");
        var ids = inputs.Select(item => item.Id).OfType<WorkoutBlockAssignmentId>().ToArray();
        if (ids.Distinct().Count() != ids.Length || ids.Any(id => !assignments.ContainsKey(id)))
            throw new ArgumentException("Assignment identifiers must be unique and belong to this workout.");

        var lookup = await ResolveExercisesAsync(inputs, workout, ct);
        var updates = new List<WorkoutBlockAssignmentUpdate>();
        var pending = new List<(WorkoutBlock Existing, WorkoutBlock Replacement)>();
        foreach (var (input, sequence) in ordered)
        {
            WorkoutBlock block;
            if (input.Id is not { } id)
            {
                block = await ResolveNewBlockAsync(input, user, lookup, ct);
            }
            else
            {
                block = assignments[id].WorkoutBlock;
                if (input.WorkoutBlockId is { } requestedId && requestedId != block.Id)
                    throw new ArgumentException("An existing assignment cannot reference a different block directly.");

                if (input.Block is { } content)
                {
                    var candidate = WorkoutStructureFactory.BuildBlock(content, user, lookup.GetValueOrDefault, block);
                    if (!WorkoutStructureFactory.SameContent(block, candidate))
                    {
                        var shared = await blockRepository.HasOtherAssignmentsAsync(block.Id, id, ct) ||
                            inputs.Any(other => other.Id != id && other.WorkoutBlockId == block.Id);
                        if (shared)
                        {
                            block = WorkoutStructureFactory.BuildBlock(content, user, lookup.GetValueOrDefault, block, clone: true);
                        }
                        else
                        {
                            if (user.Role != UserRole.Admin && !block.Ownership.IsOwnedBy(user))
                                throw new UnauthorizedAccessException("The workout block belongs to another owner.");
                            pending.Add((block, candidate));
                        }
                    }
                }
            }

            updates.Add(new WorkoutBlockAssignmentUpdate { Id = input.Id, Sequence = sequence, WorkoutBlock = block });
        }

        foreach (var (existing, replacement) in pending)
        {
            existing.ApplyContent(replacement, user);
        }

        return updates;
    }

    private async Task<WorkoutBlock> ResolveNewBlockAsync(WorkoutBlockAssignmentInput input, User user,
        IReadOnlyDictionary<ExerciseId, ExerciseEntity> exercises, CancellationToken ct)
    {
        if (input.Block is { } content && (input.WorkoutBlockId is null || input.WorkoutBlockId.Value.Value == Guid.Empty))
            return WorkoutStructureFactory.BuildBlock(content, user, exercises.GetValueOrDefault);

        if (input.Block is not null || input.WorkoutBlockId is not { } id || id.Value == Guid.Empty)
            throw new ArgumentException("Supply either a new block or an existing workout block identifier.");

        var block = await blockRepository.GetTrackedByIdAsync(id, ct);
        if (block is null || user.Role != UserRole.Admin && !block.Ownership.IsOwnedBy(user) && !block.Visibility.IsVisibleToUser(user.Id))
            throw new KeyNotFoundException("Workout block was not found.");

        return block;
    }

    private async Task<IReadOnlyDictionary<ExerciseId, ExerciseEntity>> ResolveExercisesAsync(
        IReadOnlyList<WorkoutBlockAssignmentInput> inputs, WorkoutEntity workout, CancellationToken ct)
    {
        var steps = inputs.SelectMany(item => item.Block?.Segments ?? [])
            .SelectMany(segment => segment.Steps ?? []).ToArray();
        var prescriptions = steps.Select(step => step.Prescription).OfType<PRLab.Domain.Model.Value.Prescription.Workout.WorkoutStepPrescription>();
        var references = prescriptions.SelectMany(prescription =>
            (prescription.Partition?.RepeatDetails.Select(repeat => repeat.LoadTarget) ?? []).Append(prescription.LoadTarget))
            .Select(load => load?.LoadReference).OfType<PRLab.Domain.Model.Value.Prescription.Load.LoadReference>().ToArray();

        var existing = workout.Blocks.SelectMany(item => item.WorkoutBlock.Segments).SelectMany(segment => segment.Steps)
            .Select(step => step.Exercise).OfType<ExerciseEntity>().DistinctBy(exercise => exercise.Id).ToDictionary(exercise => exercise.Id);
        foreach (var id in steps.Select(step => step.ExerciseId).OfType<ExerciseId>().Distinct())
        {
            if (id.Value == Guid.Empty) throw new ArgumentException("Exercise identifiers cannot be empty.");
            var exercise = await exerciseRepository.GetTrackedByIdAsync(id, ct) ??
                throw new ArgumentException($"Exercise '{id.Value}' was not found.");
            existing[id] = exercise;
        }

        foreach (var id in references.Select(reference => reference.ExerciseId).OfType<ExerciseId>().Distinct())
        {
            if (!await exerciseRepository.ExistsAsync(id, ct)) throw new ArgumentException("Referenced load exercise was not found.");
        }
        foreach (var id in references.Select(reference => reference.MovementId).OfType<MovementId>().Distinct())
        {
            if (!await movementRepository.ExistsAsync(id, ct)) throw new ArgumentException("Referenced load movement was not found.");
        }

        return existing;
    }
}


