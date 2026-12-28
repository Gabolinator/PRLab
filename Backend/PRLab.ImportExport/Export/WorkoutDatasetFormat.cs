using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Formatting;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Models;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.ImportExport.Export;

public sealed class WorkoutDatasetFormat(
    IFormatter<WorkoutPresentation> formatter,
    IPresentationBuilder<WorkoutPresentationSource, WorkoutPresentation> builder,
    IEquipmentRepository equipmentRepository, IExerciseRepository exerciseRepository,
    IMovementRepository movementRepository) : IDatasetExportFormat
{
    private readonly DocumentFormatDefinition definition = formatter.Format;

    public ExportFormatCapability Capability => new(definition.Id, definition.DisplayName, definition.Extension,
        definition.ContentType, [EntityType.Workout]);

    public async Task<byte[]> ConvertAsync<TEntity>(IReadOnlyCollection<TEntity> entities, CancellationToken ct)
    {
        if (typeof(TEntity) != typeof(Workout))
        {
            throw new ArgumentException("This export format requires workouts.", nameof(entities));
        }

        var equipment = await equipmentRepository.ListAsync(ct);
        var equipmentNames = equipment.ToDictionary(item => item.Id, item => item.Name);
        var exercises = await exerciseRepository.ListAsync(ct);
        var exerciseNames = exercises.ToDictionary(item => item.Id, item => item.Name);
        var movements = await movementRepository.ListAsync(ct);
        var movementNames = movements.ToDictionary(item => item.Id, item => item.Name);
        var presentations = entities.Cast<Workout>().OrderBy(workout => workout.Name)
            .ThenBy(workout => workout.Id.Value)
            .Select(workout => builder.Build(new(workout, equipmentNames, exerciseNames, movementNames))).ToArray();
        ct.ThrowIfCancellationRequested();
        return formatter.FormatDocument(presentations).Content.ToArray();
    }
}
