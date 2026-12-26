using MediatR;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed class ExportWorkoutHandler(
    IWorkoutRepository repository,
    ICurrentUserService userService,
    ISelectedEntityExporter<Entity> exporter) : IRequestHandler<ExportWorkoutQuery, Result<EntityExportDocument>>
{
    public Task<Result<EntityExportDocument>> Handle(ExportWorkoutQuery request, CancellationToken cancellationToken) =>
        SelectedEntityExport.ExecuteAsync(
            request.EntityIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "entityIds",
            "Select at least one valid workout identifier.",
            cancellationToken);
}
