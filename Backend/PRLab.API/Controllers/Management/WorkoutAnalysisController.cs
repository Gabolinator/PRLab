using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.Mapper.Management.WorkoutMappers;
using PRLab.API.Modularity;
using PRLab.Application.Features.Workout;
using PRLab.Application.Results;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Model.Source;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/workouts/analysis")]
public sealed class WorkoutAnalysisController(ISender sender, IOptions<WorkoutImportOptions> options) : ControllerBase
{
    [HttpGet("profiles")]
    [ProducesResponseType<WorkoutAnalysisProfiles>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutAnalysisProfiles>> GetAnalysisProfiles(CancellationToken ct)
    {
        var result = await sender.Send(new GetWorkoutAnalysisProfilesQuery(), ct);
        return result.TryGetValue(out var profiles) ? Ok(profiles) : this.ToHttpFailure(result);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<WorkoutAnalysisResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutAnalysisResultDTO>> AnalyzeWorkoutSource(IFormFile sourceFile, [FromForm] string? profileId, IFormFile? profileFile, CancellationToken ct)
    {
        if (sourceFile.Length <= 0 || sourceFile.Length > options.Value.MaxWorkbookBytes)
            return this.ToHttpFailure(Result<WorkoutAnalysisResult>.Failure(ApplicationError.Validation("sourceFile", "Workbook exceeds its upload limit or is empty.")));
        if (profileFile is not null && (profileFile.Length <= 0 || profileFile.Length > options.Value.MaxProfileBytes ||
            !profileFile.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
            return this.ToHttpFailure(Result<WorkoutAnalysisResult>.Failure(ApplicationError.Validation("profileFile", "Choose a JSON profile within the configured upload limit.")));
        if ((profileFile is null) == string.IsNullOrWhiteSpace(profileId))
            return this.ToHttpFailure(Result<WorkoutAnalysisResult>.Failure(ApplicationError.Validation("profile", "Choose exactly one profile source.")));

        var source = WorkoutImportSource.FromFile(Path.GetFileName(sourceFile.FileName.Replace('\\', '/')), await ReadAsync(sourceFile, ct), sourceFile.ContentType);
        var result = await sender.Send(new AnalyzeWorkoutSourceQuery(source, profileId, profileFile is null ? null : await ReadAsync(profileFile, ct)), ct);
        return result.TryGetValue(out var analysis) ? Ok(WorkoutAnalysisMapper.ToResult(analysis)) : this.ToHttpFailure(result);
    }

    [HttpPost("validate")]
    [ProducesResponseType<WorkoutReviewValidation>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutReviewValidation>> ValidateWorkoutReview(WorkoutAnalysisReviewDTO review, CancellationToken ct)
    {
        try
        {
            var result = await sender.Send(new ValidateWorkoutReviewQuery(WorkoutAnalysisMapper.ToReview(review)), ct);
            return result.TryGetValue(out var validation) ? Ok(validation) : this.ToHttpFailure(result);
        }
        catch (ArgumentException exception)
        {
            return this.ToHttpFailure(Result<WorkoutReviewValidation>.Failure(ApplicationError.Validation("review", exception.Message)));
        }
    }

    [HttpPost("format")]
    [ProducesResponseType<WorkoutReviewFormattedContent>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutReviewFormattedContent>> FormatWorkoutReview(FormatWorkoutReviewDTO request, CancellationToken ct)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request.Workout);
            var result = await sender.Send(new FormatWorkoutReviewQuery(WorkoutAnalysisMapper.ToItem(request.Workout), request.Format), ct);
            return result.TryGetValue(out var document) ? Ok(document) : this.ToHttpFailure(result);
        }
        catch (ArgumentException exception)
        {
            return this.ToHttpFailure(Result<WorkoutReviewFormattedContent>.Failure(ApplicationError.Validation("workout", exception.Message)));
        }
    }

    [HttpPost("generate")]
    [ProducesResponseType<WorkoutReviewGenerationDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutReviewGenerationDTO>> GenerateWorkoutReview(GenerateWorkoutReviewDTO request, CancellationToken ct)
    {
        try
        {
            var result = await sender.Send(new GenerateWorkoutReviewQuery(WorkoutAnalysisMapper.ToReview(request.Review),
                request.Digest, request.SelectedIds, request.Preview), ct);
            return result.TryGetValue(out var generation)
                ? Ok(new WorkoutReviewGenerationDTO(generation.Validation, generation.Json,
                    generation.Preview is null ? null : PRLab.API.Mapper.Management.WorkoutImportMapper.ToPreviewResult(generation.Preview)))
                : this.ToHttpFailure(result);
        }
        catch (ArgumentException exception)
        {
            return this.ToHttpFailure(Result<WorkoutReviewGeneration>.Failure(ApplicationError.Validation("review", exception.Message)));
        }
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }
}


