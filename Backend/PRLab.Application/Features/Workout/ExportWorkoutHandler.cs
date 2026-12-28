using MediatR;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;
using Entity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed class ExportWorkoutHandler(
    IWorkoutRepository repository,
    ICurrentUserService userService,
    ISelectedEntityExporter<Entity> exporter,
    IEnumerable<IDatasetExportFormat> formats) : IRequestHandler<ExportWorkoutQuery, Result<EntityExportDocument>>
{
    public Task<Result<EntityExportDocument>> Handle(ExportWorkoutQuery request, CancellationToken cancellationToken)
    {
        var format = formats.SingleOrDefault(item => item.Capability.Id == request.Format &&
            item.Capability.EntityTypes.Contains(EntityType.Workout));
        if (request.Format is null or "import-json")
        {
            return SelectedEntityExport.ExecuteAsync(request.EntityIds, id => id.Value, repository.GetByIdAsync,
                userService, exporter, "entityIds", "Select at least one valid workout identifier.", cancellationToken);
        }

        if (format is null)
        {
            return Task.FromResult(Result<EntityExportDocument>.Failure(ApplicationError.Validation("format", "Unsupported export format or entity.")));
        }

        return SelectedEntityExport.ExecuteAsync<Entity, PRLab.Domain.Model.Value.Identifier.WorkoutId>(
            request.EntityIds, id => id.Value, repository.GetByIdAsync, userService,
            async (entities, ct) => new EntityExportDocument(
                exporter.ImportFileName.Replace(".import.json", format.Capability.Extension, StringComparison.Ordinal),
                await format.ConvertAsync(entities, ct), format.Capability.ContentType),
            "entityIds", "Select at least one valid workout identifier.", cancellationToken);
    }
}
