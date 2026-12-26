using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.SeedImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.Workout;

public sealed class WorkoutImportRequestHandler(
    IWorkoutImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewWorkoutImportQuery, Result<WorkoutImportPreviewResult>>,
    IRequestHandler<ExecuteWorkoutImportCommand, Result<WorkoutImportBatchResult>>
{
    public async Task<Result<WorkoutImportPreviewResult>> Handle(PreviewWorkoutImportQuery request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<WorkoutImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), cancellationToken);
        return Result<WorkoutImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<WorkoutImportBatchResult>> Handle(ExecuteWorkoutImportCommand request, CancellationToken cancellationToken)
    {
        var error = await SeedImportRequestPolicy.ValidateAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<WorkoutImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, SeedImportRequestPolicy.ResolveOptions(request.Mode), request.SelectedItemIds, cancellationToken);
        return Result<WorkoutImportBatchResult>.SuccessResult(result);
    }

}
