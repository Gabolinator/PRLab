using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal sealed class WorkoutImportBlockFactory
{
    private readonly List<WorkoutImportMaterializationIssue> warnings = [];
    private readonly WorkoutImportSegmentFactory segmentFactory;

    public WorkoutImportBlockFactory(WorkoutImportCatalogs catalogs)
    {
        segmentFactory = new WorkoutImportSegmentFactory(new WorkoutImportStepFactory(catalogs, warnings));
    }

    public IReadOnlyList<WorkoutImportMaterializationIssue> Warnings => warnings;

    public WorkoutBlock CreateFromDraftRows(
        IReadOnlyList<WorkoutImportRowDraft> draftRows,
        User user)
    {
        ArgumentNullException.ThrowIfNull(draftRows);
        ArgumentNullException.ThrowIfNull(user);

        if (draftRows.Count == 0)
        {
            throw new ArgumentException(
                "At least one draft row is required.",
                nameof(draftRows));
        }

        var block = WorkoutBlock.NewImported(
            "General Training",
            WorkoutBlockType.Custom,
            user,
            BlockRepeatPrescription.Once());

        for (var sequence = 0;
             sequence < draftRows.Count;
             sequence++)
        {
            var segment = segmentFactory.CreateSegmentFromRow(
                block.Id,
                sequence + 1,
                draftRows[sequence]);

            block.AddSegment(segment);
        }

        return block;
    }

    public WorkoutBlock CreateFromBlockDraft(
        WorkoutBlockImportDraft draftBlock,
        User user)
    {
        ArgumentNullException.ThrowIfNull(draftBlock);
        ArgumentNullException.ThrowIfNull(user);

        if (string.IsNullOrWhiteSpace(draftBlock.Name))
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidBlock,
                "An explicit workout block requires a name.");
        }

        if (WorkoutImportIntervalValidation.GetBlockIssue(draftBlock) is { } intervalIssue)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidBlock,
                intervalIssue);
        }

        var type = draftBlock.BlockType ?? WorkoutBlockType.Custom;

        var repeatPrescription =
            CreateBlockRepeatPrescription(draftBlock);

        var block = WorkoutBlock.NewImported(
            draftBlock.Name,
            type,
            user,
            repeatPrescription);

        var defaultIntensity =
            ResolveBlockIntensity(draftBlock);

        var orderedSegments =
            draftBlock.Segments
                .OrderBy(segment => segment.Order ?? int.MaxValue)
                .ToList();

        for (var segmentIndex = 0;
             segmentIndex < orderedSegments.Count;
             segmentIndex++)
        {
            var segment = segmentFactory.CreateSegmentFromDraft(
                block.Id,
                segmentIndex + 1,
                orderedSegments[segmentIndex],
                defaultIntensity);

            block.AddSegment(segment);
        }

        return block;
    }

    private static BlockRepeatPrescription CreateBlockRepeatPrescription(
        WorkoutBlockImportDraft draftBlock)
    {
        try
        {
            return CreateRepeatPrescription(draftBlock);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Block '{draftBlock.Name}' has an invalid repeat prescription: {exception.Message}",
                exception);
        }
    }

    private static BlockRepeatPrescription CreateRepeatPrescription(
        WorkoutBlockImportDraft draftBlock)
    {
        var restBetweenRepeats =
            draftBlock.RestBetweenRepeatsSeconds is { } seconds
                ? RestTarget.SecondsDuration(seconds)
                : null;

        if (draftBlock.RepeatCount == 1 &&
            restBetweenRepeats is null)
        {
            return BlockRepeatPrescription.Once();
        }

        return BlockRepeatPrescription.Repeat(
            repeatCount: draftBlock.RepeatCount,
            prepareTime: null,
            restAfterBlock: null,
            restBetweenRepeats: restBetweenRepeats,
            estimatedRepeatDuration: null);
    }

    private static TargetIntensity? ResolveBlockIntensity(
        WorkoutBlockImportDraft draftBlock) =>
        draftBlock.Intensity is { } level
            ? TargetIntensity.Qualitative(level)
            : null;
}
