using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Workout;

public sealed class WorkoutAnalysisRequestHandler(IWorkoutAnalysisService service, ICurrentUserService users) :
    IRequestHandler<GetWorkoutAnalysisProfilesQuery, Result<WorkoutAnalysisProfiles>>,
    IRequestHandler<AnalyzeWorkoutSourceQuery, Result<WorkoutAnalysisResult>>,
    IRequestHandler<ValidateWorkoutReviewQuery, Result<WorkoutReviewValidation>>,
    IRequestHandler<GenerateWorkoutReviewQuery, Result<WorkoutReviewGeneration>>
{
    public Task<Result<WorkoutAnalysisProfiles>> Handle(GetWorkoutAnalysisProfilesQuery request, CancellationToken ct) =>
        ExecuteAsync(_ => service.GetProfilesAsync(ct), ct);

    public Task<Result<WorkoutAnalysisResult>> Handle(AnalyzeWorkoutSourceQuery request, CancellationToken ct) =>
        ExecuteAsync(user => service.AnalyzeAsync(request, user, ct), ct);

    public Task<Result<WorkoutReviewValidation>> Handle(ValidateWorkoutReviewQuery request, CancellationToken ct) =>
        ExecuteAsync(user => service.ValidateAsync(request.Review, user, ct), ct);

    public Task<Result<WorkoutReviewGeneration>> Handle(GenerateWorkoutReviewQuery request, CancellationToken ct) =>
        ExecuteAsync(user => service.GenerateAsync(request, user, ct), ct);

    private async Task<Result<T>> ExecuteAsync<T>(Func<User, Task<T>> action, CancellationToken ct)
    {
        var user = users.IsAuthenticated ? await users.GetCurrentUserAsync(ct) : null;
        if (user is null) return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        if (user.Role != UserRole.Admin) return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Forbidden));
        try
        {
            return Result<T>.SuccessResult(await action(user));
        }
        catch (Exception exception) when (exception is WorkoutImportException or ArgumentException or InvalidOperationException)
        {
            return Result<T>.Failure(ApplicationError.Validation("analysis", exception.Message));
        }
    }
}

