using MediatR;
using PRLab.Application.Features.SeedExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed class ExportWorkoutSeedHandler(
    IWorkoutRepository repository,
    ICurrentUserService userService,
    ISelectedSeedExporter<Entity> exporter) : IRequestHandler<ExportWorkoutSeedQuery, Result<SeedExportDocument>>
{
    public Task<Result<SeedExportDocument>> Handle(ExportWorkoutSeedQuery request, CancellationToken cancellationToken) =>
        SelectedSeedExport.ExecuteAsync(
            request.EntityIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "entityIds",
            "Select at least one valid workout identifier.",
            cancellationToken);
}
