using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Workout;

public sealed record FormatWorkoutReviewQuery(WorkoutReviewItem Workout, string Format) : IRequest<Result<WorkoutReviewFormattedContent>>;
public sealed record WorkoutReviewFormattedContent(string Content);

public interface IWorkoutReviewFormattingService
{
    Task<WorkoutReviewFormattedContent> FormatAsync(WorkoutReviewItem workout, string format, CancellationToken ct);
}

public sealed class FormatWorkoutReviewHandler(IWorkoutReviewFormattingService service, ICurrentUserService users)
    : IRequestHandler<FormatWorkoutReviewQuery, Result<WorkoutReviewFormattedContent>>
{
    public async Task<Result<WorkoutReviewFormattedContent>> Handle(FormatWorkoutReviewQuery request, CancellationToken ct)
    {
        var user = users.IsAuthenticated ? await users.GetCurrentUserAsync(ct) : null;
        if (user is null) return Result<WorkoutReviewFormattedContent>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        if (user.Role != UserRole.Admin) return Result<WorkoutReviewFormattedContent>.Failure(new ApplicationError(ApplicationErrorKind.Forbidden));

        try
        {
            return Result<WorkoutReviewFormattedContent>.SuccessResult(await service.FormatAsync(request.Workout, request.Format, ct));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            return Result<WorkoutReviewFormattedContent>.Failure(ApplicationError.Validation("workout",
                $"Unable to format this review. Correct the affected fields in Structured view and try again. {exception.Message}"));
        }
    }
}
