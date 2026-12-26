using MediatR;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Application.Features.EntityImport;

using PRLab.Application.Features.Equipment;

namespace PRLab.Application.Features.Exercise;

public sealed class ExerciseImportRequestHandler(
    IExerciseImportService importService, ICurrentUserService userService) :
    IRequestHandler<PreviewExerciseImportQuery, Result<ExerciseImportPreviewResult>>,
    IRequestHandler<ExecuteExerciseImportCommand, Result<ExerciseImportBatchResult>>
{
    public async Task<Result<ExerciseImportPreviewResult>> Handle(PreviewExerciseImportQuery request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<ExerciseImportPreviewResult>.Failure(error);
        }

        var result = await importService.PreviewAsync(request.Json, options!, cancellationToken);
        return Result<ExerciseImportPreviewResult>.SuccessResult(result);
    }

    public async Task<Result<ExerciseImportBatchResult>> Handle(ExecuteExerciseImportCommand request, CancellationToken cancellationToken)
    {
        var (error, options) = await EntityImportRequestPolicy.ResolveAsync(userService, request.Mode, cancellationToken);
        if (error is not null)
        {
            return Result<ExerciseImportBatchResult>.Failure(error);
        }

        var result = await importService.ExecuteAsync(request.Json, options!, request.SelectedItemIds, cancellationToken);
        return Result<ExerciseImportBatchResult>.SuccessResult(result);
    }

}
